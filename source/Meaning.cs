using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Globalization;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace SkillBoxApp {
    // all-MiniLM-L6-v2 (a 6-layer BERT, 384 wide) run on the CPU: text in, meaning vector out.
    public sealed class Embedder {
        const int Width=384,Heads=12,HeadSize=32,Inner=1536,Layers=6,MaxTokens=256;
        readonly Dictionary<string,int> vocab=new Dictionary<string,int>(StringComparer.Ordinal);
        readonly Dictionary<string,float[]> w=new Dictionary<string,float[]>(StringComparer.Ordinal);
        public Embedder(string folder){
            string[] lines=File.ReadAllLines(Path.Combine(folder,"vocab.txt"),Encoding.UTF8);
            for(int i=0;i<lines.Length;i++)if(!vocab.ContainsKey(lines[i]))vocab[lines[i]]=i;
            byte[] data=File.ReadAllBytes(Path.Combine(folder,"model.safetensors"));
            int size=(int)BitConverter.ToInt64(data,0);
            var header=(Dictionary<string,object>)new JavaScriptSerializer().DeserializeObject(Encoding.UTF8.GetString(data,8,size));
            foreach(var pair in header){
                var info=pair.Value as Dictionary<string,object>;object dtype;if(info==null||!info.TryGetValue("dtype",out dtype)||(string)dtype!="F32")continue;
                var offsets=(object[])info["data_offsets"];int start=Convert.ToInt32(offsets[0]),end=Convert.ToInt32(offsets[1]);
                var values=new float[(end-start)/4];Buffer.BlockCopy(data,8+size+start,values,0,end-start);w[pair.Key]=values;
            }
        }
        static bool IsPunctuation(char c){return (c>=33&&c<=47)||(c>=58&&c<=64)||(c>=91&&c<=96)||(c>=123&&c<=126)||Char.IsPunctuation(c);}
        // BERT uncased: lowercase, strip accents, split spaces and punctuation, then greedy WordPiece.
        public List<int> Tokenize(string text){
            int unk=vocab["[UNK]"];var ids=new List<int>{vocab["[CLS]"]};var words=new List<string>();var word=new StringBuilder();
            foreach(char c in (text??"").Normalize(NormalizationForm.FormD).ToLowerInvariant()){
                if(CharUnicodeInfo.GetUnicodeCategory(c)==UnicodeCategory.NonSpacingMark||c==0||c==0xFFFD||(Char.IsControl(c)&&!Char.IsWhiteSpace(c)))continue;
                bool split=Char.IsWhiteSpace(c),alone=IsPunctuation(c)||(c>=0x4E00&&c<=0x9FFF);
                if((split||alone)&&word.Length>0){words.Add(word.ToString());word.Clear();}
                if(alone)words.Add(c.ToString());else if(!split)word.Append(c);
            }
            if(word.Length>0)words.Add(word.ToString());
            foreach(string piece in words){
                if(piece.Length>100){ids.Add(unk);continue;}
                var parts=new List<int>();int start=0;
                while(start<piece.Length){
                    int end=piece.Length,found=-1;
                    while(start<end){int id;if(vocab.TryGetValue((start>0?"##":"")+piece.Substring(start,end-start),out id)){found=id;break;}end--;}
                    if(found<0){parts=null;break;}
                    parts.Add(found);start=end;
                }
                if(parts==null)ids.Add(unk);else ids.AddRange(parts);
                if(ids.Count>=MaxTokens-1)break;
            }
            if(ids.Count>MaxTokens-1)ids.RemoveRange(MaxTokens-1,ids.Count-(MaxTokens-1));
            ids.Add(vocab["[SEP]"]);return ids;
        }
        public float[] Embed(string text){
            var ids=Tokenize(text);int n=ids.Count;var x=new float[n*Width];
            float[] word=w["embeddings.word_embeddings.weight"],position=w["embeddings.position_embeddings.weight"],type=w["embeddings.token_type_embeddings.weight"];
            for(int t=0;t<n;t++)for(int i=0;i<Width;i++)x[t*Width+i]=word[ids[t]*Width+i]+position[t*Width+i]+type[i];
            Norm(x,n,"embeddings.LayerNorm");
            for(int layer=0;layer<Layers;layer++){
                string p="encoder.layer."+layer+".";
                float[] q=Dense(x,n,Width,p+"attention.self.query",Width),k=Dense(x,n,Width,p+"attention.self.key",Width),v=Dense(x,n,Width,p+"attention.self.value",Width);
                var context=new float[n*Width];float scale=1f/(float)Math.Sqrt(HeadSize);
                Parallel.For(0,Heads,h=>{
                    var scores=new float[n];int o=h*HeadSize;
                    for(int i=0;i<n;i++){
                        float max=float.MinValue,sum=0;
                        for(int j=0;j<n;j++){float dot=0;for(int d=0;d<HeadSize;d++)dot+=q[i*Width+o+d]*k[j*Width+o+d];scores[j]=dot*scale;if(scores[j]>max)max=scores[j];}
                        for(int j=0;j<n;j++){scores[j]=(float)Math.Exp(scores[j]-max);sum+=scores[j];}
                        for(int j=0;j<n;j++){float a=scores[j]/sum;for(int d=0;d<HeadSize;d++)context[i*Width+o+d]+=a*v[j*Width+o+d];}
                    }
                });
                var attended=Dense(context,n,Width,p+"attention.output.dense",Width);
                for(int i=0;i<x.Length;i++)x[i]+=attended[i];Norm(x,n,p+"attention.output.LayerNorm");
                var inner=Dense(x,n,Width,p+"intermediate.dense",Inner);
                for(int i=0;i<inner.Length;i++){double z=inner[i];inner[i]=(float)(.5*z*(1+Erf(z/Math.Sqrt(2))));}
                var output=Dense(inner,n,Inner,p+"output.dense",Width);
                for(int i=0;i<x.Length;i++)x[i]+=output[i];Norm(x,n,p+"output.LayerNorm");
            }
            var mean=new float[Width];for(int t=0;t<n;t++)for(int i=0;i<Width;i++)mean[i]+=x[t*Width+i]/n;
            double length=Math.Sqrt(mean.Sum(f=>(double)f*f));for(int i=0;i<Width;i++)mean[i]=(float)(mean[i]/length);
            return mean;
        }
        float[] Dense(float[] input,int n,int inWidth,string name,int outWidth){
            float[] weight=w[name+".weight"],bias=w[name+".bias"];var result=new float[n*outWidth];
            Parallel.For(0,outWidth,o=>{int row=o*inWidth;for(int t=0;t<n;t++){float sum=bias[o];int col=t*inWidth;for(int i=0;i<inWidth;i++)sum+=input[col+i]*weight[row+i];result[t*outWidth+o]=sum;}});
            return result;
        }
        void Norm(float[] x,int n,string name){
            float[] gamma=w[name+".weight"],beta=w[name+".bias"];
            for(int t=0;t<n;t++){
                int o=t*Width;double mean=0,variance=0;for(int i=0;i<Width;i++)mean+=x[o+i];mean/=Width;
                for(int i=0;i<Width;i++){double d=x[o+i]-mean;variance+=d*d;}double inverse=1/Math.Sqrt(variance/Width+1e-12);
                for(int i=0;i<Width;i++)x[o+i]=(float)((x[o+i]-mean)*inverse)*gamma[i]+beta[i];
            }
        }
        // Abramowitz-Stegun 7.1.26, error below 1.5e-7: .NET Framework has no Math.Erf.
        static double Erf(double z){double t=1/(1+.3275911*Math.Abs(z));double y=1-((((1.061405429*t-1.453152027)*t+1.421413741)*t-.284496736)*t+.254829592)*t*Math.Exp(-z*z);return z>=0?y:-y;}
    }

    // Each skill is embedded as its full text plus one vector per sentence; a skill scores by its
    // best-matching piece, so one clear sentence is not drowned out by a long description.
    // Vectors are keyed by file path and edit time and cached in data/meaning-cache.txt.
    public static class Meaning {
        static Embedder model;
        static readonly object gate=new object();
        static readonly Dictionary<string,List<float[]>> vectors=new Dictionary<string,List<float[]>>(StringComparer.OrdinalIgnoreCase);
        static bool loaded;
        static string Data {get{return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"data");}}
        static string Folder {get{return Path.Combine(Data,"model");}}
        static string CacheFile {get{return Path.Combine(Data,"meaning-cache.txt");}}
        public static bool Available {get{return File.Exists(Path.Combine(Folder,"model.safetensors"))&&File.Exists(Path.Combine(Folder,"vocab.txt"));}}
        static string Key(Skill s){return s.Path+"|"+s.Modified.Ticks;}
        public static List<string> Pieces(Skill s){
            string name=(s.Name??"").Replace('-',' '),text=System.Text.RegularExpressions.Regex.Replace(s.Description??""," +"," ").Trim();
            if(text.Length==0||text==Skill.Missing)text=Prose(s.Body);
            var pieces=new List<string>{name+". "+text};
            foreach(string part in System.Text.RegularExpressions.Regex.Split(text,@"(?<=[.;!?])\s+|\s+[—-]\s+|,\s+(?=(?:use|invoke)\b)",System.Text.RegularExpressions.RegexOptions.IgnoreCase)){string p=part.Trim();if(p.Length>12)pieces.Add(name+": "+p);}
            return pieces;
        }
        static List<float[]> purposes;
        public static bool CategoriesReady {get{return purposes!=null;}}
        // The purpose category closest in meaning to a skill, or null until both are embedded.
        public static string Nearest(Skill s){
            var cats=purposes;List<float[]> v;lock(vectors)vectors.TryGetValue(Key(s),out v);if(cats==null||v==null)return null;
            int best=0;double top=-2;for(int c=0;c<cats.Count;c++){double dot=0;for(int k=0;k<v[0].Length;k++)dot+=v[0][k]*cats[c][k];if(dot>top){top=dot;best=c;}}
            return top<CollectionBuilder.MinFit?"Other":CollectionBuilder.Purposes[best][0];
        }
        // The opening prose of a skill file: no headings, tables, quotes or code.
        static string Prose(string body){
            var kept=new List<string>();bool code=false;
            foreach(string raw in (body??"").Split('\n')){string line=raw.Trim();if(line.StartsWith("```")){code=!code;continue;}if(code||line.Length==0||"#|>".IndexOf(line[0])>=0)continue;kept.Add(line.TrimStart('-','*',' '));if(kept.Sum(k=>k.Length)>1200)break;}
            return System.Text.RegularExpressions.Regex.Replace(String.Join(" ",kept),@"\*\*|`","");
        }
        // The sentence closest in meaning to the whole skill, skipping "Use when…" trigger lines; null until the skill is indexed.
        public static string Pick(Skill s){
            List<float[]> v;lock(vectors)vectors.TryGetValue(Key(s),out v);var pieces=Pieces(s);if(v==null||v.Count!=pieces.Count)return null;
            int prefix=(s.Name??"").Length+2,best=-1;double top=-2;
            for(int i=1;i<pieces.Count;i++){int len=pieces[i].Length-prefix;if(len<30||len>240||System.Text.RegularExpressions.Regex.IsMatch(pieces[i].Substring(prefix),@"^\W*(use|invoke|triggers?)\b",System.Text.RegularExpressions.RegexOptions.IgnoreCase))continue;double dot=0;for(int k=0;k<v[0].Length;k++)dot+=v[0][k]*v[i][k];if(dot>top){top=dot;best=i;}}
            if(best<0)return null;string text=pieces[best].Substring(prefix).Trim().TrimEnd(';',',',':');return text.EndsWith(".")||text.EndsWith("!")||text.EndsWith("?")?text:text+".";
        }
        static Embedder Model(){lock(gate){if(model==null)model=new Embedder(Folder);return model;}}
        public static float[] Embed(string text){return Model().Embed(text);}
        public static List<int> Tokenize(string text){return Model().Tokenize(text);}
        public static bool Ready(IEnumerable<Skill> skills){lock(vectors)return skills.All(s=>vectors.ContainsKey(Key(s)));}
        static string Encode(float[] v){var bytes=new byte[v.Length*4];Buffer.BlockCopy(v,0,bytes,0,bytes.Length);return Convert.ToBase64String(bytes);}
        static float[] Decode(string text){var bytes=Convert.FromBase64String(text);var v=new float[bytes.Length/4];Buffer.BlockCopy(bytes,0,v,0,bytes.Length);return v;}
        public static void Index(IEnumerable<Skill> skills){
            var list=skills.ToList();
            lock(vectors)if(!loaded){loaded=true;try{if(File.Exists(CacheFile))foreach(string line in File.ReadAllLines(CacheFile)){int tab=line.LastIndexOf('\t');if(tab>0)vectors[line.Substring(0,tab)]=line.Substring(tab+1).Split(',').Select(Decode).ToList();}}catch(FormatException){vectors.Clear();}catch(IOException){}}
            if(purposes==null)purposes=CollectionBuilder.Purposes.Select(p=>Embed(p[0]+". "+p[1])).ToList();
            var missing=list.Where(s=>{lock(vectors)return !vectors.ContainsKey(Key(s));}).ToList();
            if(missing.Count==0)return;
            foreach(var s in missing){var v=Pieces(s).Select(Embed).ToList();lock(vectors)vectors[Key(s)]=v;}
            lock(vectors){
                var live=new HashSet<string>(list.Select(Key),StringComparer.OrdinalIgnoreCase);
                try{Directory.CreateDirectory(Data);File.WriteAllLines(CacheFile,vectors.Where(p=>live.Contains(p.Key)).Select(p=>p.Key+"\t"+String.Join(",",p.Value.Select(Encode))));}catch(IOException){}catch(UnauthorizedAccessException){}
            }
        }
        // Best cosine over a skill's pieces, plus a small lift when every typed word literally appears in it.
        public static List<KeyValuePair<Skill,double>> Rank(IEnumerable<Skill> skills,string query,float[] q){
            var terms=query.Split(new[]{' ','\t'},StringSplitOptions.RemoveEmptyEntries);var result=new List<KeyValuePair<Skill,double>>();
            foreach(var s in skills){
                List<float[]> pieces;lock(vectors)vectors.TryGetValue(Key(s),out pieces);if(pieces==null)continue;
                double score=pieces.Max(v=>{double dot=0;for(int i=0;i<v.Length;i++)dot+=v[i]*q[i];return dot;});
                if(terms.Length>0&&terms.All(t=>(s.Name+" "+s.Description).IndexOf(t,StringComparison.OrdinalIgnoreCase)>=0))score+=.08;
                result.Add(new KeyValuePair<Skill,double>(s,score));
            }
            return result.OrderByDescending(p=>p.Value).ToList();
        }
    }
}

using System;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;

namespace SkillBoxApp {
    public sealed class SkillCollection {
        public int Index {get;set;}
        public string Folio {get{return Index.ToString("00");}}
        public string Key {get;set;}
        public string Title {get;set;}
        public string Repository {get;set;}
        public List<Skill> Skills {get;set;}
        public string Accent {get;set;}
        public string CountLabel {get{return Skills.Count+" skills";}}
        public string Caption {get{return Repository=="Local"?"Downloaded collection":Repository;}}
        public string Initial {get{return Title.Substring(0,1).ToUpperInvariant();}}
    }
    public static class CollectionBuilder {
        public static List<SkillCollection> Build(IEnumerable<Skill> source,string query,string tab,string repo) {
            var all=source.ToList();var familyCounts=all.GroupBy(s=>s.Family).ToDictionary(g=>g.Key,g=>g.Count());
            var matching=Catalog.Filter(all,query,tab,repo).ToList();
            var grouped=matching.GroupBy(s=>Key(s,familyCounts));var result=new List<SkillCollection>();
            foreach(var group in grouped){
                var first=group.First();string title=first.Repository;
                if(String.IsNullOrWhiteSpace(title)||title=="Local")title=familyCounts[first.Family]>1?first.Family:"Other";
                else if(title=="linkedin-agent-skill")title="LinkedIn";
                else if(title=="replica-skill")title="Replica";
                else if(title=="unhinged-claude-skills")title="Unhinged";
                else if(title=="master-skills")title="Master skills";
                else title=CultureInfo.InvariantCulture.TextInfo.ToTitleCase(title.Replace('-',' '));
                string[] accents={"#E5D9C0","#DED6C4","#E2DECF","#EBE2CF"};
                int code=0;foreach(char c in group.Key)code=(code+c)%accents.Length;
                result.Add(new SkillCollection {Key=group.Key,Title=title,Repository=first.Repository??"Local",Accent=accents[code],Skills=group.OrderBy(s=>s.Name,StringComparer.OrdinalIgnoreCase).ToList()});
            }
            var ordered=result.OrderByDescending(c=>c.Skills.Count).ThenBy(c=>c.Title,StringComparer.OrdinalIgnoreCase).ToList();for(int i=0;i<ordered.Count;i++)ordered[i].Index=i+1;return ordered;
        }
        static string Key(Skill s,Dictionary<string,int> counts){
            if(!String.IsNullOrEmpty(s.Repository)&&s.Repository!="Local")return "repo:"+s.Repository;
            return counts[s.Family]>1?"family:"+s.Family:"local:personal";
        }
    }
}


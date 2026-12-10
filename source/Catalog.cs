using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Data;
using System.ComponentModel;
using Forms = System.Windows.Forms;

namespace SkillBoxApp {
    public class Skill {
        public string Name { get; set; }
        public string Description { get; set; }
        public const string Missing="A summary is not available for this skill yet.";
        public string Summary {
            get {
                string text=Regex.Replace(Description??"",@"\s+"," ").Trim();
                // No usable description: let the meaning model pick the sentence from the skill's own file that best sums it up.
                if(text.Length==0||text==Missing)return Meaning.Pick(this)??Missing;
                // Author descriptions often begin with a role title, followed by their purpose.
                text=Regex.Replace(text,@"^(?:The\s+)?(?:[A-Z][A-Za-z'-]*\s+){1,4}[A-Z][A-Za-z'-]*\.\s+","");
                text=Regex.Match(text,@"^.*?(?:[.!?](?=\s+[A-Z]|$)|$)").Value;
                int divider=text.IndexOfAny(new[]{';',':'});if(divider>=35)text=text.Substring(0,divider).Trim();
                if(text.Length>320){int end=text.LastIndexOf(' ',317);return text.Substring(0,end>0?end:317).TrimEnd(',',';',':')+"…";}
                return text.Length==0?"A summary is not available for this skill yet.":text.TrimEnd('.')+(text.EndsWith("!")||text.EndsWith("?")?"":".");
            }
        }
        public string Path { get; set; }
        public string Source { get; set; }
        public string Group { get; set; }
        public string Body { get; set; }
        public DateTime Modified { get; set; }
        public bool Pinned { get; set; }
        public string Repository { get; set; }
        public string RepositoryEvidence { get; set; }
        public string Family { get {string key=Regex.Split(Name??"skill",@"[-_:\s]+")[0];if(key.Length==0)key="skill";return key=="li"?"LinkedIn":Char.ToUpperInvariant(key[0])+key.Substring(1);} }
        public string DisplayName { get {return Regex.Replace(Name??"",@"^(hunter|li|replica)[-:]","",RegexOptions.IgnoreCase).Replace('-',' ');} }
        public string PinLabel { get { return Pinned ? "PINNED  /  " + Source : Source; } }
        public string PinMark { get { return Pinned ? "✦" : ""; } }
        public string Initial { get { return String.IsNullOrEmpty(Name) ? "s" : Name.Substring(0,1).ToLowerInvariant(); } }
        public string TileColor { get { return Group=="Plugins" ? "#B7C59B" : (Name.Length%3==0?"#E6AD86":"#C7D1BB"); } }
        public string Invocation { get { return "Use $" + Name + ". Skill instructions: " + Path; } }
        // Plugins ship agents and slash commands next to their skills.
        public string Kind { get { string file=System.IO.Path.GetFileName(Path??"");return file=="SKILL.md"||file==""?"Skill":System.IO.Path.GetFileName(System.IO.Path.GetDirectoryName(Path))=="agents"?"Agent":"Command"; } }
        public string Command { get { return Kind=="Agent" ? "Use the " + Name + " agent" : "/" + Name; } }
    }
    public class Preferences {
        public List<string> Folders { get; set; }
        public string SkillsFolder { get; set; }
        public List<string> Pins { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public bool AlwaysOnTop { get; set; }
        public Preferences() { Folders = new List<string>(); Pins = new List<string>(); X = Double.NaN; Y = Double.NaN; AlwaysOnTop=true; }
    }
    public class ScanResult {
        public List<Skill> Skills = new List<Skill>();
        public List<string> Warnings = new List<string>();
        public string Fingerprint;
    }
    public class SourceFolder {
        public string Path, Label, Group;
        public SourceFolder(string path, string label, string group) { Path = path; Label = label; Group = group; }
    }
    public static partial class Catalog {
        public static string UserHome {
            get {
                string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                if (String.IsNullOrWhiteSpace(home)) home = Environment.GetEnvironmentVariable("USERPROFILE");
                if (String.IsNullOrWhiteSpace(home)) throw new IOException("Windows user profile could not be located. Set CODEX_HOME or add your skills folder.");
                return home;
            }
        }
        public static string CodexHome {
            get { string home = Environment.GetEnvironmentVariable("CODEX_HOME"); return String.IsNullOrWhiteSpace(home) ? System.IO.Path.Combine(UserHome, ".codex") : home; }
        }
        public static string PersonalSkillsHome {
            get { return System.IO.Path.Combine(UserHome,"Downloads","Skills in Claude Code"); }
        }
        public static List<SourceFolder> Roots(string folder) {
            // The folder the user chose plus the Ponytail plugin (asked for by name); no other cached plugins or agent folders.
            var roots=new List<SourceFolder>();if(!String.IsNullOrWhiteSpace(folder))roots.Add(new SourceFolder(folder,"Downloaded","Downloaded"));
            string ponytail=System.IO.Path.Combine(UserHome,".claude","plugins","cache","ponytail","ponytail");
            // Old versions can linger in the cache after an update, so only the newest one counts.
            string newest=Directory.Exists(ponytail)?Directory.GetDirectories(ponytail).OrderByDescending(Directory.GetLastWriteTimeUtc).FirstOrDefault():null;
            if(newest!=null)roots.Add(new SourceFolder(System.IO.Path.Combine(newest,"skills"),"ponytail","Plugin"));
            // A Claude Code plugin dropped into the chosen folder (like ECC) is listed by its manifest name, with its agents and commands.
            if(!String.IsNullOrWhiteSpace(folder)&&Directory.Exists(folder))foreach(string dir in Directory.GetDirectories(folder).Where(IsPlugin))roots.Add(new SourceFolder(dir,PluginName(dir),"Plugin"));
            return roots;
        }
        public static bool IsPlugin(string dir){return File.Exists(System.IO.Path.Combine(dir,".claude-plugin","plugin.json"));}
        static string PluginName(string dir){
            try{var name=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(File.ReadAllText(System.IO.Path.Combine(dir,".claude-plugin","plugin.json")))["name"] as string;if(!String.IsNullOrWhiteSpace(name))return name;}catch(Exception){}
            return System.IO.Path.GetFileName(dir).ToLowerInvariant();
        }
        // Only what Claude Code loads from a plugin: skills/<name>/SKILL.md, agents/*.md and commands/*.md, not the copies a plugin keeps for other tools.
        static IEnumerable<string> PluginFiles(string dir){
            var found=new List<string>();
            string skills=System.IO.Path.Combine(dir,"skills");if(Directory.Exists(skills))foreach(string d in Directory.GetDirectories(skills)){string f=System.IO.Path.Combine(d,"SKILL.md");if(File.Exists(f))found.Add(f);}
            foreach(string kind in new[]{"agents","commands"}){string d=System.IO.Path.Combine(dir,kind);if(Directory.Exists(d))found.AddRange(Directory.GetFiles(d,"*.md",SearchOption.TopDirectoryOnly));}
            return found;
        }
        // Walk iteratively; skip junctions/symlinks to avoid loops and arbitrary subtree traversal.
        public static IEnumerable<string> Files(string root, List<string> warnings) {
            var found = new List<string>(); var pending = new Stack<string>();
            if (!Directory.Exists(root)) return found;
            pending.Push(root);
            while (pending.Count > 0) {
                string dir = pending.Pop();
                try {
                    found.AddRange(Directory.GetFiles(dir, "SKILL.md", SearchOption.TopDirectoryOnly));
                    foreach (string child in Directory.GetDirectories(dir)) {
                        string n = System.IO.Path.GetFileName(child);
                        if (n == ".git" || n == "node_modules" || n == ".venv" || IsPlugin(child)) continue;
                        if ((File.GetAttributes(child) & FileAttributes.ReparsePoint) == 0) pending.Push(child);
                    }
                } catch (UnauthorizedAccessException) { warnings.Add("Access denied: " + dir); }
                  catch (IOException) { warnings.Add("Could not read: " + dir); }
            }
            return found;
        }
        static string Unquote(string s) {
            s = s.Trim();
            if (s.Length > 1 && s[0] == '"' && s[s.Length - 1] == '"') {
                try { return new JavaScriptSerializer().Deserialize<string>(s); } catch { return s.Substring(1, s.Length - 2); }
            }
            if (s.Length > 1 && s[0] == '\'' && s[s.Length - 1] == '\'') return s.Substring(1, s.Length - 2).Replace("''", "'");
            return Regex.Replace(s, @"\s+#.*$", "").Trim();
        }
        public static Skill Parse(string path, string source, string group) {
            string raw = File.ReadAllText(path, Encoding.UTF8).TrimStart('\uFEFF');
            string name = System.IO.Path.GetFileName(path) == "SKILL.md" ? System.IO.Path.GetFileName(System.IO.Path.GetDirectoryName(path)) : System.IO.Path.GetFileNameWithoutExtension(path);
            string description = Skill.Missing;
            string body = raw;
            string[] lines = raw.Replace("\r\n", "\n").Split('\n');
            if (lines.Length > 0 && lines[0].Trim() == "---") {
                int end = Array.FindIndex(lines, 1, l => l.Trim() == "---" || l.Trim() == "...");
                if (end > 0) {
                    for (int i = 1; i < end; i++) {
                        Match match = Regex.Match(lines[i], @"^(name|description):\s*(.*)$");
                        if (!match.Success) continue;
                        string value = match.Groups[2].Value.Trim();
                        if (value.StartsWith(">") || value.StartsWith("|")) {
                            bool literal = value.StartsWith("|"); var block = new List<string>();
                            while (i + 1 < end && (String.IsNullOrWhiteSpace(lines[i + 1]) || Char.IsWhiteSpace(lines[i + 1][0]))) block.Add(lines[++i].Trim());
                            value = String.Join(literal ? "\n" : " ", block).Trim();
                        } else {
                            // YAML also permits a quoted or plain scalar to continue on indented lines.
                            while (i + 1 < end && lines[i + 1].Length > 0 && Char.IsWhiteSpace(lines[i + 1][0])) value += " " + lines[++i].Trim();
                            value = Unquote(value);
                        }
                        if (match.Groups[1].Value == "name" && value.Length > 0) name = value;
                        if (match.Groups[1].Value == "description" && value.Length > 0) description = value;
                    }
                    body = String.Join("\n", lines.Skip(end + 1)).Trim();
                }
            }
            return new Skill { Name = name, Description = description, Path = System.IO.Path.GetFullPath(path), Source = source, Group = group, Body = body, Modified = File.GetLastWriteTimeUtc(path) };
        }
        public static ScanResult Scan(IEnumerable<SourceFolder> roots) {
            var r = new ScanResult(); var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var fingerprint = new StringBuilder();
            foreach (SourceFolder root in roots) {
                foreach (string file in (IsPlugin(root.Path) ? PluginFiles(root.Path) : Files(root.Path, r.Warnings)).OrderBy(p => p, StringComparer.OrdinalIgnoreCase)) {
                    if (!seen.Add(System.IO.Path.GetFullPath(file))) continue;
                    try {
                        var skill = Parse(file, root.Label, root.Group);if(root.Group=="Plugin")skill.Name=root.Label+":"+skill.Name;SetRepository(skill,root);r.Skills.Add(skill);
                        fingerprint.Append(skill.Path).Append(skill.Name).Append(skill.Description).Append(skill.Body).Append(skill.Modified.Ticks).Append(skill.Repository);
                    } catch (IOException) { r.Warnings.Add("Temporarily unavailable: " + file); }
                      catch (UnauthorizedAccessException) { r.Warnings.Add("Access denied: " + file); }
                }
            }
            r.Skills = r.Skills.OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase).ThenBy(s => s.Path).ToList();
            r.Fingerprint = fingerprint.ToString(); return r;
        }
        public static List<Skill> Filter(IEnumerable<Skill> skills, string query, string filter,string repository="All repos") {
            var terms = query.Split(new char[] {' ', '\t', '\n'}, StringSplitOptions.RemoveEmptyEntries);
            return skills.Where(s => (repository=="All repos"||s.Repository==repository) && (filter == "All" || (filter == "Pinned" ? s.Pinned : s.Group == filter)) && terms.All(t => (s.Name + " " + s.Description + " " + s.Source+" "+s.Repository+" "+s.Family+" "+s.Kind).IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0))
                .OrderBy(s=>s.Family,StringComparer.OrdinalIgnoreCase).ThenByDescending(s => s.Pinned).ThenBy(s => s.Name, StringComparer.OrdinalIgnoreCase).ThenBy(s => s.Path).ToList();
        }
    }

}



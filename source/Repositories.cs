using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace SkillBoxApp {
    public static partial class Catalog {
        static readonly string[] Unhinged=("apollo-13 autopilot-chaos basement-hacker caffeine-overdose chinese-grandpa cowboy-coder crackhead-energy divorced-dad duct-tape-dev feral-goblin gas-station-genius goblin-mode keyboard-gremlin macgyver meth-lab panic-mode questionable-engineering rage-compile redneck-engineer schizotech sleep-deprived-founder speedrun tax-fraud weaponized-autism zero-sleep").Split(' ');
        // Published collection matches are distinct from recorded installation provenance.
        public static void SetRepository(Skill skill,SourceFolder root) {
            string remote=FindRemote(Path.GetDirectoryName(skill.Path),root.Path);
            if(!String.IsNullOrEmpty(remote)){skill.Repository=RemoteName(remote);skill.RepositoryEvidence="Recorded Git origin: "+remote;return;}
            string recorded=LockedSource(skill.Name);
            if(!String.IsNullOrEmpty(recorded)){skill.Repository=recorded;skill.RepositoryEvidence="Recorded in the skill install lock file";return;}
            if(skill.Group=="Plugins") {skill.Repository=skill.Source.Replace("Plugin / ","");skill.RepositoryEvidence="Local Codex plugin package; a Git repository URL was not recorded.";return;}
            string folder=Path.GetDirectoryName(skill.Path),license=Path.Combine(folder,"LICENSE");
            bool jake=File.Exists(license)&&File.ReadAllText(license).IndexOf("Jake Schincariol",StringComparison.OrdinalIgnoreCase)>=0;
            string matched=null;
            if(jake){
                if(Unhinged.Contains(skill.Name))matched="unhinged-claude-skills";
                else if(skill.Name.StartsWith("li-"))matched="linkedin-agent-skill";
                else if(skill.Name.StartsWith("replica-"))matched="replica-skill";
                else if(new[]{"build","edit","virality"}.Contains(skill.Name))matched="master-skills";
                else if(skill.Name=="arena")matched="arena-skill";
                else if(skill.Name=="promptmaster")matched="promptmaster-skill";
            }
            skill.Repository=matched??"Local";
            skill.RepositoryEvidence=matched==null?"Repository was not recorded when this skill was copied. Grouped by skill name.":"Matched name and author to https://github.com/Jakeschincariol/"+matched+". Original installation repository was not recorded.";
        }
        static string FindRemote(string folder,string root) {
            string stop=Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar);
            for(int i=0;i<8&&!String.IsNullOrEmpty(folder);i++){
                string config=Path.Combine(folder,".git","config");
                if(File.Exists(config)){
                    string content=File.ReadAllText(config);var origin=Regex.Match(content,@"(?ms)^\s*\[remote\s+""origin""\](.*?)(?=^\s*\[|\z)");
                    var url=Regex.Match(origin.Value,@"(?m)^\s*url\s*=\s*(.+)$");if(url.Success)return url.Groups[1].Value.Trim();
                }
                if(String.Equals(folder.TrimEnd(Path.DirectorySeparatorChar),stop,StringComparison.OrdinalIgnoreCase))break;
                folder=Path.GetDirectoryName(folder);
            }return null;
        }
        public static string RemoteName(string remote) {return Regex.Replace(remote.Trim().TrimEnd('/'),@"\.git$","").Split('/').Last().Split(':').Last();}
        static string LockedSource(string name) {
            foreach(string path in new[]{Path.Combine(PersonalSkillsHome,".skill-lock.json"),Path.Combine(UserHome,".agents",".skill-lock.json"),Path.Combine(CodexHome,"skills",".skill-lock.json"),Path.Combine(CodexHome,".skill-lock.json")}){
                if(!File.Exists(path))continue;
                try {var json=new JavaScriptSerializer().DeserializeObject(File.ReadAllText(path))as Dictionary<string,object>;object values,entry,source;
                    if(json!=null&&json.TryGetValue("skills",out values)){var skills=values as Dictionary<string,object>;if(skills!=null&&skills.TryGetValue(name,out entry)){var skill=entry as Dictionary<string,object>;if(skill!=null&&skill.TryGetValue("source",out source))return RemoteName(Convert.ToString(source));}}
                }catch(IOException){}catch(ArgumentException){}
            }return null;
        }
    }
}

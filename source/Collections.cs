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
    // Skills grouped by what they are for, not by who wrote them. data\categories.txt ("skill-name = Category")
    // decides first; any skill not listed there goes to the purpose closest in meaning, or "Other" until the model is ready.
    public static class CollectionBuilder {
        public static readonly string[][] Purposes={
            new[]{"LinkedIn","LinkedIn posts, comments, DMs, connection requests, profile, inbox, carousels and engagement on LinkedIn"},
            new[]{"Job hunting","Job search: find jobs, tailor a resume, cover letters, job applications, interviews, salary, hiring managers, recruiters, company research, tracking applications and follow-ups"},
            new[]{"Front end & design","Front end web user interface, visual design, colors, fonts, typography, layout, UX; make a vibe-coded website look professional, natural and hand-made instead of AI-generated"},
            new[]{"Backend","Backend server code, database schema, API routes, authentication, payments, email, background jobs, error handling and retries in TypeScript, Python or Go"},
            new[]{"Security","Security holes, hardening an app, protecting against attackers, secure authentication, vulnerabilities and traps for intruders"},
            new[]{"Reverse engineering","Reverse engineer an existing app or binary, clone an app, map how it works, compare a clone with the original"},
            new[]{"Testing & QA","Tests, test-driven development, end-to-end testing, QA, verification, code review and quality audits to find bugs"},
            new[]{"Token optimization","Save tokens, credits and context window, optimize prompts, reduce cost and wasted model usage"},
            new[]{"Multi-agent","Many Claude agents at once: several Claudes compete, debate, judge or review in parallel as a panel or tournament"},
            new[]{"Coding modes","A working style mode for Claude while coding: lazy minimal changes, the shortest path, fix every error, incident triage, obsessive detail, cut the backlog"},
            new[]{"Planning","Plan before coding: requirements, PRD, task list, project docs and user flows"},
            new[]{"Code understanding","Understand an existing codebase: code maps, knowledge graphs, call graphs, who calls what, architecture and onboarding into unfamiliar code"},
            new[]{"Build & launch","Build a website or app end to end and ship it: deploy, launch, landing page, branding, pricing, git branches, commits and merges"},
            new[]{"Video & content","Edit videos, reels and short-form content, captions, viral scripts and posts for Instagram, YouTube, TikTok and X"},
            // General purposes so other people's skill collections sort well too, not only the author's.
            new[]{"Documents & files","Create, read or edit documents and files: PDF, Word, Excel spreadsheets, PowerPoint slides, CSV and forms"},
            new[]{"Data & analysis","Analyze data: SQL queries, charts, dashboards, statistics, notebooks, machine learning and data pipelines"},
            new[]{"DevOps & cloud","Docker, Kubernetes, CI/CD pipelines, GitHub Actions, cloud infrastructure on AWS, GCP or Azure, servers and monitoring"},
            new[]{"Mobile apps","Build iOS and Android mobile apps with Swift, Kotlin, React Native, Expo or Flutter"},
            new[]{"Writing & research","Write articles, blog posts, newsletters and docs; research a topic across many sources and write a report"},
            new[]{"AI APIs & MCP","Call a model API from code: Anthropic or OpenAI SDK, MCP servers, tool calling, RAG, embeddings and chatbots"},
            new[]{"Productivity","Everyday personal tasks: email, inbox, calendar, meetings, notes, to-do lists, meal plans and routines"}};
        // Below this similarity a skill fits no purpose well and goes to "Other" instead of a wrong guess.
        public const double MinFit=0.22;
        public static string ChoicesFile {get{return System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"data","categories.txt");}}
        // "skill-name = Category" per line; blank lines and # comments are ignored.
        public static Dictionary<string,string> ReadChoices(){
            var map=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            try{if(System.IO.File.Exists(ChoicesFile))foreach(string raw in System.IO.File.ReadAllLines(ChoicesFile)){string line=raw.Trim();int eq=line.IndexOf('=');if(line.StartsWith("#")||eq<1)continue;string name=line.Substring(0,eq).Trim(),cat=line.Substring(eq+1).Trim();if(name.Length>0&&cat.Length>0)map[name]=cat;}}
            catch(System.IO.IOException){}catch(UnauthorizedAccessException){}
            return map;
        }
        public static string CategoryOf(Skill s,Dictionary<string,string> choices){string c;return choices.TryGetValue(s.Name,out c)?c:(Meaning.Nearest(s)??"Other");}
        public static List<SkillCollection> Build(IEnumerable<Skill> source,string query,string tab,string repo) {
            var choices=ReadChoices();var result=new List<SkillCollection>();
            foreach(var group in Catalog.Filter(source.ToList(),query,tab,repo).GroupBy(s=>CategoryOf(s,choices),StringComparer.OrdinalIgnoreCase))
                result.Add(new SkillCollection {Key="cat:"+group.Key.ToLowerInvariant(),Title=group.Key,Repository="Local",Accent="#E5D9C0",Skills=group.OrderBy(s=>s.Name,StringComparer.OrdinalIgnoreCase).ToList()});
            // Largest first; "Other" always last.
            var ordered=result.OrderBy(c=>c.Title=="Other").ThenByDescending(c=>c.Skills.Count).ThenBy(c=>c.Title,StringComparer.OrdinalIgnoreCase).ToList();for(int i=0;i<ordered.Count;i++)ordered[i].Index=i+1;return ordered;
        }
    }
}


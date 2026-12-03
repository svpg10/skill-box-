using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace SkillBoxApp {
    public static class StartupIntegration {
        public static string Programs {get{return Path.Combine(Environment.GetEnvironmentVariable("APPDATA")??Path.Combine(Catalog.UserHome,"AppData","Roaming"),"Microsoft","Windows","Start Menu","Programs");}}
        public static string ShortcutPath {get{return Path.Combine(Programs,"Skill Box.lnk");}}
        public static string StartupPath {get{return Path.Combine(Programs,"Startup","Skill Box.lnk");}}
        public static string DesktopPath {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"Skill Box.lnk");}}
        public static bool IsEnabled {get{return File.Exists(StartupPath);}}
        public static bool HasShellHotkey {
            get {if(!File.Exists(ShortcutPath))return false;object shell=null,link=null;try{shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));link=shell.GetType().InvokeMember("CreateShortcut",BindingFlags.InvokeMethod,null,shell,new object[]{ShortcutPath});string key=(string)link.GetType().InvokeMember("Hotkey",BindingFlags.GetProperty,null,link,null);string target=(string)link.GetType().InvokeMember("TargetPath",BindingFlags.GetProperty,null,link,null);return String.Equals(key,"Shift+F9",StringComparison.OrdinalIgnoreCase)&&String.Equals(target,Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"SkillBox.exe"),StringComparison.OrdinalIgnoreCase)&&File.Exists(target);}catch{return false;}finally{if(link!=null)Marshal.ReleaseComObject(link);if(shell!=null)Marshal.ReleaseComObject(shell);}}
        }
        static void Set(object target,string name,object value){target.GetType().InvokeMember(name,BindingFlags.SetProperty,null,target,new[]{value});}
        static void WriteShortcut(string path,string args,bool hotkey){
            Directory.CreateDirectory(Path.GetDirectoryName(path));object shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));object link=null;
            try {
                link=shell.GetType().InvokeMember("CreateShortcut",BindingFlags.InvokeMethod,null,shell,new object[]{path});
                string exe=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"SkillBox.exe");Set(link,"TargetPath",exe);Set(link,"Arguments",args);Set(link,"WorkingDirectory",AppDomain.CurrentDomain.BaseDirectory);Set(link,"Description","Open Skill Box · Shift + F9 toggles the pin while running");Set(link,"IconLocation",exe+",0");Set(link,"WindowStyle",1);Set(link,"Hotkey","");link.GetType().InvokeMember("Save",BindingFlags.InvokeMethod,null,link,null);
            }finally{if(link!=null)Marshal.ReleaseComObject(link);Marshal.ReleaseComObject(shell);}
        }
        public static void Install(){WriteShortcut(ShortcutPath,"--show",false);WriteShortcut(DesktopPath,"--show",false);SetEnabled(true);}
        public static void SetEnabled(bool enabled){if(enabled)WriteShortcut(StartupPath,"--startup",false);else if(File.Exists(StartupPath))File.Delete(StartupPath);}
    }
}

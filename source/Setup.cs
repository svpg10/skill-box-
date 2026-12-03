using System;
using System.IO;
using System.Diagnostics;
using System.Windows.Forms;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

public static class SkillBoxSetup {
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string className,string title);
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr handle,out uint pid);
    [DllImport("user32.dll")]static extern bool PostMessage(IntPtr handle,uint message,IntPtr w,IntPtr l);
    static bool SameBytes(byte[] first,byte[] second){if(first.Length!=second.Length)return false;using(var sha=SHA256.Create()){byte[] a=sha.ComputeHash(first),b=sha.ComputeHash(second);for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;}return true;}
    static string PreviousInstall(){
        object shell=null,link=null;try{string shortcut=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),"Skill Box.lnk");if(!File.Exists(shortcut))return null;shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));link=shell.GetType().InvokeMember("CreateShortcut",BindingFlags.InvokeMethod,null,shell,new object[]{shortcut});string path=(string)link.GetType().InvokeMember("TargetPath",BindingFlags.GetProperty,null,link,null);return String.Equals(Path.GetFileName(path),"SkillBox.exe",StringComparison.OrdinalIgnoreCase)?path:null;}catch{return null;}finally{if(link!=null)Marshal.ReleaseComObject(link);if(shell!=null)Marshal.ReleaseComObject(shell);}
    }
    static void UpdateApp(string app){
        byte[] payload;
        using(var resource=Assembly.GetExecutingAssembly().GetManifestResourceStream("SkillBox.Payload")){
            if(resource==null)return;using(var memory=new MemoryStream()){resource.CopyTo(memory);payload=memory.ToArray();}
        }
        if(File.Exists(app)&&SameBytes(File.ReadAllBytes(app),payload))return;
        string previous=PreviousInstall();
        foreach(var running in Process.GetProcessesByName("SkillBox")){
            try{
                string path;try{path=running.MainModule.FileName;}catch{continue;}
                if(!String.Equals(path,app,StringComparison.OrdinalIgnoreCase)&&!String.Equals(path,previous,StringComparison.OrdinalIgnoreCase))continue;
                IntPtr window=FindWindow(null,"Skill Box");uint owner=0;if(window!=IntPtr.Zero)GetWindowThreadProcessId(window,out owner);
                if(owner==running.Id)PostMessage(window,0x10,IntPtr.Zero,IntPtr.Zero);
                if(!running.WaitForExit(1500)){running.Kill();running.WaitForExit(3000);}
            }finally{running.Dispose();}
        }
        if(File.Exists(app)&&SameBytes(File.ReadAllBytes(app),payload))return;
        string next=app+".updating";File.WriteAllBytes(next,payload);
        if(File.Exists(app)){string backup=Path.Combine(Path.GetDirectoryName(app),"data","previous-version.exe");Directory.CreateDirectory(Path.GetDirectoryName(backup));File.Replace(next,app,backup);}else File.Move(next,app);
    }
    [STAThread]public static void Main(){
        string folder=AppDomain.CurrentDomain.BaseDirectory;
        string app=Path.Combine(folder,"SkillBox.exe");
        try {
            UpdateApp(app);
            if(!File.Exists(app))throw new IOException("Keep this installer in the same folder as SkillBox.exe.");
            using(var setup=Process.Start(new ProcessStartInfo(app,"--install"){UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,WorkingDirectory=folder})){
                setup.WaitForExit();if(setup.ExitCode!=0)throw new IOException("Windows could not install the shortcuts. See Setup-status.txt in the app folder.");
            }
            Process.Start(new ProcessStartInfo(app,"--show"){UseShellExecute=true,WorkingDirectory=folder});
        }catch(Exception e){MessageBox.Show(e.Message,"Skill Box setup",MessageBoxButtons.OK,MessageBoxIcon.Error);}
    }
}

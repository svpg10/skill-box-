using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Runtime.InteropServices;
using System.Windows;

namespace SkillBoxApp {
    public static class App {
        [DllImport("user32.dll")]static extern IntPtr GetThreadDesktop(uint id);
        [DllImport("kernel32.dll")]static extern uint GetCurrentThreadId();
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern bool GetUserObjectInformation(IntPtr h,int index,StringBuilder value,int length,out int needed);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string className,string title);
        [DllImport("user32.dll")]static extern bool PostMessage(IntPtr h,uint message,IntPtr w,IntPtr l);
        static string Desktop(){var s=new StringBuilder(256);int n;return GetUserObjectInformation(GetThreadDesktop(GetCurrentThreadId()),2,s,512,out n)?s.ToString():"Default";}
        public static bool ShouldShowOnLaunch(string[] args){return !args.Contains("--startup");}
        [STAThread]public static void Main(string[] args){
            if(args.Contains("--install")){try{StartupIntegration.Install();File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Setup-status.txt"),"Installed desktop and Start Menu launchers plus hidden sign-in startup. Cleared Shell hotkey; the running app owns Shift+F9.");}catch(Exception e){File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Setup-status.txt"),e.ToString());Environment.ExitCode=1;}return;}
            if(args.Length>0&&args[0]=="--test"){Specs.Run(args.Length>1?args[1]:".");return;}
            using(var mutex=new Mutex(false,"Local\\SkillBox.Pendant.v4."+Regex.Replace(Desktop(),@"[^\w.-]","_"))){
                bool own=false;try{own=mutex.WaitOne(0,false);}catch(AbandonedMutexException){own=true;}
                if(!own){if(ShouldShowOnLaunch(args)){IntPtr previous=FindWindow(null,"Skill Box");if(previous!=IntPtr.Zero)PostMessage(previous,args.Contains("--toggle")?0x8535u:0x8536u,IntPtr.Zero,IntPtr.Zero);}return;}
                try{var application=new Application {ShutdownMode=ShutdownMode.OnExplicitShutdown};var pendant=new PendantWindow(false);application.MainWindow=pendant;pendant.Initialize();if(ShouldShowOnLaunch(args))pendant.ShowPendant();application.Run();}
                finally{mutex.ReleaseMutex();}
            }
        }
    }
}

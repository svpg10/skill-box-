using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace SkillBoxApp {
    // Asks once for the folder that holds the user's skills, so Skill Box works with any tool's skill folder.
    public sealed class FolderPrompt:Window {
        readonly TextBox path;readonly TextBlock status;readonly Button use;
        public string Chosen {get;private set;}
        static Brush B(string c){return (Brush)new BrushConverter().ConvertFromString(c);}
        static TextBlock T(string text,double size,string color){return new TextBlock{Text=text,FontSize=size,Foreground=B(color),TextWrapping=TextWrapping.Wrap};}
        // A sensible first guess: the folder this install already used, else Claude Code's own skills folder.
        public static string Suggestion(){foreach(string p in new[]{Catalog.PersonalSkillsHome,Path.Combine(Catalog.UserHome,".claude","skills")})if(Directory.Exists(p))return p;return "";}
        // Returns the cleaned path and how many SKILL.md files are inside, or -1 when the folder does not exist.
        public static int Count(string raw,out string clean){clean=(raw??"").Trim().Trim('"').Trim();if(clean.Length==0||!Directory.Exists(clean))return -1;clean=Path.GetFullPath(clean);return Catalog.Files(clean,new List<string>()).Count();}
        public FolderPrompt(string current){
            Title="Skill Box · your skills folder";Width=560;SizeToContent=SizeToContent.Height;WindowStyle=WindowStyle.None;AllowsTransparency=true;Background=Brushes.Transparent;ResizeMode=ResizeMode.NoResize;Topmost=true;WindowStartupLocation=WindowStartupLocation.CenterScreen;FontFamily=new FontFamily("Candara");
            var stack=new StackPanel{Margin=new Thickness(30,26,30,26)};
            stack.Children.Add(T("SKILL BOX",15,"#FFB25C"));
            var title=T("Where are your skills?",30,"#F7EEF3");title.FontFamily=new FontFamily("Candara Light, Candara");title.Margin=new Thickness(0,4,0,10);stack.Children.Add(title);
            stack.Children.Add(T("Paste the path of the folder that holds your skills. Each skill is a folder with a SKILL.md file inside. New skills you add there show up by themselves.",17,"#D9CCDD"));
            path=new TextBox{Text=current??"",FontSize=17,Height=46,Margin=new Thickness(0,18,0,8),Padding=new Thickness(12,0,12,0),VerticalContentAlignment=VerticalAlignment.Center,Background=B("#251A2E"),Foreground=B("#F1ECE4"),BorderBrush=B("#5A4566"),CaretBrush=B("#FFB25C"),FontFamily=new FontFamily("Cascadia Mono, Consolas")};
            System.Windows.Automation.AutomationProperties.SetName(path,"Skills folder path");stack.Children.Add(path);
            status=T("",15,"#BBA9C2");stack.Children.Add(status);
            var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,18,0,0)};
            var cancel=new Button{Content="Not now",FontSize=16,Padding=new Thickness(16,8,16,8),Margin=new Thickness(0,0,10,0),Background=Brushes.Transparent,Foreground=B("#EADFEE"),BorderBrush=B("#5A4566"),IsCancel=true,Cursor=Cursors.Hand};
            use=new Button{Content="Use this folder",FontSize=16,FontWeight=FontWeights.Bold,Padding=new Thickness(18,8,18,8),Background=B("#FFB25C"),Foreground=B("#2A1B22"),BorderThickness=new Thickness(0),IsDefault=true,Cursor=Cursors.Hand};
            cancel.Click+=delegate{DialogResult=false;};use.Click+=delegate{string clean;if(Count(path.Text,out clean)>0){Chosen=clean;DialogResult=true;}};
            buttons.Children.Add(cancel);buttons.Children.Add(use);stack.Children.Add(buttons);
            Content=new Border{CornerRadius=new CornerRadius(18),BorderThickness=new Thickness(1),BorderBrush=B("#55405D"),Background=new LinearGradientBrush(Color.FromRgb(50,33,58),Color.FromRgb(29,20,37),90),Child=stack};
            path.TextChanged+=delegate{Check();};Loaded+=delegate{Check();path.Focus();path.SelectAll();};
            MouseLeftButtonDown+=delegate(object s,MouseButtonEventArgs e){if(e.OriginalSource==Content||e.OriginalSource is Border)DragMove();};
        }
        void Check(){
            string clean;int n=Count(path.Text,out clean);use.IsEnabled=n>0;
            if(path.Text.Trim().Length==0){status.Text="Example: C:\\Users\\you\\.claude\\skills";status.Foreground=B("#BBA9C2");}
            else if(n<0){status.Text="That folder doesn't exist. Check the path and try again.";status.Foreground=B("#FF8A6B");}
            else if(n==0){status.Text="No SKILL.md files in that folder yet.";status.Foreground=B("#FF8A6B");}
            else{status.Text="Found "+n+(n==1?" skill.":" skills.");status.Foreground=B("#FFC98A");}
        }
    }
}

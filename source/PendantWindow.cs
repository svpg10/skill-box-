using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Forms=System.Windows.Forms;

namespace SkillBoxApp {
    public sealed class PendantWindow:Window {
        const int Hotkey=0x5342;
        [DllImport("user32.dll",SetLastError=true)]static extern bool RegisterHotKey(IntPtr handle,int id,uint modifiers,uint key);
        [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr handle,int id);
        [DllImport("user32.dll")]static extern bool PostMessage(IntPtr handle,uint message,IntPtr w,IntPtr l);
        readonly bool testing;
        readonly Preferences preferences;
        readonly string stateFile;
        readonly ShelfWindow shelf;
        DesktopCord cord;
        IntPtr handle;
        Forms.NotifyIcon tray;
        DispatcherTimer refreshTimer;
        DispatcherTimer hotkeyRetry;
        public int HotkeyError {get;private set;}
        readonly DispatcherTimer motionTimer=new DispatcherTimer {Interval=TimeSpan.FromMilliseconds(16)};
        readonly RotateTransform rotation=new RotateTransform();
        RopePhysics motion;
        const double Pivot=160;
        Point home; Vector grabOffset;
        Button pendant;
        PendantArt art;
        readonly System.Diagnostics.Stopwatch motionClock=System.Diagnostics.Stopwatch.StartNew(); double lastMotionTime;
        bool pressedDown,repositioning;
        bool busy,disposed,dragged;
        Point pressed;
        List<Skill> skills=new List<Skill>();
        public bool HotkeyRegistered {get;private set;}
        public string Error {get;private set;}
        public PendantWindow(bool test){
            testing=test;stateFile=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"data","settings.json");preferences=ReadPreferences();
            Title="Skill Box";Width=320;Height=320;WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;AllowsTransparency=true;Background=Brushes.Transparent;ShowInTaskbar=false;ShowActivated=false;Topmost=preferences.AlwaysOnTop;
            home=new Point(Double.IsNaN(preferences.X)?SystemParameters.WorkArea.Right-100:preferences.X+50,Double.IsNaN(preferences.Y)?144:preferences.Y+9);Left=home.X-Pivot;Top=home.Y-Pivot;
            shelf=new ShelfWindow(PinsChanged);
            pendant=new Button {Width=100,Height=150,Background=Brushes.Transparent,BorderThickness=new Thickness(0),Padding=new Thickness(0),Cursor=Cursors.Hand,ToolTip="ARGO · click and tell it what you need\nDrag and flick · Shift-drag to move the tether · Shift + F9 to hide"};
            pendant.Template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'><Border Background='Transparent'><ContentPresenter/></Border></ControlTemplate>");
            art=new PendantArt {Width=100,Height=150};pendant.Content=art;pendant.RenderTransform=rotation;rotation.CenterX=50;rotation.CenterY=9;
            var canvas=new Canvas();Canvas.SetLeft(pendant,Pivot-50);Canvas.SetTop(pendant,Pivot-9);canvas.Children.Add(pendant);Content=canvas;
            System.Windows.Automation.AutomationProperties.SetName(pendant,"Open ARGO skill finder");
            motionTimer.Tick+=delegate{if(motion==null)return;double now=motionClock.Elapsed.TotalSeconds;bool active=motion.Advance(now-lastMotionTime);lastMotionTime=now;ApplyMotion();if(!active)motionTimer.Stop();};
            pendant.PreviewMouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e){if(motion==null)return;pressed=Pointer();grabOffset=pressed-motion.End;pressedDown=true;dragged=false;repositioning=(Keyboard.Modifiers&ModifierKeys.Shift)!=0;if(!pendant.CaptureMouse()){pressedDown=false;return;}if(!repositioning){motion.BeginDrag(motionClock.Elapsed.TotalSeconds);if(SystemParameters.ClientAreaAnimation)StartMotion();}e.Handled=true;};
            pendant.PreviewMouseMove+=delegate{if(!pressedDown)return;if(Mouse.LeftButton!=MouseButtonState.Pressed){FinishGesture();return;}Point point=Pointer();if(!dragged&&(point-pressed).Length>5){dragged=true;shelf.Hide();}if(!dragged)return;if(repositioning){home=point-grabOffset;EnsurePhysics(true);}else {motion.DragTo(point-grabOffset,motionClock.Elapsed.TotalSeconds);if(!SystemParameters.ClientAreaAnimation){motion.Advance(1.0/60);ApplyMotion();}else StartMotion();}};
            pendant.PreviewMouseLeftButtonUp+=delegate(object sender,MouseButtonEventArgs e){if(!pressedDown)return;bool moved=dragged;FinishGesture();if(!moved)OpenCollections();e.Handled=true;};
            pendant.LostMouseCapture+=delegate{FinishGesture();};
            pendant.Click+=delegate{OpenCollections();};pendant.ContextMenu=CreateMenu();
            SourceInitialized+=delegate{handle=new WindowInteropHelper(this).Handle;HwndSource.FromHwnd(handle).AddHook(Hook);RegisterShortcut();};
            Closed+=delegate{DisposeResident();if(!testing)Application.Current.Shutdown();};
        }
        Preferences ReadPreferences(){if(!testing&&File.Exists(stateFile))try{var p=new JavaScriptSerializer().Deserialize<Preferences>(File.ReadAllText(stateFile));if(p!=null){if(p.Pins==null)p.Pins=new List<string>();if(p.Folders==null)p.Folders=new List<string>();return p;}}catch{}return new Preferences();}
        void Save(){if(testing)return;try{preferences.X=home.X-50;preferences.Y=home.Y-9;Directory.CreateDirectory(Path.GetDirectoryName(stateFile));File.WriteAllText(stateFile,new JavaScriptSerializer().Serialize(preferences));}catch(Exception e){Error=e.Message;}}
        void StartMotion(){if(motionTimer.IsEnabled)return;lastMotionTime=motionClock.Elapsed.TotalSeconds;motionTimer.Start();}
        void RegisterShortcut(){if(HotkeyRegistered)return;HotkeyRegistered=RegisterHotKey(handle,Hotkey,0x4004,0x78);HotkeyError=HotkeyRegistered?0:Marshal.GetLastWin32Error();WriteLaunchStatus();}
        void WriteLaunchStatus(){if(testing)return;try{Directory.CreateDirectory(Path.GetDirectoryName(stateFile));File.WriteAllText(Path.Combine(Path.GetDirectoryName(stateFile),"launch-status.txt"),"Updated: "+DateTime.Now.ToString("s")+"\r\nExecutable: "+System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName+"\r\nPendant visible: "+IsVisible+"\r\nShift+F9 registered: "+HotkeyRegistered+"\r\nWindows error: "+HotkeyError);}catch{}}
        public void Initialize(){new WindowInteropHelper(this).EnsureHandle();EnsurePhysics(true);if(!testing){MakeTray();Refresh();if(String.IsNullOrEmpty(preferences.SkillsFolder))Dispatcher.BeginInvoke(new Action(()=>ChooseFolder()),DispatcherPriority.ApplicationIdle);refreshTimer=new DispatcherTimer {Interval=TimeSpan.FromSeconds(5)};refreshTimer.Tick+=delegate{Refresh();};refreshTimer.Start();hotkeyRetry=new DispatcherTimer {Interval=TimeSpan.FromSeconds(1)};hotkeyRetry.Tick+=delegate{RegisterShortcut();if(HotkeyRegistered)hotkeyRetry.Stop();};if(!HotkeyRegistered)hotkeyRetry.Start();}}
        Point Pointer(){Point screen=PointToScreen(Mouse.GetPosition(this));var source=PresentationSource.FromVisual(this);return source==null?screen:source.CompositionTarget.TransformFromDevice.Transform(screen);}
        void FinishGesture(){if(!pressedDown)return;pressedDown=false;if(repositioning){EnsurePhysics(true);Save();}else if(motion!=null&&motion.Dragging){motion.Release(motionClock.Elapsed.TotalSeconds);if(SystemParameters.ClientAreaAnimation)StartMotion();else{motion.Settle();ApplyMotion();}}if(pendant.IsMouseCaptured)pendant.ReleaseMouseCapture();}
        void EnsurePhysics(bool reset){ClampHome();var screen=Forms.Screen.FromHandle(new WindowInteropHelper(this).Handle).Bounds;var source=PresentationSource.FromVisual(this);double top=(source==null?new Point(screen.Left,screen.Top):source.CompositionTarget.TransformFromDevice.Transform(new Point(screen.Left,screen.Top))).Y;Point anchor=new Point(home.X,top);double length=Math.Max(45,home.Y-top);if(motion==null||reset||(motion.Anchor-anchor).Length>.1||Math.Abs(motion.Length-length)>.1)motion=new RopePhysics(anchor,length);motion.SetBounds(WorkArea());ApplyMotion();}
        void ApplyMotion(){if(motion==null)return;Left=motion.End.X-Pivot;Top=motion.End.Y-Pivot;rotation.Angle=motion.Angle;if(cord!=null)cord.Update(motion);}
        public void ShowPendant(){if(!IsVisible)TogglePendant();else{if(cord!=null){cord.Update(motion);cord.Show();}WriteLaunchStatus();}}
        public void TogglePendant(){
            if(IsVisible){FinishGesture();motionTimer.Stop();shelf.Hide();if(cord!=null)cord.Hide();Hide();if(motion!=null){motion.Settle();ApplyMotion();}WriteLaunchStatus();return;}
            EnsurePhysics(true);shelf.Hide();Show();if(cord==null)cord=new DesktopCord(this,motion);cord.Topmost=Topmost;cord.Update(motion);cord.Show();WriteLaunchStatus();
        }
        // Shows the folder prompt; returns false when the user leaves it without choosing a folder.
        public bool ChooseFolder(){
            var prompt=new FolderPrompt(String.IsNullOrEmpty(preferences.SkillsFolder)?FolderPrompt.Suggestion():preferences.SkillsFolder);
            if(prompt.ShowDialog()!=true)return false;preferences.SkillsFolder=prompt.Chosen;Save();Refresh();return true;
        }
        public void OpenCollections(){
            if(!testing&&String.IsNullOrEmpty(preferences.SkillsFolder)&&!ChooseFolder())return;
            if(!IsVisible)TogglePendant();shelf.UpdateSkills(skills);shelf.ShowCollections();
            Rect area=WorkArea();Size size=ShelfWindow.PanelSize(area);shelf.Width=size.Width;shelf.Height=size.Height;
            shelf.Left=Math.Max(area.Left+8,Math.Min(motion.End.X+26,area.Right-shelf.Width-8));shelf.Top=Math.Max(area.Top+8,Math.Min(motion.End.Y+130,area.Bottom-shelf.Height-8));shelf.Topmost=Topmost;
            // The eye sits 41 px below the tether point, rotated with the swinging body.
            if(SystemParameters.ClientAreaAnimation&&!shelf.IsVisible){double a=motion.Angle*Math.PI/180;art.Flash();new ProjectionBeam(new Point(Left+Pivot-41*Math.Sin(a),Top+Pivot+41*Math.Cos(a)),new Rect(shelf.Left,shelf.Top,shelf.Width,shelf.Height)).Play();}
            shelf.Show();shelf.Activate();shelf.FocusSearch();
        }
        IntPtr Hook(IntPtr h,int message,IntPtr w,IntPtr l,ref bool handled){if(message==0x8536){ShowPendant();handled=true;}else if((message==0x312&&w.ToInt32()==Hotkey)||message==0x8534||message==0x8535){TogglePendant();handled=true;}return IntPtr.Zero;}
        public void Refresh(){
            if(busy||disposed)return;busy=true;var folder=preferences.SkillsFolder;
            Task.Run(()=>Catalog.Scan(Catalog.Roots(folder))).ContinueWith(task=>{if(Dispatcher.HasShutdownStarted)return;Dispatcher.BeginInvoke(new Action(()=>{try{if(disposed)return;if(task.IsFaulted)Error=task.Exception.GetBaseException().Message;else SetSkills(task.Result.Skills);}finally{busy=false;}}));});
        }
        public void SetSkills(List<Skill> value){skills=value;foreach(var s in skills)s.Pinned=preferences.Pins.Contains(s.Path,StringComparer.OrdinalIgnoreCase);shelf.UpdateSkills(skills);}
        void PinsChanged(){preferences.Pins=skills.Where(s=>s.Pinned).Select(s=>s.Path).ToList();Save();}
        Rect WorkArea(){var r=Forms.Screen.FromHandle(new WindowInteropHelper(this).Handle).WorkingArea;var source=PresentationSource.FromVisual(this);Matrix m=source==null?Matrix.Identity:source.CompositionTarget.TransformFromDevice;return new Rect(m.Transform(new Point(r.Left,r.Top)),m.Transform(new Point(r.Right,r.Bottom)));}
        void ClampHome(){Rect a=WorkArea();home=new Point(Math.Max(a.Left+95,Math.Min(home.X,Math.Max(a.Left+95,a.Right-95))),Math.Max(a.Top+55,Math.Min(home.Y,Math.Max(a.Top+55,a.Bottom-145))));}
        ContextMenu CreateMenu(){var menu=new ContextMenu();var toggle=new MenuItem {Header="Show / hide ARGO    Shift + F9"};toggle.Click+=delegate{TogglePendant();};menu.Items.Add(toggle);var open=new MenuItem {Header="Find a skill"};open.Click+=delegate{OpenCollections();};menu.Items.Add(open);var folderItem=new MenuItem {Header="Change skills folder…"};folderItem.Click+=delegate{ChooseFolder();};menu.Items.Add(folderItem);var startup=new MenuItem {Header="Start with Windows",IsCheckable=true,IsChecked=StartupIntegration.IsEnabled};startup.Click+=delegate{try{StartupIntegration.SetEnabled(startup.IsChecked);}catch(Exception e){Error=e.Message;}};menu.Items.Add(startup);menu.Items.Add(new Separator());var quit=new MenuItem {Header="Quit Skill Box"};quit.Click+=delegate{Close();if(!testing)Application.Current.Shutdown();};menu.Items.Add(quit);return menu;}
        void MakeTray(){System.Drawing.Icon icon=System.Drawing.SystemIcons.Application;string file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"source","SkillBox.ico");if(File.Exists(file))try{icon=new System.Drawing.Icon(file);}catch{}tray=new Forms.NotifyIcon {Icon=icon,Text="Skill Box · Shift + F9",Visible=true};tray.MouseClick+=delegate(object s,Forms.MouseEventArgs e){if(e.Button==Forms.MouseButtons.Left)TogglePendant();};var menu=new Forms.ContextMenuStrip();menu.Items.Add("Show / hide ARGO",null,delegate{TogglePendant();});menu.Items.Add("Find a skill",null,delegate{OpenCollections();});menu.Items.Add("Quit",null,delegate{Close();Application.Current.Shutdown();});tray.ContextMenuStrip=menu;}
        void DisposeResident(){if(disposed)return;disposed=true;motionTimer.Stop();if(refreshTimer!=null)refreshTimer.Stop();if(hotkeyRetry!=null)hotkeyRetry.Stop();if(handle!=IntPtr.Zero&&HotkeyRegistered)UnregisterHotKey(handle,Hotkey);if(tray!=null)tray.Dispose();if(cord!=null)cord.Close();shelf.CloseResident();Save();}
        public bool CordVisible {get{return cord!=null&&cord.IsVisible;}}
        public bool ShelfVisible {get{return shelf.IsVisible;}}
        public ShelfWindow Shelf {get{return shelf;}}
        public void SimulateHotkey(){PostMessage(handle,0x312,new IntPtr(Hotkey),IntPtr.Zero);}
        public void SimulateAppClick(){PostMessage(handle,0x8536,IntPtr.Zero,IntPtr.Zero);}
        public void Screenshot(string file){UpdateLayout();var bmp=new System.Windows.Media.Imaging.RenderTargetBitmap((int)ActualWidth,(int)ActualHeight,96,96,PixelFormats.Pbgra32);bmp.Render(this);var png=new System.Windows.Media.Imaging.PngBitmapEncoder();png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));using(var stream=File.Create(file))png.Save(stream);}
    }
}


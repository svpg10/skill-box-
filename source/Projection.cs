using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace SkillBoxApp {
    // A soft cone of light from the robot's eye onto the opening panel. Click-through, never focused,
    // closes itself after the animation.
    public sealed class ProjectionBeam:Window {
        [DllImport("user32.dll",EntryPoint="GetWindowLong")]static extern int GetWindowLong(IntPtr h,int index);
        [DllImport("user32.dll",EntryPoint="SetWindowLong")]static extern int SetWindowLong(IntPtr h,int index,int value);
        sealed class Cone:FrameworkElement {
            public Point Eye;public Rect Panel;
            protected override void OnRender(DrawingContext dc){
                // Land on the panel edge that faces the eye (normally its top edge).
                bool below=Panel.Top>=Eye.Y;double y=below?Panel.Top+18:Panel.Bottom-18;
                Point left=new Point(Panel.Left+26,y),right=new Point(Panel.Right-26,y),middle=new Point((left.X+right.X)/2,y);
                Color light=Color.FromRgb(255,196,120);
                foreach(var layer in new[]{new[]{7.0,46,0},new[]{2.2,120,26}}){
                    var g=new StreamGeometry();using(var c=g.Open()){c.BeginFigure(Eye+new Vector(-layer[0],0),true,true);c.LineTo(left,false,false);c.LineTo(right,false,false);c.LineTo(Eye+new Vector(layer[0],0),false,false);}g.Freeze();
                    var fill=new LinearGradientBrush(new GradientStopCollection{new GradientStop(Color.FromArgb((byte)layer[1],light.R,light.G,light.B),0),new GradientStop(Color.FromArgb((byte)(layer[1]*.35),light.R,light.G,light.B),.7),new GradientStop(Color.FromArgb((byte)layer[2],light.R,light.G,light.B),1)},Eye,middle){MappingMode=BrushMappingMode.Absolute};
                    dc.DrawGeometry(fill,null,g);
                }
                dc.DrawEllipse(new RadialGradientBrush(Color.FromArgb(200,255,226,180),Color.FromArgb(0,255,196,120)),null,Eye,16,16);
            }
        }
        public ProjectionBeam(Point eye,Rect panel){
            Rect bounds=Rect.Union(new Rect(eye,eye),panel);bounds.Inflate(24,24);
            Left=bounds.Left;Top=bounds.Top;Width=bounds.Width;Height=bounds.Height;
            WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;AllowsTransparency=true;Background=Brushes.Transparent;ShowInTaskbar=false;Topmost=true;ShowActivated=false;Focusable=false;IsHitTestVisible=false;
            Content=new Cone{IsHitTestVisible=false,Eye=eye-new Vector(bounds.Left,bounds.Top),Panel=new Rect(panel.Left-bounds.Left,panel.Top-bounds.Top,panel.Width,panel.Height)};
            SourceInitialized+=delegate{var h=new WindowInteropHelper(this).Handle;SetWindowLong(h,-20,GetWindowLong(h,-20)|0x08000000|0x20|0x80);};
        }
        // Waits for the two eye blinks, brightens, holds while the panel appears, then fades.
        public void Play(){
            Opacity=0;Show();
            var fade=new DoubleAnimationUsingKeyFrames();
            foreach(var k in new[]{new[]{0.0,0},new[]{.32,0},new[]{.5,1},new[]{1.05,1},new[]{1.75,0}})fade.KeyFrames.Add(new LinearDoubleKeyFrame(k[1],KeyTime.FromTimeSpan(TimeSpan.FromSeconds(k[0]))));
            fade.Completed+=delegate{Close();};BeginAnimation(OpacityProperty,fade);
        }
    }
}

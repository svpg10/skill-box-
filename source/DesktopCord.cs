using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Forms=System.Windows.Forms;
namespace SkillBoxApp {
    public sealed class CordDrawing:FrameworkElement {
        public RopePhysics Model;
        public Point Origin;
        static Pen RopePen(byte r,byte g,byte b,double width){var p=new Pen(new SolidColorBrush(Color.FromRgb(r,g,b)),width);p.StartLineCap=p.EndLineCap=PenLineCap.Round;return p;}
        protected override void OnRender(DrawingContext dc){
            if(Model==null)return;dc.PushTransform(new TranslateTransform(-Origin.X,-Origin.Y));var curve=Model.Curve();dc.DrawGeometry(null,RopePen(22,23,26,3.4),curve);dc.DrawGeometry(null,RopePen(74,78,85,2.2),curve);
            var flat=curve.GetFlattenedPathGeometry();int steps=Math.Max(12,Math.Min(650,(int)((Model.Length+Math.Abs(Model.End.X-Model.Anchor.X)*.4)/2)));
            for(int strand=0;strand<2;strand++){
                var fibers=new StreamGeometry();using(var c=fibers.Open())for(int i=0;i<=steps;i++){
                    Point point,tangent;double fraction=(double)i/steps;flat.GetPointAtFractionLength(fraction,out point,out tangent);double length=Math.Sqrt(tangent.X*tangent.X+tangent.Y*tangent.Y);if(length<.0001)length=1;
                    double offset=Math.Sin(fraction*Model.Length*Math.PI/4+strand*Math.PI)*.8;
                    Point fiber=new Point(point.X-tangent.Y/length*offset,point.Y+tangent.X/length*offset);if(i==0)c.BeginFigure(fiber,false,false);else c.LineTo(fiber,true,false);
                }fibers.Freeze();dc.DrawGeometry(null,strand==0?RopePen(164,169,177,.6):RopePen(255,178,92,.35),fibers);
            }
            dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(141,146,154)),RopePen(22,23,26,.7),new Point(Model.End.X,Model.End.Y-1),2.1,2.8);dc.Pop();
        }
    }
    public sealed class DesktopCord:Window {
        [DllImport("user32.dll",EntryPoint="GetWindowLong")]static extern int GetWindowLong(IntPtr h,int index);
        [DllImport("user32.dll",EntryPoint="SetWindowLong")]static extern int SetWindowLong(IntPtr h,int index,int value);
        readonly Window box;readonly CordDrawing drawing;
        public DesktopCord(Window owner,RopePhysics model){
            box=owner;Owner=owner;WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;AllowsTransparency=true;Background=Brushes.Transparent;ShowInTaskbar=false;Topmost=owner.Topmost;ShowActivated=false;Focusable=false;IsHitTestVisible=false;
            drawing=new CordDrawing {IsHitTestVisible=false,Model=model};Content=drawing;
            SourceInitialized+=delegate{var handle=new WindowInteropHelper(this).Handle;SetWindowLong(handle,-20,GetWindowLong(handle,-20)|0x08000000|0x20|0x80);HwndSource.FromHwnd(handle).AddHook(delegate(IntPtr h,int message,IntPtr w,IntPtr l,ref bool handled){if(message==0x84){handled=true;return new IntPtr(-1);}return IntPtr.Zero;});};
            Update(model);
        }
        public void Update(RopePhysics model){
            var screen=Forms.Screen.FromHandle(new WindowInteropHelper(box).Handle).Bounds;var source=PresentationSource.FromVisual(box);var matrix=source==null?Matrix.Identity:source.CompositionTarget.TransformFromDevice;
            Point screenTop=matrix.Transform(new Point(screen.Left,screen.Top)),screenBottom=matrix.Transform(new Point(screen.Right,screen.Bottom));double reach=(model.Length+model.PullAllowance)*1.04+14;Point top=new Point(Math.Max(screenTop.X,Math.Floor(model.Anchor.X-reach)),screenTop.Y),bottom=new Point(Math.Min(screenBottom.X,Math.Ceiling(model.Anchor.X+reach)),Math.Min(screenBottom.Y,Math.Ceiling(model.Anchor.Y+reach)));
            if(Left!=top.X)Left=top.X;if(Top!=top.Y)Top=top.Y;if(Width!=bottom.X-top.X)Width=bottom.X-top.X;if(Height!=bottom.Y-top.Y)Height=bottom.Y-top.Y;
            drawing.Model=model;drawing.Origin=top;drawing.InvalidateVisual();
        }
    }
}


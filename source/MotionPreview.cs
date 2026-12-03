using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace SkillBoxApp {
    public static class MotionPreview {
        public static void Save(string output){
            string folder=Path.Combine(output,"rope-motion-frames");Directory.CreateDirectory(folder);
            var canvas=new Canvas {Width=480,Height=430,Background=(Brush)new BrushConverter().ConvertFromString("#EAE5DA")};
            var rope=new RopePhysics(new Point(240,0),155);rope.SetBounds(new Rect(0,0,480,430));var drawing=new CordDrawing {Width=480,Height=430,Model=rope};canvas.Children.Add(drawing);
            var turn=new RotateTransform(0,50,9);var pin=new PendantArt {Width=100,Height=150,RenderTransform=turn};canvas.Children.Add(pin);
            rope.BeginDrag(0);
            for(int frame=0;frame<360;frame++){
                double time=frame/30.0;
                if(frame<27){double t=Math.Min(1,frame/18.0);t=t*t*(3-2*t);rope.DragTo(new Point(240,155+85*t),time);}else if(frame==27)rope.Release(time);
                rope.Advance(1.0/30);Canvas.SetLeft(pin,rope.End.X-50);Canvas.SetTop(pin,rope.End.Y-9);turn.Angle=rope.Angle;drawing.InvalidateVisual();
                canvas.Measure(new Size(480,430));canvas.Arrange(new Rect(0,0,480,430));canvas.UpdateLayout();
                if(frame%2!=0)continue;var bitmap=new RenderTargetBitmap(480,430,96,96,PixelFormats.Pbgra32);bitmap.Render(canvas);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));using(var file=File.Create(Path.Combine(folder,(frame/2).ToString("D3")+".png")))png.Save(file);
            }
        }
    }
}


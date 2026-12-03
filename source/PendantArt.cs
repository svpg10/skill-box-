using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
namespace SkillBoxApp {
    // ARGO: a small deep-space probe on a tether. Drawn in vector so it stays crisp at any DPI.
    public sealed class PendantArt:FrameworkElement {
        static Brush B(string c){var b=(Brush)new BrushConverter().ConvertFromString(c);b.Freeze();return b;}
        static Pen P(string c,double w){var p=new Pen(B(c),w);p.Freeze();return p;}
        static Brush Glow(Color c,double opacity){var g=new RadialGradientBrush(Color.FromArgb((byte)(255*opacity),c.R,c.G,c.B),Color.FromArgb(0,c.R,c.G,c.B));g.Freeze();return g;}
        static readonly Color Amber=Color.FromRgb(255,178,92);
        public static readonly DependencyProperty FlashProperty=DependencyProperty.Register("Flash",typeof(double),typeof(PendantArt),new FrameworkPropertyMetadata(0.0,FrameworkPropertyMetadataOptions.AffectsRender));
        // Two quick blinks, then the eye stays bright while it projects, then dims.
        public void Flash(){var k=new System.Windows.Media.Animation.DoubleAnimationUsingKeyFrames();foreach(var p in new[]{new[]{0.0,0},new[]{.06,1},new[]{.13,.1},new[]{.2,1},new[]{.27,.1},new[]{.34,1},new[]{1.1,1},new[]{1.7,0}})k.KeyFrames.Add(new System.Windows.Media.Animation.LinearDoubleKeyFrame(p[1],System.Windows.Media.Animation.KeyTime.FromTimeSpan(TimeSpan.FromSeconds(p[0]))));BeginAnimation(FlashProperty,k);}
        protected override void OnMouseEnter(MouseEventArgs e){base.OnMouseEnter(e);InvalidateVisual();}
        protected override void OnMouseLeave(MouseEventArgs e){base.OnMouseLeave(e);InvalidateVisual();}
        // Your own picture, if you put one at data\pendant.png (read once at startup); otherwise ARGO is drawn.
        static readonly System.Windows.Media.Imaging.BitmapSource Custom=LoadCustom();
        static System.Windows.Media.Imaging.BitmapSource LoadCustom(){
            string file=System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"data","pendant.png");if(!System.IO.File.Exists(file))return null;
            try{var image=new System.Windows.Media.Imaging.BitmapImage();image.BeginInit();image.CacheOption=System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;image.UriSource=new Uri(file);image.EndInit();image.Freeze();return image;}catch(Exception){return null;}
        }
        protected override void OnRender(DrawingContext dc){
            base.OnRender(dc);double scale=Math.Min(ActualWidth/100,ActualHeight/146);if(scale<=0)return;
            dc.PushTransform(new TranslateTransform((ActualWidth-100*scale)/2,(ActualHeight-146*scale)/2));dc.PushTransform(new ScaleTransform(scale,scale));
            if(Custom!=null){
                dc.DrawEllipse(null,P("#8D929A",1.6),new Point(50,9),3,3);
                double height=128,width=height*Custom.PixelWidth/Custom.PixelHeight;if(width>96){width=96;height=width*Custom.PixelHeight/Custom.PixelWidth;}
                dc.DrawImage(Custom,new Rect(50-width/2,13,width,height));dc.Pop();dc.Pop();return;
            }
            double flash=Math.Max(IsMouseOver?.75:0,(double)GetValue(FlashProperty));bool lit=flash>.5;
            // Thruster wash under the probe.
            dc.DrawEllipse(Glow(Amber,lit?.55:.32),null,new Point(50,128),16,12);
            // Tether eyelet and mast.
            dc.DrawEllipse(null,P("#8D929A",1.6),new Point(50,9),3,3);
            dc.DrawRectangle(B("#5B5F66"),null,new Rect(48.6,12,2.8,13));
            // Side thruster pods.
            foreach(double x in new[]{14.5,78.5}){dc.DrawRoundedRectangle(B("#25272B"),P("#45484E",.8),new Rect(x,68,7,22),3,3);dc.DrawEllipse(B(lit?"#FFC98A":"#C98A45"),null,new Point(x+3.5,92),1.6,1.6);}
            // Hull: graphite capsule with a soft left-side sheen.
            var hull=new Rect(21,24,58,90);
            var metal=new LinearGradientBrush(Color.FromRgb(70,74,80),Color.FromRgb(24,26,29),90);metal.Freeze();
            dc.DrawRoundedRectangle(metal,P("#5C6067",1),hull,19,19);
            var sheen=new LinearGradientBrush(Color.FromArgb(46,255,255,255),Color.FromArgb(0,255,255,255),0);sheen.Freeze();
            dc.DrawRoundedRectangle(sheen,null,new Rect(23,26,20,86),17,17);
            // Panel seams.
            dc.DrawLine(P("#141518",1),new Point(25,66),new Point(75,66));dc.DrawLine(P("#3B3E44",.6),new Point(25,67),new Point(75,67));
            dc.DrawLine(P("#141518",1),new Point(27,98),new Point(73,98));
            // Visor with a single scanning slit.
            dc.DrawRoundedRectangle(B("#060606"),P("#2E3035",1),new Rect(28,38,44,20),10,10);
            dc.DrawEllipse(Glow(Amber,.55+.45*flash),null,new Point(50,48),19+9*flash,7+4*flash);
            dc.DrawRoundedRectangle(B(lit?"#FFE3BC":"#FFB25C"),null,new Rect(lit?33:35,46.6,lit?34:30,2.8),1.4,1.4);
            // Status lights.
            string[] lights={"#FFB25C","#ECE7DF","#FF7B54"};for(int i=0;i<3;i++)dc.DrawEllipse(B(lights[i]),null,new Point(41+i*9,79),1.9,1.9);
            dc.DrawRoundedRectangle(null,P("#34373C",.8),new Rect(34,74,32,10),5,5);
            // Nozzle.
            var nozzle=new StreamGeometry();using(var c=nozzle.Open()){c.BeginFigure(new Point(41,113),true,true);c.LineTo(new Point(59,113),true,false);c.LineTo(new Point(55,121),true,false);c.LineTo(new Point(45,121),true,false);}nozzle.Freeze();
            dc.DrawGeometry(B("#2A2C30"),P("#4A4D53",.8),nozzle);
            dc.DrawRectangle(B(lit?"#FFD9A8":"#FF9E4A"),null,new Rect(46,120.2,8,1.6));
            dc.Pop();dc.Pop();
        }
    }
}

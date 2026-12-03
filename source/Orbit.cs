using System;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace SkillBoxApp {
    // The star map: a black hole at the centre, one orbit per world, one star per skill.
    // While searching, the best matches glow and get pulled toward the horizon by a thin line.
    public sealed class OrbitMap:FrameworkElement {
        public List<SkillCollection> Worlds=new List<SkillCollection>();
        public Dictionary<string,Brush> Colors=new Dictionary<string,Brush>();
        public Dictionary<Skill,double> Scores;   // 0..1 relative fit; null when nothing is typed
        public string FocusWorld;
        public Skill Selected;
        public event Action<Skill> SkillClicked;
        struct Star {public Skill Skill;public Point At;public Brush Color;public int Ring;}
        readonly List<Star> stars=new List<Star>();
        readonly DispatcherTimer timer=new DispatcherTimer {Interval=TimeSpan.FromMilliseconds(40)};
        readonly System.Diagnostics.Stopwatch clock=System.Diagnostics.Stopwatch.StartNew();
        double spin,last;Skill hover;
        static readonly Point[] Dust=MakeDust();
        static Point[] MakeDust(){var r=new Random(7);return Enumerable.Range(0,150).Select(i=>new Point(r.NextDouble(),r.NextDouble())).ToArray();}
        static Brush Solid(byte a,byte r,byte g,byte b){var s=new SolidColorBrush(Color.FromArgb(a,r,g,b));s.Freeze();return s;}
        static Pen Line(Brush b,double w){var p=new Pen(b,w);p.Freeze();return p;}
        public OrbitMap(){timer.Tick+=delegate{double now=clock.Elapsed.TotalSeconds;spin+=Math.Min(.2,now-last);last=now;InvalidateVisual();};Cursor=Cursors.Arrow;}
        public void Run(bool on){if(on&&SystemParameters.ClientAreaAnimation){last=clock.Elapsed.TotalSeconds;timer.Start();}else timer.Stop();}
        Point Center {get{return new Point(ActualWidth/2,ActualHeight/2+6);}}
        double Radius(int ring,int count){double inner=50,outer=Math.Min(ActualWidth,ActualHeight)/2-22;return count<=1?(inner+outer)/2:inner+(outer-inner)*ring/(count-1);}
        void Place(){
            stars.Clear();int n=Worlds.Count;
            for(int w=0;w<n;w++){
                // Largest world on the outer orbit, where it has the most room.
                int ring=n-1-w;var world=Worlds[w];double r=Radius(ring,n),speed=.035+.05*(n-ring)/Math.Max(1,n),phase=ring*1.7;
                Brush color;if(!Colors.TryGetValue(world.Key,out color))color=Brushes.White;
                for(int i=0;i<world.Skills.Count;i++){double a=phase+spin*speed+2*Math.PI*i/world.Skills.Count;stars.Add(new Star {Skill=world.Skills[i],At=Center+new Vector(Math.Cos(a)*r,Math.Sin(a)*r),Color=color,Ring=ring});}
            }
        }
        FormattedText Text(string value,double size,Brush brush,bool bold){return new FormattedText(value,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface(new FontFamily("Candara"),FontStyles.Normal,bold?FontWeights.SemiBold:FontWeights.Normal,FontStretches.Normal),size,brush,VisualTreeHelper.GetDpi(this).PixelsPerDip);}
        protected override void OnRender(DrawingContext dc){
            double w=ActualWidth,h=ActualHeight;if(w<50||h<50)return;Place();Point c=Center;
            dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,w,h));
            for(int i=0;i<Dust.Length;i++){double size=.35+(i%5)*.18;dc.DrawEllipse(Solid((byte)(40+(i*37)%150),236,231,223),null,new Point(Dust[i].X*w,Dust[i].Y*h),size,size);}
            DrawHole(dc,c);
            int n=Worlds.Count;
            for(int ring=0;ring<n;ring++){
                var world=Worlds[n-1-ring];bool focus=world.Key==FocusWorld;Brush color;if(!Colors.TryGetValue(world.Key,out color))color=Brushes.White;
                var pen=focus?new Pen(color,.9){DashStyle=null}:new Pen(Solid(26,236,231,223),.7){DashStyle=ring%2==0?null:new DashStyle(new double[]{2,5},0)};
                if(focus)pen.Brush=new SolidColorBrush(((SolidColorBrush)color).Color){Opacity=.55};
                dc.DrawEllipse(null,pen,c,Radius(ring,n),Radius(ring,n));
            }
            var ranked=Scores==null?new List<Star>():stars.Where(s=>Scores.ContainsKey(s.Skill)).OrderByDescending(s=>Scores[s.Skill]).Take(4).ToList();
            for(int i=0;i<Math.Min(3,ranked.Count);i++){
                // A thin curve from each top match toward the horizon: "gravity" for relevance.
                Point a=ranked[i].At;Vector toward=c-a;Point bend=a+toward*.5+new Vector(-toward.Y,toward.X)*.18;
                var path=new StreamGeometry();using(var g=path.Open()){g.BeginFigure(a,false,false);g.QuadraticBezierTo(bend,c+(-toward/toward.Length*24),true,false);}path.Freeze();
                dc.DrawGeometry(null,Line(Solid((byte)(150-i*40),255,178,92),.9),path);
            }
            foreach(var s in stars){
                double fit=Scores==null?-1:(Scores.ContainsKey(s.Skill)?Scores[s.Skill]:0);
                bool focusWorld=FocusWorld!=null&&Worlds.Any(x=>x.Key==FocusWorld&&x.Skills.Contains(s.Skill));
                double size=fit>=0?1.8+4.2*fit:(focusWorld||s.Skill==Selected||s.Skill==hover?4.2:3);if(s.Skill.Pinned)size+=.8;
                double opacity=fit>=0?.18+.82*fit:(FocusWorld==null||focusWorld?1:.28);
                dc.PushOpacity(opacity);
                if(fit>.6||s.Skill==Selected||s.Skill==hover)dc.DrawEllipse(new RadialGradientBrush(((SolidColorBrush)s.Color).Color,Color.FromArgb(0,0,0,0)),null,s.At,size*3.2,size*3.2);
                dc.DrawEllipse(s.Color,null,s.At,size,size);dc.Pop();
            }
            var labelled=new List<Star>(ranked);
            if(FocusWorld!=null&&Scores==null)labelled.AddRange(stars.Where(s=>Worlds.Any(x=>x.Key==FocusWorld&&x.Skills.Contains(s.Skill))));
            if(Selected!=null)labelled.AddRange(stars.Where(s=>s.Skill==Selected));if(hover!=null)labelled.AddRange(stars.Where(s=>s.Skill==hover));
            foreach(var s in labelled.Distinct()){
                bool strong=s.Skill==hover||s.Skill==Selected||(ranked.Count>0&&ranked[0].Skill==s.Skill);
                var text=Text(s.Skill.Name,strong?14:12,strong?Solid(255,250,242,246):Solid(215,226,214,222),strong);
                Vector out1=s.At-c;out1.Normalize();Point at=s.At+out1*9;if(out1.X<0)at.X-=text.Width;at.Y-=text.Height/2;
                at.X=Math.Max(4,Math.Min(w-text.Width-4,at.X));dc.DrawText(text,at);
            }
        }
        static void DrawHole(DrawingContext dc,Point c){
            Color amber=Color.FromRgb(255,170,80),hot=Color.FromRgb(255,232,196);
            dc.DrawEllipse(new RadialGradientBrush(Color.FromArgb(46,255,150,60),Color.FromArgb(0,255,150,60)),null,c,95,95);
            // Accretion disk, brighter on the approaching (left) side.
            var disk=new LinearGradientBrush(new GradientStopCollection{new GradientStop(hot,0),new GradientStop(amber,.35),new GradientStop(Color.FromArgb(150,255,110,50),.75),new GradientStop(Color.FromArgb(60,255,90,40),1)},0);
            dc.DrawEllipse(null,new Pen(new SolidColorBrush(Color.FromArgb(40,255,160,70)),17),c,57,11);
            dc.DrawEllipse(null,new Pen(disk,4.6),c,54,10);
            // Light from the far side of the disk, bent over and under the horizon.
            var top=new StreamGeometry();using(var g=top.Open()){g.BeginFigure(c+new Vector(-29,0),false,false);g.ArcTo(c+new Vector(29,0),new Size(29,28),0,false,SweepDirection.Clockwise,true,false);}top.Freeze();
            var under=new StreamGeometry();using(var g=under.Open()){g.BeginFigure(c+new Vector(-26,0),false,false);g.ArcTo(c+new Vector(26,0),new Size(26,20),0,false,SweepDirection.Counterclockwise,true,false);}under.Freeze();
            dc.DrawGeometry(null,new Pen(new SolidColorBrush(Color.FromArgb(70,255,160,70)),8),top);
            dc.DrawGeometry(null,new Pen(new LinearGradientBrush(hot,amber,0),2.2),top);
            dc.DrawGeometry(null,new Pen(new SolidColorBrush(Color.FromArgb(110,255,170,80)),1.6),under);
            // Event horizon with its thin photon ring.
            dc.DrawEllipse(Brushes.Black,new Pen(new SolidColorBrush(Color.FromArgb(220,255,214,160)),1),c,20,20);
            // Near side of the disk passes in front of the horizon.
            var front=new StreamGeometry();using(var g=front.Open()){g.BeginFigure(c+new Vector(-54,0),false,false);g.ArcTo(c+new Vector(54,0),new Size(54,10),0,false,SweepDirection.Counterclockwise,true,false);}front.Freeze();
            dc.DrawGeometry(null,new Pen(disk,4.6),front);
            dc.DrawGeometry(null,new Pen(new SolidColorBrush(Color.FromArgb(200,255,240,215)),1),front);
        }
        Skill Nearest(Point p){Star best=new Star();double d=11;foreach(var s in stars){double e=(s.At-p).Length;if(e<d){d=e;best=s;}}return best.Skill;}
        protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);var near=Nearest(e.GetPosition(this));if(near!=hover){hover=near;Cursor=near==null?Cursors.Arrow:Cursors.Hand;InvalidateVisual();}}
        protected override void OnMouseLeave(MouseEventArgs e){base.OnMouseLeave(e);if(hover!=null){hover=null;InvalidateVisual();}}
        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e){base.OnMouseLeftButtonUp(e);var near=Nearest(e.GetPosition(this));if(near!=null&&SkillClicked!=null){SkillClicked(near);e.Handled=true;}}
    }
}

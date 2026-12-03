using System;
using System.IO;
using System.Text;
using System.Windows;
namespace SkillBoxApp {
    public static class PhysicsSpecs {
        public static void Run(Action<bool,string> check,string output){
            var down=new RopePhysics(new Point(300,0),180);down.BeginDrag(0);
            for(int i=1;i<=120;i++){down.DragTo(new Point(300,265),i/120.0);down.Advance(1.0/120);}
            check(down.End.Y>260&&down.Anchor==new Point(300,0),"ordinary downward drag stretches the rope with a fixed top");
            check(down.DeployedLength<=down.Length+down.PullAllowance&&down.MaximumStretch<1.02,"downward pull has a bounded elastic allowance");
            down.Release(2);double lowest=down.End.Y,highest=down.End.Y;int verticalCrossings=0;double lastY=down.End.Y-180;double downWorst=0;
            for(int i=0;i<2400;i++){down.Advance(1.0/120);lowest=Math.Max(lowest,down.End.Y);highest=Math.Min(highest,down.End.Y);double y=down.End.Y-180;if(y*lastY<0)verticalCrossings++;lastY=y;downWorst=Math.Max(downWorst,down.MaximumStretch);}
            check(highest<175&&verticalCrossings>=2,"released downward tug recoils above rest and bounces naturally");
            check(down.Sleeping&&Math.Abs(down.End.Y-180)<.1&&Math.Abs(down.DeployedLength-180)<.1,"downward bounce settles at the original hanging height");
            check(downWorst<1.02,"links remain connected during downward recoil");
            var rope=new RopePhysics(new Point(300,0),180);rope.BeginDrag(0);double worst=0;
            for(int i=1;i<=72;i++){double t=i/120.0;rope.DragTo(new Point(300+100*Math.Min(1,t/.35),180-105*Math.Min(1,t/.35)),t);rope.Advance(1.0/120);worst=Math.Max(worst,rope.MaximumStretch);}
            check(rope.Anchor==new Point(300,0),"rope top remains fixed throughout a pull");
            double bow=0;for(int i=1;i<RopePhysics.Segments;i++){Point line=rope.Anchor+(rope.End-rope.Anchor)*i/RopePhysics.Segments;bow=Math.Max(bow,(rope.Node(i)-line).Length);}
            check(bow>7,"independent rope links form real slack and curvature while held");
            rope.Release(.6);int crossings=0;double previous=rope.End.X-300,early=0,late=0,angle=0;bool moving=false;var trace=new StringBuilder("seconds,end_x,end_y,pin_angle,maximum_link_stretch\n");
            for(int i=0;i<2400;i++){moving=rope.Advance(1.0/120);double x=rope.End.X-300;if(x*previous<0)crossings++;previous=x;worst=Math.Max(worst,rope.MaximumStretch);angle=Math.Max(angle,Math.Abs(rope.Angle));if(i<360)early=Math.Max(early,Math.Abs(x));if(i>=1200)late=Math.Max(late,Math.Abs(x));if(i==360)check(moving,"released pin retains a natural swing after three seconds");if(i%12==0)trace.AppendFormat(System.Globalization.CultureInfo.InvariantCulture,"{0:F2},{1:F3},{2:F3},{3:F3},{4:F5}\n",i/120.0,rope.End.X,rope.End.Y,rope.Angle,rope.MaximumStretch);}
            File.WriteAllText(Path.Combine(output,"rope-motion.csv"),trace.ToString());
            check(crossings>=4&&angle>10,"pin swings across the anchor repeatedly and rotates with its rigid body");
            check(late<early*.2,"damping dissipates the swing instead of looping an animation");
            check(!moving&&rope.Sleeping,"settled rope stops the solver");
            check(worst<=1.02,"rope links retain their length under pull and recoil (worst "+worst.ToString("F4")+")");
            rope.Nudge(new Vector(120,0));check(!rope.Sleeping&&rope.Advance(.02),"touching a settled rope wakes the same simulation");
            var a=new RopePhysics(new Point(300,0),180);var b=new RopePhysics(new Point(300,0),180);a.Nudge(new Vector(450,-130));b.Nudge(new Vector(450,-130));for(int i=0;i<240;i++)a.Advance(1.0/60);for(int i=0;i<576;i++)b.Advance(1.0/144);check((a.End-b.End).Length<.05&&Math.Abs(a.Angle-b.Angle)<.05,"fixed 240 Hz physics agrees at 60 and 144 Hz display rates");
            var extreme=new RopePhysics(new Point(300,0),180);extreme.BeginDrag(0);double extremeStretch=0;for(int i=1;i<=120;i++){extreme.DragTo(new Point(i%2==0?100000:-100000,100000),i/60.0);extreme.Advance(1.0/60);extremeStretch=Math.Max(extremeStretch,extreme.MaximumStretch);}
            check(!Double.IsNaN(extreme.End.X)&&!Double.IsInfinity(extreme.End.X)&&(extreme.End-extreme.Anchor).Length<=extreme.DeployedLength*1.02,"extreme cursor movements stay finite and inside the rope reach");
            check(extremeStretch<=1.02,"violent pulls keep individual links within their deployed length (worst "+extremeStretch.ToString("F4")+")");
            var flick=new RopePhysics(new Point(300,0),180);flick.BeginDrag(0);for(int i=1;i<=18;i++){flick.DragTo(new Point(300-i*4,180-i*2),i/120.0);flick.Advance(1.0/120);}flick.Release(.15);check(flick.EndVelocity.X < -200,"a fast release carries the actual pointer momentum");
            var held=new RopePhysics(new Point(300,0),180);held.BeginDrag(0);held.DragTo(new Point(240,100),.1);held.Advance(.1);held.Release(2);check(held.EndVelocity.Length<.01,"holding still before release adds no invented bounce impulse");
            var edge=new RopePhysics(new Point(100,0),150);edge.SetBounds(new Rect(0,40,800,600));edge.Nudge(new Vector(-1400,-500));bool safe=true;for(int i=0;i<1200;i++){edge.Advance(1.0/120);safe&=edge.Center.X>=71.9&&edge.Center.Y>=111.9&&edge.Center.Y<=568.1&&!Double.IsNaN(edge.End.X);}check(safe&&edge.Anchor==new Point(100,0),"desktop contacts keep the pin visible without moving the rope anchor");
            extreme.Release(5);check((extreme.End-extreme.Anchor).Length<=extreme.DeployedLength*1.02,"release preserves the fixed top attachment");
        }
    }
}


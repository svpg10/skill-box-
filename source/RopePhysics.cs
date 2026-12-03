using System;
using System.Windows;
using System.Windows.Media;
namespace SkillBoxApp {
    // Independent position-based rope implementation; all motion shares this one state.
    public sealed class RopePhysics {
        public const int Segments=20;
        public const double FixedStep=1.0/240;
        readonly Point[] points=new Point[Segments+1],previous=new Point[Segments+1];
        Point body,bodyPrevious,dragTarget,lastTarget;
        Vector dragVelocity;
        double accumulator,quietTime,lastPointerTime,extension,extensionVelocity;
        bool hasBounds;
        Rect bounds;
        public Point Anchor {get;private set;}
        public double Length {get;private set;}
        public double PullAllowance {get{return Math.Min(110,Length*.65);}}
        public double DeployedLength {get{return Length+extension;}}
        public double BodyLength {get;private set;}
        public bool Dragging {get;private set;}
        public bool Sleeping {get;private set;}
        public Point End {get{return points[Segments];}}
        public Point Center {get{return body;}}
        public double Angle {get{Vector d=body-End;return -Math.Atan2(d.X,d.Y)*180/Math.PI;}}
        public Point Node(int index){return points[index];}
        public RopePhysics(Point anchor,double length){BodyLength=64;Reset(anchor,length);}
        public void Reset(Point anchor,double length){Anchor=anchor;Length=Math.Max(45,length);Dragging=false;Settle();}
        public void SetBounds(Rect area){bounds=area;hasBounds=true;}
        public void Settle(){extension=extensionVelocity=0;for(int i=0;i<=Segments;i++)points[i]=previous[i]=new Point(Anchor.X,Anchor.Y+Length*i/Segments);body=bodyPrevious=End+new Vector(0,BodyLength);accumulator=quietTime=0;Sleeping=true;}
        void Wake(){Sleeping=false;quietTime=0;}
        public void BeginDrag(double timestamp){Dragging=true;dragTarget=lastTarget=End;dragVelocity=new Vector();lastPointerTime=timestamp;Wake();}
        public void DragTo(Point target,double timestamp){
            if(hasBounds)target=new Point(Math.Max(bounds.Left+22,Math.Min(target.X,bounds.Right-22)),Math.Max(Anchor.Y+5,Math.Min(target.Y,bounds.Bottom-145)));
            Vector reach=target-Anchor;double extra=Math.Min(PullAllowance,Math.Max(0,reach.Y-Length));double max=(Length+extra)*.998;if(reach.Length>max){reach.Normalize();target=Anchor+reach*max;}
            double dt=timestamp-lastPointerTime;if(dt>.001){Vector velocity=(target-lastTarget)/dt;if(velocity.Length>1800){velocity.Normalize();velocity*=1800;}dragVelocity=dragVelocity*.35+velocity*.65;lastPointerTime=timestamp;lastTarget=target;}
            dragTarget=target;Wake();
        }
        public void Release(double timestamp){if(!Dragging)return;Dragging=false;double pause=Math.Max(0,timestamp-lastPointerTime);Vector velocity=dragVelocity*Math.Exp(-pause*16);previous[Segments]=End-velocity*FixedStep;Wake();}
        public void Nudge(Vector velocity){previous[Segments]-=velocity*FixedStep;bodyPrevious-=velocity*FixedStep;Wake();}
        public double MaximumStretch {get{double max=0,rest=DeployedLength/Segments;for(int i=1;i<=Segments;i++)max=Math.Max(max,(points[i]-points[i-1]).Length/rest);return max;}}
        public Vector EndVelocity {get{return (End-previous[Segments])/FixedStep;}}
        public double Speed {get{return (body-bodyPrevious).Length/FixedStep;}}
        public bool Advance(double elapsed){
            if(Sleeping&&!Dragging)return false;
            accumulator+=Math.Max(0,Math.Min(.12,elapsed));
            while(accumulator+1e-12>=FixedStep){accumulator-=FixedStep;Step();if(Sleeping&&!Dragging)break;}
            return !Sleeping||Dragging;
        }
        static void Integrate(ref Point current,ref Point old,double damping){Point position=current;current+=(current-old)*damping+new Vector(0,2100*FixedStep*FixedStep);old=position;}
        double Mass(int index){return index==0||(Dragging&&index==Segments)?0:(index==Segments?.35:1);}
        static void Distance(ref Point a,ref Point b,double rest,double massA,double massB){
            double mass=massA+massB;if(mass==0)return;Vector difference=b-a;double length=difference.Length;if(length<.000001){difference=new Vector(0,1);length=1;}
            Vector correction=difference*((length-rest)/(length*mass));a+=correction*massA;b-=correction*massB;
        }
        void Contact(ref Point point,ref Point old,double margin){
            if(!hasBounds)return;double left=bounds.Left+margin,right=bounds.Right-margin,top=Math.Max(Anchor.Y+1,bounds.Top+margin),bottom=bounds.Bottom-margin;
            if(point.X<left){point.X=left;old.X=Math.Min(old.X,left);}if(point.X>right){point.X=right;old.X=Math.Max(old.X,right);}
            if(point.Y<top){point.Y=top;old.Y=Math.Min(old.Y,top);}if(point.Y>bottom){point.Y=bottom;old.Y=Math.Max(old.Y,bottom);}
        }
        void Step(){
            double damping=Math.Exp(-.85*FixedStep);for(int i=1;i<=Segments;i++)if(!(Dragging&&i==Segments))Integrate(ref points[i],ref previous[i],damping);Integrate(ref body,ref bodyPrevious,Math.Exp(-.75*FixedStep));
            Point held=End;if(Dragging){Vector pull=dragTarget-held;double maximum=1600*FixedStep;if(pull.Length>maximum){pull.Normalize();pull*=maximum;}held+=pull;points[Segments]=held;}points[0]=Anchor;
            // A downward tug stretches the linked rope; its stored tension returns
            // the rope length after release, moving the pin through the same solver.
            if(Dragging){extension=Math.Min(PullAllowance,Math.Max(0,(held-Anchor).Length/.998-Length));extensionVelocity=0;}
            else {
                extensionVelocity+=(-95*extension-5.5*extensionVelocity)*FixedStep;
                extension+=extensionVelocity*FixedStep;
                double minimum=-Math.Min(Length*.22,PullAllowance*.6);
                if(extension<minimum){extension=minimum;extensionVelocity=Math.Max(0,extensionVelocity);}
            }
            double rest=DeployedLength/Segments;
            for(int pass=0;pass<768;pass++){
                Distance(ref points[Segments],ref body,BodyLength,Mass(Segments),.06);
                if((pass&1)==0){for(int i=1;i<=Segments;i++)Distance(ref points[i-1],ref points[i],rest,Mass(i-1),Mass(i));}
                else {for(int i=Segments;i>=1;i--)Distance(ref points[i-1],ref points[i],rest,Mass(i-1),Mass(i));}
                points[0]=Anchor;if(Dragging)points[Segments]=held;
                Contact(ref points[Segments],ref previous[Segments],22);Contact(ref body,ref bodyPrevious,72);if(pass>=71&&pass%24==23&&MaximumStretch<1.015)break;
            }
            double speed=Speed;for(int i=1;i<=Segments;i++)speed=Math.Max(speed,(points[i]-previous[i]).Length/FixedStep);
            if(!Dragging&&speed<1.5&&Math.Abs(extension)<.1&&Math.Abs(extensionVelocity)<.5&&Math.Abs(End.X-Anchor.X)<.5&&Math.Abs(Angle)<.35)quietTime+=FixedStep;else quietTime=0;
            if(quietTime>.65)Settle();
        }
        public Geometry Curve(){
            var path=new StreamGeometry();using(var c=path.Open()){
                c.BeginFigure(points[0],false,false);for(int i=0;i<Segments;i++){
                    Point p0=points[Math.Max(0,i-1)],p1=points[i],p2=points[i+1],p3=points[Math.Min(Segments,i+2)];
                    c.BezierTo(p1+(p2-p0)/6,p2-(p3-p1)/6,p2,true,false);
                }
            }path.Freeze();return path;
        }
    }
}


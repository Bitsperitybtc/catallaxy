using System;
using Catallaxy.World;
using Godot;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Overlay
{
    void Crack(Unit u)
    {
        if(u.Action.Step!=ActionStep.Swat)return;
        var a=u.Action;
        var hinge=a.Direction*2.731f+Battle.Side(a.Direction)*a.Charge*ValeHunts.ClawGap;
        float start=Atan2(hinge.Y,hinge.X)-Acos(.834f);
        float arc=2*Acos(.834f);
        var path=Ring(u.At,1.64f,.051f,22,start,arc);
        DrawPolyline(path,Fade(ink,.83f),6.2f,true);
        DrawPolyline(path,mint,2.77f,true);
        Diamond(path[0],3.7f,pale);Diamond(path[^1],3.7f,pale);
        var mid=Point(u.At+V.Normalize(hinge)*1.64f,.052f);
        Diamond(mid,7.17f,ink);
        Diamond(mid,5.21f,ValeHunts.Seam(u,Me.At)?pale:mint);
    }

    void ValeTell(Unit u,Species s,float phase,Color tint,float fill)
    {
        var a=u.Action;
        V dir=a.Direction,across=Battle.Side(dir);
        if(u.Kind==Kind.Crab)
        {
            for(int i=-1;i<=1;i+=2)
            {
                V q=ValeHunts.Claw(a,i,false),p=ValeHunts.Claw(a,i,true);
                Lane(q,p,s.Area,tint,fill,phase);
                var center=V.Lerp(q,p,.364f+.344f*phase);
                var tip=center+across*(i*a.Charge*.629f);
                for(int j=0;j<2;j++)
                {
                    var n=tip-dir*(j*.62f);
                    Line(Point(n),Point(n-dir*.39f-across*(i*a.Charge*.479f)),pale,2.36f);
                    Line(Point(n),Point(n-dir*.39f),pale,2.36f);
                }
            }
            var b=ValeHunts.Claw(a,0,false);
            var e=ValeHunts.Claw(a,0,true);
            for(int i=1;i<=6;i++)
            {
                V p=V.Lerp(b,e,i/7f);
                Diamond(Point(p),i%2==0?4.7f:3.26f,ink);
                Diamond(Point(p),i%2==0?3.11f:1.824f,mint);
            }
            return;
        }
        if(u.Kind==Kind.Heron)
        {
            bool twice=ValeHunts.Echo(u);
            var p=a.Goal;
            Disc(p,s.Area,tint,fill,2.9f);
            float r=s.Area+1.079f*(1-phase);
            var tone=twice?new Color("ffeeb9"):pale;
            for(int j=0;j<4;j++)
            {
                float angle=.84f*phase+j*PI*.5f;
                DrawPolyline(Ring(p,r,.061f,15,angle-.476f,.952f),tone,1.85f,true);
                if(twice)DrawPolyline(Ring(p,r+.204f,.06f,15,angle-.38f,.76f),tint,1.87f,true);
                var d=new V(Cos(angle),Sin(angle));
                Diamond(Point(p+d*r),4.022f,tone);
            }
            var target=Point(p);
            for(int i=0;i<=(twice?1:0);i++)
            {
                var spot=target+new Vector2(twice?i*14-7:0,0);
                Diamond(spot,7.1f,ink);Diamond(spot,5.1f,tone);
            }
            for(int j=0;j<6;j++)
            {
                var t=(j+phase)*.121f;
                Diamond(Point(V.Lerp(a.Origin,p,t)),2.55f,tint);
            }
            return;
        }
        if(u.Kind==Kind.Boar)
        {
            if(a.To==a.Origin)return;
            int k=Math.Clamp(Now-(a.Impact-ValeHunts.Stride),0,ValeHunts.Stride-1);
            // Draw the part of the swept trail that can still deal damage.
            // Short strips avoid self-intersections in the tight inner turn.
            int step=ValeHunts.Stride;
            for(int i=k;i<step;i++)
            {
                var start=ValeHunts.Bend(a,i/(float)step);
                var end=ValeHunts.Bend(a,(i+1)/(float)step);
                V d=Battle.Normal(end-start,dir);
                var edge=Battle.Side(d)*s.Area;
                var layer=Fade(tint,fill);
                if(V.DistanceSquared(start,end)>.0001f)
                    DrawColoredPolygon([Point(start+edge),Point(end+edge),Point(end-edge),Point(start-edge)],layer);
                for(int j=-1;j<2;j+=2)
                {
                    var normal=edge*j;
                    var c=Point(start+normal);var p=Point(end+normal);
                    Line(c,p,Fade(ink,.52f),4.44f);
                    Line(c,p,tint,2.19f);
                    if(i+1<step)
                    {
                        var next=ValeHunts.Bend(a,(i+2)/(float)step);
                        var n=Battle.Side(Battle.Normal(next-end,d))*(s.Area*j);
                        Line(p,Point(end+n),tint,2.14f);
                    }
                    if(i%4==0)
                    {
                        var tail=Point(end-d*.35f+normal*.38f);
                        Line(Point(end),tail,Fade(ink,.53f),4.41f);
                        Line(Point(end),tail,pale,2.25f);
                    }
                }
                if(i==k)
                {
                    var path=Ring(start,s.Area,.027f,18,Atan2(d.Y,d.X)+PI/2,PI);
                    DrawPolyline(path,Fade(ink,.52f),4.44f,true);DrawPolyline(path,tint,2.19f,true);
                }
                if(i==step-1)
                {
                    var path=Ring(end,s.Area,.027f,18,Atan2(d.Y,d.X)-PI/2,PI);
                    DrawPolyline(path,Fade(ink,.52f),4.44f,true);DrawPolyline(path,tint,2.19f,true);
                }
            }
            float approach=Min(phase*(s.Windup/(float)(s.Windup-step)),1);
            var marker=ValeHunts.Bend(a,approach*.999f);
            Diamond(Point(marker),6.27f,pale);
            return;
        }
        float angle0=Atan2(dir.Y,dir.X);
        var arc=Ring(a.Origin,s.Reach,.041f,29,angle0-s.Area,2*s.Area);
        var apex=Point(a.Origin,.041f);
        DrawColoredPolygon([apex,..arc],Fade(tint,fill));
        DrawPolyline([apex,..arc,apex],Fade(ink,.57f),4.6f,true);
        DrawPolyline([apex,..arc,apex],tint,2.35f,true);
        var radius=Max(.126f,phase*s.Reach);
        DrawPolyline(Ring(a.Origin,radius,.045f,26,angle0-s.Area,2*s.Area),gold,2.09f,true);
        for(int i=-2;i<=2;i++)
        {
            var ray=Battle.Rotate(dir,s.Area*i*.423f);
            var tip=Point(a.Origin+ray*radius,.045f);
            Diamond(tip,i==0?5.4f:3.772f,pale);
        }
    }
}

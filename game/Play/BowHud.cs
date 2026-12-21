using System;
using Catallaxy.World;
using Godot;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Overlay
{
    static readonly Color windGold=new("ffcc58"),windGreen=new("5fffc9");
    void DrawBowLine()
    {
        var spec=Sim.Description(Me,Slot.Q,ActionStep.First);
        var d=Battle.Normal(Game.Aim-Me.At,Me.Face);
        var beam=Sim.FlightPath(Me.At,d,.52f,spec.Reach,spec.Width);
        if(beam.A==beam.B)return;
        var tip=beam.B;
        var start=beam.A;
        var normal=Battle.Side(d);
        bool primed=Me.Gauge==100;
        var tone=primed?windGold:Me.Peak>0?peach:windGreen;
        var off=normal*spec.Width;
        var p=Point(start);var q=Point(tip);
        DrawColoredPolygon([Point(start+off),Point(tip+off),Point(tip-off),Point(start-off)],Fade(tone,.087f));
        for(int i=-1;i<=1;i+=2)
        {
            var a=Point(start+i*off);
            var b=Point(tip+i*off);
            Line(a,b,Fade(ink,.55f),2.6f);Line(a,b,Fade(tone,.93f),1.49f);
            Line(b,Point(tip-d*.69f+i*off),tone,2.4f);
        }
        DrawPolyline(Ring(tip,spec.Width,.026f,18,Atan2(d.Y,d.X)-PI*.5f,PI),tone,1.58f,true);
        var course=q-p;
        float len=course.Length();if(len<2)return;
        var along=course/len;
        var side=along.Orthogonal();
        for(int j=0;j<2;j++)
        {
            float k=.22f+j*.52f;
            var tick=p+course*k;
            Line(tick-along*9,tick+along*9,Fade(tone,.94f),1.6f);
            Line(tick-side*3,tick+side*3,Fade(tone,.83f));
        }
        Triangle(q+along*6,q-along*7+side*5,q-along*7-side*5,tone);
        if(V.Distance(start,tip)<spec.Reach-.05f)
        {
            Line(Point(tip-off),Point(tip+off),rose,3.8f);
            return;
        }
        float arc=Atan2(d.Y,d.X);
        DrawPolyline(Ring(start,spec.Reach,.013f,40,arc-.64f,1.28f),Fade(tone,.38f),1.36f,true);
    }

    void AngleGuide(Field f,Unit owner)
    {
        if(!Sim.Live(f.Target,out var prey) || !Sim.Sight(Me,prey))return;
        if(owner!=Me)
        {
            if(prey==Me && Sim.Sight(Me,owner))
                Feather(Point(Me.At,2.88f)+Vector2.Right*57,Point(Me.At,2.88f)+new Vector2(70,-21),rose,6);
            return;
        }
        var mark=prey.At;
        var away=Me.At-mark;
        var back=-f.Move;
        float angle=Atan2(back.Y,back.X);
        bool ready=Battle.Flanks(f,-away);
        var tone=ready?windGreen:windGold;
        float r=Math.Max(.91f,prey.Radius+.59f);
        float fill=Math.Clamp((f.End-Now)/(float)(f.End-f.Born),0,1);
        float alpha=.81f+.19f*Mathf.SmoothStep(0,.15f,fill);
        var wedge=Ring(mark,r,.032f,20,angle-Battle.CrossAngle,Battle.CrossAngle*2);
        DrawPolyline(wedge,Fade(ink,.86f),6,true);
        DrawPolyline(wedge,Fade(ready?muted:windGold,alpha),2.52f,true);
        var band=Ring(mark,r,.03f,56,angle+Battle.CrossAngle,(Tau-Battle.CrossAngle*2)*fill);
        DrawPolyline(band,Fade(ink,.68f),3.7f,true);
        DrawPolyline(band,Fade(ready?windGreen:pale,alpha),ready?2.16f:1.28f,true);
        for(int j=-1;j<=1;j+=2)
        {
            var axis=Battle.Rotate(back,Battle.CrossAngle*j);
            var tangent=Battle.Side(axis)*j;
            var inside=Point(mark+axis*r,.04f);
            var outside=Point(mark+axis*(r+.38f),.04f);
            Line(inside,outside,Fade(ink,.77f),4);
            Line(inside,outside,tone,2.17f);
            var cue=Point(mark+axis*(r+.19f)+tangent*.41f,.04f);
            Triangle(cue,inside,outside,Fade(tone,.91f));
        }
        var indicator=Point(mark+Battle.Normal(away,back)*r,.042f);
        Diamond(indicator,6.56f,ink);
        Diamond(indicator,4.35f,tone);
        // Keep the feather out of the hit cone and the name strip.
        var icon=Point(mark,2.28f)+Vector2.Right*52;
        if(ready)
        {
            Line(icon+new Vector2(-7,-8),icon+new Vector2(6,7),ink,4.2f);
            Feather(icon+new Vector2(5,6),icon+new Vector2(-7,-10),windGreen,4.6f);
        }
        Line(icon+new Vector2(-6,7),icon+new Vector2(7,-9),ink,5.2f);
        Feather(icon+new Vector2(-6,7),icon+new Vector2(7,-10),tone,4.78f);
    }
}

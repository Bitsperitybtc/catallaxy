using System;
using Catallaxy.World;
using Godot;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Overlay
{
    void SwordWindow(Slot slot,Vector2 p)
    {
        int kind=Me.Build.Technique(slot);
        (int end,int life)=slot switch
        {
            Slot.Q=>(Me.Window,Me.Combo==3?49:100),
            Slot.E=>(Me.LinkEnd,97),
            Slot.R=>(Me.Empowered,Duel.UltDuration),
            _ when kind==2=>(Sim.Owned(Me,FieldKind.Standard)?.End??Now,240),
            _ when kind==3=>(Me.Guard,Battle.StanceDuration(Me)),
            _=>(Me.ReturnEnd,Battle.ReturnTicks)
        };
        float left=(end-Now)/(float)life;
        Meter(new(p.X-21,-63,42,3),left,left<.2f?rose:gold);
        if(slot==Slot.Q)
        {
            var n=new Vector2(p.X-19,-49);
            Box(new(n-new Vector2(8,10),new(16,19)),ink,Fade(gold,.73f),3);
            TextAt((Me.Combo+1).ToString(),n,13,white,false,1);
        }
    }

    void SwordBar()
    {
        bool live=Me.Empowered>Now;
        bool judge=Me.Action is {Slot:Slot.R,Step:ActionStep.Follow} a && Now<=a.Impact+9;
        Meter(new(-127,-76,233,4),live?(Me.Empowered-Now)/(float)Duel.UltDuration:Me.Gauge/100,live?aqua:gold);
        if(!live && !judge || !Me.Alive)return;
        int mask=live?Me.Seals:Me.Action.Charge;
        bool whole=mask==7;
        var line=whole?gold:aqua;
        Box(new(-193,-141,386,36),Fade(ink,.958f),Fade(line,.82f),9,1.31f);
        float x=-171;
        for(int i=0;i<3;i++)
        {
            bool yes=(mask&(1<<i))!=0;
            var point=new Vector2(x,-123);
            var col=yes?gold:muted;
            Diamond(point,10,yes?gold:border);
            Diamond(point,8,yes?new("8c431f"):leather);
            if(yes)
            {
                Line(point+new Vector2(-4,0),point+new Vector2(-1,4),white,2);
                Line(point+new Vector2(-1,4),point+new Vector2(5,-5),white,2);
            }
            else Diamond(point,3,muted);
            LabelAt(i==0?"Hieb":i==1?"Kette":"Abwehr",x+13,-123,15,col);
            x+=i==0?62:i==1?70:89;
        }
        Line(new(43,-134),new(43,-112),border);
        Box(new(54,-134,34,22),slate,line,4);
        LabelAt(Keys.Label(Button.R),71,-123,15,white,false,1,29);
        LabelAt(whole?"Doppelbruch":"Urteil",95,-123,15,line,false,0,90);
    }

    // Only the most urgent short window is repeated by the fighter. Bindings
    // are read on draw, including alternate maps and secondary techniques.
    void FightPrompt(Slot slot,string title,Color glow,float fraction,float y=1.87f)
    {
        var p=Point(Me.At+V.UnitY*y);
        if(Sim.Live(Me.Link,out var foe) && Me.LinkEnd>Now && foe.At.Y-Me.At.Y is >.6f and <5 && Abs(Me.At.X-foe.At.X)<3)
            p.X+=(Me.At.X>foe.At.X?1:-1)*97;
        var key=Keys.Label((Button)slot);
        float w=Min(182,Length(title,15)+52);
        var rect=new Rect2(p.X-w*.5f,p.Y-15,w,30);
        Box(rect,Fade(ink,.93f),Fade(glow,.91f),7,1.3f);
        Box(new(rect.Position.X+5,p.Y-11,31,21),slate,Fade(glow,.56f),4);
        TextAt(key,new(rect.Position.X+20,p.Y),14,white,false,1,28);
        TextAt(title,new(rect.Position.X+42,p.Y),15,glow,false,0,w-47);
        float left=rect.Position.X+9;
        Line(new(left,p.Y+14),new(left+(w-18)*Mathf.Clamp(fraction,0,1),p.Y+14),glow,2.4f);
    }

    void SideGuide()
    {
        if(Pad.Panel!=Layer.Game || Me.Stunned>Now)return;
        if(Me.StepWindow>Now)
        {
            float left=(Me.StepWindow-Now)/48f;
            for(int i=-1;i<=1;i+=2)
            {
                var off=Battle.Side(Me.StepAxis)*i;
                var side=Me.StepAxis*.28f;
                var tip=Point(Me.At+off*1.72f);
                var a=Point(Me.At+off*1.29f-side);
                var b=Point(Me.At+off*1.29f+side);
                var hue=Battle.CanCrossstep(Me,Battle.Normal(Game.Aim-Me.At,default),Now)?mint:gold;
                Line(a,tip,ink,5);Line(b,tip,ink,5);
                Line(a,tip,hue,2.4f);Line(b,tip,hue,2.4f);
                var arc=Ring(Me.At,1.064f,.05f,18,Atan2(off.Y,off.X)-.84f*left,1.68f*left);
                DrawPolyline(arc,Fade(ink,.76f),5,true);
                DrawPolyline(arc,hue,2,true);
            }
        }
        if(Me.ReturnEnd>Now)
            FightPrompt(Me.ReturnKey,"Zurückwerfen",gold,(Me.ReturnEnd-Now)/(float)Battle.ReturnTicks);
        else if(Me.LinkEnd>Now)
            FightPrompt(Slot.E,"Nachziehen",aqua,(Me.LinkEnd-Now)/97f);
        else if(Me.Action is {Slot:Slot.E,Step:ActionStep.Follow,Landed:false} pull &&
            Me.Queue?.Order.Cast!=Slot.Q && Me.Timers[(int)Slot.Q]<=pull.Impact+1)
            FightPrompt(Slot.Q,"Im Flug zielen",mint,(pull.Impact+1-Now)/11f);
        else if(Me.Guard>Now)
            FightPrompt(Me.Build.First==3?Slot.D:Slot.F,"Lösen",gold,(Me.Guard-Now)/(float)Battle.StanceDuration(Me));
        else if(Me.Combo==3 && Me.Window>Now)
            FightPrompt(Slot.Q,"Nachstoß",gold,(Me.Window-Now)/49f);
    }

    void Notch(Field f)
    {
        if(!Sim.Live(f.Target,out var prey) || !Sim.Sight(Me,prey))return;
        float sign=prey.At.X>=Me.At.X?1:-1;
        var point=Point(prey.At,2.72f)+Vector2.Right*(sign*49);
        var n=new Vector2(5,-8);
        var h=new Vector2(-4,-2);
        DrawCircle(point,10,Fade(ink,.92f));
        DrawArc(point,11,-PI/2,-PI/2+Tau*Min(1,(f.End-Now)/105f),26,windGold,2.1f,true);
        Line(point-n,point+n,gold,2.3f);
        Line(point-n*.41f+h,point-n*.41f-h,pale,2.4f);
    }
    void HomeGuide(Field f)
    {
        bool valid=Sim.Validate(Me,new(default,Me.At,f.Source),ActionStep.Follow)==Outcome.Started;
        var tint=valid?gold:rose;
        DrawPolyline(Ring(f.A,.82f,.047f,38,-PI/2,Tau*Min(1,(f.End-Now)/240f)),tint,2.75f,true);
        if(V.DistanceSquared(Me.At,f.A)<1.9f)return;
        var p=Point(f.A,2.37f);
        TextAt(Keys.Label((Button)f.Source),p,15,tint,false,1,40,true);
    }
    void Snare(Field f,bool danger,bool mine)
    {
        Color rim=danger?rose:mine?gold:aqua;
        Disc(f.A,f.Radius,Fade(ink,.56f),0,4.91f);
        Disc(f.A,f.Radius,Fade(rim,.9f),.016f,1.38f);
        float progress=(f.End-Now)/(float)Max(1,f.End-f.Born);
        DrawPolyline(Ring(f.A,f.Radius+.157f,.03f,56,-PI/2,Tau*progress),rim,2,true);
        for(int i=0;i<8;i++)
        {
            var pt=Point(f.A+Battle.Rotate(V.UnitX,i*Tau/8)*f.Radius);
            Diamond(pt,5.5f,ink);
            Diamond(pt,3.8f,rim);
        }
    }

    void SwordAim(Slot slot)
    {
        var step=Sim.Next(Me,slot);
        var info=Sim.Description(Me,slot,step);
        var d=Battle.Normal(Game.Aim-Me.At,Me.Face);
        var start=Me.At;
        var goal=Battle.Limit(start,Game.Aim,info.Reach);
        if(slot==Slot.Q)start=Sim.SwordFoot(Me,d,step);
        if(step==ActionStep.Follow && slot==Slot.E)goal=Sim.HookFoot(Me);
        if(step==ActionStep.Follow && Me.Build.Technique(slot)==2 && Sim.Owned(Me,FieldKind.Standard) is {} f)
        {
            var valid=Sim.Validate(Me,new(default,Me.At,slot),step)==Outcome.Started;
            DrawShape(Me,start,d,f.A,info,valid?mint:rose,.13f,0);return;
        }
        if(info.Shape==Shape.Ray && (slot==Slot.E || step==ActionStep.Follow && slot!=Slot.Q))
        {
            V? anchor=null;
            var lane=slot==Slot.R?Sim.VerdictLine(start,d):
                Sim.FlightPath(start,d,slot==Slot.E?.4f:.6f,info.Reach,info.Width,
                    slot==Slot.E && Me.Build.C>=2,out anchor);
            Lane(lane.A,lane.B,lane.Radius,mint,.14f);
            if(anchor is V p)IronRim(p,gold);
            return;
        }
        if(slot is Slot.D or Slot.F && Me.Build.Technique(slot) is 0 or 4)
        {
            Lane(start,start+d*info.Reach,info.Width,mint,.13f);return;
        }
        Disc(start,info.Reach,Fade(mint,.37f),0);
        DrawShape(Me,start,d,goal,info,mint,.13f,0);
    }
}

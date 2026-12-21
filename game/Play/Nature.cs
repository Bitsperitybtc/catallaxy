using Godot;
using System;
using Catallaxy.World;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Playfield
{
    internal Observation? study;
    void BeginObservation()
    {
        if(!Enum.TryParse<Kind>(Options.Value("--study"),true,out var animal) || !Species.All.ContainsKey(animal))
            animal=Kind.Moss;
        study=new(animal,Options.Hero);
        Sim=study.World.Sim;Hero=study.Me;Demo=true;
        if(Options.Has("--macro"))Lens.Size=8.5f;
        Land=new Landscape(this);Land.Visit(Hero.At,0);
        Present(true);
    }
    void NaturalHistory()
    {
        var o=study!;
        o.Next(!Options.Has("--stand"));
        Land!.Visit(Hero.At,Time);
        Present(false);
        if(ValeHunts.Local(o.Subject.Kind) && Clock is 214 or 222 or 225 or 229 or 232 or 235 or 238 or 253 or 269 ||
           Clock is 8 or 54 or 82 or 135 or 170 or 189 or 199 or 209 or 218 or 241 or 295 or 362 or 410 or 500 or 644)
            Snap(o.Subject.Kind.ToString()+(Options.Has("--macro")?"-near":"")+"-"+Clock);
        if(Clock>=Options.Number("--length",o.Limit))
        {
            GD.Print($"NATURE {o.Subject.Kind} · cue={o.Warned} impact={o.Impact} loss={o.FirstLoss} hp={o.Me.Hp} foe={o.Subject.Hp}");
            CloseGame();
        }
    }
}

internal partial class Overlay
{
    void ForecastWild(Unit u,Species s,float phase,Color tint,float fill)
    {
        var a=u.Action;
        if(Battle.Vines(u) || u.Kind==Kind.Moth || u.Kind==Kind.Founder && a.Slot==Slot.R)return;
        if(ValeHunts.Local(u.Kind)){ValeTell(u,s,phase,tint,fill);return;}
        if(u.Kind==Kind.Newt)
        {
            Lane(a.Origin,a.Goal,s.Area,tint,fill,phase);
            for(int i=0;i<16;i++)
            {
                var point=V.Lerp(a.Origin,a.Goal,i/15f);
                Diamond(Point(point,.058f),3.7f,Foundry.Wet(point)?mint:new("ff902e"));
            }
            return;
        }
        if(u.Kind is Kind.Ram or Kind.Stag)
        {
            Lane(a.Origin,a.Goal,s.Area,tint,fill,phase);
            if(a.Step==ActionStep.Follow)
            {
                var across=Battle.Side(a.Direction);
                for(int sgn=-1;sgn<=1;sgn+=2)
                    Line(Point(a.Origin+across*(s.Area-.138f)*sgn),Point(a.Goal+across*(s.Area-.138f)*sgn),pale,2);
            }
            if(a.Charge>0)
            {
                var center=Point(a.Goal+a.Direction*.172f,.24f);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    Vector2 v=new(8*sign,8);
                    Line(center+v,center-v,mint,3);
                }
            }
            return;
        }
        if(u.Kind==Kind.Otter)
        {
            Lane(a.Origin,a.Goal,s.Area,tint,fill,phase);
            var tip=V.Lerp(a.Origin,a.Goal,phase);
            for(int j=0;j<3;j++)
            for(int h=-1;h<=1;h+=2)
            {
                var point=tip-a.Direction*(j*.38f);
                Line(Point(point),Point(point-a.Direction*1.11f+Battle.Side(a.Direction)*h*s.Area),j==0?pale:aqua,2.7f-j*.4f);
            }
            return;
        }
        Disc(a.Goal,s.Area,tint,fill,2.1f);
        var p=a.Goal;
        var col=Fade(pale,.67f);
        for(int i=0;i<4;i++)
        {
            var d=Battle.Rotate(V.UnitX,i*PI*.5f);
            var almost=p+d*(s.Area+.64f*(1-phase));
            Line(Point(almost+Battle.Side(d)*.16f),Point(almost-d*.16f),col,2);
            Line(Point(almost-Battle.Side(d)*.16f),Point(almost-d*.16f),col,2);
        }
        DrawPolyline(Ring(p,s.Area,.02f,38,-.5f*PI,Tau*phase),pale,2,true);
    }

    void RootWall(Field f)
    {
        bool moving=f.Start<=Now;
        float progress=moving?1:Math.Clamp((Now-f.Born)/(float)(f.Start-f.Born),0,1);
        var d=Battle.Normal(f.B-f.A,V.UnitX);
        int n=(int)Ceiling(V.Distance(f.A,f.B)*2.8f);
        var color=moving?new Color("ff8355"):new Color("eea664");
        if(!moving)
        {
            for(int i=1;i<=3;i++)
            {
                var edge=f.Move*i*25;
                Line(Point(f.A+edge),Point(f.B+edge),Fade(color,.37f),1.16f);
            }
            Line(Point(f.A),Point(f.A+f.Move*84),mint,1.66f);
        }
        Lane(f.A,f.B,f.Radius,color,moving?.24f:.12f,0);
        for(int i=0;i<n;i++)
        {
            var a=V.Lerp(f.A,f.B,i/(float)n);
            float h=(moving?1.31f:.6f*progress)*(.8f+.245f*Sin(i+Now*.066f));
            var end=Point(a+d*.178f,h);
            var baseP=Point(a,.027f);
            Line(baseP,end,new("54293a"),6.5f);
            Line(baseP+Vector2.Right,end,color,2.63f);
            var leaf=end+new Vector2(5*Sign(Sin(i+1)),-4);
            Line(end,leaf,new("86af3a"),3);
            Diamond(leaf,2.8f,gold);
        }
        Diamond(Point(f.A-d*.63f,.19f),5.63f,mint);
    }
}

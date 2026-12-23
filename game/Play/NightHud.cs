using System;
using Catallaxy.World;
using Godot;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

// What Nyra's player reads while fighting: SP, the way to the next critical
// hit, the rank of every skill and the total of a running combo.
internal partial class Overlay
{
    static readonly Color moonYellow=new("ffd277"),manaBlue=new("6db3ff");
    void NightBar()
    {
        var t=Me.Traits;
        Meter(new(-127,-76,Wing-26,4),Me.Gauge/t.Sp,manaBlue);
        LabelAt($"SP {Floor(Me.Gauge)}",Wing-22,-76,13,manaBlue,false,-1);
        // The meter fills with every swing. Full means the next one is critical.
        float ready=Me.Ambush>Now?1:(Me.CritMeter+t.Crit)/100;
        Meter(new(20-Wing,-71,60,3),ready,ready>=1?moonYellow:new Color("8fb0e8"));
        if(Me.Kind==Kind.Thessa)OrbStock();else NightStock();
        LabelAt("KRIT",87-Wing,-77,12,ready>=1?moonYellow:muted);
    }
    int NightLeft(Slot slot)=>Battle.Skilled(Me,slot) switch
    {
        Art.Hook=>Me.Window-Now,Art.Rift=>Me.Empowered-Now,Art.Shade=>Me.AltEnd-Now,_=>0
    };
    // Blades in her hands on the left, collected souls on the right.
    void NightStock()
    {
        int hand=Sim.InHand(Me);
        for(int i=0;i<Battle.Hands;i++)
            if(i<hand)CurvedKnife(new(-13+i*26,-122),12,-.55f,new Color("eef6ff"),1);
            else Diamond(new(-13+i*26,-118),4,Fade(new Color("0c1626"),.85f),1);
        if(Me.Build.Rank(Art.Thread)<1)return;
        for(int i=0;i<Battle.SoulCap;i++)
            Diamond(new(-125+i*7.4f,-69),2.6f,i<Me.Souls?new Color("d43a4b"):Fade(new Color("56698c"),.5f),1);
    }
    // Below this notch the fall of the moon kills. Only her own player sees it.
    void VerdictNotch(Unit v,Vector2 start,float w,float h)
    {
        // Both sides see where the fall kills: she on her prey, her prey on itself.
        if(v.Pet)return;
        float share=0;
        foreach(var u in Sim.Actors)
        {
            if(u.Kind!=Kind.Nyra || !u.Alive || u.Build.Rank(Art.Rift)<1 || !Sim.Enemies(u,v) || u!=Me && v!=Me)continue;
            if(u!=Me && Sim.Phase(u,v)==null && Battle.Casting(u)!=Art.Rift)continue;
            share=Max(share,Battle.Verdict(u,v,Sim.Phase(u,v)?.Health??0));
        }
        if(share<=0)return;
        float x=w*Min(1,share);bool doomed=v.Hp<=v.MaxHp*share;
        Line(start+new Vector2(x,-2),start+new Vector2(x,h+2),doomed?white:new Color("ff5a5a"),2);
        if(doomed)Diamond(start+new Vector2(w+9,h/2),5.5f,new("ff3b46"),1);
    }
    void RankMark(Slot slot,Rect2 place)
    {
        var art=Battle.Skilled(Me,slot);
        if(art==Art.None)return;
        int rank=Me.Build.Rank(art);
        if(rank>0)
        {
            var p=place.Position+new Vector2(46,11);
            Box(new(p.X-9,p.Y-9,18,17),Fade(ink,.86f),rank>=Sheet.MaxRank?moonYellow:Fade(Me.Kind==Kind.Thessa?SpellArt.Dye(ElementBook.Of(art)):new Color("8fb0e8"),.7f),4,1);
            TextAt(rank.ToString(),p,13,rank>=Sheet.MaxRank?moonYellow:pale,false,1,18);
        }
        // New points can be spent on the road, one click per level.
        if(Game.InMatch || Pad.Panel!=Layer.Game || Me.InCombat(Now) || Game.View?.You.Data is not {Sheeted:true} d)return;
        if(Sheet.Learn(d.Build,art,1,Sheet.Base(d.Experience),Sheet.Job(d.Experience)) is not {} next)return;
        Btn(place.Position.X+14,place.Position.Y-66,28,26,"+",()=>Game.Send(new(Verb.Build,Build:next)));
    }

    void CritBurst(Vector2 p,float width,int age,int end,bool enemy)
    {
        // Ragnarok's jagged star behind a critical number.
        float grow=Mathf.SmoothStep(-2,5,age),fade=1-Mathf.SmoothStep(end*.6f,end,age);
        if(fade<=.01f)return;
        var points=new Vector2[24];
        for(int i=0;i<points.Length;i++)
        {
            float a=Tau*i/points.Length,r=i%2==0?1:.64f;
            points[i]=p+new Vector2(Cos(a)*(width*.62f+7),Sin(a)*25)*r*grow;
        }
        DrawColoredPolygon(points,Fade(enemy?new Color("7c1238"):new Color("c2372b"),.88f*fade));
        DrawPolyline([..points,points[0]],Fade(moonYellow,fade),1.8f,true);
    }

    int comboTarget=-1,comboHits,comboTotal,comboLast=-1000,comboSeen;
    void NightWords()
    {
        // Names of the big techniques, called out above the head.
        foreach(var u in Sim.Actors)
        {
            var a=u.Action;
            if(!Catalog.Sheeted(u.Kind) || !u.Alive || a.Slot is not (>=Slot.Q and <=Slot.S) || a.Step==ActionStep.Follow)continue;
            var art=Battle.Skilled(u,a.Slot);
            // The two spells of every other second stay silent.
            if(art is Art.None || (int)art==0 || art==(u.Kind==Kind.Thessa?Art.Orbs:Art.Hook))continue;
            bool great=(int)art==3;
            if(u.Invisible>Now && !great && u!=Me || Crowded && u!=Me && !great)continue;
            int age=Now-a.Start;
            if(age is <0 or >44 || !Game.Figures.TryGetValue(u.Id,out var model) || !model.Parent.Visible && !great)continue;
            string name=Sheet.Spec(u.Build,art).Name+" !!";
            var at=great?Point(a.Origin,4.5f):Point(u.At,4.5f);
            float fade=1-Mathf.SmoothStep(30,44,age),w=Length(name,17)+22;
            var r=new Rect2(at.X-w/2,at.Y-13,w,26);
            Box(r,Fade(ink,.8f*fade),Fade(Sim.Enemies(Me,u)?rose:u.Kind==Kind.Nyra?new Color("8fb0e8"):lilac,fade),6,1.3f);
            TextAt(name,at,17,Fade(pale,fade),false,1,w);
        }
        if(!Catalog.Sheeted(Me.Kind))return;
        if(Now<comboSeen){comboHits=comboTotal=0;comboLast=-1000;}
        foreach(var f in Game.Feedback)
        {
            if(f.Tick<=comboSeen || f.Spark!=Spark.Contact || f.Actor!=Me.Id || f.Target<0)continue;
            if(f.Target!=comboTarget || f.Tick-comboLast>(Me.Kind==Kind.Thessa?100:66)){comboTarget=f.Target;comboHits=comboTotal=0;}
            comboHits++;comboTotal+=f.Amount;comboLast=f.Tick;
        }
        comboSeen=Now;
        int since=Now-comboLast;
        if(comboHits<3 || since>78 && Me.Kind!=Kind.Thessa || since>112)return;
        float alpha=1-Mathf.SmoothStep(56,78,since);
        float pulse=Config.Reduced?0:1-Mathf.SmoothStep(0,9,since);
        var place=new Vector2(1180,330);
        TextAt(comboTotal.ToString(),place,(int)(38+9*pulse),Fade(moonYellow,alpha),true,1,240,true);
        TextAt(comboHits+" Treffer",place+Vector2.Down*33,17,Fade(pale,alpha),false,1,200,true);
    }
}

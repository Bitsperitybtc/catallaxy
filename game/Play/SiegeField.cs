using System;
using System.Collections.Generic;
using static System.MathF;
using Godot;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Overlay
{
    SiegeView? Keep=>Game.InMatch?Game.View?.People.Arena?.Fort:null;
    bool Crowded=>Keep is {Small:false};
    void Stations(SiegeView fort,ArenaView war)
    {
        if(Now<war.Start)return;
        // Stationary rims show the real rule radii. The short arcs outside
        // indicate progress and are never used as hit boundaries.
        void Change(V p,float r,float t,Color col)
        {
            if(t<=0)return;
            var curve=Ring(p,r+.127f,.03f,56,-PI/2,Tau*Min(1,t));
            DrawPolyline(curve,Fade(ink,.55f),5.24f,true);
            DrawPolyline(curve,col,2.88f,true);
        }
        void Job(V at,float y,string goal,Color tone)
        {
            var p=Point(at,y);
            if(p.X<86 || p.X>1355 || p.Y<161 || p.Y>685)return;
            float w=Length(goal,16)+38;
            Box(new(p.X-w*.5f,p.Y-14,w,28),Fade(ink,.928f),Fade(tone,.81f),4);
            Diamond(p+Vector2.Right*(12-w*.5f),4.4f,tone);
            TextAt(goal,p+Vector2.Right*5,16,pale,false,1);
        }
        var ram=Siege.Cart(fort.Ram);
        if((fort.Open&Access.Gate)==0 && OnScreen(ram,200))
        {
            var active=fort.Push>fort.Stop?TeamColor(War.West):fort.Stop>0?TeamColor(War.East):gold;
            Disc(ram,Siege.Reach,Fade(active,.8f),0);
            Change(ram,Siege.Reach,fort.Ram/(float)Siege.Run,gold);
            for(int j=0;j<12;j++)
            {
                float a=j*PI/6;
                var angle=new V(Cos(a),Sin(a));
                var p=Point(ram+angle*Siege.Reach);
                Diamond(p,3.8f,ink);Diamond(p,2.7f,active);
            }
            string text=fort.Push+ "  /  "+fort.Stop;
            Job(ram-new V(0,Siege.Reach+1.08f),0,"Rammbock    "+text,active);
        }
        if((fort.Open&Access.Locks)==0)for(int key=0;key<2;key++)
        {
            var p=Siege.Target(key);
            if(!OnScreen(p,183))continue;
            var owner=fort.Latched(key)?War.West:War.East;
            Color tone=TeamColor(owner);
            Disc(p,Siege.Handle,Fade(tone,.77f),.018f);
            string label=Siege.Point(key)+(owner==War.West?" offen":" gesperrt");
            if(fort.Work(key) is Hoist turn)
            {
                tone=TeamColor(turn.Team);
                Change(p,Siege.Handle,(Now-turn.Start)/(float)(turn.End-turn.Start),tone);
                label=Siege.Point(key)+"    "+((turn.End-Now)/60f).ToString("0.0")+" s";
            }
            Job(p,6.17f,label,tone);
        }
        if(fort.Open==Access.None)return;
        for(int key=0;key<2;key++)
        {
            V p=Siege.Tower(key);
            if(!OnScreen(p,204))continue;
            var flag=fort.Tower(key);
            var col=TeamColor(flag.Owner);
            Disc(p,Siege.Radius,col,.022f,2);
            if(flag.Change>0)Change(p,Siege.Radius,flag.Change/(float)Siege.Claim,flag.Owner==Me.Side?rose:mint);
            Job(p-new V(0,Siege.Radius+1.1f),0,Siege.Flag(key)+"    "+flag.West+"  /  "+flag.East,col);
        }
        var b=Siege.Target(2);
        if(OnScreen(b,360))
        {
            bool valid=fort.Held(War.West);
            var tone=valid?gold:muted;
            Disc(b,Siege.Handle,Fade(tone,.82f),0,1.9f);
            if(fort.Bell is Hoist grip)
            {
                int t=Now-grip.Start;
                tone=TeamColor(grip.Team);
                Change(b,Siege.Handle,t/(float)Siege.Ring,tone);
                var palm=Game.Figures.TryGetValue(grip.Id,out var model) && model.Body!=null ?
                    Game.Screen(model.Body.Hand) : Point(grip.At,1.36f);
                Vector2 end=Point(b-V.UnitY*5.27f,2.034f);
                Line(end,palm,ink,5);
                Line(end,palm,gold,2.7f);
                float age=t%120/120f;
                DrawArc(end,Game.Zoom*(1.17f+2.88f*age),0,Tau,67,Fade(gold,(1-age)*.53f),2.44f,true);
                Job(b+V.UnitY*4,0,Me.Side==War.West?"Seil schützen":"Unterbrechen",tone);
            }
            else Job(b+V.UnitY*4,0,valid?"Glockenseil":"Einen Turm halten",tone);
        }
    }

    // Only the focused combatants and the person at the rope need full
    // names. Never connect displaced labels across the whole melee.
    readonly List<(Unit Actor,Vector2 Head,int Order)> ranked=[];
    readonly List<Rect2> armySlots=[];
    void ArmyTags(SiegeView keep)
    {
        armySlots.Clear();ranked.Clear();
        foreach(var u in Sim.Actors)
        {
            if(!u.Alive || !Game.Figures.TryGetValue(u.Id,out var model) || !model.Parent.Visible)continue;
            bool self=u==Me,chose=u.Id==Game.Focus,bell=keep.Bell?.Id==u.Id;
            if(u.Pet && !chose && (u.Owner!=Me.Id || u.Hp==u.MaxHp))continue;
            Vector2 p=Point(u.At,u.Player?3.49f:2.17f);
            if(p.X<28 || p.X>1412 || p.Y<100 || p.Y>760)continue;
            int order=self?0:chose?1:bell?2:u.Side!=Me.Side?3:u.Hp<u.MaxHp?4:5;
            ranked.Add((u,p,order));
        }
        ranked.Sort(static (a,b)=>a.Order!=b.Order?a.Order-b.Order:a.Actor.Id-b.Actor.Id);
        bool Clear(Rect2 rect)
        {
            foreach(var name in armySlots)if(rect.Intersects(name))return false;
            return true;
        }
        foreach(var (u,head,order) in ranked)
        {
            var p=head;
            bool self=order==0,selected=order<=2;
            if(!selected && order==5 && ranked.Count>9)continue;
            bool enemy=u.Side!=Me.Side;
            Color tone=self?mint:enemy?rose:aqua;
            bool warn=u.Stunned>Now || u.Rooted>Now;
            int w=self?93:selected?73:u.Pet?32:enemy?49:39;
            int h=selected?7:5;
            Rect2 Space(Vector2 at)=>new(at.X-w*.5f-9,at.Y-(selected?26:6),w+11,selected?35:13);
            if(!selected && !Clear(Space(p)))
            {
                p.Y-=14;
                if(!Clear(Space(p)))continue;
            }
            armySlots.Add(Space(p));
            if(selected)
            {
                string name=self?(u.Name.EndsWith(" Bot")?u.Kind.ToString():u.Name):u.Kind.ToString();
                if(warn)name=u.Stunned>Now?"Betäubt":"Gebunden";
                if(self && u.Immune>Now)name="Standhaft";
                if(!self && keep.Bell?.Id==u.Id)name="Glocke";
                TextAt(name,p+new Vector2(0,-17),16,warn?gold:white,self,1,122,true);
            }
            var start=p-new Vector2(w*.5f,h*.5f);
            DrawRect(new Rect2(start-Vector2.One*1.6f,new(w+3.2f,h+3.2f)),ink);
            DrawRect(new Rect2(start,new(w*(u.Hp/(float)u.MaxHp),h)),tone);
            if(selected)LostHealth(u,start,w,h);
            if(selected)for(int j=1;j<5;j++)Line(start+new Vector2(w*j/5,0),start+new Vector2(w*j/5,h),ink,1);
            if(u.Shield>0)Meter(new(start+Vector2.Up*5,new(w,2)),u.Shield/(u.MaxHp*.2f),aqua);
            var symbol=start+new Vector2(-7,h*.5f);
            if(enemy)DrawColoredPolygon([symbol-Vector2.One*4,symbol+new Vector2(4,-4),symbol+Vector2.Down*5],tone);
            else Diamond(symbol,4.4f,tone);
            if(warn && !selected)Diamond(p+Vector2.Right*(w/2+6),4,gold);
            if(!self)continue;
            var foot=Point(u.At);
            float r=Game.Zoom*.902f;
            DrawArc(foot,r,PI*.13f,PI*.87f,18,ink,5.6f,true);
            DrawArc(foot,r,PI*.13f,PI*.87f,18,mint,3,true);
            var tip=p+Vector2.Down*14;
            DrawColoredPolygon([tip+new Vector2(-8,-6),tip+new Vector2(8,-6),tip+Vector2.Down*4],mint);
        }
    }
}

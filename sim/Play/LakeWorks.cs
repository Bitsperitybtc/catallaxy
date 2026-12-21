#nullable enable
using System;
using System.Linq;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public sealed partial class Realm
{
    readonly Bowl[] bowls=new Bowl[2];
    SongOfIria song;
    public LakeView? Reservoir=>Data.Water is Waterworks water?new(water,bowls[0],bowls[1],song):null;

    void CheckShore(Character hero,Unit u)
    {
        if(!Lake.Below(u.At))return;
        if(Data.Water is not {} lake || lake.Id!=hero.Sound || !Terrain.CanStand(u.At))
        {
            // A guest may reconnect after everyone else has gone home.
            // Never strand one on a floor which has since sunk.
            u.At=u.Prev=u.Home=Bellvale.Mouth;
            hero.Sound=0;
            return;
        }
        // A running combat phase is not replayed across a server restart.
        // The last dry approach and every open conduit are preserved.
        if(lake.Returned==0 && V.DistanceSquared(u.At,Lake.Pool)<18*18)u.At=u.Prev=u.Home=Lake.Seat;
    }
    void LakeMove(Player p,V at,long id)
    {
        void Place(Player who,V goal)
        {
            var u=who.Body;
            int hp=u.Hp;
            Sim.Purge(u);
            u.Reset(goal,Time,false);
            if(hp>0)u.Hp=hp;
            u.Face=id==0?V.UnitY:-V.UnitY;
            u.Safe=Time+67;u.Invulnerable=false;
            who.Casting=null;who.Gesture=Gesture.None;who.Trail.Clear();who.Trial=null;
            who.EscortEnd=who.RouteEnd=0;who.Quarry=-1;who.Preview=who.Wind=who.RouteHelp=who.Shelter=0;
            if(who.Choir!=0)StopSinging(who);
            who.Data.Sound=id;
            Sim.Emit(Spark.Rise,u,goal);
        }
        Place(p,at);
        if(Follower(p) is {Online:true} helper)
            Place(helper,Terrain.Path(helper.Body,at,at+new V(-1.51f,.21f)));
    }
    void EnterLake(Player p)
    {
        if(Data.Water==null)
        {
            Data.Water=new(Data.Id());Array.Clear(bowls);song=default;
            Terrain.LakePaths=LakeWay.Dry;
        }
        LakeMove(p,Lake.Landing,Data.Water.Id);
        p.Say(Time,"Der hängende See   ·   Hier fällt das Wasser nach oben",212);
        Change("lake-in",p.Data.Id);
    }
    void LeaveLake(Player p,bool home)
    {
        LakeMove(p,home?Lake.MillBank:Bellvale.Mouth,0);
        if(home)
        {
            p.Say(Time,"Brückenhain   ·   Ein leiser Ton am Mühlrad",225);
            p.Data.Memories.Add(Lake.Homecoming);
        }
        else p.Say(Time,"Am gebrochenen Zulauf   ·   Quellbruch");
        Change(home?"sluice":"lake-out",p.Data.Id);
        // A network disconnect does not call LeaveLake. Only the last
        // deliberate exit drains the central bridges for a new trip.
        if(Players.Values.Any(q=>q.Online && !q.Bot && Lake.Below(q.Body.At)))return;
        StopCarp();
        Data.Water=null;Terrain.LakePaths=LakeWay.Dry;Array.Clear(bowls);song=default;
    }
    void LakeReturn(Player p)
    {
        if(p.Bot || p.Body.Alive || !p.Online || p.InBattle || !Lake.Below(p.Body.At))return;
        bool vault=(Terrain.LakePaths&LakeWay.Gallery)!=0 && p.Body.At.Y<Lake.Sill.Y;
        V place=vault?Lake.Seat:Lake.Landing;
        Sim.Purge(p.Body);
        p.Body.Reset(place,Time,false);p.Body.Safe=Time+115;
        p.Preview=0;p.Casting=null;p.Gesture=Gesture.None;
        Sim.Emit(Spark.Rise,p.Body,place);
        p.Say(Time,vault?"Zurück an der Schwelle   ·   Die beiden Ströme fließen":"Zurück am Schrägschacht");
        Change("dry-step",p.Data.Id);
    }
    void UseLake(Player p,Request r)
    {
        if(p.Bot || !p.Online || p.InBattle || !p.Body.Alive || p.Crossing!=null ||
           r.Index<(int)LakeKey.Descend || r.Index>(int)LakeKey.Wheel)return;
        var k=(LakeKey)r.Index;
        if(!Lake.Near(p.Body.At,k) || !Terrain.Visible(p.Body.At,Lake.Point(k)))
        {p.Say(Time,"Noch ein Stück näher herantreten",104);return;}
        if(!Peace(p) || p.Casting!=null)
        {p.Say(Time,"Erst zur Ruhe kommen",93);return;}
        if(k is LakeKey.Descend or LakeKey.Wheel)
        {
            if(r.Id==0 && (k==LakeKey.Descend || p.Data.Bag.Worn==Trinket.Bell && p.Data.Bag.Has(Trinket.Bell)))EnterLake(p);
            return;
        }
        if(Data.Water is not {} water || water.Id!=r.Id || p.Data.Sound!=r.Id)return;
        if(!Lake.Available(k,Reservoir,Time) || !Terrain.CanStand(Lake.Point(k)))return;
        switch(k)
        {
            case LakeKey.Leave:LeaveLake(p,false);return;
            case LakeKey.Spill:LeaveLake(p,true);return;
            case LakeKey.Paper:
                if(p.Data.Memories.Add(Lake.Fold))
                {
                    p.Say(Time,"Papierfisch   ·   Auf der Flosse steht Tessas Name",241);
                    Advance(p,21);Change("fold",p.Data.Id);
                }
                else p.Say(Time,"Im Licht durch das Papier ist ein Mühlrad zu sehen",200);
                return;
            case LakeKey.Chime:
                if(water.Chime>0){p.Say(Time,"Die kleine Glocke klingt bis ans andere Ufer");return;}
                Data.Water=water with{Chime=Time};
                p.Say(Time,"Die Stufen heben sich aus dem Wasser",152);
                Change("garden",p.Data.Id);return;
            case LakeKey.Lotus:case LakeKey.Porcelain:
                int wing=k==LakeKey.Lotus?0:1;
                if((wing==0?water.West:water.East)>0)
                {p.Say(Time,"Das Wasser läuft schon zur Flutwarte",126);return;}
                if(!bowls[wing].Moving)bowls[wing]=new(Time);
                p.Say(Time,Lake.RequestStep(Lake.Answer(wing,bowls[wing])),88);
                return;
            case LakeKey.Rope:CallIria(p);return;
        }
    }

    bool Visitor(Player p)=>p.Online && !p.InBattle && !p.Bot && p.Body.Alive &&
        Lake.Below(p.Body.At) && p.Data.Sound==Data.Water?.Id;
    void LakeEcho(V point,float range,string message,int duration=131)
    {
        foreach(var p in Players.Values)
            if(Visitor(p) && V.DistanceSquared(point,p.Body.At)<=range*range)p.Say(Time,message,duration);
    }
    void Beat(int wing)
    {
        Bowl bowl=bowls[wing];
        if(!bowl.Moving || bowl.Due>Time || Data.Water is not {} water)return;
        var band=Lake.Answer(wing,bowl);
        Player? answer=null;
        foreach(var q in Players.Values)
            if(Visitor(q) && band.Safe(q.Body.At)){answer=q;break;}
        if(answer==null)
        {
            bowls[wing]=new(0,bowl.Beat,Time);
            LakeEcho(band.Center,18,"Schale leer   ·   "+Lake.RequestStep(band)+"   ·   In der Mitte neu anschlagen",194);
            return;
        }
        if(bowl.Beat==0)
        {
            bowls[wing]=new(Time,1);
            LakeEcho(band.Center,17,wing==0?"Zweiter Schlag   ·   Zur Mitte":"Zweiter Schlag   ·   Der Scherbe folgen",101);
            return;
        }
        bowls[wing]=default;
        var current=Data.Water=wing==0?water with{West=Time}:water with{East=Time};
        Change(wing==0?"lily":"china",answer.Data.Id);
        LakeEcho(band.Center,21,"Die Schale läuft über   ·   Folge dem Wasser",116);
        if(current.West>0 && current.East>0)
            LakeEcho(Lake.Junction,129,"Beide Wasserläufe erreichen die Flutwarte im Norden",186);
    }
    void AdvanceLake()
    {
        if(Data.Water==null)return;
        Beat(0);Beat(1);
        AdvanceIria();
        Terrain.LakePaths=Data.Water.Paths(Time);
    }
}

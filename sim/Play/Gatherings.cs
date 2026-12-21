#nullable enable
using System;
using System.Linq;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public sealed partial class Realm
{
    public const int Bar=160;
    public static bool CanBless(Character d,Stone id,int time)=>d.Blessing>time && d.Visited.Contains(id) &&
        id is Stone.Pines or Stone.Quarry or Stone.Ridge && Province.StoneEnabled(id);
    public static int Recovery(Unit u,bool choir,bool dew=false)=>Math.Max(1,u.MaxHp/31)*(choir?6:dew?3:2)/2;
    public static int RestTime(Unit u,bool choir,int time,bool dew=false)=>u.Hp>=u.MaxHp?0:
        Math.Max(0,300-(time-u.Contact))+30*(int)Math.Ceiling((u.MaxHp-u.Hp)/(double)Recovery(u,choir,dew));

    bool FallenSafe(Player p)=>p.Online && !p.InBattle && !p.Body.Hidden && p.Body.Hp<=0 &&
        !p.Body.InCombat(Time) && !BossNear(p.Body) && Landing(p.Body.At);
    bool ReadyToHelp(Player hero,Player fallen)=>Peace(hero) && FallenSafe(fallen) &&
        V.DistanceSquared(hero.Body.At,fallen.Body.At)<9.55f && Terrain.Visible(hero.Body.At,fallen.Body.At);

    bool ChooseRoleHelp(Player p,Request r,Service kind,ref V at,ref V goal,ref int target)
    {
        if(kind>=Service.Hunt)return TrailChoice(p,r,kind,ref goal,ref target);
        Unit u=p.Body;
        if(kind is >=Service.Camp and <=Service.Distract)return FieldChoice(p,r,kind,ref goal);
        switch(kind)
        {
            case Service.Scout:
                var watched=Fauna.Where(v=>v.Patrol!=default && v.Target<0 && v.Alive && !v.InCombat(Time) &&
                    V.DistanceSquared(v.At,u.At)<24*24 && Sim.Sight(u,v)).MinBy(v=>V.DistanceSquared(v.At,u.At));
                if(watched==null){p.Say(Time,"Keine Patrouille in Sichtweite");return false;}
                target=watched.Id;goal=watched.At;
                break;
            case Service.Wind:
                var dir=Battle.Normal(r.Aim-u.At,u.Face);
                for(int j=1;j<=39;j++)
                {
                    var q=u.At+dir*(j*.5f);
                    if(!Province.Open(q) || !Terrain.Visible(u.At,q))break;
                    goal=q;
                }
                if(V.Distance(u.At,goal)<3){p.Say(Time,"Mehr Platz in Blickrichtung nötig");return false;}
                break;
            case Service.Revive:
                var person=Players.Values.Where(v=>!v.Bot && ReadyToHelp(p,v)).MinBy(v=>V.DistanceSquared(v.Body.At,r.Aim));
                if(person==null){p.Say(Time,"Nach dem Kampf direkt bei einem Gefallenen einsetzen");return false;}
                target=person.Body.Id;at=goal=person.Body.At;
                break;
            case Service.Chorus:
                if(Offers.Any(o=>o.Kind==kind && V.DistanceSquared(u.At,o.At)<144))
                {p.Say(Time,"In der Nähe erklingt bereits ein Chor");return false;}
                break;
        }
        return true;
    }

    bool RoleOffer(Player p,Offer offer)
    {
        if(offer.Kind>=Service.Hunt)return TrailOffer(p,offer);
        if(offer.Kind is >=Service.Camp and <=Service.Distract)return FieldOffer(p,offer);
        switch(offer.Kind)
        {
            case Service.Scout:
                if(!Sim.Live(offer.Target,out var watched) || watched.Target>=0 || !Sim.Sight(p.Body,watched))return false;
                offer.End=Time+1380;
                // Start on the body. A newly spawned scout can still be catching
                // up with its patrol, so integrate the same bounded movement.
                var spot=watched.At;
                offer.Trail.Add(spot);
                for(int i=1;i<=16*47;i++)
                {
                    if(watched.Rooted<=Time+i)
                        spot=Terrain.Path(watched,spot,Battle.Limit(spot,Battle.PatrolSpot(watched,Time+i),watched.Speed/Battle.Hz));
                    if(i%47==0)offer.Trail.Add(spot);
                }
                break;
            case Service.Track:offer.Trail.Add(offer.At);break;
            case Service.Wind:offer.End=Time+1310;break;
            case Service.Revive:
                if(!Players.TryGetValue(offer.Target,out var fallen) || !ReadyToHelp(p,fallen))return false;
                offer.End=Time+1065;offer.Places=1;
                fallen.Say(Time,p.Data.Name+" bietet Wiederkehr an   ·   Mit V prüfen",450);break;
            case Service.Chorus:
                if(Offers.Any(o=>o.Kind==offer.Kind && V.DistanceSquared(o.At,offer.At)<144))return false;
                offer.End=Time+3600;
                Sing(p,offer,0);
                break;
        }
        return true;
    }

    void ConsiderRevival(Player fallen,Request r)
    {
        long preview=fallen.Preview;
        fallen.Preview=0;
        if(r.Verb==Verb.Decline){fallen.Say(Time,"Abgelehnt");return;}
        if(Find(fallen,r.Id) is not {Kind:Service.Revive} o || o.Target!=fallen.Body.Id ||
            !Players.TryGetValue(o.Owner,out var helper) || !ReadyToHelp(helper,fallen))
        {fallen.Say(Time,"Für Wiederkehr müssen beide in Sicherheit sein");return;}
        if(r.Verb==Verb.Inspect)
        {
            fallen.Preview=o.Id;fallen.PreviewUntil=Math.Min(o.End,Time+480);return;
        }
        if(preview!=o.Id || fallen.PreviewUntil<=Time){fallen.Say(Time,"Zuerst Wiederkehr prüfen");return;}
        var body=fallen.Body;
        body.Reset(body.At,Time,false);body.Hp=body.MaxHp/2;
        helper.Body.Stats.Saves++;
        o.Places=0;o.End=Time;
        Sim.Emit(Spark.Revive,helper.Body,body.At,default,body.Hp,body.Id);
        Change("revived",fallen.Data.Id);
        fallen.Say(Time,"Willkommen zurück");helper.Say(Time,fallen.Data.Name+" ist wieder da");
    }

    void Sing(Player p,Offer o,int part)
    {
        p.Part=part;p.Choir=o.Id;
        p.Beat=Time+(Bar-Time%Bar);
        p.Gesture=part==-1?Gesture.Sit:Gesture.Song;
        p.GestureStart=p.Beat;p.GestureEnd=o.End;
        p.VoiceNext=Time+30;
        p.Say(Time,part<0?"Rast am Chor":"Stimme "+(part+1)+" ab dem nächsten Takt");
    }
    void StopSinging(Player p)
    {
        p.Part=-1;p.Beat=0;p.Choir=0;
        p.Gesture=Gesture.None;
    }
    bool Resting(Player p)
    {
        if(p.Gesture is not (Gesture.Song or Gesture.Sit) || !Peace(p))return false;
        foreach(var o in Offers)
            if(o.Kind==Service.Chorus && o.End>Time && o.Near(p.Body.At))return true;
        return false;
    }
    bool TakeRoleHelp(Player p,Request r,Offer o)
    {
        if(o.Kind>=Service.Hunt)return !o.Triggered && AcceptTrail(p,r,o);
        if(o.Kind is >=Service.Camp and <=Service.Distract && !o.Triggered)return AcceptField(p,o);
        switch(o.Kind)
        {
            case Service.Bless:
                p.Data.Blessing=Time+36000;p.Say(Time,"Reisesegen   ·   Ein Biwak für den nächsten Wiedereinstieg");return true;
            case Service.Chorus:
                if(p.VoiceNext>Time || r.Index is <-1 or >2)return false;
                Sing(p,o,r.Index);return true;
            case Service.Wind:
                EndBoost(p);p.Wind=o.Id;p.Say(Time,"Rückenwind   ·   Folge den Pfeilen");return true;
            case Service.Scout:case Service.Track:
                p.RouteHelp=o.Id;
                p.Say(Time,o.Kind==Service.Track?"Folge der Sternspur":"Patrouillenweg sichtbar");return true;
            case Service.Revive:p.Say(Time,"Nur für die gefallene Person");return false;
        }
        return false;
    }
    void WindStep(Player p)
    {
        var u=p.Body;
        if(Find(p,p.Wind) is not {Kind:Service.Wind} o){p.Wind=0;return;}
        if(Battle.LineDistance(u.At,o.At,o.Goal)<1.82f && V.Dot(o.Goal-o.At,u.Input.Move)>0)
            u.TravelBoost=MathF.Max(u.TravelBoost,1.26f);
    }

    void VillageStep()
    {
        foreach(var o in Offers)
        {
            if(o.End<=Time)continue;
            if(o.Kind>=Service.Hunt){TrailStep(o);continue;}
            if(o.Kind==Service.Scout && (!Sim.Live(o.Target,out var npc) || npc.Target>=0 || npc.InCombat(Time)))
                o.End=Time;
            if(o.Kind==Service.Revive && (!Players.TryGetValue(o.Target,out var patient) || !FallenSafe(patient)))
                o.End=Time;
            if(o.Kind==Service.Chorus && (!Players.TryGetValue(o.Owner,out var conductor) || !conductor.Online ||
               conductor.Choir!=o.Id || !Peace(conductor)))o.End=Time;
            if(o.Kind==Service.Track && Time%9==0 && Sim.Live(o.Owner,out var walker))
            {
                V q=o.Trail[^1];
                float distance=V.Distance(q,walker.At);
                if(distance>6 || !Province.Open(walker.At) || walker.InCombat(Time) || walker.Side!=1)
                    o.End=Time;
                else if(distance>.72f)
                {
                    if(o.Trail.Count==61)o.Trail.RemoveAt(0);
                    o.Trail.Add(walker.At);
                }
            }
        }
        foreach(var p in Players.Values)
        {
            if(!p.Online)continue;
            if(p.Choir!=0 && Find(p,p.Choir)==null)StopSinging(p);
            if(p.RouteHelp!=0 && !Offers.Any(o=>o.Id==p.RouteHelp && o.End>Time))p.RouteHelp=0;
            if(p.Markers.Count>0)p.Markers.RemoveAll(m=>m.Until<=Time);
        }
    }
}

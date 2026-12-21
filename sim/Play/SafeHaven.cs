#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public sealed partial class Realm
{
    // Camps live only as long as their public tent. A newer tent must never
    // silently replace the place someone consented to.
    bool CampHere(V place)=>Landing(place) && Province.Zone(place)!=Region.Town &&
        Province.ClosestSpan(place,1.8f)<0;
    bool CampReturn(Player p,long id,out V bed)
    {
        bed=default;
        if(id<=0 || p.Tent!=id || Province.Zone(p.Body.At) is Region.Foundry or Region.Keep)return false;
        foreach(var o in Offers)
            if(o.Id==id && o.Kind==Service.Camp && o.End>Time && CampHere(o.At))
            {
                bed=o.At;
                return true;
            }
        return false;
    }
    Landmark? Haven(V from)
    {
        Landmark? result=null;
        float best=float.MaxValue;
        foreach(var landmark in Province.Places)
        {
            if(!Province.StoneEnabled(landmark.Id) || !Landing(landmark.At))continue;
            float distance=V.DistanceSquared(landmark.At,from);
            if(distance>=best)continue;
            result=landmark;best=distance;
        }
        return result;
    }
    bool Counterfeit(Unit npc,V spot,Player? caller=null)
    {
        if(!npc.Alive || !npc.Wild || npc.Kind==Kind.Newt || npc.Target>=0 || npc.InCombat(Time) ||
            npc.DecoyEnd>Time || !npc.Action.Ready || !Province.Open(spot) || Province.Refuge(spot) ||
            V.DistanceSquared(spot,npc.At)>8.8f*8.8f || V.DistanceSquared(spot,npc.Home)>12*12 ||
            !Terrain.Visible(npc.At,spot) || V.DistanceSquared(Terrain.Path(npc,npc.At,spot),spot)>.04f)
            return false;
        foreach(var p in Players.Values)
            if(p!=caller && p.Online && p.Body.Alive && !p.InBattle &&
               Battle.LineDistance(p.Body.At,npc.At,spot)<Species.Get(npc.Kind).Notice+1.24f)return false;
        return true;
    }
    bool CanDivert(V point)=>Fauna.Any(v=>Counterfeit(v,point));
    bool FieldChoice(Player p,Request r,Service kind,ref V goal)
    {
        if(Province.Zone(p.Body.At) is Region.Keep or Region.Foundry)
        {p.Say(Time,"Diese Hilfe ist für die offene Provinz gedacht");return false;}
        switch(kind)
        {
            case Service.Camp:
                if(CampHere(p.Body.At))return true;
                p.Say(Time,"Freie Fläche fern von Dorf und Gefahr suchen");return false;
            case Service.Exit:
                if(Haven(p.Body.At) is not {} refuge)return false;
                goal=refuge.At;return true;
            case Service.Reveal:
                if(Concealed(p.Body.At).Any())return true;
                p.Say(Time,"Keine getarnte Kreatur in der Nähe");return false;
            case Service.Distract:
                goal=Battle.Limit(p.Body.At,r.Aim,14);
                if(Terrain.Visible(p.Body.At,goal) && CanDivert(goal))return true;
                p.Say(Time,"Eine freie Stelle bei Tieren weit ab von Reisenden wählen");return false;
        }
        return true;
    }
    IEnumerable<Unit> Concealed(V at)=>Fauna.Where(v=>v.Alive && v.Burrow && v.Target<0 &&
        !v.InCombat(Time) && V.DistanceSquared(v.At,at)<20*20 && Terrain.Visible(at,v.At));
    bool FieldOffer(Player p,Offer o)
    {
        switch(o.Kind)
        {
            case Service.Camp:o.End=Time+18000;return CampHere(o.At);
            case Service.Exit:return Landing(o.Goal);
            case Service.Rest:o.End=Time+3600;return true;
            case Service.Reveal:return Concealed(o.At).Any();
            case Service.Distract:return CanDivert(o.Goal);
        }
        return true;
    }

    bool AcceptField(Player p,Offer o)
    {
        switch(o.Kind)
        {
            case Service.Camp:
                if(!CampHere(o.At) || !o.Registered.Add(p.Data.Id))
                {p.Say(Time,"Hier ist es gefährlich oder du warst schon angemeldet");return false;}
                p.Tent=o.Id;
                p.Say(Time,"Feldlager vorgemerkt   ·   Einmal nach dem Tod mit V wählen");return true;
            case Service.Rest:
                p.Shelter=o.Id;
                p.Gesture=Gesture.Sit;p.GestureStart=Time;p.GestureEnd=o.End;
                p.Say(Time,"Schildrast   ·   Stillhalten oder mit einem Schritt lösen");return true;
            case Service.Exit:
                if(!Landing(o.Goal)){p.Say(Time,"Der Wegstein ist nicht mehr sicher");return false;}
                p.Quarry=-1;p.RouteEnd=Time+5400;p.Route=o.Goal;
                p.Say(Time,"Die goldenen Pfeile weisen zur sicheren Rast");return true;
            case Service.Veil:
                p.Data.Sharpened=0;p.Body.Split=false;p.Data.VeilUntil=Time+36000;
                p.Say(Time,"Schleier   ·   Leise gehen, mit V aufheben");return true;
            case Service.Reveal:
                int found=0;
                foreach(var v in Concealed(o.At))
                {
                    v.Revealed=Time+1140;found++;
                    Sim.Emit(Spark.Reveal,p.Body,v.At,default,0,v.Id);
                }
                if(found==0){p.Say(Time,"Der Hinterhalt ist schon vorbei");return false;}
                p.Say(Time,"Für alle sichtbar   ·   "+found+" aufgedeckt");return true;
            case Service.Distract:
                int turns=0;
                foreach(var v in Fauna)
                {
                    if(!Counterfeit(v,o.Goal))continue;
                    v.DecoyEnd=Time+262;v.Decoy=o.Goal;
                    if(++turns>=3)break;
                }
                if(turns==0){p.Say(Time,"Weg nicht mehr frei oder Tier im Kampf");return false;}
                o.End=Time+262;o.Triggered=true;
                Sim.Emit(Spark.Ping,p.Body,o.Goal);
                p.Say(Time,turns==1?"Ein Tier folgt dem Trugbild":turns+" Tiere folgen dem Trugbild");return true;
        }
        return false;
    }

    bool AidsAllowed(Player p)=>!p.InBattle && p.Body.Alive && !InFurnace(p) && !BossNear(p.Body) &&
        p.Data.StarBegin==0 && p.Data.StreakStart==0 && p.Crossing==null;

    void QuietWalk(Player p,bool allowed)
    {
        var u=p.Body;u.NoticeScale=1;
        if(p.Tent>0 && !Offers.Any(o=>o.Id==p.Tent && o.End>Time))p.Tent=0;
        if(!allowed || u.InCombat(Time) || u.Input.Cast!=Slot.None || u.Input.Attack)
        {p.Shelter=0;return;}
        if(p.Data.VeilUntil>Time)
        {
            u.Stride*=.59f;
            u.TravelBoost=1;
            u.NoticeScale=.41f;
        }
        if(p.Shelter==0)return;
        var shelter=Find(p,p.Shelter);
        if(shelter!=null && u.Input.HasAction)shelter.Moving=Time;
        if(shelter==null || u.Input.Move!=default || p.Gesture!=Gesture.Sit)
        {p.Shelter=0;return;}
        // One moving guest drops the shared protection for that step.
        foreach(var guest in Players.Values)
            if(guest.Shelter==p.Shelter && guest.Online && guest.Body.Input.HasAction)return;
        if(shelter.Moving!=Time)u.NoticeScale=0;
    }
}

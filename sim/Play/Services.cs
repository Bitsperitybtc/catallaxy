#nullable enable
using System;
using System.Linq;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

public sealed partial class Realm
{
    static Service Of(Player p,int slot)=>p.Body.Kind==Kind.Thessa?
        // A mage opens portals, sees what hides and calls the wind.
        slot switch {0=>Service.Portal,1=>Service.Reveal,_=>Service.Wind}:(Service)((int)p.Body.Kind*3+slot);
    public bool Landing(V where)
    {
        if(!Province.Open(where) || Province.Zone(where) is Region.Keep or Region.Foundry or Region.Lake)return false;
        foreach(var v in Sim.Actors)
            if(v.Alive && (v.Wild || v.Elite || v.Boss) && V.DistanceSquared(v.At,where)<(v.Elite||v.Boss?v.InCombat(Time)?324:111:20))
                return false;
        return true;
    }

    void BeginService(Player p,Request r)
    {
        var u=p.Body;
        if(Lake.Below(u.At) && p.Body.Kind is Kind.Iven or Kind.Thessa){p.Say(Time,"Der Rückweg führt zum Schacht oder zum Überlauf");return;}
        if(InFurnace(p) && (p.Body.Kind is Kind.Iven or Kind.Thessa || Dungeon!.Active))
        {p.Say(Time,"Der Rückweg führt hier über den Förderkorb");return;}
        if(!Peace(p) || p.Casting!=null || p.Request.Index is <0 or >2)
        {p.Say(Time,"Erst fünf Sekunden zur Ruhe kommen");return;}
        int slot=r.Index;
        if((p.TravelMask&(1<<slot))==0){p.Say(Time,"Diese Fähigkeit fehlt dir noch");return;}
        int delay=p.Data.Services[slot]-Time;
        if(delay>0){p.Say(Time,$"Erneut bereit in {(delay+59)/60} s");return;}
        var kind=Of(p,slot);
        V at=u.At,goal=at;
        int target=(int)r.Id;
        if(!ChooseRoleHelp(p,r,kind,ref at,ref goal,ref target))return;
        var stone=Stone.Town;
        if(kind is Service.Portal or Service.Route)
        {
            if(r.Id<0 || r.Id>=Province.Places.Length || !Province.StoneEnabled((Stone)r.Id) || !p.Data.Visited.Contains((Stone)r.Id))
            {p.Say(Time,"Besuche diesen Wegstein zuerst");return;}
            stone=(Stone)r.Id;
            goal=Province.Place(stone).At;
            if(!Landing(goal)){p.Say(Time,"Am Ziel ist es zu gefährlich");return;}
        }
        if(kind==Service.Span)
        {
            int index=Province.ClosestSpan(u.At);
            if(index<0){p.Say(Time,"An einem Ufer mit Eisenringen einsetzen");return;}
            var site=Province.Crossings[index];
            (at,goal)=V.DistanceSquared(at,site.Left)<V.DistanceSquared(at,site.Right)?(site.Left,site.Right):(site.Right,site.Left);
        }
        if(kind==Service.Anchor && (Province.Zone(at)==Region.Town || !Landing(at)))
        {p.Say(Time,"Suche außerhalb des Dorfs einen sicheren Platz");return;}
        p.Preview=0;
        p.Complete=Time+(kind==Service.Portal?120:48);
        p.Casting=new(){Id=Data.Id(),Owner=u.Id,Name=p.Data.Name,Kind=kind,At=at,Goal=goal,Stone=stone,
            Target=target,Places=kind==Service.Portal?5:99,Started=Time};
        p.Say(Time,"In Vorbereitung   ·   "+u.Kit!.Travel[slot].Name,p.Complete-Time);
    }
    void CreateOffer(Player p)
    {
        var offer=p.Casting!;p.Casting=null;
        if(!Peace(p) || V.DistanceSquared(offer.At,p.Body.At)>10 ||
           (offer.Kind is Service.Portal or Service.Span or Service.Anchor && !Landing(offer.Goal)))
        {p.Say(Time,"Kein sicherer Übergang");return;}
        int slot=(int)offer.Kind%3;
        p.Data.Services[slot]=Time+(offer.Kind==Service.Portal?5400:offer.Kind==Service.Anchor?1800:420);
        offer.End=Time+(offer.Kind==Service.Portal?1500:offer.Kind==Service.Span?2100:2700);
        if(!RoleOffer(p,offer))
        {
            p.Data.Services[slot]=0;p.Say(Time,"Die Bedingungen haben sich geändert");return;
        }
        Offers.RemoveAll(x=>x.Owner==p.Body.Id && x.Kind==offer.Kind);
        Offers.Add(offer);Dirty=true;
        Sim.Emit(Spark.Service,p.Body,offer.At,offer.Goal-offer.At,(int)offer.Kind);
        p.Say(Time,p.Body.Kit!.Travel[slot].Name+" bereit   ·   V für Details");
    }

    Offer? Find(Player p,long id)
    {
        var offer=Offers.FirstOrDefault(x=>x.Id==id && x.End>Time && x.Places>0);
        if(offer!=null && offer.Near(p.Body.At))return offer;
        return null;
    }
    public static string Describe(Offer o)
    {
        string action=o.Kind switch {
            Service.Hunt=>"Zwei Minuten der nächsten Spur folgen   ·   "+Catalog.Name(o.Animal),
            Service.Lure=>Catalog.Name(o.Animal)+" aus dem Rudel zu "+o.Name+" rufen",
            Service.Study=>"Wildkunde   ·   "+Catalog.Name(o.Animal)+" zwölf Sekunden beobachten",
            Service.Brew=>"Zehn Minuten bis zum ersten Feindkontakt   ·   Eine Wahl",
            Service.Rebuild=>"Gespeicherten PvE-Build laden. Abklingzeiten bleiben.",
            Service.Explore=>"Der Käfer zeigt 20 Sekunden lang Tiere an der Abzweigung",
            Service.Camp=>"Einmal nach dem Tod hier starten, solange das Lager sicher ist",
            Service.Rest=>"Im Sitzen vor gewöhnlichen Tieren verstecken. Schritte lösen die Rast",
            Service.Exit=>"90 Sekunden den Weg zur nächsten sicheren Rast zeigen",
            Service.Veil=>"10 min Schleichen mit 59 % Tempo und 41 % Entdeckungsweite",
            Service.Reveal=>"Ruhende Tarnmonster 19 Sekunden für alle aufdecken",
            Service.Distract=>"Bis zu drei ungebundene Tiere folgen kurz dem Schatten",
            Service.Scout=>"Patrouille im Blick, solange sie ungestört bleibt",
            Service.Track=>"Die letzten Schritte von "+o.Name+" im Gelände verfolgen",
            Service.Wind=>"Mit dem Wind 26 % schneller bis zum ersten Feindkontakt",
            Service.Revive=>"Hier mit halber Lebenskraft aufstehen, wenn die Gegend sicher bleibt",
            Service.Bless=>"Zehn Minuten für eine Rückkehr in ein bekanntes Biwak",
            Service.Chorus=>"Schneller rasten. Deine Stimme setzt zum nächsten Takt ein.",
            Service.Sharpen=>"Einzelziel 70 % und zweites Monster 50 % für 10 Minuten",
            Service.Guide=>"Zu "+o.Name+" aufschließen",
            Service.Portal=>"Reise nach "+Province.Place(o.Stone).Name+"   ·   "+o.Places+" Plätze",
            Service.Span=>"Auf die andere Seite der Schlucht",
            Service.Anchor=>"Ein Rückweg aus dem Dorf für fünf Minuten",
            Service.Route=>"Bis zu sechs Minuten den Weg zeigen   ·   "+Province.Place(o.Stone).Name,
            _=>Catalog.Get((Kind)((int)o.Kind/3)).Travel[(int)o.Kind%3].Action
        };
        return action;
    }
    void Inspect(Player p,long id)
    {
        if(!Peace(p)){p.Say(Time,"Außerhalb des Kampfes benutzen");return;}
        p.Preview=0;
        if(id==-1)
        {
            if(p.AnchorEnd<=Time || Province.Zone(p.Body.At)!=Region.Town){p.Say(Time,"Kein Rückweg verfügbar");return;}
            p.Preview=-1;p.PreviewUntil=Math.Min(Time+480,p.AnchorEnd);return;
        }
        var offer=Find(p,id);
        if(offer==null){p.Say(Time,"Außer Reichweite oder abgelaufen");return;}
        if(offer.Kind==Service.Portal && !p.Data.Visited.Contains(offer.Stone))
        {p.Say(Time,"Diesen Wegstein musst du selbst entdecken");return;}
        p.Preview=id;p.PreviewUntil=Math.Min(offer.End,Time+480);
    }

    void Accept(Player p,Request r)
    {
        if(!Peace(p) || p.Casting!=null){p.Preview=0;p.Say(Time,"Gefahr   ·   Aktion unterbrochen");return;}
        if(r.Id==-2){JoinParty(p,r.Index);return;}
        if(r.Id==0 || p.Preview!=r.Id || p.PreviewUntil<=Time){p.Preview=0;p.Say(Time,"Zuerst Ziel und Wirkung prüfen");return;}
        p.Preview=0;
        if(r.Id==-1)
        {
            if(p.AnchorEnd>Time && Province.Zone(p.Body.At)==Region.Town && Travel(p,p.ReturnTo))
            {p.AnchorEnd=0;p.Anchor=0;}
            return;
        }
        var offer=Find(p,r.Id);
        if(offer==null){p.Say(Time,"Nicht mehr verfügbar");return;}
        var u=p.Body;
        switch(offer.Kind)
        {
            case Service.Sharpen:
                p.Data.Sharpened=Time+36000;p.Data.VeilUntil=0;u.Split=AidsAllowed(p);
                p.Say(Time,"Breitschliff aktiv   ·   Über V aufheben");
                break;
            case Service.Guide:
                if(offer.Owner==u.Id || !Sim.Live(offer.Owner,out _)){p.Say(Time,"Für Nachzügler gedacht");return;}
                EndBoost(p);p.Escort=offer.Owner;p.EscortEnd=Time+1080;
                p.Say(Time,"Geleit   ·   Lauf auf "+offer.Name+" zu");break;
            case Service.Span:
                V end=offer.Destination(u.At);
                if(!Landing(end)){p.Say(Time,"Das andere Ufer ist blockiert");return;}
                p.Crossing=new(offer.Id,u.At,end==offer.At?offer.Goal:offer.At,end,Time,Time+Journey.Duration);
                Change("crossing",p.Data.Id);
                break;
            case Service.Portal:
                if(!p.Data.Visited.Contains(offer.Stone) || !Travel(p,offer.Goal))return;
                break;
            case Service.Anchor:
                p.Anchor=offer.Id;p.ReturnTo=offer.At;p.AnchorEnd=Time+18000;
                p.Say(Time,"Im Dorf mit V zurückreisen");break;
            case Service.Route:
                p.Quarry=-1;p.RouteEnd=Time+21600;p.Route=offer.Goal;
                p.Say(Time,"Folge den leuchtenden Wegzeichen");break;
            default:
                if(!TakeRoleHelp(p,r,offer))return;
                break;
        }
        offer.Places--;Dirty=true;
    }

    bool Travel(Player p,V at)
    {
        if(InFurnace(p) || Lake.Below(p.Body.At) || !Landing(at) || !Peace(p)){p.Say(Time,"Am Ziel ist es zu gefährlich");return false;}
        var u=p.Body;
        Sim.Emit(Spark.Service,u,u.At,at-u.At,(int)Service.Portal);
        u.At=at;u.Prev=at;u.Input=default;u.Queue=null;u.LinkEnd=0;
        p.Quarry=-1;p.EscortEnd=p.RouteEnd=0;p.Wind=p.RouteHelp=0;if(p.Choir!=0)StopSinging(p);
        p.Say(Time,"Angekommen   ·   "+Province.Name(Province.Zone(at)));
        Sim.Emit(Spark.Rise,u,at);
        Change("passage",p.Data.Id);
        return true;
    }
}

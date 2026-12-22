#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public enum Verb:byte
{
    None,Service,Inspect,Accept,Decline,DropEffect,Build,Respawn,Pin,Invite,Leave,Emote,Learn,
    JoinBridge,ExitMatch,Use,Chat,Ping,CreateGuild,JoinGuild,Duel,Partner,JoinSiege,Helper,Voices,QuitGuild,Transfer,Signal,SetStyle,Visit,Title,Operate,Resonate,SiegePractice,SiegeUse,Reinforce,Listen,Wear,Dive
}
public readonly record struct Request(Verb Verb,long Id=0,int Index=0,V Aim=default,
    Loadout Build=default,string Text="");
public readonly record struct Message(Order Command,Request Request=default);
public enum Gesture : byte { None,Sit,Wave,Point,Pose,Song }
public enum Service:byte
{
    Sharpen,Guide,Span,Portal,Anchor,Route,
    Scout,Track,Wind,Revive,Chorus,Bless,
    Camp,Rest,Exit,Veil,Reveal,Distract,
    Hunt,Lure,Study,Brew,Rebuild,Explore
}
public sealed class Offer
{
    public long Id {get;init;}
    public int Owner {get;init;}
    public string Name {get;init;}="";
    public Service Kind {get;init;}
    public V At {get;set;}
    public V Goal {get;init;}
    public int Target {get;init;}=-1;
    public Kind Animal {get;set;}
    public List<Sighting>? Sightings {get;set;}
    public int Activated {get;set;}
    public Stone Stone {get;init;}
    public int End {get;set;}
    public int Places {get;set;}
    public int Started {get;init;}
    public bool Triggered {get;set;}
    internal readonly HashSet<long> Registered=[];
    internal int Moving;
    public List<V> Trail {get;set;}=[];
    public bool Travel=>Kind is Service.Span or Service.Portal;
    // Both clients and the world resolve a bidirectional crossing from the
    // bank the traveller is standing on. Other services have a fixed goal.
    public V Destination(V from)=>Kind==Service.Span && V.DistanceSquared(from,Goal)<V.DistanceSquared(from,At)?At:Goal;
    public bool Near(V p)=>V.DistanceSquared(At,p)<16 || (Kind==Service.Span && V.DistanceSquared(Goal,p)<16) ||
        Kind==Service.Chorus && V.DistanceSquared(At,p)<64 || Kind==Service.Track && Trail.Any(x=>V.DistanceSquared(x,p)<16) ||
        Kind==Service.Wind && Battle.LineDistance(p,At,Goal)<2.35f;
}

public readonly record struct Journey(long Offer,V From,V Gate,V To,int Begin,int End)
{
    public const int Duration=87;
    public void Follow(Unit u,int now)
    {
        // Board at the iron eyes. A diagonal shortcut from anywhere in the
        // interaction radius would leave the traveller walking on air.
        float land=V.Distance(From,Gate),deck=V.Distance(Gate,To);
        float walked=(land+deck)*Math.Clamp((now-Begin)/(float)(End-Begin),0,1);
        bool entering=walked<land;
        u.Face=V.Normalize(entering?Gate-From:To-Gate);
        u.At=now>=End?To:entering?V.Lerp(From,Gate,walked/land):V.Lerp(Gate,To,(walked-land)/deck);
    }
}
public sealed class Player
{
    public readonly Character Data;
    public readonly Unit Body;
    public bool Online=true, Bot;
    public int Aide=-1,Leader=-1,Call,WaitFor;
    public bool FirstAid,ReturnReady;
    public readonly Queue<V> Trail=[];
    public V LastPoint;
    public int Group=-1;
    public long Choir,RouteHelp,Wind,Tent,Shelter;
    public int Part=-1,Beat,Resume,VoiceNext;
    public int SocialNext,PingNext;
    public readonly List<Post> Posts=[];
    public readonly List<Pickup> Pickups=[];
    public readonly List<Marker> Markers=[];
    public int Ack,LastPacket,NextUse;
    public Request Request;
    public string Hint="";
    public int Notice,HintEnd;
    public Gesture Gesture;
    public int GestureStart,GestureEnd;
    public Offer? Casting;
    public Lesson? Trial;
    public int Complete;
    public long Preview;
    public int PreviewUntil;
    public Journey? Crossing;
    public long Anchor;
    public int AnchorEnd;
    public V ReturnTo;
    public int Escort=-1,EscortEnd;
    public int RouteEnd,Quarry=-1;
    public V Route;
    public int PartyInvite=-1,InviteUntil;
    public int JoinedAt;
    public int SkillMask=>Data.Learned;
    public int TravelMask=>Data.WorldSkills;
    public bool InBattle;
    public int Seat,Reinforce;
    public int ActiveGroup=>InBattle?1000000+Body.Side*4+Seat/4:Group;
    public int Rank=>Data.Level;

    public Player(Character data,Unit body){Data=data;Body=body;}
    public void Say(int now,string message,int duration=165)
    {
        Hint=message;Notice++;HintEnd=now+duration;
    }
}

public sealed partial class Realm
{
    readonly Archive archive;
    public readonly Province Terrain;
    public readonly History Data;
    public readonly Battle Sim;
    public readonly Dictionary<int,Player> Players=[];
    readonly Dictionary<string,Player> tickets=[];
    public readonly List<Offer> Offers=[];
    readonly List<Journal> changes=[];
    public int Time=>Sim.Now;
    public int Connected {get;private set;}
    public bool Dirty {get;private set;}
    public long Saves {get;private set;}
    internal Action? BeforeCommit {get;set;}
    readonly bool backgroundPositions,backgroundTravel;
    public int SavingSince {get;private set;}
    public Realm(Archive archive,bool backgroundPositions=false,bool backgroundTravel=false,LandAtlas? surface=null)
    {
        Terrain=new Province(surface??Province.Atlas);
        this.backgroundTravel=backgroundTravel;
        this.backgroundPositions=backgroundPositions || backgroundTravel;
        this.archive=archive;
        Data=archive.Read();
        Terrain.LakePaths=Data.Water?.Paths(Data.Tick)??LakeWay.Dry;
        Sim=new Battle(Terrain,Data.Tick){Adventure=true};
        Sim.Trace=OutcomeHint;Sim.Damaged=Hurt;Sim.Burned=FurnaceBurn;ResumeWar();
    }

    public static string Clean(string name,int max=18)
    {
        return new string(name.Where(c=>!char.IsControl(c) && !char.IsSurrogate(c) &&
            (char.IsLetterOrDigit(c) || " -_!.,?'äöüÄÖÜß".Contains(c))).Take(max).ToArray()).Trim();
    }
    public Player Enter(string key,string name,Kind kind,bool bot=false)
    {
        if(!Guid.TryParseExact(key,"N",out _) || !Catalog.Playable(kind))throw new ArgumentException("Ungültiges Profil");
        if(tickets.TryGetValue(key,out var known))
        {
            if(known.Online)throw new InvalidOperationException("Profil bereits verbunden");
            if(Lake.Below(known.Body.At) && known.Data.Sound!=Data.Water?.Id)CheckShore(known.Data,known.Body);
            known.Online=true;
            known.Body.Hidden=false;
            known.Body.Queue=null;known.Body.Input=default;
            known.Ack=0;known.LastPacket=Time;known.JoinedAt=Time;
            known.Pickups.Clear();known.Preview=0;known.Casting=null;known.Request=default;
            if(!known.Bot)Connected++;if(GuideSolo && !known.Bot && !known.InBattle)Recruit(known);known.Say(Time,"Willkommen zurück");
            return known;
        }
        if(!Data.Heroes.TryGetValue(key,out var data))
        {
            var clean=Clean(name);
            if(clean.Length<2)clean=kind.ToString();
            if(Data.Heroes.Values.Any(o=>o.Name.Equals(clean,StringComparison.OrdinalIgnoreCase)))
                clean=clean[..Math.Min(clean.Length,12)]+" "+Data.NextId;
            data=new(){Id=Data.Id(),Name=clean,Kind=kind,Health=Catalog.Get(kind).Health,
                Position=new(-3+(Players.Count%5)*2.5f,1.3f+2.35f*(Players.Count/5%4))};
            if(!Terrain.CanStand(data.Position))data.Position=V.Zero;
            data.OpenSheet();
            if(!bot){Data.Heroes.Add(key,data);Change("arrival",data.Id);}
        }
        var body=Sim.Spawn(data.Kind,1,data.Position,data.Build);
        body.Name=data.Name;
        body.Hp=Math.Clamp(data.Health,0,body.MaxHp);
        body.Contact=data.Contact;
        data.Timers.CopyTo(body.Timers,0);
        CheckShore(data,body);
        if(!(Lake.Surface(body.At)?Terrain.Surface.Open(body.At):Province.Open(body.At)))body.At=Province.Place(data.Home).At;
        var player=new Player(data,body){JoinedAt=Time,LastPacket=Time,Bot=bot};
        Players.Add(body.Id,player);tickets.Add(key,player);if(!bot)Connected++;
        if(!bot && GuideSolo)Recruit(player);
        player.Say(Time,data.Experience==0 && Province.Zone(body.At)==Region.Town && data.Memories.Count==0?
            "Brückenhain   ·   Vier Tore führen ins Umland":"Willkommen zurück   ·   "+Province.Name(body.At));
        return player;
    }
    public void Leave(Player player)
    {
        if(!player.Online)return;
        var u=player.Body;
        if(player.InBattle)Match?.Fort?.Interrupt(player,Time);
        StopNote(player);
        if(player.Crossing is Journey j){u.At=j.To;player.Crossing=null;u.Invulnerable=false;u.Rooted=0;}
        player.LastPacket=Time;player.Online=false;player.Casting=null;player.Trial=null;player.Preview=0;player.Request=default;
        player.Gesture=Gesture.None;
        player.Part=-1;player.Beat=0;player.Posts.Clear();player.Markers.Clear();player.Choir=player.RouteHelp=player.Wind=player.Shelter=0;
        u.Hidden=true;u.Input=default;u.Action=default;u.Queue=null;u.Partner=false;
        Sim.Purge(u);
        if(!player.Bot)Connected--;
        if(Follower(player) is {Online:true} aide)Leave(aide);
        RemoveFromGroup(player);
        Dirty=true;
    }
    public void Submit(Player p,Message input)
    {
        if(!p.Online || input.Command.Number<=p.Ack || !input.Command.Finite ||
           !float.IsFinite(input.Request.Aim.LengthSquared()))return;
        p.Ack=input.Command.Number;p.LastPacket=Time;
        p.Body.Input=input.Command;
        p.Request=input.Request;
    }

    public void Step()
    {
        if(backgroundPositions)
        {
            archive.Poll();
            if(!archive.Writing)SavingSince=0;
        }
        BeforeWar();
        while(helpersWanted.TryDequeue(out int leader))Recruit(Players[leader]);
        foreach(var p in Players.Values)if(p.Online && p.Leader>=0)Follow(p);
        foreach(var p in Players.Values)if(p.Online)Before(p);
        RecallUnsafeLures();
        Sim.Advance();
        Data.Tick=Time;
        Wildlife();
        AdvanceFurnace();
        AdvanceLake();
        AdvanceWar();
        VillageStep();
        Geography();SkyStep();
        Offers.RemoveAll(o=>o.End<=Time || o.Places<=0);
        foreach(var p in Players.Values)if(p.Online)
        {
            Pursuits(p);After(p);
            if(p.Request.Verb!=Verb.None)
            {
                Interact(p,p.Request);
                LessonAction(p,p.Request);
            }
            if(p.Trial!=null && (p.Trial.Until<=Time || !Peace(p)))p.Trial=null;
            p.Request=default;
        }
        // In a battle the saved overworld characters are frozen at entry.
        // Do not fsync the same party every four seconds just to advance a
        // clock in a non-resumable match. Match results stay synchronous.
        bool checkpoint=Time%240==0 && Connected!=0 && (Match==null || Data.Song!=null ||
            Players.Values.Any(p=>p.Online && !p.Bot && !p.InBattle));
        if(Dirty)
        {
            if(backgroundTravel && Match==null && Connected>0 && changes.TrueForAll(JourneyChange))
            {
                CollectPositions();
                archive.Travel(Data,changes,BeforeCommit);
                changes.Clear();Dirty=false;Saves++;
                if(!archive.Writing)SavingSince=0;
                else if(SavingSince==0)SavingSince=Time;
            }
            else Save();
        }
        else if(checkpoint)
        {
            if(!backgroundPositions)Save();
            else
            {
                CollectPositions();
                if(archive.Checkpoint(Data,BeforeCommit))Saves++;
            }
        }
    }

    // Only exploration and its personal rewards may be shown as pending.
    // New types, joins, party transfers and match results commit before reply.
    static bool JourneyChange(Journal e)=>e.Category is
        "observation" or "discovery" or "memory" or "wind" or "beast" or "wear" or "wisp" or
        "lake-in" or "lake-out" or "sluice" or "dry-step" or "fold" or "garden" or
        "lily" or "china" or "second-bell";
    void Change(string category,long actor,long id=0)
    {
        changes.Add(new(id==0?Data.Id():id,category,actor,Time));Dirty=true;
    }
    void CollectPositions()
    {
        Data.Tick=Time;
        foreach(var p in Players.Values)
        {
            if(p.Bot || p.InBattle)continue;
            var u=p.Body;var d=p.Data;
            if(p.Crossing is Journey crossing)d.Position=crossing.To;
            else if(InFurnace(p))d.Position=Province.Sluice;
            else d.Position=u.At;
            d.Health=u.Hp;
            d.Contact=u.Contact;
            u.Timers.CopyTo(d.Timers,0);
        }
    }
    public void Save()
    {
        CollectPositions();
        archive.Save(Data,changes,BeforeCommit);
        SavingSince=0;changes.Clear();Dirty=false;Saves++;
    }
    void Before(Player p)
    {
        var u=p.Body;
        while(p.Pickups.Count>0 && Time-p.Pickups[0].Tick>300)p.Pickups.RemoveAt(0);
        u.NoticeScale=u.TravelBoost=1;
        u.Stride=Province.Footing(u.At);
        if(Whale!=null)MountainInput(p);
        if(p.Crossing is Journey trip)
        {
            u.Input=default;u.Invulnerable=true;u.Rooted=trip.End+1;
            return;
        }
        if(p.Request.Verb==Verb.Use && u.Input.Cast==Slot.None && !u.Input.Attack && !u.Input.Drawing && Sim.Plate(u,p.Request.Id))
        {
            p.Casting=null;p.Preview=0;p.Gesture=Gesture.None;
            if(p.Choir!=0)StopSinging(p);
        }
        if(!p.InBattle && u.Input.Cast is Slot.D or Slot.F &&
            !p.Data.Sheeted && (p.Rank<2 || (p.SkillMask&(1<<u.Build.Technique(u.Input.Cast)))==0))
        {
            var command=u.Input;
            u.LastAttempt=new(command.Number,Time,Time,0,command.Cast,command.Aim,command.Selected,Outcome.Unlearned);
            u.Input=command with {Cast=Slot.None};
        }
        if(u.Input.HasAction && u.Alive)
        {
            if(p.Casting!=null)p.Say(Time,"Vorbereitung abgebrochen",68);
            p.Casting=null;p.Preview=0;p.Gesture=Gesture.None;
            if(p.Choir!=0)StopSinging(p);
        }
        if(!u.Alive || u.InCombat(Time) || p.InBattle || BossNear(u))
        {
            p.EscortEnd=0;p.Wind=0;
            if(u.Alive)p.Preview=0;
            if(p.Choir!=0)StopSinging(p);
        }
        bool aids=AidsAllowed(p);
        u.Split=p.Data.Sharpened>Time && aids;
        if(p.EscortEnd>Time && Sim.Live(p.Escort,out var other))
        {
            float gap=V.Distance(u.At,other.At);
            if(gap<=2.5f || gap>18 || !Terrain.Visible(u.At,other.At))p.EscortEnd=0;
            else if(V.Dot(u.Input.Move,other.At-u.At)>0)u.TravelBoost=1.26f;
        }
        if(p.Wind!=0)WindStep(p);
        TravelAids(p,aids);
        QuietWalk(p,aids);
        if(aids)WalkWith(p,Time);
    }

    void After(Player p)
    {
        var u=p.Body;
        if(p.InBattle)return;
        CheckTrail(p);
        if(!u.Alive)
        {
            p.Casting=null;p.Data.Sharpened=p.Data.VeilUntil=0;p.Gesture=Gesture.None;
            if(p.PreviewUntil<=Time)p.Preview=0;
            if(u.LostAt==Time){p.Say(Time,"Gefallen   ·   V für den Wiedereinstieg",500);Dirty=true;}
            return;
        }
        if(p.Crossing is Journey j)
        {
            j.Follow(u,Time);
            if(Time>=j.End)
            {
                p.Crossing=null;u.Invulnerable=false;u.Rooted=0;
                p.Say(Time,"Sicher angekommen");
            }
            return;
        }
        if(p.GestureEnd<=Time)p.Gesture=Gesture.None;
        if(p.PreviewUntil<=Time)p.Preview=0;
        if(p.Casting!=null)
        {
            if(!Peace(p)){p.Casting=null;p.Say(Time,"Gefahr   ·   Vorbereitung abgebrochen");}
            else if(Time>=p.Complete)CreateOffer(p);
        }
        if(!u.InCombat(Time) && Time%30==0 && u.Hp<u.MaxHp)
            u.Hp=Math.Min(u.MaxHp,u.Hp+Recovery(u,Resting(p),p.Data.Bag.Worn==Trinket.Cap && AidsAllowed(p)));
        FindSecrets(p);ListenToSky(p);
        foreach(var stone in Province.Places)
        {
            if(!Province.StoneEnabled(stone.Id) || V.DistanceSquared(stone.At,u.At)>10)continue;
            if(p.Data.Visited.Add(stone.Id))
            {
                Change("discovery",p.Data.Id);
                p.Say(Time,"Wegstein entdeckt   ·   "+stone.Name);
                Advance(p,10);
            }
            if(p.Data.Home!=stone.Id && !u.InCombat(Time)){p.Data.Home=stone.Id;Dirty=true;}
        }
    }
    public void Advance(Player p,int amount)
    {
        int prior=p.Rank,level=p.Data.BaseLevel,job=p.Data.JobLevel;
        p.Data.Experience=Math.Min(Progress.Cap(p.Data.Kind),p.Data.Experience+Math.Max(0,amount));
        if(p.Data.Sheeted)
        {
            if(p.Data.BaseLevel==level && p.Data.JobLevel==job){Dirty=true;return;}
            Sim.Emit(Spark.Rise,p.Body,p.Body.At,default,p.Data.BaseLevel);
            p.Say(Time,p.Data.JobLevel>job?$"Level {p.Data.BaseLevel}   ·   Job {p.Data.JobLevel}   ·   Neuer Skillpunkt, B öffnet den Skilltree":
                $"Level {p.Data.BaseLevel}   ·   Neue Statuspunkte, B öffnet deine Werte",270);
        }
        else if(p.Rank>prior)p.Say(Time,$"Meisterschaft {p.Rank}   ·   B öffnet dein Talentbuch",270);
        Dirty=true;
    }

    void OutcomeHint(Unit actor,Attempt attempt)
    {
        if(!Players.TryGetValue(actor.Id,out var p))return;
        if(attempt.Result==Outcome.Consent)p.Say(Time,"Dein Partner muss dem Tausch zustimmen");
    }
    public bool BossNear(Unit u)
    {
        foreach(var v in Sim.Actors)
            if(v.Alive && (v.Boss || v.Elite) && v.InCombat(Time) && V.DistanceSquared(u.At,v.At)<21*21)return true;
        return false;
    }
    public bool Peace(Player p)=>p.Online && p.Body.Alive && !p.InBattle && !p.Body.InCombat(Time) &&
        p.Body.Action.Ready && p.Body.Stunned<=Time && p.Crossing==null && !BossNear(p.Body);

    void Interact(Player p,Request r)
    {
        var u=p.Body;
        if(r.Verb==Verb.ExitMatch && p.InBattle && Match!=null)
        {
            if(!Match.Launched)
            {
                var old=Match;
                old.Entries.Remove(p);
                old.DropGuild(u.Side,Data.Defenders);Restore(p);Dirty=true;
                if(old.Entries.Count==0)Finish(0,"Zurückgezogen");
            }
            else p.Say(Time,"Eine laufende Runde endet gemeinsam");
            return;
        }
        if(r.Verb is Verb.SiegeUse or Verb.Reinforce)
        {
            if(!p.InBattle || Match is not {Fort:{} fort} war || war.Id!=r.Id)return;
            if(r.Verb==Verb.Reinforce && r.Index is >=0 and <=3)
            {
                p.Reinforce=r.Index;
                p.Say(Time,r.Index switch{1=>"Wenn möglich am Nordturm",2=>"Wenn möglich am Südturm",3=>"Im Hinterland",_=>"Bei der Gruppe"},86);
            }
            else if(r.Verb==Verb.SiegeUse && war.Launched)fort.Begin(p,Time,r.Index);
            return;
        }
        if(r.Verb==Verb.Dive){UseLake(p,r);return;}
        if(r.Verb==Verb.Respawn && Lake.Below(u.At)){LakeReturn(p);return;}
        if(r.Verb==Verb.Resonate){RingStone(p,r);return;}
        if(r.Verb==Verb.Operate){HandleFurnace(p,r);return;}
        if(r.Verb==Verb.Respawn && InFurnace(p)){FurnaceRespawn(p);return;}
        if(r.Verb==Verb.Title){ShowTitle(p,r.Index);return;}
        if(Community(p,r))return;
        if(r.Verb==Verb.Visit || r.Verb==Verb.Accept && Province.Arrival(r.Id,out _))
        {Visit(p,r);return;}
        if(!u.Alive && !p.InBattle && r.Verb is Verb.Inspect or Verb.Accept or Verb.Decline)
        {ConsiderRevival(p,r);return;}
        if(r.Verb==Verb.Respawn)
        {
            if(u.Alive || p.InBattle || !p.Online)return;
            V bed=Province.Place(p.Data.Home).At;
            if(r.Index==1)
            {
                if(r.Id<0 || r.Id>=Province.Places.Length || !CanBless(p.Data,(Stone)r.Id,Time) ||
                   !Landing(Province.Place((Stone)r.Id).At))
                {p.Say(Time,"Das Biwak ist nicht sicher oder der Segen fehlt");return;}
                bed=Province.Place((Stone)r.Id).At;
            }
            if(r.Index==2)
            {
                if(!CampReturn(p,r.Id,out bed))
                {p.Say(Time,"Lager unsicher oder erloschen   ·   Der Wegstein bleibt verfügbar");return;}
                p.Tent=0;
            }
            p.Data.Blessing=0;p.Preview=0;
            u.Reset(bed,Time,false);
            p.Say(Time,"Wieder auf den Beinen");Sim.Emit(Spark.Rise,u,u.At);
            Change("respawn",p.Data.Id);return;
        }
        if(!u.Alive || p.Crossing!=null)return;
        switch(r.Verb)
        {
            case Verb.JoinSiege:case Verb.SiegePractice:Enroll(p,WarMode.Siege,r.Index,r.Build,r.Verb==Verb.SiegePractice);break;
            case Verb.JoinBridge:Enroll(p,WarMode.Bridge,r.Index,r.Build);break;
            case Verb.Duel:Enroll(p,WarMode.Duel,r.Index,r.Build);break;
            case Verb.Service:BeginService(p,r);break;
            case Verb.Listen:VisitHost(p,r);break;
            case Verb.Wear:Wear(p,r);break;
            case Verb.Inspect:Inspect(p,r.Id);break;
            case Verb.Accept:Accept(p,r);break;
            case Verb.Decline:p.Preview=0;p.PartyInvite=-1;p.Say(Time,"Abgelehnt");break;
            case Verb.DropEffect:
                if(Peace(p))
                {
                    if(r.Index is 0 or 1)p.Tent=0;
                    if(r.Index is 0 or 2){p.Data.Sharpened=p.Data.VeilUntil=0;u.Split=false;}
                    if(r.Index is 0 or 3){p.RouteEnd=0;p.Quarry=-1;p.RouteHelp=0;EndBoost(p);}
                    if(r.Index is 0 or 5)p.Data.Blessing=0;
                    if(r.Index is 0 or 6){p.Anchor=0;p.AnchorEnd=0;}
                    if(r.Index is 0 or 4 && p.Shelter!=0){p.Shelter=0;p.Gesture=Gesture.None;}
                    Dirty=true;p.Say(Time,"Effekt aufgehoben");
                }
                break;
            case Verb.Build:ApplyBuild(p,r.Build);break;
            case Verb.Learn:BeginLesson(p,r.Index);break;
            case Verb.Helper:Assist(p,r.Index);break;
            case Verb.Invite:Invite(p,(int)r.Id);break;
            case Verb.Leave:RemoveFromGroup(p);break;
            case Verb.Partner:u.Partner=!u.Partner;p.Say(Time,u.Partner?"Platztausch erlaubt":"Platztausch gesperrt");break;
            case Verb.Pin:
                if(Chart.SamePage(u.At,r.Aim) && (r.Index==-1 || Terrain.CanStand(r.Aim)))
                {
                    if(r.Index==-1)
                    {
                        if(p.Data.Pins.Remove(r.Aim)){Dirty=true;p.Say(Time,"Markierung entfernt");}
                        break;
                    }
                    if(p.Data.Pins.Count==10)p.Data.Pins.RemoveAt(0);
                    p.Data.Pins.Add(r.Aim);p.Say(Time,"Karte markiert");Dirty=true;
                }
                break;
            case Verb.Emote:
                if(Peace(p) && r.Index is >0 and <=4 && p.NextUse<=Time)
                {
                    if(p.Choir!=0)StopSinging(p);
                    p.NextUse=Time+35;p.Gesture=(Gesture)r.Index;p.GestureStart=Time;
                    p.GestureEnd=Time+(p.Gesture==Gesture.Sit?3600:100);
                    u.Face=Battle.Normal(r.Aim-u.At,u.Face);
                }
                break;
        }
    }

    // New points may be spent on the road. Taking points back needs a camp.
    static bool Grows(Player p,Loadout kit)=>p.Data.Sheeted && Sheet.Grows(p.Data.Build,kit);
    void ApplyBuild(Player p,Loadout kit)
    {
        if(!Peace(p) || !Province.Refuge(p.Body.At) && !Grows(p,kit)){p.Say(Time,"Nur am sicheren Rastplatz");return;}
        if(p.Data.Sheeted)
        {
            if(!p.Data.Fits(kit)){p.Say(Time,"Dafür fehlen noch Punkte");return;}
            bool grown=kit with {Bar=0}!=p.Data.Build with {Bar=0};
            EquipPage(p,kit);
            if(grown)p.Say(Time,"Gelernt   ·   "+FieldNotes.Summary(p.Body.Kind,kit));
            return;
        }
        if(!Mastery.CanLearn(p.Data,kit,out int learned))
        {
            p.Say(Time,p.Data.Learned==0?"Zuerst ein empfohlenes Paar wählen":"Noch keine weitere Technik frei");
            return;
        }
        p.Data.Learned=learned;EquipPage(p,kit);
        p.Say(Time,"Gelernt   ·   "+FieldNotes.Summary(p.Body.Kind,kit));
    }
    void Invite(Player p,int id)
    {
        if(p.Body.Id==id || !Players.TryGetValue(id,out var target) || !target.Online || target.Group>=0 || target.Bot ||
            V.Distance(p.Body.At,target.Body.At)>17 || target.InBattle)return;
        target.PartyInvite=p.Body.Id;target.InviteUntil=Time+1200;
        target.Say(Time,p.Data.Name+" lädt dich ein   ·   V",360);
    }
    bool JoinParty(Player p,int caller)
    {
        if(p.PartyInvite!=caller || caller<0 || p.InviteUntil<=Time || p.Group>=0 ||
           !Players.TryGetValue(caller,out var other) || !other.Online || other.InBattle || other.Bot || V.Distance(p.Body.At,other.Body.At)>17)return false;
        int id=other.Group>=0?other.Group:other.Body.Id;
        if(Players.Values.Count(v=>v.Group==id)>=4){p.Say(Time,"Gruppe ist voll");return false;}
        other.Group=p.Group=id;p.PartyInvite=-1;
        p.Say(Time,"Gemeinsam mit "+other.Data.Name);other.Say(Time,p.Data.Name+" ist beigetreten");
        return true;
    }
    void RemoveFromGroup(Player p)
    {
        int group=p.Group;p.Group=-1;
        if(group==-1)return;
        var members=Players.Values.Where(v=>v.Group==group).ToArray();
        foreach(var m in members)m.Group=members.Length>1?members[0].Body.Id:-1;
    }
}

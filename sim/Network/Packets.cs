#nullable enable
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Collections.Generic;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public record Login(int Version,string Ticket,string Name,Kind Kind);
public record Presence(int Id,int Group,string Guild,bool Bot,Gesture Gesture,int EmoteTick,int Form,int Dye,int Part=-1,int Beat=0,long Choir=0,Feat Title=Feat.None,int Working=-1,int Complete=0,int Seat=-1,
    [property:System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    int Bridge=0,
    [property:System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    Trinket Wisp=Trinket.None);
public record Overview(Presence[] Players,List<Offer> Offers,Chronicle[] Stories,string Banner,ArenaView? Arena,MatchReport? Report,GuildCard[] Guilds,Beacon[] Beacons,FurnaceView? Furnace=null,CloudView? Whale=null,string Defenders="",
    [property:System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    int BellTick=0,
    [property:System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    LakeView? Lake=null,
    [property:System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    int SavingSince=0);
public record Personal(int Id,int Ack,int Notice,string Hint,int HintEnd,int ChannelEnd,Offer? Casting,
    long Preview,int AnchorEnd,V ReturnTo,int RouteEnd,V Route,int Inviter,int Until,Character Data,Lesson? Trial,int Helper,int EscortEnd,long Wind,long RouteHelp,List<Post> Posts,List<Marker> Markers,long Tent,long Shelter,int Quarry=-1,int Reinforce=0,
    [property:System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    int? Escort=null,
    [property:System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    List<Pickup>? Pickups=null);
public record Snapshot(Battle Sim,Overview People,Personal You)
{
    public Unit Me=>Sim.Actors[You.Id];
    public long Arena=>Me.Side is War.West or War.East?People.Arena?.Id??0:0;
}

public static partial class Wire
{
    // Lake paths and the timing of all four beats are shared by spectators
    // and players. The new Dive command must name the current expedition.
    public const int Version=21;
    const int StateVersion=18;
    public const int Port=42670;
    public const int Interval=3;
    public const int FlashTicks=12;
    public const int MaxFrame=1<<21;
    public static byte[] Encode<T>(T value)=>JsonSerializer.SerializeToUtf8Bytes(value,Archive.Json);
    public static T Decode<T>(ReadOnlySpan<byte> buffer)=>JsonSerializer.Deserialize<T>(buffer,Archive.Json)
        ??throw new InvalidDataException("Leere Nachricht");
    static void Write(this BinaryWriter w,V p){w.Write(p.X);w.Write(p.Y);}
    static V Point(this BinaryReader r)=>new(r.ReadSingle(),r.ReadSingle());
    static void Write(this BinaryWriter w,Loadout k)
    {
        w.Write(k.A);w.Write(k.B);w.Write(k.C);w.Write(k.First);w.Write(k.Second);w.Write(k.Sheet);
        if(k.Sheet){w.Write(k.Ranks);w.Write(k.Stats);w.Write(k.Bar);}
    }
    static Loadout Kit(this BinaryReader r)
    {
        var kit=new Loadout(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
        return r.ReadBoolean()?kit with {Ranks=r.ReadUInt64(),Stats=r.ReadUInt64(),Bar=r.ReadUInt32()}:kit;
    }

    public static byte[] Submit(Message m,long arena=0)
    {
        using var buffer=new MemoryStream(96);
        using var w=new BinaryWriter(buffer,Encoding.UTF8,true);
        var c=m.Command;
        w.Write(arena);w.Write(c.Number);w.Write(c.Move);w.Write(c.Aim);
        w.Write((byte)c.Cast);w.Write(c.Attack);w.Write(c.Selected);w.Write((byte)c.Charge);w.Write((byte)c.Held);w.Write((byte)c.Edge);w.Write(c.Turned);
        var q=m.Request;
        w.Write((byte)q.Verb);
        if(q.Verb!=Verb.None)
        {
            w.Write(q.Id);w.Write(q.Index);w.Write(q.Aim);w.Write(q.Build);w.Write(q.Text??"");
        }
        return buffer.ToArray();
    }
    public static Message ReadOrder(byte[] data)=>ReadOrder(data,out _);
    public static Message ReadOrder(byte[] data,out long arena)
    {
        using var r=new BinaryReader(new MemoryStream(data,false));
        arena=r.ReadInt64();
        int seq=r.ReadInt32();
        var c=new Order(r.Point(),r.Point(),(Slot)r.ReadByte(),r.ReadBoolean(),seq,r.ReadInt32(),r.ReadByte(),(Slot)r.ReadByte(),(InputEdge)r.ReadByte(),r.ReadBoolean());
        var verb=(Verb)r.ReadByte();
        var q=verb==Verb.None?default:new Request(verb,r.ReadInt64(),r.ReadInt32(),r.Point(),r.Kit(),r.ReadString());
        if(!c.Finite || seq<=0 || !Enum.IsDefined(verb) || !float.IsFinite(q.Aim.LengthSquared()))
            throw new InvalidDataException("Ungültige Eingabe");
        return new(c,q);
    }

    static void Write(this BinaryWriter w,Unit u)
    {
        w.Write((byte)u.Kind);w.Write(u.Name);w.Write(u.Side);w.Write(u.At);w.Write(u.Face);w.Write(u.Build);
        w.Write(u.Hp);w.Write(u.MaxHp);w.Write(u.Speed);w.Write(u.Radius);w.Write(u.Hidden);w.Write(u.Partner);
        w.Write(u.Owner);w.Write(u.Target);w.Write(u.Contact);w.Write(u.LastHit);w.Write(u.LostAt);w.Write(u.Slayer);
        w.Write(u.Gauge);w.Write(u.TravelBoost);w.Write(u.Stride);w.Write(u.NoticeScale);
        if(u.Player)foreach(int t in u.Timers)w.Write(t);
        var a=u.Action;
        w.Write((byte)a.Slot);
        if(!a.Ready)
        {
            w.Write((byte)a.Step);w.Write(a.Start);w.Write(a.Impact);w.Write(a.End);w.Write(a.Target);
            w.Write(a.Charge);w.Write(a.Origin);w.Write(a.Direction);w.Write(a.Goal);w.Write(a.To);w.Write(a.Landed);
        }
        w.Write(u.Combo);w.Write(u.Window);w.Write(u.Link);w.Write(u.LinkEnd);w.Write(u.LinkAt);
        w.Write(u.Empowered);w.Write(u.Parry);w.Write(u.Catch);w.Write(u.Guard);w.Write(u.Shield);
        w.Write(u.Stunned);w.Write(u.Rooted);w.Write(u.Slow);w.Write(u.Quick);w.Write(u.Safe);
        w.Write(u.Revealed);w.Write(u.Invisible);w.Write(u.MarkEnd);w.Write(u.AltEnd);w.Write(u.Split);
        w.Write(u.Wet);w.Write(u.WetFrom);w.Write(u.ChillEnd);w.Write(u.Chill);w.Write(u.Frozen);
        w.Write(u.Injured);w.Write(u.Blind);w.Write(u.Muted);w.Write(u.Formation);
        if(u.Pet || u.Player)
        {
            w.Write((byte)u.Duty);w.Write(u.MateId);w.Write(u.TaskUntil);w.Write(u.Supply);w.Write(u.Interceptor);
            w.Write(u.Renew);w.Write(u.Recall);w.Write(u.Expiry);w.Write(u.SnareGuard);w.Write(u.Anchor);w.Write(u.Bearing);w.Write(u.Course);w.Write(u.SpawnTick);
        }
        if(u.Player)
        {
            w.Write(u.Drift);w.Write(u.DrawFrom);w.Write(u.Peak);w.Write(u.Glide);w.Write(u.ChainTime);w.Write(u.ChainStep);
            w.Write(u.SongBeat);w.Write(u.BeatEnd);w.Write(u.QuietUntil);
            w.Write(u.FlankId);w.Write(u.FlankEnd);w.Write(u.RetreatUntil);w.Write(u.NoPush);w.Write(u.Immune);
            if(u.Kind==Kind.Kael)
            {
                w.Write((byte)u.ReturnKey);w.Write(u.ReturnEnd);w.Write((byte)u.Seals);
                w.Write(u.StepWindow);w.Write(u.StepUntil);w.Write(u.StepAxis);
            }
            if(u.Kind==Kind.Sera){w.Write(u.DirectedBeat);w.Write(u.StrongBeat);}
            if(u.Kind==Kind.Nyra)
            {
                w.Write(u.CritMeter);w.Write(u.FleeMeter);w.Write(u.Ambush);w.Write(u.Hush);w.Write(u.Coated);w.Write(u.LinkAt);w.Write(u.Souls);w.Write((byte)u.Holding);w.Write(u.Lead);
            }
            if(u.Kind==Kind.Thessa){w.Write(u.CritMeter);w.Write(u.FleeMeter);w.Write((byte)u.Holding);w.Write(u.OrbCount);w.Write(u.OrbFirst);w.Write(u.OrbRow);w.Write((byte)u.Attuned);w.Write(u.WishTarget);w.Write(u.WishEnd);w.Write(u.Stones);w.Write(u.StonesEnd);w.Write(u.Well);w.Write(u.Eager);}
            if(u.Kind==Kind.Iven){w.Write(u.StoneRefill);w.Write(u.TagEnd);}
            var a1=u.LastAttempt;
            w.Write(a1.Number);w.Write(a1.Arrived);w.Write(a1.Allowed);w.Write(a1.Started);
            w.Write((byte)a1.Slot);w.Write(a1.Aim);w.Write(a1.Target);w.Write((byte)a1.Result);
        }
    }

    static void ReadUnit(BinaryReader r,Battle sim)
    {
        Kind kind=(Kind)r.ReadByte();
        string name=r.ReadString();
        int side=r.ReadInt32();
        var at=r.Point();var face=r.Point();
        var u=sim.Spawn(kind,side,at,r.Kit());u.Face=face;u.Name=name;
        u.Hp=r.ReadInt32();u.MaxHp=r.ReadInt32();u.Speed=r.ReadSingle();u.Radius=r.ReadSingle();
        u.Hidden=r.ReadBoolean();u.Partner=r.ReadBoolean();
        u.Owner=r.ReadInt32();u.Target=r.ReadInt32();u.Contact=r.ReadInt32();u.LastHit=r.ReadInt32();
        u.LostAt=r.ReadInt32();u.Slayer=r.ReadInt32();
        u.Gauge=r.ReadSingle();u.TravelBoost=r.ReadSingle();u.Stride=r.ReadSingle();u.NoticeScale=r.ReadSingle();
        if(u.Player)for(int i=0;i<u.Timers.Length;i++)u.Timers[i]=r.ReadInt32();
        var slot=(Slot)r.ReadByte();
        if(slot!=Slot.None)
            u.Action=new() {Slot=slot,Step=(ActionStep)r.ReadByte(),Start=r.ReadInt32(),Impact=r.ReadInt32(),
                End=r.ReadInt32(),Target=r.ReadInt32(),Charge=r.ReadInt32(),Origin=r.Point(),Direction=r.Point(),
                Goal=r.Point(),To=r.Point(),Landed=r.ReadBoolean()};
        u.Combo=r.ReadInt32();u.Window=r.ReadInt32();u.Link=r.ReadInt32();u.LinkEnd=r.ReadInt32();u.LinkAt=r.Point();
        u.Empowered=r.ReadInt32();u.Parry=r.ReadInt32();u.Catch=r.ReadInt32();u.Guard=r.ReadInt32();u.Shield=r.ReadInt32();
        u.Stunned=r.ReadInt32();u.Rooted=r.ReadInt32();u.Slow=r.ReadInt32();u.Quick=r.ReadInt32();u.Safe=r.ReadInt32();
        u.Revealed=r.ReadInt32();u.Invisible=r.ReadInt32();u.MarkEnd=r.ReadInt32();u.AltEnd=r.ReadInt32();u.Split=r.ReadBoolean();
        u.Wet=r.ReadInt32();u.WetFrom=r.ReadInt32();u.ChillEnd=r.ReadInt32();u.Chill=r.ReadByte();u.Frozen=r.ReadInt32();
        u.Injured=r.ReadInt32();u.Blind=r.ReadInt32();u.Muted=r.ReadInt32();u.Formation=r.ReadInt32();
        if(u.Pet || u.Player)
        {
            u.Duty=(Duty)r.ReadByte();u.MateId=r.ReadInt32();u.TaskUntil=r.ReadInt32();u.Supply=r.ReadInt32();
            u.Interceptor=r.ReadInt32();u.Renew=r.ReadInt32();u.Recall=r.ReadInt32();u.Expiry=r.ReadInt32();
            u.SnareGuard=r.ReadInt32();u.Anchor=r.Point();u.Bearing=r.Point();u.Course=r.Point();u.SpawnTick=r.ReadInt32();
        }
        if(!u.Player)return;
        u.Drift=r.Point();u.DrawFrom=r.ReadInt32();u.Peak=r.ReadInt32();u.Glide=r.ReadInt32();u.ChainTime=r.ReadInt32();u.ChainStep=r.ReadInt32();
        u.SongBeat=r.ReadInt32();u.BeatEnd=r.ReadInt32();u.QuietUntil=r.ReadInt32();
        u.FlankId=r.ReadInt32();u.FlankEnd=r.ReadInt32();u.RetreatUntil=r.ReadInt32();u.NoPush=r.ReadInt32();u.Immune=r.ReadInt32();
        if(u.Kind==Kind.Kael)
        {
            u.ReturnKey=(Slot)r.ReadByte();u.ReturnEnd=r.ReadInt32();u.Seals=r.ReadByte();
            u.StepWindow=r.ReadInt32();u.StepUntil=r.ReadInt32();u.StepAxis=r.Point();
        }
        if(u.Kind==Kind.Sera){u.DirectedBeat=r.ReadInt32();u.StrongBeat=r.ReadInt32();}
        if(u.Kind==Kind.Nyra)
        {
            u.CritMeter=r.ReadSingle();u.FleeMeter=r.ReadSingle();
            u.Ambush=r.ReadInt32();u.Hush=r.ReadInt32();u.Coated=r.ReadInt32();u.LinkAt=r.Point();u.Souls=r.ReadByte();u.Holding=(Slot)r.ReadByte();u.Lead=r.Point();
        }
        if(u.Kind==Kind.Thessa){u.CritMeter=r.ReadSingle();u.FleeMeter=r.ReadSingle();u.Holding=(Slot)r.ReadByte();u.OrbCount=r.ReadByte();u.OrbFirst=r.ReadByte();u.OrbRow=r.ReadUInt16();u.Attuned=(Element)r.ReadByte();u.WishTarget=r.ReadInt32();u.WishEnd=r.ReadInt32();u.Stones=r.ReadByte();u.StonesEnd=r.ReadInt32();u.Well=r.ReadInt32();u.Eager=r.ReadBoolean();}
        if(u.Kind==Kind.Iven){u.StoneRefill=r.ReadInt32();u.TagEnd=r.ReadInt32();}
        u.LastAttempt=new(r.ReadInt32(),r.ReadInt32(),r.ReadInt32(),r.ReadInt32(),(Slot)r.ReadByte(),
            r.Point(),r.ReadInt32(),(Outcome)r.ReadByte());
    }

    // Public view is encoded once per network tick. Login tickets never leave the server.
    public static byte[] Public(Realm world,List<Flash> pulses)
    {
        using var ms=new MemoryStream();
        using var w=new BinaryWriter(ms,Encoding.UTF8,true);
        var sim=world.Sim;
        w.Write(StateVersion);w.Write(sim.Now);w.Write(sim.Actors.Count);
        foreach(var u in sim.Actors)w.Write(u);
        w.Write(sim.Fields.Count);
        foreach(var f in sim.Fields)
        {
            w.Write((byte)f.Kind);w.Write((byte)f.Source);w.Write(f.Id);w.Write(f.Owner);w.Write(f.Born);w.Write(f.Start);w.Write(f.End);
            w.Write(f.Power);w.Write(f.A);w.Write(f.B);w.Write(f.Move);w.Write(f.Radius);w.Write(f.Health);
            w.Write(f.Silenced);w.Write(f.Exposed);w.Write(f.Target);w.Write(f.Flipped);w.Write(f.Critical);w.Write(f.Sort);
            if(f.Kind is FieldKind.Crossing or FieldKind.Current)
            {
                w.Write(f.Seen.Count);
                foreach(int id in f.Seen)w.Write(id);
            }
        }
        w.Write(sim.Shots.Count);
        foreach(var s in sim.Shots)
        {
            w.Write((byte)s.Kind);w.Write((byte)s.Source);w.Write(s.Id);w.Write(s.Owner);w.Write(s.At);w.Write(s.Velocity);
            w.Write(s.Radius);w.Write(s.Power);w.Write(s.Child);w.Write(s.Critical);w.Write(s.Target);w.Write(s.Start);w.Write(s.End);w.Write((byte)s.Bounces);
        }
        w.Write(pulses.Count);
        foreach(var e in pulses)
        {
            w.Write(e.Tick);w.Write((byte)e.Spark);w.Write(e.Actor);w.Write(e.Target);
            w.Write(e.At);w.Write(e.Direction);w.Write(e.Amount);w.Write((byte)e.Slot);w.Write(e.Step);
        }
        var view=Encode(OverviewOf(world));
        w.Write(view.Length);w.Write(view);
        return ms.ToArray();
    }
    static Overview OverviewOf(Realm world)=>new(world.Players.Values.Where(p=>p.Online)
            .Select(p=>new Presence(p.Body.Id,p.ActiveGroup,p.Data.Guild,p.Bot,p.Gesture,p.GestureStart,p.Data.Form,p.Data.Dye,p.Part,p.Beat,p.Choir,p.Data.Title,p.Casting is {} job?(int)job.Kind%3:-1,p.Complete,p.InBattle?p.Seat:-1,
                p.Crossing is {} passage?1+Province.ClosestSpan(passage.Gate):0,p.InBattle?Trinket.None:p.Data.Bag.Wisp)).ToArray(),
            world.Offers,world.Data.Stories.TakeLast(6).ToArray(),world.Data.Banner,world.Match?.View(),world.Report,world.Directory(),world.Activity.ToArray(),world.Dungeon?.View(),
            world.Whale?.View(world.Players.Values),world.Data.Defenders,world.Data.BellTick,world.Reservoir,world.SavingSince);
    static Personal PersonalOf(Player p)=>new(p.Body.Id,p.Ack,p.Notice,p.Hint,p.HintEnd,
        p.Complete,p.Casting,p.Preview,p.AnchorEnd,p.ReturnTo,p.RouteEnd,p.Route,p.PartyInvite,p.InviteUntil,p.Data,p.Trial,p.Aide,p.EscortEnd,p.Wind,p.RouteHelp,p.Posts,p.Markers,p.Tent,p.Shelter,p.Quarry,p.Reinforce,p.EscortEnd>0?p.Escort:null,p.Pickups.Count==0?null:p.Pickups);
    public static byte[] Private(Player p)=>Encode(PersonalOf(p));
    public static Snapshot Inspect(Realm realm,Player player)=>new(realm.Sim,OverviewOf(realm),PersonalOf(player));

    public static Snapshot Read(byte[] data)
    {
        using var ms=new MemoryStream(data,false);
        using var r=new BinaryReader(ms,Encoding.UTF8);
        if(r.ReadInt32()!=StateVersion)throw new InvalidDataException("Andere Protokollversion");
        var sim=new Battle(new Province(),r.ReadInt32()){Adventure=true};
        for(int i=r.ReadInt32();i>0;i--)ReadUnit(r,sim);
        for(int i=r.ReadInt32();i>0;i--)
        {
            sim.Fields.Add(new(){Kind=(FieldKind)r.ReadByte(),Source=(Slot)r.ReadByte(),Id=r.ReadInt32(),Owner=r.ReadInt32(),
                Born=r.ReadInt32(),Start=r.ReadInt32(),End=r.ReadInt32(),Power=r.ReadInt32(),A=r.Point(),B=r.Point(),
                Move=r.Point(),Radius=r.ReadSingle(),Health=r.ReadInt32(),Silenced=r.ReadInt32(),Exposed=r.ReadInt32(),
                Target=r.ReadInt32(),Flipped=r.ReadBoolean(),Critical=r.ReadBoolean(),Sort=r.ReadByte()});
            var field=sim.Fields[^1];
            if(field.Kind is FieldKind.Crossing or FieldKind.Current)
                for(int n=r.ReadInt32();n>0;n--)field.Seen.Add(r.ReadInt32());
        }
        for(int i=r.ReadInt32();i>0;i--)
            sim.Shots.Add(new(){Kind=(ShotKind)r.ReadByte(),Source=(Slot)r.ReadByte(),Id=r.ReadInt32(),Owner=r.ReadInt32(),At=r.Point(),
                Velocity=r.Point(),Radius=r.ReadSingle(),Power=r.ReadInt32(),Child=r.ReadBoolean(),Critical=r.ReadBoolean(),Target=r.ReadInt32(),Start=r.ReadInt32(),End=r.ReadInt32(),Bounces=r.ReadByte()});
        for(int i=r.ReadInt32();i>0;i--)
            sim.Events.Add(new(r.ReadInt32(),(Spark)r.ReadByte(),r.ReadInt32(),r.ReadInt32(),
                r.Point(),r.Point(),r.ReadInt32(),(Slot)r.ReadByte(),r.ReadInt32()));
        int len=r.ReadInt32();
        var view=Decode<Overview>(data.AsSpan((int)ms.Position,len));
        var player=Decode<Personal>(data.AsSpan((int)ms.Position+len));
        ((Province)sim.Ground).Arena=view.Arena?.Mode??WarMode.Peace;
        ((Province)sim.Ground).LakePaths=view.Lake?.Water.Paths(sim.Now)??LakeWay.Dry;
        ((Province)sim.Ground).Doors=view.Arena?.Fort?.Open??Access.None;
        if(view.Lake?.Iria is {Active:true} song && sim.At(song.Actor) is {Kind:Kind.Iria} carp)
            carp.Invulnerable=song.Phase!=Tide.Gills;
        if(sim.At(player.Id)?.Kit==null)throw new InvalidDataException("Figur fehlt");
        return new(sim,view,player);
    }
}

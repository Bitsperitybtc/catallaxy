#nullable enable
using System;
using System.Linq;
using System.Text;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    sealed class Camp:IDisposable
    {
        public readonly Archive Record=new(":memory:");
        public readonly Realm World;
        public Camp(){World=new(Record);}
        public Player Add(Kind kind,V at,string? key=null)
        {
            var p=World.Enter(key??Identity(),kind.ToString(),kind);
            p.Body.At=p.Body.Prev=at;p.Data.WorldSkills=7;p.Data.Experience=720;p.Data.Learned=63;
            return p;
        }
        public void Steps(int n=1){for(int i=0;i<n;i++)World.Step();}
        public void Act(Player p,Verb v=Verb.None,long id=0,int index=0,string text="",V aim=default,V move=default)
        {
            World.Submit(p,new(new(move,aim,Number:p.Ack+1),new(v,id,index,aim,Text:text)));
            Steps();
        }
        public Offer Cast(Player p,int slot,V target=default,int id=0)
        {
            Act(p,Verb.Service,id,slot,aim:target);
            Test(p.Casting!=null,$"{p.Body.Kind} channel {slot} · {p.Hint}");
            Steps(p.Complete-World.Time);
            var offer=World.Offers.FirstOrDefault(x=>x.Owner==p.Body.Id && (int)x.Kind%3==slot);
            Test(offer!=null,$"create {slot} · {p.Hint}");
            return offer!;
        }
        public void Take(Player p,Offer o,int index=0)
        {
            Act(p,Verb.Inspect,o.Id);
            Test(p.Preview==o.Id,$"preview {o.Kind} · {p.Hint}");
            Act(p,Verb.Accept,o.Id,index);
            Test(p.Preview==0,"single use confirmation");
        }
        public void Dispose()=>Record.Dispose();
    }

    static void ChoirTest()
    {
        using var c=new Camp();
        var w=c.World;
        var conductor=c.Add(Kind.Sera,new(-3,1));
        var lead=c.Add(Kind.Kael,new(-2,1));
        var guest=c.Add(Kind.Kael,new(-2,2));
        var other=c.Add(Kind.Liora,new(-2,3));
        var music=c.Cast(conductor,1);
        Test(conductor.Part==0 && lead.Choir==0 && guest.Part==-1,"choir opt in");
        c.Steps(119);c.Act(lead,Verb.Voices,music.Id,2);
        Test(lead.Part==2 && lead.Beat%Realm.Bar==0 && lead.Beat>w.Time && lead.Beat-conductor.Beat==Realm.Bar,"late entry next bar");
        c.Act(guest,Verb.Emote,index:(int)Gesture.Sit);
        c.Act(other,Verb.Voices,music.Id,3);
        Test(other.Choir==0 && other.Gesture==Gesture.None,"voices bounded");
        for(int i=0;i<3;i++)
        {
            var p=new[]{lead,guest,other}[i];
            p.Body.Hp=260;
        }
        int first=w.Time;
        c.Steps(150);
        int delta=guest.Body.Hp-260;
        Test(guest.Body.Hp==lead.Body.Hp && delta>=480 && other.Body.Hp-260<180,"rest and singers equally healed");
        Console.WriteLine($"CHOIR t={first}..{w.Time} HP gained singer={lead.Body.Hp-260} seated={delta} nearby={other.Body.Hp-260} beat={lead.Beat}");
        c.Act(lead,Verb.Voices,index:-2);
        Test(lead.Part==-1 && lead.Gesture==Gesture.None && lead.Choir==0,"leave");
        c.Act(other,Verb.Voices,music.Id,1);
        c.Act(conductor,move:V.UnitX);
        Test(!w.Offers.Contains(music) && other.Choir==0 && other.Gesture==Gesture.None,"silence on departure");
        var gap=c.Cast(conductor,2);
        c.Act(lead,Verb.Inspect,gap.Id);c.Act(lead,Verb.Decline);
        Test(lead.Data.Blessing==0,"decline blessing");
        c.Take(lead,gap);Test(lead.Data.Blessing>w.Time,"blessing");
        lead.Body.Hp=0;lead.Body.LostAt=w.Time;
        c.Act(lead,Verb.Respawn,(int)Stone.Pines,1);
        Test(!lead.Body.Alive && lead.Data.Blessing>w.Time,"no unknown camps");
        lead.Data.Visited.Add(Stone.Pines);
        c.Act(lead,Verb.Respawn,(int)Stone.Pines,1);
        Test(lead.Body.At==Province.Place(Stone.Pines).At && lead.Data.Blessing==0,"blessing just once");

        guest.Body.Hp=0;guest.Body.LostAt=w.Time;guest.Body.Contact=w.Time;
        c.Act(conductor,Verb.Service,aim:guest.Body.At);
        Test(conductor.Casting==null,"cannot help until safe");
        c.Steps(300);
        var revival=c.Cast(conductor,0,guest.Body.At);
        c.Act(other,Verb.Accept,revival.Id);Test(!guest.Body.Alive,"third party cannot resurrect");
        c.Act(guest,Verb.Accept,revival.Id);Test(!guest.Body.Alive,"no automatic resurrection");
        c.Act(guest,Verb.Inspect,revival.Id);c.Act(guest,Verb.Decline);
        Test(!guest.Body.Alive,"decline revival");
        c.Act(guest,Verb.Inspect,revival.Id);conductor.Body.Contact=w.Time;c.Act(guest,Verb.Accept,revival.Id);
        Test(!guest.Body.Alive,"unsafe helper");
        c.Steps(300);c.Take(guest,revival);
        Test(guest.Body.Alive && guest.Body.Hp==guest.Body.MaxHp/2 && conductor.Body.Stats.Saves==1,"consensual revival");
        c.Act(guest,Verb.Accept,revival.Id);
        Test(conductor.Body.Stats.Saves==1,"no duplicate");
    }
    static void TrackerTest()
    {
        using var c=new Camp();
        var w=c.World;
        var anchor=new V(87,9);
        var a=c.Add(Kind.Liora,anchor);
        var b=c.Add(Kind.Kael,anchor+new V(-1,.11f));
        var rider=c.Add(Kind.Kael,anchor+new V(-1,.11f));
        var prey=w.PlaceBeast(Kind.Moss,new(96,12),true);
        prey.Patrol=new(4,-.23f);
        var scout=c.Cast(a,0);
        c.Take(b,scout);
        Test(scout.Trail.Count==17 && b.RouteHelp==scout.Id,"received patrol track");
        Test(scout.Target==prey.Id && V.Distance(scout.Trail[0],prey.At)<.24f,"first point matches");
        for(int i=1;i<=16;i++)
        {
            c.Steps(i==1?45:47);
            Test(V.Distance(scout.Trail[i],prey.At)<.085f,$"prediction {i} {scout.Trail[i]} {prey.At}");
        }
        var wind=c.Cast(a,2,anchor+V.UnitX*20);
        c.Take(b,wind);Test(b.Wind==wind.Id && rider.Wind==0,"voluntary wind");
        for(int i=0;i<82;i++)
        {
            foreach(var p in new[]{b,rider})w.Submit(p,new(new(V.UnitX,anchor,Number:p.Ack+1)));
            w.Step();
        }
        float spare=b.Body.At.X-rider.Body.At.X;
        Test(spare>1.82f && spare<2.33f,"travel bonus");
        Console.WriteLine($"WIND walking={rider.Body.At.X-anchor.X+1:F2} m aided={b.Body.At.X-anchor.X+1:F2} m");
        b.Body.Contact=w.Time;c.Steps();Test(b.Body.TravelBoost==1 && b.Wind==0,"first threat stops wind");
        var track=c.Cast(a,1);
        for(int i=0;i<80;i++)c.Act(a,move:i<40?V.UnitX:-V.UnitY);
        Test(track.Trail.Count>=7 && V.Distance(track.Trail[^1],a.Body.At)<1.33f,"recorded course, including turn");
        rider.Body.At=track.Trail[4];c.Take(rider,track);
        Test(rider.RouteHelp==track.Id,"late trail");
        a.Body.At=new V(32,0);c.Steps(10);
        Test(!w.Offers.Contains(track) && rider.RouteHelp==0,"no teleport trail");
        c.Act(rider,Verb.Inspect,wind.Id);rider.Body.At=new(21,3);c.Act(rider,Verb.Accept,wind.Id);
        Test(rider.Wind==0 && rider.Preview==0,"leave radius during confirmation");
    }
    static void GuildTest()
    {
        using var c=new Camp();
        var w=c.World;
        string key=Identity();
        var l=c.Add(Kind.Liora,default,key);
        var s=c.Add(Kind.Sera,new(1,1));
        var k=c.Add(Kind.Kael,new(2,1));
        var i=c.Add(Kind.Iven,new(0,1));
        var visitor=c.Add(Kind.Liora,new(1,0));
        c.Act(l,Verb.CreateGuild,text:"Flussgold");
        c.Act(s,Verb.CreateGuild,text:"flussgold");
        Test(s.Data.Guild=="" && w.Data.Guilds.Count==1,"guild uniqueness");
        c.Act(s,Verb.JoinGuild,text:"Flussgold");
        c.Act(s,Verb.Transfer,k.Body.Id);Test(w.Directory().Single().Head==l.Data.Id,"member cannot transfer");
        c.Act(l,Verb.Transfer,s.Body.Id);
        Test(w.Directory().Single().Head==s.Data.Id,"succession");
        c.Act(l,Verb.Chat,index:(int)Audience.Guild,text:"Weg zum Weidenkönig");
        Test(s.Posts.Count==1 && k.Posts.Count==0,"private guild text");
        var sent=Wire.Public(w,[]).Concat(Wire.Private(k)).ToArray();
        Test(sent.AsSpan().IndexOf(Encoding.UTF8.GetBytes("Weg zum"))<0,"wire does not leak guild message");
        foreach(var p in new[]{s,k,i,visitor})
        {
            c.Act(l,Verb.Invite,p.Body.Id);
            c.Act(p,Verb.Accept,-2,l.Body.Id);
        }
        Test(visitor.Group==-1 && s.Group==l.Group && s.Group>=0 && i.Group==k.Group,"party of four");
        c.Act(s,Verb.Chat,index:1,text:"Zusammen");
        c.Act(s,Verb.Chat,index:1,text:"Spammen");
        c.Act(l,Verb.Pin,aim:new V(8,3));
        Test(k.Posts.Count==1 && visitor.Posts.Count==0 && k.Markers.Count==1 && visitor.Markers.Count==0,"party pin and post cooldown");
        Test(Wire.Read(Wire.Public(w,[]).Concat(Wire.Private(s)).ToArray()).You.Markers.Count==1,"pin encoded");
        c.Steps(370);Test(k.Markers.Count==0,"pin expired");
        w.Leave(l);w.Save();var restored=new Realm(c.Record);
        var p2=restored.Enter(key,"",Kind.Liora);
        Test(p2.Data.Guild=="Flussgold" && restored.Directory().Single().Head==s.Data.Id && p2.Posts.Count==0,"guild persists, chat ephemeral");
        Console.WriteLine("GUILD 4 players, 1 bystander, 2 guild members, private channels and transferred leadership");
    }
    public static void Company()
    {
        int start=checks;
        ChoirTest();TrackerTest();GuildTest();
        foreach(var slot in new[]{Slot.W,Slot.D,Slot.F})
        {
            var t=new Trial(Kind.Sera,Branching(0,0,0));
            var friend=t.Sim.Spawn(Kind.Kael,1,new(9.5f,0));
            var origin=t.Hero.At;
            t.Press(slot,friend.At,friend.Id);
            Test(t.Hero.LastAttempt.Result==Outcome.NoTarget && t.Hero.At==origin &&
                t.Hero.Timers[(int)slot]==0,"no implicit self-cast, movement or cooldown at range");
        }
        Console.WriteLine($"OK  {checks-start} community checks");
    }
}

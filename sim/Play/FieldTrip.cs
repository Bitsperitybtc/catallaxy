#nullable enable
using System;
using System.Linq;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// Plays from the same public frame as the user. No path teleport, extra
// levels, combat modifiers or access to the other travellers' private saves.
public sealed class FieldTrip(int count=1)
{
    public int Stage {get;private set;}
    public int Since {get;private set;}
    public bool Done=>Stage==26;
    public Action<string>? Log;
    int wait,slot,read,called;
    const string guild="Schwalbennest";
    public int Deaths {get;private set;}
    public int Bestiary {get;private set;}
    public Message Decide(Snapshot frame)
    {
        if(Done)return default;
        var sim=frame.Sim;var p=frame.You;var me=frame.Me;var d=p.Data;
        int now=sim.Now;
        if(now<wait)return default;
        int age=now-Since;
        var people=frame.People.Players.Where(x=>!x.Bot).OrderBy(x=>x.Id).ToArray();
        var party=people.Select(x=>sim.Actors[x.Id]).ToArray();
        var self=people.First(x=>x.Id==me.Id);
        bool inParty=count>1;
        float z=count==1?0:(slot-1.5f)*.962f;
        bool leader=slot==0;
        bool calm=me.Free(now) && !me.InCombat(now);
        bool Proximity(float distance)=>party.All(x=>V.Distance(x.At,me.At)<distance);
        bool Slower(float gap)=>party.Any(x=>me.At.X-x.At.X>gap);
        Message Go(int stage)
        {
            Log?.Invoke($"t={now,5} {me.Name,-10} {Stage,2}→{stage,2}  {me.At.X:0.0} / {me.At.Y:0.0}   LP {me.Hp}   EP {d.Experience}   {p.Hint}");
            Stage=stage;Since=now;return default;
        }
        Message Ask(Verb verb,long id=0,int index=0,string text="",V aim=default,Loadout build=default)
        {wait=now+11;return new(default,new(verb,id,index,aim,build,text));}
        Message Move(V goal)=>new(new(goal-me.At,goal));
        Message Walk(V goal,int stage,float radius=.48f)=>V.Distance(me.At,goal)<radius?Go(stage):Move(goal);
        if(!me.Alive)
        {
            if(age>200){Deaths++;return Ask(Verb.Respawn);}
            return default;
        }
        if(Stage is >=6 and <=21)
        {
            Unit? prey=null;
            float best=15;
            foreach(var v in sim.Actors)
            {
                if(!v.Alive || !(v.Wild || v.Elite) || !sim.Sight(me,v))continue;
                bool hunt=party.Any(x=>x.Owns(v.Target) || x.Owns(v.Slayer) && v.InCombat(now)) ||
                    v.Kind==Kind.Otter && Stage==9 && v.At.Y>0 && v.At.X>40 ||
                    v.Kind==Kind.Moss && Stage==10 && v.At.Y>0 && v.At.X<58 ||
                    v.Kind==Kind.Willow && Stage==21;
                if(!hunt)continue;
                float r=V.Distance(me.At,v.At);
                if(r<best){best=r;prey=v;}
            }
            if(prey!=null)return new(Tactics.Fight(sim,me,prey,slot,learned:d.Learned));
            if(Slower(8) && Stage>6 && Stage<19)return default;
        }
        switch(Stage)
        {
            case 0:
                if(people.Length!=count || now<80)break;
                slot=Array.FindIndex(people,x=>x.Id==me.Id);
                return Go(inParty?1:6);
            case 1:
                if(d.Guild=="" && leader)return Ask(Verb.CreateGuild,text:guild);
                if(d.Guild=="" && frame.People.Guilds.Any(x=>x.Name==guild))return Ask(Verb.JoinGuild,text:guild);
                if(people.All(x=>x.Guild==guild))return Go(2);
                break;
            case 2:
                if(people.All(x=>x.Group==self.Group && x.Group>=0))return Go(3);
                if(leader && people.Skip(1).FirstOrDefault(x=>x.Group<0) is Presence who)
                    return Ask(Verb.Invite,who.Id);
                if(!leader && self.Group<0 && p.Inviter==party[0].Id)return Ask(Verb.Accept,-2,p.Inviter);
                break;
            case 3:
                if(p.Posts.Any(x=>x.To==Audience.Guild)){read++;return Go(4);}
                if(leader && age>24)return Ask(Verb.Chat,index:(int)Audience.Guild,text:"Wer kommt mit zum Weidenkönig?");
                break;
            case 4:
                if(p.Posts.Any(x=>x.To==Audience.Party)){read++;return Go(5);}
                if(slot==2 && age>36)return Ask(Verb.Chat,index:(int)Audience.Party,text:"Wir treffen uns am Ostufer.");
                break;
            case 5:
                if(age<79)break;
                if(read!=2)throw new InvalidOperationException("Missing messages");
                if(p.Markers.Count>0)return Go(6);
                if(slot==1 && age>93)return Ask(Verb.Pin,aim:new V(13,2));
                break;
            case 6:return Walk(new(26,z),7);
            case 7:return Walk(new(32.75f,1.93f+z*.65f),8,.31f);
            case 8:return Walk(new(39.1f,1.93f+z*.65f),9,.37f);
            case 9:return Walk(new(45,1.2f+z),10,1.1f);
            case 10:return Walk(new(55,1.29f+z),11,1.2f);
            case 11:return Walk(Province.OnRoad(68,z),12,.9f);
            case 12:
                if(!calm || !Proximity(7))break;
                if(d.Level<2)throw new InvalidOperationException("No mastery for first route");
                if(d.Learned==0)return Ask(Verb.Build,build:Mastery.Suggest((int)me.Kind%3,d.Budget));
                return Go(13);
            case 13:
                if(!Mastery.Missing(d,1))return Go(14);
                if(!calm)break;
                if(p.Trial==null)return Ask(Verb.Learn,index:1);
                if(V.Distance(p.Trial.At,me.At)>1.36f)return Move(p.Trial.At);
                return Ask(Verb.Emote,index:(int)Gesture.Wave,aim:p.Trial.At);
            case 14:return Walk(Province.OnRoad(68,z),15);
            case 15:
                if(age<45)break;
                return Go(16);
            case 16:return Walk(new(84,z),17,1.28f);
            case 17:return Walk(new(106,-1.8f+z),18,1.45f);
            case 18:return Walk(new(124,Province.Trail(129)+z),19);
            case 19:return Walk(new(136,Province.Trail(129)+z),20);
            case 20:
                if(V.Distance(me.At,new V(139,-6+z))>.71f)return Move(new(139,-6+z));
                if(party.All(x=>x.At.X>137))return Go(21);
                break;
            case 21:
                if(d.Bestiary.TryGetValue(Kind.Willow,out var record) && record.Kills>0)
                {Bestiary=d.Bestiary.Count;return Go(22);}
                return Move(Province.Willow);
            case 22:return Walk(new(148,-6+z),23,.42f);
            case 23:
                if(!calm || !Proximity(4.1f))break;
                if(party.All(x=>x.Kind!=Kind.Iven))return Go(26);
                if(frame.People.Offers.Any(x=>x.Kind==Service.Portal))return Go(24);
                if(me.Kind==Kind.Iven && p.Casting==null && called<now)
                {called=now+130;return Ask(Verb.Service);}
                break;
            case 24:
                if(me.At.X<20)return Go(25);
                if(frame.People.Offers.FirstOrDefault(x=>x.Kind==Service.Portal) is Offer portal)
                {
                    if(!portal.Near(me.At))return Move(portal.At);
                    if(p.Preview!=portal.Id)return Ask(Verb.Inspect,portal.Id);
                    if(now-wait>38)return Ask(Verb.Accept,portal.Id);
                }
                break;
            case 25:
                if(age>65 && party.All(x=>x.At.X<20))return Go(26);
                break;
        }
        return default;
    }
}

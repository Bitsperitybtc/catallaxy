#nullable enable
using System;
using System.Linq;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// A public-input walkthrough, shared between a fast regression and the actual
// visible clients. No access to Realm, storage, hidden rewards or clock setters.
public sealed class FirstEvening(bool paired=false,bool shrine=false)
{
    public int Stage {get;private set;}
    public int Started {get;private set;}
    public bool Done=>Stage==42;
    public Action<string>? Log;
    int entered,quiet;
    public bool Refused,UsedSharp,SawGuide;
    public int Distance,Splits;
    public int[] Hits=new int[4];
    public Message Decide(Snapshot frame)
    {
        var sim=frame.Sim;
        var me=frame.Me;
        var p=frame.You;
        var data=p.Data;
        int now=sim.Now;
        if(Started==0)Started=now;
        if(Done)return default;
        bool kael=me.Kind==Kind.Kael;
        bool receive=!paired || !kael;
        var company=frame.People.Players.FirstOrDefault(b=>b.Id!=me.Id && b.Bot!=paired);
        Unit? other=company==null?null:sim.At(company.Id);
        float side=!paired?0:kael?1.31f:-1.31f;
        bool peace=me.Alive && !me.InCombat(now) && me.Free(now);
        int age=now-entered;
        foreach(var flash in sim.Events)
        {
            if(flash.Spark==Spark.Chain && flash.Slot==Slot.Basic && flash.Actor==me.Id)Splits++;
            if(flash.Spark==Spark.Contact && flash.Actor==me.Id && sim.At(flash.Target) is Unit foe)
            {
                if(foe.Kind==Kind.Moss)Hits[0]++;
                if(foe.Kind==Kind.Otter)Hits[1]++;
                if(foe.Kind==Kind.Root)Hits[2]++;
                if(foe.Kind==Kind.Willow)Hits[3]++;
            }
        }
        void Go(int n)
        {
            Log?.Invoke($"{now,6} {me.Name,-13} {Stage,2}→{n,-2}  {me.At.X,6:0.0} {me.At.Y,6:0.0} · HP {me.Hp,4} · EP {data.Experience,3} · {p.Hint}");
            Stage=n;entered=now;
        }
        Message Move(V to)
        {
            var dir=to-me.At;
            return new(new(dir,to));
        }
        Message Walk(V to,int n,float r=.63f)
        {
            if(V.Distance(me.At,to)>r)return Move(to);
            Go(n);return default;
        }
        Message Ask(Verb verb,long id=0,int index=0,V aim=default,Loadout build=default)
        {
            quiet=now+11;
            return new(default,new(verb,id,index,aim,build));
        }
        Offer? OfferFor(Service kind)=>frame.People.Offers.FirstOrDefault(o=>o.Kind==kind && o.End>now && o.Places>0);
        Message Use(Offer offer,int next,bool reject=false)
        {
            if(!offer.Near(me.At))return Move(offer.At);
            if(!peace)return default;
            if(p.Preview!=offer.Id)return Ask(Verb.Inspect,offer.Id);
            if(now-quiet<16)return default;
            Go(next);
            if(reject){Refused=true;return Ask(Verb.Decline);}
            return Ask(Verb.Accept,offer.Id);
        }
        Message Learn(int slot,int next)
        {
            if(!Mastery.Missing(data,slot) || !Mastery.CanStudy(data,slot)){Go(next);return default;}
            if(!peace)return default;
            if(p.Trial==null)return Ask(Verb.Learn,index:slot);
            if(slot==2)return Ask(Verb.Pin,aim:p.Trial.At);
            if(V.Distance(p.Trial.At,me.At)>1.65f)return Move(p.Trial.At);
            return Ask(Verb.Emote,index:(int)Gesture.Wave,aim:p.Trial.At);
        }

        if(!me.Alive)return age>140?Ask(Verb.Respawn):default;
        if(now<quiet)return default;
        if(Stage is >4 and <32)
        {
            Unit? target=null;
            float best=16;
            foreach(var u in sim.Actors)
            {
                if(!u.Alive || !(u.Wild || u.Elite) || !sim.Sight(me,u))continue;
                float dst=V.Distance(me.At,u.At);
                if(dst>best)continue;
                if(!me.Owns(u.Target) && (other==null || !other.Owns(u.Target)) &&
                    !(Stage==30 && u.Kind==Kind.Willow) && !(me.Owns(u.Slayer) && u.InCombat(now)))continue;
                best=dst;target=u;
            }
            if(target!=null)
            {
                if(target.Kind==Kind.Moss && me.Split && sim.Actors.Count(a=>a.Wild && a.Target==me.Id)>1 && best<me.Kit!.Reach-.29f)
                    return new(new(default,target.At,Attack:true,Selected:target.Id));
                return new(Tactics.Fight(sim,me,target,kael?1:0,learned:data.Learned));
            }
        }
        if(other==null && Stage is >0 and <40 && !(shrine && Stage>=27))return default;
        switch(Stage)
        {
            case 0:
                if(other!=null && now-Started>95)Go(1);
                break;
            case 1:
                if(OfferFor(Service.Sharpen)!=null){Go(2);break;}
                if(kael && p.Casting==null && peace)return Ask(Verb.Service);
                break;
            case 2:
                if(!receive){if(other!.Split)Go(4);break;}
                if(OfferFor(Service.Sharpen) is Offer edge)return Use(edge,3);
                break;
            case 3:
                if(me.Split){UsedSharp=true;Go(4);}else if(age>27)Go(2);
                break;
            case 4:
                if(!paired || company!.Group>=0){Go(5);break;}
                if(kael && age%49<4)return Ask(Verb.Invite,other!.Id);
                if(p.Inviter==other!.Id)return Ask(Verb.Accept,-2,p.Inviter);
                break;
            case 5:return Walk(new(27,side*.61f),6);
            case 6:return Walk(new(32.7f,1.93f+side*.68f),7,.32f);
            case 7:return Walk(new(39.1f,1.93f+side*.71f),8,.36f);
            case 8:return Walk(new(52,1.33f+side),9,1.18f);
            case 9:return Walk(Province.OnRoad(68,side),10,1.03f);
            case 10:
                if(!peace)break;
                if(data.Level<2)return Walk(new(82,.3f+side),11);
                Go(12);break;
            case 11:return Walk(Province.OnRoad(68,side),10);
            case 12:
                if(data.Learned==0)return Ask(Verb.Build,build:Mastery.Suggest(kael?0:1,data.Budget));
                Go(13);break;
            case 13:return Learn(1,14);
            case 14:return Walk(Province.OnRoad(68,side*.84f),15,.41f);
            case 15:
                if(kael && OfferFor(Service.Guide)==null && p.Casting==null)return Ask(Verb.Service,index:1);
                if(!paired && !kael){Go(17);break;}
                if(OfferFor(Service.Guide) is Offer offer)
                {
                    if(!kael){SawGuide=true;return Use(offer,17);}
                    if(offer.Places<99){SawGuide=true;Go(17);}
                }
                break;
            case 17:
                if(!kael && paired && other!.At.X-me.At.X<6 && age<130)break;
                return Walk(new(84,.007f+side),18,2.1f);
            case 18:
                if(!peace)break;
                if(data.Level>=3 && Mastery.Missing(data,2))Go(19);else Go(22);
                break;
            case 19:return Walk(Province.OnRoad(68,side),20,1);
            case 20:return Learn(2,21);
            case 21:
                if(data.Build.Points<data.Budget)return Ask(Verb.Build,build:Mastery.Suggest(kael?0:1,data.Budget));
                Go(22);break;
            case 22:return Walk(new(105,-1.7f+side),23,1.4f);
            case 23:return Walk(new(120,1.79f+side),24);
            case 24:return Walk(new(124,Province.Trail(129)+side),25);
            case 25:return Walk(new(136,Province.Trail(129)+side),26);
            case 26:return Walk(new(139,-6+side),shrine?27:30);
            case 27:return Walk(new(139,-18+side),28);
            case 28:return Walk(Province.Place(Stone.Shrine).At+V.UnitY*side,29);
            case 29:
                if(data.Visited.Contains(Stone.Shrine) && data.Home==Stone.Shrine)Go(42);
                break;
            case 30:
                if(data.Bestiary.TryGetValue(Kind.Willow,out var record) && record.Kills>0)Go(31);
                else return Move(Province.Willow);
                break;
            case 31:return Walk(new(148,-6+side),32,.92f);
            case 32:
                if(!peace)break;
                if(OfferFor(Service.Portal)!=null){Go(33);break;}
                if(!kael && p.Casting==null && V.Distance(other!.At,me.At)<3.75f)return Ask(Verb.Service);
                if(!paired && kael && age>550 && age%119<5)return Ask(Verb.Helper,index:0);
                break;
            case 33:
                if(kael && OfferFor(Service.Portal) is Offer gate)return Use(gate,34,true);
                if(!kael && other!.At.X<12 && OfferFor(Service.Portal) is Offer home)return Use(home,36);
                break;
            case 34:
                if(p.Preview==0 && age>31 && me.At.X>130)Go(35);
                break;
            case 35:
                if(OfferFor(Service.Portal) is Offer again)return Use(again,36);
                break;
            case 36:
                if(me.At.X<4 && (!paired || other!.At.X<4))Go(40);
                else if(age>74 && me.At.X>130)Go(kael?35:33);
                break;
            case 40:
                if(age>111 && data.Home==Stone.Town)Go(42);
                break;
        }
        return default;
    }
}

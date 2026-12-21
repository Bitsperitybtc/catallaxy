#nullable enable
using System;
using System.Linq;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// Long-form solo walk driven entirely from the client view. The actor starts
// with an empty book, rests and learns on the road, and rides home by rail.
public sealed class Trek
{
    static readonly Stone[] camps=[Stone.Meadow,Stone.Pines,Stone.Quarry,Stone.Ridge];
    public int Stage {get;private set;}
    public int Deaths {get;private set;}
    public bool Done=>Stage>=7;
    public Action<string>? Log;
    int wait,rest,retry,stamp;
    bool down;
    float maximum;
    int lastPrey=-1;
    public Message Decide(Snapshot frame)
    {
        if(Done)return default;
        var me=frame.Me;var sim=frame.Sim;var p=frame.You;var d=p.Data;
        int now=sim.Now;
        if(now<wait || now<70)return default;
        void Note(string label)=>Log?.Invoke($"t={now,5} {me.At.X,6:0.0}/{me.At.Y,5:0.0}  LP {me.Hp,4}  EP {d.Experience,3}  {d.Home,-7}  {label}");
        Message Ask(Verb verb,long id=0,int index=0,Loadout build=default)
        {wait=now+11;return new(default,new(verb,id,index,Build:build));}
        Message Go(int next)
        {Note("Etappe "+Stage+" → "+next);Stage=next;stamp=now;return default;}
        Message Walk(V target)=>new(new(target-me.At,target));
        if(!me.Alive)
        {
            if(!down){down=true;Deaths++;Note("Gefallen");retry=now+87;}
            if(now>=retry)return Ask(Verb.Respawn);
            return default;
        }
        down=false;
        if(Stage>=4)
        {
            var stop=Province.Stop(Site.Rail);
            if(me.At.X<10)
            {
                if(Stage<6)return Go(6);
                if(me.At.X< -4.43f)return Walk(new(-3.9f,10));
                if(V.Distance(me.At,default)>.89f)return Walk(default);
                if(now-stamp>205 && d.Home==Stone.Town)return Go(7);
                return default;
            }
            if(!stop.Close(me.At))return Walk(stop.At);
            if(!me.Free(now) || me.InCombat(now))return default;
            if(p.Preview!=stop.Preview)return Ask(Verb.Visit,stop.Preview);
            if(Stage==4)return Go(5);
            if(now-stamp>74)return Ask(Verb.Accept,stop.Preview);
            return default;
        }
        Unit? prey=null;
        float best=15;
        foreach(var v in sim.Actors)
        {
            if(!v.Alive || !(v.Wild || v.Elite) || !sim.Sight(me,v))continue;
            if(!me.Owns(v.Target) && !(me.Owns(v.Slayer) && v.InCombat(now)))continue;
            float radius=V.Distance(me.At,v.At);
            if(radius>=best)continue;
            prey=v;best=radius;
        }
        if(prey!=null)
        {
            if(prey.Id!=lastPrey){Note(prey.Name);lastPrey=prey.Id;}
            rest=0;
            return new(Tactics.Fight(sim,me,prey,learned:d.Learned));
        }
        if(lastPrey>=0){lastPrey=-1;Note("Weiter");}
        var place=Province.Place(camps[Stage]);
        if(V.Distance(place.At,me.At)<1.76f)
        {
            if(!me.Free(now) || me.InCombat(now) || d.Home!=place.Id)return default;
            if(me.Build.Points<d.Budget)
                return Ask(Verb.Build,build:Mastery.Suggest((int)me.Kind%3,d.Budget));
            if(rest==0){rest=now+77;return Ask(Verb.Emote,index:(int)Gesture.Sit);}
            if(rest>now || me.Hp<me.MaxHp)return default;
            rest=0;
            return Go(Stage+1);
        }
        if(me.At.X>maximum+70){maximum=me.At.X;Note("Weg");}
        if(me.Hp<me.MaxHp*.54f || rest>0)
        {
            if(me.InCombat(now))return default;
            if(rest==0){rest=now+38;return Ask(Verb.Emote,index:(int)Gesture.Sit);}
            if(me.Hp<me.MaxHp)return default;
            rest=0;
        }
        var goal=place.At.X-me.At.X<4.2f?place.At:Province.RoadTarget(me.At,1);
        // Return to the road after fighting on the slopes. Keep a shoulder
        // clear of any boulder on that line.
        foreach(var rock in Province.Outcrops)
        {
            if(Abs(rock.X-me.At.X)>6)continue;
            if(Battle.LineDistance(rock,me.At,goal)>1.63f)continue;
            var from=me.At-rock;
            var side=Battle.Side(Battle.Normal(from,V.UnitX));
            if(side.X<0)side=-side;
            goal=rock+Battle.Normal(from,side)*1.96f+side*2.36f;
            break;
        }
        return Walk(goal);
    }
}

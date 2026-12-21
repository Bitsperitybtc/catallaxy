#nullable enable
using System;
using System.Linq;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public sealed class BellRun(int people=1)
{
    public int Stage {get;private set;}
    public int Failures {get;private set;}
    public int PhaseMask {get;private set;}
    public bool Done=>Stage==4;
    public Action<string>? Log;
    int delay,since,last=-1,ready,seat;
    public Message Decide(Snapshot scene)
    {
        if(Done)return default;
        var sim=scene.Sim;var p=scene.You;var me=scene.Me;
        int now=sim.Now;
        if(now<delay)return default;
        var view=scene.People.Furnace;
        var crowd=scene.People.Players.Where(x=>!x.Bot && (me.At.Y<120 || view==null || view.Actors.Contains(x.Id))).OrderBy(x=>x.Id).ToArray();
        Message Ask(Verb verb,long id=0,int index=0)
        {delay=now+10;return new(default,new(verb,id,index));}
        Message HandleNow(Handle h)=>Ask(Verb.Operate,view!.Id,(int)h);
        Message Go(int next){Stage=next;since=now;return default;}
        Message Walk(V where,float radius=.48f)=>V.Distance(me.At,where)<radius?default:new(new(Avoid(sim,me,where),where));
        bool leader=seat==0;
        var station=Province.Stop(Site.Lift);
        if(Stage==0)
        {
            if(crowd.Length<people)return default;
            seat=Array.FindIndex(crowd,x=>x.Id==me.Id);
            if(people>1 && !crowd.All(x=>x.Group==crowd[0].Group && x.Group>=0))
            {
                if(seat==0)
                {
                    if(crowd.Skip(1).FirstOrDefault(x=>x.Group<0) is Presence other)return Ask(Verb.Invite,other.Id);
                }
                else if(p.Inviter==crowd[0].Id)return Ask(Verb.Accept,-2,p.Inviter);
                return default;
            }
            return Go(1);
        }
        if(Stage==1)
        {
            if(me.At.Y>120)return Go(2);
            if(!station.Close(me.At))return Walk(station.At);
            if(!leader && view==null)return default;
            if(p.Preview!=station.Preview)return Ask(Verb.Visit,station.Preview);
            if(now-since<44)return default;
            return Ask(Verb.Accept,station.Preview);
        }
        if(Stage==3)
        {
            if(me.At.Y<120)
            {
                if(now-since>90)return Go(4);
                return default;
            }
            if(view!=null)return HandleNow(Handle.Exit);
            return default;
        }
        if(view==null || view.Phase==BellPhase.Entry && view.Actors.Length<people)return default;
        if(last!=(int)view.Phase)
        {
            last=(int)view.Phase;PhaseMask|=1<<last;ready=now;
            Log?.Invoke($"t={now,5} {me.Name,-9} {view.Phase,-9} {me.At.X,5:0.0}/{me.At.Y:0.0}  LP {me.Hp,4}  boss {sim.Actors[view.Boss].Hp}  waves {view.Waves}  valves {view.Count}/{view.Required} clean={view.Clean}");
            if(view.Phase==BellPhase.Wipe)Failures++;
        }
        if(view.Phase==BellPhase.Won)
        {
            if(now-ready>120)return Go(3);
            return default;
        }
        if(view.Phase==BellPhase.Wipe)return leader && now-ready>=132?HandleNow(Handle.Encore):default;
        if(!me.Alive)return view.Phase==BellPhase.Entry?Ask(Verb.Respawn):default;
        var boss=sim.Actors[view.Boss];
        if(view.Phase==BellPhase.Entry)
        {
            var lizard=sim.Actors.Where(v=>v.Kind==Kind.Newt && v.Alive).OrderBy(v=>V.Distance(me.At,v.At)).FirstOrDefault();
            if(lizard==null)return default;
            if(FireStep(sim,me) is V move)return Walk(move);
            if(lizard.Target<0 && V.Distance(me.At,lizard.At)>6)return Walk(lizard.At+V.UnitY*seat*.29f);
            var strike=lizard.Action;
            if(!strike.Ready && !strike.Landed && Battle.LineDistance(me.At,strike.Origin,strike.Goal)<1.52f)
                return Walk(me.At+Battle.Side(strike.Direction)*2);
            return new(Tactics.Fight(sim,me,lizard,seat,learned:p.Data.Learned));
        }
        if(view.Phase==BellPhase.Ready)
        {
            var mark=Foundry.Threshold+V.UnitY*seat*.57f;
            if(V.DistanceSquared(me.At,mark)>1.1f)return Walk(mark);
            if(me.InCombat(now) || me.Hp<me.MaxHp*.93f)
            {
                if(!me.InCombat(now) && crowd[seat].Gesture!=Gesture.Sit)return Ask(Verb.Emote,index:(int)Gesture.Sit);
                return default;
            }
            if(leader && crowd.All(x=>V.Distance(sim.Actors[x.Id].At,mark)<6 && sim.Actors[x.Id].Hp>=sim.Actors[x.Id].MaxHp*.86f))
                return HandleNow(Handle.Begin);
            return default;
        }
        var mallet=boss.Action;
        if(mallet.Slot==Slot.Q && !mallet.Landed && V.Distance(mallet.Goal,me.At)<2.78f)
            return Walk(me.At+Battle.Side(mallet.Direction)*((seat&1)==0?3.2f:-3.2f));
        if(view.TurnedBy==me.Id)return default;
        if(view.Phase==BellPhase.Waves)
        {
            var wave=sim.Fields.LastOrDefault(x=>x.Kind==FieldKind.Harmonic);
            if(wave!=null)return Walk(Foundry.Anvil+wave.B*(5.3f+seat*.56f));
            return Walk(Foundry.Anvil-new V(6,0));
        }
        if(Foundry.NeedsValve(view.Phase))
        {
            V target=Foundry.Valve(view.Valve);
            bool mine=view.Count%people==seat || !sim.Actors[crowd[view.Count%people].Id].Alive;
            if(view.Phase==BellPhase.Storm && mine)
            {
                // A wave can be avoided via the currently safe side or by
                // crossing the thin ring during a normal dodge.
                foreach(var f in sim.Fields)
                {
                    if(f.Kind!=FieldKind.Harmonic || !f.Active(now))continue;
                    float gap=V.Distance(me.At,f.A)-f.Radius;
                    if(gap is >.61f and <1.65f && !Battle.ThroughGap(f,me.At) && me.Timers[(int)Slot.Dodge]<=now)
                        return new(new(f.A-me.At,target,Slot.Dodge));
                }
            }
            if(!mine && people>1)return Walk(Foundry.Valve((seat&1)^(view.Count%2^view.Valve))+V.UnitX*(seat*.32f));
            if(!Foundry.Turnable(view.Valve,me.At))return Walk(target);
            if(view.LockedUntil>now || view.TurnedBy>=0 || !me.Free(now))return default;
            return HandleNow(view.Valve==0?Handle.Copper:Handle.Jade);
        }
        if(FireStep(sim,me) is V goal)return Walk(goal);
        var duel=Tactics.Fight(sim,me,boss,seat,learned:p.Data.Learned);
        if(duel.Move!=default && duel.Cast==Slot.None)
            duel=duel with {Move=Avoid(sim,me,me.At+Battle.Normal(duel.Move,me.Face)*3)};
        return new(duel);
    }

    // Find a walkable tangent around each visible patch of hot floor.
    // The pilot never teleports and receives the same collision data as VFX.
    static V Avoid(Battle sim,Unit me,V target)
    {
        V dir=Battle.Normal(target-me.At,me.Face);
        float len=Min(V.Distance(me.At,target),3.7f);
        foreach(var f in sim.Fields)
        {
            if(f.Kind!=FieldKind.Flame || f.End<=sim.Now || f.Radius<1)continue;
            float radius=f.Radius+.26f,range=V.Distance(me.At,f.A);
            if(range<radius || Battle.LineDistance(f.A,me.At,me.At+dir*len)>radius)continue;
            V mid=Battle.Normal(f.A-me.At,dir);
            V edge=Battle.Side(mid);
            float angle=Asin(Min(1,radius/range))+.069f;
            dir=Battle.Rotate(mid,V.Dot(edge,dir)<0?-angle:angle);
        }
        return dir;
    }
    static V? FireStep(Battle sim,Unit me)
    {
        foreach(var f in sim.Fields)
        {
            if(f.Kind!=FieldKind.Flame || Foundry.Wet(me.At) || V.Distance(me.At,f.A)>f.Radius+.28f)continue;
            var away=Battle.Normal(me.At-f.A,V.UnitX);
            return me.At+away*1.6f;
        }
        return null;
    }
}

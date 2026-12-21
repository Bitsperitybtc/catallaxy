#nullable enable
using System;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// Public objectives and delayed observations only. A network client and a
// substitute in a vacant seat use the very same orders.
public enum Strategy:byte { Split,Bridge,Wheels }
public enum Objective:byte { Escort,Winch,Tower,Bell,Order }
public readonly record struct Mission(Objective Job,V Center,float Radius,int Lane=-1)
{
    public int Lever=>Job==Objective.Winch?Lane:Job==Objective.Bell?2:-1;
}

public sealed class SiegePilot
{
    readonly Rival fighter;
    readonly Strategy opening;
    readonly int startLane;
    int refresh=-1,rest,issued=-1,observed=-1;
    V oldGoal,walk;
    Access routes;
    public Mission Task {get;private set;}
    public SiegePilot(Rival mind,Strategy strategy,int lane)
    {
        fighter=mind;opening=strategy;startLane=lane&1;
    }
    public SiegePilot(int seed,Approach style,Strategy strategy,int lane):this(new Rival(seed,style),strategy,lane){}
    public static Mission Assign(SiegeView fort,int elapsed,int seat,bool red,Strategy strategy,int start)
    {
        int team=red?War.West:War.East;
        int squad=fort.Small?seat:seat/4;
        int cycle=elapsed/(60*42);
        bool ordered=cycle%3!=2;
        int group=(squad+4-(ordered?0:1))%4;
        if(fort.Open==Access.None)
        {
            bool bridge=strategy switch
            {
                Strategy.Bridge=>ordered || group<2,
                Strategy.Wheels=>!ordered && group<2,
                _=>group<2
            };
            int wing=(group+start)%2;
            if(!red)
            {
                if(fort.Ram>Siege.Run*.22f && fort.Push>=4 && fort.Turned==0 && group<3)bridge=true;
                if(fort.Ram>Siege.Run*.68f && fort.Push>=3)bridge=true;
                if(fort.Turned>0 && group==1)bridge=false;
            }
            if(!bridge && red && fort.Latched(wing))wing=1-wing;
            if(!bridge)return new(Objective.Winch,Siege.Target(wing),1.2f,wing);
            return new(Objective.Escort,Siege.Cart(fort.Ram),2.88f);
        }
        int lane=(start+squad%2)%2;
        bool claimed=fort.Held(War.West);
        if(red)
        {
            if(!claimed)
            {
                bool northBusy=fort.North.Change>=Siege.Claim/3;
                bool southBusy=fort.South.Change>=Siege.Claim/3;
                if(northBusy!=southBusy && group<2)lane=northBusy?0:1;
                else if(group==0)lane=(start+cycle)%2;
            }
            else
            {
                if(squad>=1)return new(Objective.Bell,Siege.Target(2),2.13f);
                if(fort.Tower(lane).Owner!=team)lane=1-lane;
            }
        }
        else
        {
            if(squad==0 || squad==2 || claimed && (fort.Small || fort.Bell!=null || seat%4==0) && squad==3)
                return new(Objective.Bell,fort.Bell?.At??Siege.Target(2)-V.UnitX*4,2.38f);
            lane=squad==1?0:1;
            if(claimed && fort.Tower(lane).Owner==team)lane=1-lane;
        }
        return new(Objective.Tower,Siege.Tower(lane),2.6f,lane);
    }

    static V Spread(Mission duty,Unit me,int seat)
    {
        int sign=me.Side==War.West?-1:1;
        V offset=new((seat%2==0?-.7f:.72f)*sign,(seat%4-1.5f)*1.02f);
        if(duty.Job==Objective.Winch || duty.Job==Objective.Bell)offset*=.65f;
        else if(duty.Job==Objective.Escort)offset.X+=sign*.88f;
        return duty.Center+offset;
    }

    // Do not grab the rope again as soon as the previous hand is stunned.
    // Count only nearby, visible fighters. Protect a clearer opening while
    // there's time. The last minute is for attempts under pressure.
    int holdUntil;
    bool ReadyToRing(Battle sim,Unit me,SiegeView fort,int start)
    {
        if(fort.Bell!=null)return false;
        int left=(fort.Small?Siege.PracticeLimit:Siege.Limit)-(sim.Now-start);
        if(left<60*60)return true;
        if(sim.Now<holdUntil)return false;
        int friends=0,foes=0;
        foreach(var v in sim.Actors)
        {
            if(!v.Player || me==v || !v.Alive || !Siege.Close(me.At,v.At,9.43f) || !sim.Sight(me,v))continue;
            if(v.Side==me.Side)friends++;else foes++;
        }
        if(foes==0)return true;
        return me.Hp*5>me.MaxHp*2 && friends>=foes;
    }
    public Message Decide(Battle sim,Unit me,int seat,long match,int start,SiegeView state,V? rally=null)
    {
        int now=sim.Now;
        Message Wait(Request request=default)=>new(new(default,me.At,Number:now+1),request);
        if(!me.Alive || now+1<start)
        {
            if(!me.Alive)fighter.Next(sim,me);
            refresh=-1;observed=-1;
            return Wait();
        }
        bool red=me.Side==War.West;
        Task=Assign(state,now+1-start,seat,red,opening,startLane);
        fighter.Priority=-1;
        if(!red)
        {
            if(state.Bell is {} bell)fighter.Priority=bell.Id;
            else if(Task.Job==Objective.Winch && state.Work(Task.Lane) is {Team:War.West} turn)fighter.Priority=turn.Id;
        }
        if(rally is V point)
        {
            int target=Siege.Near(point);
            if(target>=0)Task=new(target==2?Objective.Bell:Objective.Winch,Siege.Target(target),1.5f,target);
            else if((state.Open&Access.Gate)==0 && Siege.Close(point,Siege.Cart(state.Ram),Siege.Reach))
                Task=new(Objective.Escort,Siege.Cart(state.Ram),2.88f);
            else Task=new(Objective.Order,point,2);
        }
        for(int i=0;i<3;i++)
            if(state.Work(i)?.Id==me.Id)
            {
                observed=i;refresh=-1;
                return Wait();
            }
        if(state.Bell!=null)holdUntil=now+221;
        if(observed>=0){rest=now+39;observed=-1;}
        int key=Task.Lever;
        if(key>=0 && Siege.CanTurn(key,me.Side,state.Open,state.Turned,state.Held(War.West)) &&
           state.Work(key)==null && Siege.Close(me.At,Siege.Target(key),Siege.Handle-.36f) &&
           now>=rest && me.Stunned<=now && me.Rooted<=now && me.DrawFrom<=0 && me.Action.Ready && me.Queue==null &&
           (key!=2 || ReadyToRing(sim,me,state,start)))
        {
            if(now-issued<12 || me.LastMove!=default)return Wait();
            issued=now;
            return Wait(new(Verb.SiegeUse,match,key));
        }
        var goal=Spread(Task,me,seat);
        if(!Citadel.Floor(goal-War.Center,state.Open))goal=Task.Center;
        if(now>=refresh || routes!=state.Open || !Siege.Close(goal,oldGoal,1.08f) || Siege.Close(me.At,walk,.68f))
        {
            routes=state.Open;oldGoal=goal;refresh=now+19+seat%5;
            if(!CourtPath.Next(me.At,goal,routes,out walk))
                walk=me.At;
        }
        bool passing=!Siege.Close(goal,walk,1.17f);
        var targetPoint=new TaskPoint(walk,passing?.64f:Task.Radius,
            passing || !Siege.Close(me.At,Task.Center,Task.Job==Objective.Bell?6.58f:4.79f));
        Order input=fighter.Next(sim,me,targetPoint);
        // Rendezvous tolerance suits the final objective. At a narrow
        // gate, finish the last half metre to the next visible corner too.
        if(passing && !input.HasAction && fighter.LastTarget<0 && fighter.Passage==0 &&
           me.Rooted<=now && me.Stunned<=now && (walk-me.At).LengthSquared()>.035f)
            input=input with {Move=walk-me.At,Aim=walk};
        if(!red && state.Open!=Access.None && me.At.X<-11 && Task.Center.X>0 && me.Rooted<=now)
            return new(new(walk-me.At,walk,Number:now+1));
        if(fighter.Passage>0)return new(input,new(Verb.Use,fighter.Passage));
        return new(input);
    }
}

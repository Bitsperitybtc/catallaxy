#nullable enable
using System;
using System.Linq;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// A real client can follow this route without inspecting the server. It
// only reads the ordinary snapshot, uses click paths and sends player orders.
public sealed class LakeWalk(int visitors=1,int seat=0,bool stumble=false,bool takeFish=true,bool basic=false,bool inVault=false)
{
    public int Stage {get;private set;}=inVault?26:0;
    public int Mask {get;private set;}
    public int Rings {get;private set;}
    public int Wipes {get;private set;}
    public bool Done=>Stage==33;
    public Action<string>? Log;
    int wait,stamp,retry,stuck;
    bool missed;
    Tide phase;
    V old,goal;
    readonly ClickRoute path=new();
    public Message Decide(Snapshot frame)
    {
        if(Done)return default;
        var sim=frame.Sim;var p=frame.You;var u=frame.Me;int tick=sim.Now;
        if(tick<wait)return default;
        var view=frame.People.Lake;
        var map=(Province)sim.Ground;
        Message Repeat(Request request){wait=tick+9;return new(default,request);}
        Message Use(LakeKey k)=>Repeat(Lake.Touch(k,view));
        Message Next(int stage,int pause=0)
        {
            Stage=stage;stamp=tick;wait=tick+pause;
            goal=default;stuck=0;path.Clear();
            if(Log!=null)Log($"{tick,5} {u.Name,-8} {Stage,2} {Lake.Plan(u.At),20} hp={u.Hp}");
            return default;
        }
        Message Walk(V dest)
        {
            if(goal!=dest || path.Steps.Count==0 || stuck>18)
            {
                stuck=0;
                if(!path.Plan(map,u,dest) || path.Adjusted)
                    throw new InvalidOperationException($"unreachable {Stage} {Lake.Plan(u.At)} -> {Lake.Plan(dest)} [{map.LakePaths}]");
                goal=dest;
            }
            if(V.DistanceSquared(u.At,old)<.00001f)stuck++;else stuck=0;
            old=u.At;V q=path.Turn(map,u);
            return new(new(q-u.At,q));
        }
        Message Go(V dest,int next,float near=.43f,int pause=0)=>
            V.Distance(u.At,dest)<near?Next(next,pause):Walk(dest);
        Message StepToward(V point,float stop=.29f)=>V.Distance(point,u.At)<stop?default:new(new(point-u.At,point));
        Message Bowl(int side,int next)
        {
            if(view!.Filled(side)>0)return Next(next,31);
            V center=Lake.Cup(side);var bowl=view.Wing(side);
            if(!bowl.Moving)
            {
                if(bowl.Missed>0 && !missed){missed=true;return Next(Stage,55);}
                if(V.Distance(u.At,center)>1.15f)return Walk(center);
                if(tick-stamp<32)return default;
                return Use(side==0?LakeKey.Lotus:LakeKey.Porcelain);
            }
            if(side==0 && stumble && !missed && seat==0)return default;
            var n=Lake.Answer(side,bowl);
            if(tick-bowl.Begin<24)return default;
            V move=side==0?center+new V(bowl.Beat==0?-8.66f:-1.64f,.9f):n.Lead(u.At);
            return StepToward(move);
        }
        if(!u.Alive)
        {
            Stage=26;Wipes++;
            return Repeat(new(Verb.Respawn));
        }
        switch(Stage)
        {
            case 0:
                if(frame.People.Players.Count(q=>!q.Bot)<visitors)return default;
                if(Lake.Below(u.At))return Next(1,21);
                if(u.At.Y> -26)return Walk(new(0,-29));
                if(u.At.Y> -42)return Walk(new(3,-45));
                if(u.At.Y> -62)return Walk(new(4,-66));
                if(u.At.Y> -76)return Walk(new(7,-79));
                if(!Lake.Near(u.At,LakeKey.Descend))return Walk(Bellvale.Mouth);
                return Use(LakeKey.Descend);
            case 1:return Go(Lake.Porch,2,.56f,19);
            case 2:return Go(Lake.Chime,3,2.11f);
            case 3:
                if(view!.Water.Chime>0)return Next(takeFish?4:11,takeFish?52:1);
                if(tick-stamp<25)return default;
                return Use(LakeKey.Chime);
            case 4:return Go(Lake.At(-21.92f,50.22f),5);
            case 5:return Go(Lake.Fall,6);
            case 6:return Go(Lake.Nest,7,2.12f,19);
            case 7:
                if(p.Data.Memories.Contains(Lake.Fold))return Next(8,57);
                return Use(LakeKey.Paper);
            case 8:return Go(Lake.Fall,9);
            case 9:return Go(Lake.At(-21.92f,50.22f),10);
            case 10:return Go(Lake.Chime,11,1.7f);
            case 11:
                if((map.LakePaths&LakeWay.Steps)==0)return default;
                return Go(Lake.Crossing,seat==0?12:19,.76f,17);
            case 12:return Go(Lake.At(-17,11),13);
            case 13:return Go(Lake.West,14,.8f);
            case 14:return Bowl(0,15);
            case 15:return Go(Lake.At(-23,-24),16);
            case 16:return Go(Lake.Junction,visitors==1?17:24);
            case 17:return Go(Lake.At(22,-26),18);
            case 18:return Go(Lake.East,21,.74f);
            case 19:return Go(Lake.At(20,9),18);
            case 21:return Bowl(1,22);
            case 22:return Go(Lake.At(22,-26),23);
            case 23:return Go(Lake.Junction,24);
            case 24:
                if((map.LakePaths&LakeWay.Gallery)==0)return default;
                return Next(25);
            case 25:return Go(Lake.Seat,26,.64f,27);
            case 26:return Go(Lake.Rope+new V(seat*1.18f,0),27,.63f,38);
            case 27:
                if(view!.Iria.Active)return Next(28);
                if(seat>0 || frame.People.Players.Count(q=>!q.Bot && sim.Live(q.Id,out var who) && Lake.InPool(who.At))<visitors)return default;
                if(tick<retry)return default;
                retry=tick+20;
                return Use(LakeKey.Rope);
            case 28:
                var s=view!.Iria;
                if(phase!=s.Phase)
                {
                    Mask|=1<<(int)s.Phase;phase=s.Phase;
                    Log?.Invoke($"{tick,5} {u.Name,-8} {phase,-6} hp={u.Hp} iria={sim.At(s.Actor)?.Hp}");
                    if(phase is Tide.Fin or Tide.Flood or Tide.Ebb)Rings++;
                }
                if(s.Phase==Tide.Clear)return Next(29,105);
                if(!s.Active)return Next(26,111);
                if(s.Phase==Tide.Gills && sim.Live(s.Actor,out var fish))
                {
                    if(!basic)return new(Tactics.Fight(sim,u,fish,seat,true,p.Data.Learned));
                    if(V.Distance(fish.At,u.At)>fish.Radius+u.Kit!.Reach-.24f)return StepToward(fish.At);
                    return new(new(default,fish.At,Attack:true,Selected:fish.Id));
                }
                var band=Lake.Warning(s);
                if(band.Shape==Wake.None || tick-s.Since<19)return default;
                if(band.Shape==Wake.Lane && band.Safe(u.At))return default;
                var lead=band.Lead(u.At);
                if(band.Shape==Wake.Out)
                    lead=Lake.Pool+Battle.Rotate(Lake.Window(s),seat==0?-.61f:.69f)*9.24f;
                if(band.Shape==Wake.Gap)lead+=Battle.Side(band.Axis)*(.71f*(seat==0?-1:1));
                return StepToward(lead);
            case 29:
                if((map.LakePaths&LakeWay.Overflow)==0)return default;
                return Go(Lake.Spill,30,1.6f,37);
            case 30:
                if(!Lake.Below(u.At))return Next(32,112);
                return Use(LakeKey.Spill);
            case 32:return Next(33);
            default:throw new InvalidOperationException("shore "+Stage);
        }
    }
}

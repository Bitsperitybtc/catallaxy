using System;
using Catallaxy.World;
using Godot;
using static System.MathF;
using V=System.Numerics.Vector2;
namespace Catallaxy.Play;

internal partial class Playfield
{
    internal readonly ClickRoute PathOrder=new();
    int lastPlan=-1000,lastStepTone=-1000,heldAt,stoppedTicks;
    bool draggingGround,searching;
    Vector2? followingMark;
    Bellhouse? entering;

    // A movement order on the jewel means walking to its landing.
    // Ctrl leaves the projected ground point alone. Aim and attack-move
    // always use their original rays, even through the tip of a jewel.
    internal bool HoverStone(out Landmark stop)
    {
        stop=default;
        return Land!=null && !InMatch && Hero.Alive && !Hero.InCombat(Time) && Focus<0 &&
            Pad.Panel==Layer.Game && Pad.Aiming==Slot.None && !Input.IsKeyPressed(Key.Ctrl) &&
            Land.Pointed(Pointer,out stop);
    }
    int lastAttackOrder=-1000;
    internal bool AttackRange=>Pad.RangeHeld || Clock-lastAttackOrder<22 || searching;
    int chaseId=-1;
    Access doors;
    V reference;
    internal int AcknowledgedClick=-1000;
    internal V ClickPoint;
    internal bool Shortened;
    internal int Victim=>chasing?chaseId:-1;

    bool PlanWalk(V target)
    {
        reference=Hero.At;
        doors=(Sim.Ground as Province)?.Doors??Access.None;
        waterLevel=(Sim.Ground as Province)?.LakePaths??LakeWay.Dry;
        lastPlan=Clock;
        stoppedTicks=0;
        return PathOrder.Plan(Sim.Ground,Hero,target);
    }
    void MouseOrder(bool attackMove)
    {
        if(!Hero.Alive)return;
        heldAt=AcknowledgedClick=Clock;
        chasing=Focus>=0 && Sim.At(Focus) is Unit u && Sim.Enemies(Hero,u) && !Input.IsKeyPressed(Key.Ctrl);
        searching=attackMove && !chasing;
        if(attackMove)lastAttackOrder=Clock;
        draggingGround=!chasing && !attackMove;
        chaseId=chasing?Focus:-1;
        V end=chasing?Sim.Actors[chaseId].At:groundAim;
        followingMark=null;entering=null;Approaching=LakeKey.None;
        if(draggingGround && HoverLake(out var key))
        {
            Approaching=key;walkInWater=View!.You.Data.Sound;
            end=Lake.Point(key);followingMark=Pointer;
            if(Options.Has("--key-check"))GD.Print($"MOUSE_WATER {key} {end}");
        }
        else if(draggingGround && HoverDoor(out var house,out bool leaving))
        {
            end=leaving?house.Apron:house.Landing(Sim,Hero);
            if(!leaving && end==house.Hall)entering=house;
            followingMark=Pointer;
            if(Options.Has("--key-check"))GD.Print($"MOUSE_DOOR {house.Id} exit={leaving} landing={end} ray={groundAim}");
        }
        else if(draggingGround && HoverStone(out var stop))
        {
            end=Landscape.Approach(stop);
            followingMark=Pointer;
            if(Options.Has("--key-check"))GD.Print($"MOUSE_STONE {stop.Id} landing={end} ray={groundAim}");
        }
        if(!Muted && Config.Sound>0 && Clock-lastStepTone>8)
        {
            audio.Play(chasing?Cue.Challenge:Cue.StepOrder,.44f*Config.Sound);
            lastStepTone=Clock;
        }
        bool valid=PlanWalk(end);
        ClickPoint=valid?PathOrder.End:groundAim;
        Shortened=!valid || PathOrder.Adjusted;
        Destination=chasing || !valid?null:PathOrder.End;
        if(Options.Has("--key-check"))
            GD.Print($"MOUSE_WALK follow={chasing} goal={end} corners={PathOrder.Steps.Count} short={Shortened} end={ClickPoint}");
    }
    void Acquire()
    {
        if(!Hero.Alive || Destination==null)return;
        float reach=Hero.Kit!.Reach+(Hero.Kind==Kind.Kael && Hero.Empowered>Time?.77f:0);
        if(AttackSearch.Pick(Sim,Hero,Destination.Value,reach) is not Unit victim)return;
        chaseId=victim.Id;chasing=true;searching=false;
        Destination=null;
        AcknowledgedClick=Clock;
        PlanWalk(victim.At);
    }
    V Steering(V target)
    {
        if(ArriveAtLakeHandle(target))return default;
        // A faster guest can be inside by the time we finish the street.
        if(entering is {} room)
        {
            if(chasing || room.Hall!=target)entering=null;
            else if(room.Inside(Hero.At) && V.DistanceSquared(Hero.At,target)<.397f)
            {
                entering=null;
                var end=room.Landing(Sim,Hero);
                if(end!=target && PlanWalk(end))Destination=target=PathOrder.End;
            }
        }
        if(PathOrder.Steps.Count==0 || V.DistanceSquared(Hero.At,reference)>1.21f ||
           Sim.Ground is Province map && (map.Doors!=doors || map.LakePaths!=waterLevel) ||
           chasing && (V.DistanceSquared(PathOrder.Requested,target)>.34f || Clock-lastPlan>=10) ||
           stoppedTicks==9)
        {
            if(!PlanWalk(target))return default;
            if(!chasing)Destination=PathOrder.End;
        }
        else if(Battle.FreeFeet(Hero,Time))
        {
            if(V.DistanceSquared(Hero.At,reference)<.00001f)stoppedTicks++;
            else stoppedTicks=0;
        }
        reference=Hero.At;
        if(!chasing && V.DistanceSquared(Hero.At,PathOrder.End)<.018f)
        {
            // The camera is allowed to anticipate the last step. Keep the
            // destination until the world confirms arrival, so reconciliation
            // can still resume the walk after a dropped or delayed update.
            if(playback.Frame!=null && View==playback.Frame &&
                V.DistanceSquared(playback.Authoritative,PathOrder.End)>.085f)return default;
            if(Options.Has("--key-check"))GD.Print($"MOUSE_ARRIVAL gap={V.Distance(Hero.At,PathOrder.End):0.000} at={Hero.At}");
            Destination=null;return default;
        }
        return PathOrder.Turn(Sim.Ground,Hero)-Hero.At;
    }
    void DragWalk()
    {
        if(!Pad.MoveHeld){draggingGround=false;return;}
        if(!draggingGround || chasing || Clock-heldAt<9 || Clock-lastPlan<3 || ui.OverUi(Pointer))return;
        if(followingMark is Vector2 pin)
        {
            if(pin.DistanceSquaredTo(Pointer)<81)return;
            followingMark=null;
        }
        if(V.DistanceSquared(PathOrder.Requested,groundAim)<.012f)return;
        Approaching=LakeKey.None;
        if(!PlanWalk(groundAim))return;
        Destination=ClickPoint=PathOrder.End;Shortened=PathOrder.Adjusted;
    }
}
internal partial class Overlay
{
    void OrdersOnGround()
    {
        if(Pad.Panel!=Layer.Game || !Me.Alive || Game.Demo)return;
        int age=Game.Clock-Game.AcknowledgedClick;
        bool over=OverUi(Game.Pointer);
        if(Game.AttackRange)
        {
            float reach=Me.Kit!.Reach+(Me.Kind==Kind.Kael && Me.Empowered>Now?.77f:0);
            Disc(Me.At,reach,Fade(ink,.78f),0,3.8f);
            Disc(Me.At,reach,Fade(gold,.84f),.029f,1.43f);
        }
        if(!over && Game.Focus>=0 && Game.Focus!=Game.Victim && Sim.Live(Game.Focus,out var hover))
            PickRing(hover,false);
        if(Sim.Live(Game.Victim,out var prey))
        {
            PickRing(prey,true);
            if(age<19 && !Config.Reduced)SignalRing(prey.At,age,rose);
            return;
        }
        if(Game.Destination==null && age>26)return;
        V end=Game.ClickPoint;
        Color col=Game.Shortened?gold:mint;
        var path=Game.PathOrder;
        bool read=age<56 || path.Steps.Count>1 || Game.Shortened;
        if(Game.Destination!=null && read)
        {
            V here=Me.At;
            float offset=Config.Reduced?.45f:.32f+(Game.Clock%9)*.048f;
            float alpha=age>45?.6f:.94f;
            for(int j=path.Index;j<path.Steps.Count;j++)
            {
                V next=path.Steps[j],dir=Battle.Normal(next-here,default);
                float span=V.Distance(here,next);
                for(float s=offset;s<span-.18f;s+=.53f)
                {
                    if(j==path.Index && s<1.01f)continue;
                    var pt=Point(here+dir*s,.08f);
                    DrawCircle(pt,2.7f,Fade(ink,alpha*.8f));
                    DrawCircle(pt,1.52f,Fade(col,alpha));
                }
                if(j<path.Steps.Count-1)
                {
                    var joint=Point(next);
                    Diamond(joint,5,ink);Diamond(joint,3,pearlBlue);
                }
                here=next;
            }
        }
        if(Game.Shortened && age<43 && V.DistanceSquared(end,path.Requested)>.43f)
        {
            Vector2 wrong=Point(path.Requested);
            float fade=Math.Clamp((43-age)/12f,0,1);
            foreach(int side in new[]{-1,1})
            {
                Vector2 edge=new(6,6*side);
                Line(wrong-edge,wrong+edge,Fade(ink,fade),5);
                Line(wrong-edge,wrong+edge,Fade(gold,fade),2.1f);
            }
        }
        if(age<26 && !Config.Reduced)SignalRing(end,age,col);
        if(Game.Destination!=null)
        {
            var point=Point(end);
            float r=age<22?6:5;
            Diamond(point,r+2,ink);Diamond(point,r,col);Diamond(point,r*.5f,pearlBlue);
        }
    }

    static readonly Color pearlBlue=new("e8ffff");
    void SignalRing(V at,int age,Color color)
    {
        var c=Point(at);
        float t=Math.Clamp(age/25f,0,1),alpha=1-Mathf.SmoothStep(.53f,1,t);
        float r=.19f+.79f*(1-Mathf.SmoothStep(0,.64f,t));
        Light(c,31*alpha,Fade(color,.37f*alpha));
        DrawPolyline(Ring(at,.29f+.68f*t,.03f,40),Fade(color,alpha*.77f),1.71f,true);
        for(int i=0;i<4;i++)
        {
            V v=Battle.Rotate(V.UnitX,i*PI*.5f);
            var point=c+Offset(v*r);
            var back=Offset(v*.24f);
            var side=Offset(Battle.Side(v)*.15f);
            var tri=new[]{point+back-side,point,point+back+side};
            DrawPolyline(tri,Fade(ink,.98f*alpha),6,true);
            DrawPolyline(tri,Fade(color,alpha),3.1f,true);
        }
    }

    void PickRing(Unit target,bool locked)
    {
        bool foe=Sim.Enemies(Me,target);
        float radius=Max(.67f,target.Radius+.28f);
        float angle=locked?PI*.49f:PI*.31f;
        Color c=foe?new("ff603d"):mint;
        for(int i=0;i<4;i++)
        {
            float a=PI*.5f*i;
            var arc=Ring(target.At,radius,.062f,12,a-angle*.5f,angle);
            DrawPolyline(arc,Fade(ink,.83f),locked?5.8f:4.7f,true);
            DrawPolyline(arc,c,locked?3.3f:2.25f,true);
            if(!locked)continue;
            var tip=arc[6];
            var v=new V(Cos(a),Sin(a));
            var right=Offset(Battle.Side(v))*.13f;
            var b=tip+Offset(v)*.24f;
            Triangle(tip,b-right,b+right,pearlBlue);
        }
        if(!locked || !foe)return;
        var reach=Me.Kit!.Reach+(Me.Kind==Kind.Kael && Me.Empowered>Now?.77f:0);
        var towards=target.At-Me.At;
        if(towards.LengthSquared()>reach*reach)return;
        int waiting=Math.Max(0,Me.Timers[(int)Slot.Basic]-Now);
        float span=1-Math.Clamp(waiting/(float)Me.Kit.Interval,0,1);
        var line=Ring(target.At,radius+.18f,.077f,32,PI*.21f,PI*.58f);
        DrawPolyline(line,Fade(ink,.8f),4.4f,true);
        if(span>.05f)DrawPolyline(Ring(target.At,radius+.18f,.077f,32,PI*.21f,PI*.58f*span),
            waiting==0?pearlBlue:gold,2.5f,true);
    }
}

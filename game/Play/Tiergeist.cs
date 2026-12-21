#nullable enable
using System;
using Catallaxy.World;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

// A pearl remembers the animal that carried it. These are ornaments on
// the owner's visual rig, never world actors. No target, vision or damage.
internal sealed partial class Puppet
{
    internal Familiar? Friend;
    internal void FollowWith(Presence? info,Unit owner,int now,bool away)
    {
        if(Friend!=null && Friend.Item.Id!=(info?.Wisp??0))
        {
            Friend.Stage.QueueFree();Friend=null;
        }
        if(info==null || info.Wisp==0 || away)
        {
            if(Friend!=null)Friend.Stage.Visible=false;
            return;
        }
        bool show=owner.Alive && !owner.InCombat(now) && owner.Action.Ready && info.Bridge==0;
        if(Friend==null && show && Keepsake.Get(info.Wisp) is {} item)
            Friend=new Familiar(Parent,item,owner.Id);
        Friend?.Follow(owner,now,show,info.Gesture);
    }
}

internal sealed class Familiar
{
    internal readonly Node3D Stage=new();
    readonly Node3D pearl=new();
    readonly Unit pose;
    readonly Critter model;
    readonly float size,tip;
    internal readonly Keepsake Item;
    int tick=-1,standing;
    V old,at,goal;
    float blend;
    internal V Position=>at;

    public Familiar(Node3D owner,Keepsake item,int number)
    {
        Item=item;
        owner.AddChild(Stage);Stage.Visible=false;
        model=new Critter(Stage,item.Beast);
        pose=new(number,item.Beast,0,V.Zero,default);
        Stage.AddChild(pearl);
        (size,tip)=item.Beast switch{
            Kind.Iria=>(.179f,5.044f),Kind.Heron=>(.394f,3.39f),Kind.Boar=>(.43f,2.38f),Kind.Crab=>(.44f,2.01f),
            Kind.Bumble=>(.48f,2.412f),Kind.Root=>(.384f,2.31f),Kind.Willow=>(.239f,4.8f),
            Kind.Moss=>(.473f,2.248f),_=>(.438f,2.151f)
        };
        var g=new Geometry();
        var gold=new Color("ffcb69");var glow=new Color("fff7de");var accent=new Color(item.Hue);
        // An open ring with one suspended stone. Readable from either bank.
        for(int i=0;i<3;i++)
        {
            float a=Tau*i/3;
            g.Ring(.134f,.161f,gold,a+.15f,a+1.91f,13);
            var p=P(Sin(a),0,Cos(a))*.147f;
            g.Ball(p,new(.031f,.031f,.031f),glow,6,4);
        }
        g.Ball(default,new(.059f,.07f,.059f),accent,8,5);
        g.Ball(P(-.018f,.024f,.026f),new(.028f,.032f,.037f),glow,6,4);
        g.Pole(P(0,-.116f,0),P(0,-.029f,0),.005f,.036f,gold,6);
        g.Build(pearl,false);pearl.Scale=Vector3.One/size;
    }

    static bool Path(V p,V q)
    {
        int n=(int)Ceiling(V.Distance(p,q)*9);
        if(n>48)return false;
        for(int i=0;i<=n;i++)if(!Province.Open(V.Lerp(p,q,i/(float)Math.Max(n,1))))return false;
        return true;
    }

    // Try both sides of the path, then fall in behind the traveller. Near
    // walls a pearl can fold away instead of clipping through a doorpost.
    static V Beside(Unit owner,int standing,int now,Gesture action)
    {
        float t=now*.018f+owner.Id;
        float drift=standing>79?.178f*Sin(t)+.161f*Sin(t*2.166f):0;
        bool sit=action is Gesture.Sit or Gesture.Song;
        V a=owner.At;
        var forward=Battle.Normal(owner.Face,V.UnitY);
        var aside=Battle.Side(forward);
        // Keep a silhouette's width between heads in the overhead view.
        float idle=sit?1:Mathf.SmoothStep(9,24,standing);
        var back=V.Lerp(forward*-.934f,V.UnitY*(sit?.377f:.29f+drift),idle);
        var side=V.Lerp(aside*1.288f,V.UnitX*(aside.X>.01f?1:-1)*(sit?1.445f:1.619f+drift),idle);
        var pref=a+back+side;
        if(Path(a,pref))return pref;
        pref=a+back-side;
        if(Path(a,pref))return pref;
        pref=a-owner.Face*1.14f;
        return Path(a,pref)?pref:a;
    }
    public void Follow(Unit owner,int now,bool show,Gesture gesture)
    {
        bool jump=tick<0 || now<tick || now-tick>14 || V.DistanceSquared(old,owner.At)>4*4;
        if(!jump && tick==now && Stage.Visible)return;
        int elapsed=jump?1:Math.Clamp(now-tick,1,6);
        bool moving=!jump && V.DistanceSquared(old,owner.At)>.00015f;
        standing=moving || jump?0:standing+elapsed;
        old=owner.At;
        if(show && (jump || blend<.001f || moving || standing<84 || (now/12!=tick/12)))
            goal=Beside(owner,standing,now,gesture);
        tick=now;
        if(jump){at=goal;blend=0;}
        if(!Stage.Visible && show){at=goal;blend=0;}
        if(show && V.DistanceSquared(owner.At,goal)<.32f)show=false;
        blend=Math.Clamp(blend+(show?.071f:-.191f)*elapsed,0,1);
        Stage.Visible=blend>0;
        if(!Stage.Visible)return;
        var delta=goal-at;
        float pace=Min(.174f,Max(.027f,.032f+delta.Length()*.119f));
        V next=Battle.Limit(at,goal,pace*elapsed);
        if(!Path(at,next) || V.DistanceSquared(at,owner.At)>4*4)
        {
            Stage.Visible=false;blend=0;return;
        }
        var step=next-at;at=next;
        var face=(gesture==Gesture.Sit || standing>47) && step.LengthSquared()<.002f?owner.At-at:step;
        pose.Face=Battle.Normal(face,owner.Face);
        float lift=.064f*(1+Sin(.074f*now+owner.Id))+.022f;
        if(Item.Beast is Kind.Bumble or Kind.Heron)lift+=.056f;
        float arrived=Mathf.SmoothStep(0,1,blend);
        Stage.Position=Clearing.Ground(at,(1-arrived)*.71f);
        Stage.Scale=Vector3.One*(size*Max(.012f,arrived));
        pearl.Position=P(0,tip+lift/size,0);
        pearl.Rotation=P(.116f*Sin(now*.038f),now*.036f,.14f*Sin(now*.063f));
        // The small body needs more steps for the same ground distance.
        model.Pose(pose,now,lift*.43f,jump,travelled:step.Length()/size);
    }
}

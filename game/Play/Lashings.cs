using System;
using Catallaxy.World;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal sealed partial class Landscape
{
    // Sweep a closed metal band around an oval. Its short and long axes
    // are also the orientation of the hole. Adjacent links turn 90°.
    static void Eye(Geometry g,Vector3 centre,Vector3 a,Vector3 b,float bar,Color colour,int steps=12)
    {
        var face=a.Cross(b).Normalized();
        Vector3 Rim(float ang)=>a*Cos(ang)+b*Sin(ang);
        Vector3 Outer(float ang)=>(b*Cos(ang)-a*Sin(ang)).Cross(face).Normalized();
        Vector3 Strand(float ang,float side)=>centre+Rim(ang)+(face*Sin(side)+Outer(ang)*Cos(side))*bar;
        for(int i=0;i<steps;i++)
        {
            float t=Tau*i/steps,u=Tau*(i+1)/steps;
            var mid=Outer((t+u)*.5f);
            for(int j=0;j<5;j++)
            {
                float s=j*Tau/5,v=(j+1)*Tau/5;
                g.Quad(Strand(t,s),Strand(u,s),Strand(u,v),Strand(t,v),colour,mid*Cos((s+v)*.5f)+face*Sin((s+v)*.5f));
            }
        }
    }

    static void Mooring(Geometry g,Vector3 p)
    {
        g.Pole(p,p+P(0,.84f,0),.309f,.198f,stone,7);
        g.Pole(p,p+P(0,.14f,0),.39f,.375f,iron,8);
        g.Box(p+P(0,.74f,0),P(.47f,.21f,.47f),iron);
        g.Box(p+P(0,.842f,0),P(.438f,.06f,.438f),brass);
        g.Box(p+P(0,.90f,0),P(.13f,.176f,.23f),iron);
        Eye(g,p+P(0,1.15f,0),P(0,0,.224f),P(0,.233f,0),.062f,brass);
        for(int i=-1;i<=1;i+=2)
            g.Ball(p+P(.12f*i,.743f,.237f),P(.042f,.047f,.026f),brass,5,3);
    }

    sealed class Catwalk
    {
        readonly SpanSite site;
        readonly int key;
        readonly V delta;
        readonly MeshInstance3D[] bays;
        Geometry[] boards;
        readonly Vector3[] bases;
        int direction=1,last=-5000;
        float reach;
        // Numbers only, so a worker can saw the boards.
        public Catwalk(SpanSite link)
        {
            site=link;key=1+Province.ClosestSpan(link.Left);
            delta=link.Right-link.Left;
            int n=(int)Round(delta.X/.625f);
            bays=new MeshInstance3D[n];
            boards=new Geometry[n];
            bases=new Vector3[n];
            var seed=new Random(639);
            Vector3 point(int i,float u)=>Clearing.Ground(site.Left+delta*((i+u)/n));
            for(int i=0;i<n;i++)
            {
                var origin=bases[i]=point(i,.5f);
                float width=delta.X/n;
                var g=boards[i]=new Geometry();
                // Boards run north-south, so the deck still meets the
                // original four supports on the oblique mountain crossing.
                for(int j=0;j<2;j++)
                {
                    float age=seed.NextSingle();
                    var c=point(i,.25f+j*.5f)-origin;
                    g.Box(c-P(0,.072f,0),P(width*.5f-.019f,.144f,2.77f-.13f*age),
                        Tint(oak,.78f+.27f*age),0,0,.005f*Sin(4.3f*i+j));
                    for(int k=0;k<4;k++)
                    {
                        float x=.19f*(seed.NextSingle()-.5f);
                        g.Box(c+P(x,.004f,seed.NextSingle()- .56f),P(.009f+.012f*seed.NextSingle(),.007f,.25f+.57f*seed.NextSingle()),Tint(wood,1.03f+age*.25f));
                    }
                }
                for(int side=-1;side<=1;side+=2)
                {
                    var top=P(0,0,1.415f*side);
                    Vector3 Wire(float u)=>point(i,u)-origin+top+Vector3.Up*Rail((i+u)/n);
                    var tie=P(0,0,1.09f*side);
                    g.Box(tie+P(0,.015f,0),P(width*.988f,.035f,.138f),iron);
                    g.Box(top*.79f+P(0,-.074f,0),P(width+.013f,.161f,.175f),beam);
                    foreach(float sx in new[]{-.146f,.146f})
                        g.Pole(tie+P(sx,0,0),tie+P(sx,.061f,0),.05f,.042f,brass,5);
                    if(i%3==1)
                    {
                        g.Pole(tie-P(0,.09f,0),Wire(.5f),.048f,.031f,iron,6);
                        g.Box(tie+P(0,.05f,0),P(.153f,.123f,.185f),brass);
                    }
                    for(int j=0;j<2;j++)
                    {
                        var a=Wire(.5f*j);var b=Wire(.5f*(j+1));
                        var du=(b-a).Normalized();var outwards=du.Cross(Vector3.Up).Normalized();
                        var normal=j==1?outwards:outwards.Cross(du);
                        Eye(g,(a+b)*.5f,(b-a)*.72f,normal*.107f,.037f,
                            j==0?new("74604e"):i%3==1?brass:new("ada38c"),9);
                    }
                    if(i is 0 || i==n-1)
                    {
                        var end=Wire(i==0?0:1);
                        g.Pole(end,end-P(0,.31f,0),.083f,.071f,brass,6);
                    }
                }
            }
        }
        public void Hang(Node3D world)
        {
            for(int i=0;i<bays.Length;i++)
            {
                bays[i]=boards[i].Build(world);
                bays[i].Visible=false;
            }
            boards=[];
        }

        static float Deck(float t)=>.307f-.173f*4*t*(1-t);
        static float Rail(float t)=>1.15f-.314f*4*t*(1-t)-Deck(t);
        float Pressure(float t,int time)=>4*t*(1-t)*(.013f*Sin(time*.133f+3*t)+bounce*.053f*Sin(time*.298f-4*t));
        float bounce;
        public float Walk(V pos,int time)
        {
            if(reach<1)return 0;
            float t=(pos.X-site.Left.X)/delta.X;
            if(t is < -.05f or > 1.05f)return 0;
            float side=Abs(pos.Y-site.Left.Y-delta.Y*t);
            if(side>1.49f)return 0;
            float edge=Mathf.SmoothStep(-.05f,0,t)*Mathf.SmoothStep(-.05f,0,1-t);
            return edge*(1-Mathf.SmoothStep(1.13f,1.49f,side))*(Deck(t)+Pressure(t,time));
        }

        public void Step(Playfield game,V camera,int time)
        {
            float extent=0;int flow=direction;
            bool walking=false;
            if(Abs(camera.X-site.Left.X)<58 && Abs(camera.Y-site.Left.Y)<50 && game.View is {} scene)
            {
                foreach(var o in scene.People.Offers)
                {
                    if(o.Kind!=Service.Span || o.End<=time || (o.At!=site.Left && o.At!=site.Right))continue;
                    extent=1;flow=o.At==site.Left?1:-1;break;
                }
                foreach(var p in scene.People.Players)
                {
                    if(!game.Sim.Live(p.Id,out var u) || Abs(u.At.X-site.Left.X)>17 || Abs(u.At.Y-site.Left.Y)>9)continue;
                    if(p.Bridge==key)walking=true;
                    if(u.Kind!=Kind.Kael || p.Working!=2 || extent>=1)continue;
                    float a=V.DistanceSquared(u.At,site.Left),b=V.DistanceSquared(u.At,site.Right);
                    if(Min(a,b)>10)continue;
                    float build=Math.Clamp((time+45-p.Complete)/37f,0,1);
                    if(build>extent){flow=a<b?1:-1;extent=build;}
                }
            }
            if(walking)extent=1;
            if(extent==0 && reach<=0)return;
            bounce=Mathf.MoveToward(bounce,walking?1:0,.08f);
            direction=flow;
            reach=time<last || time-last>7 || extent>=reach?extent:Max(extent,reach-(time-last)/29f);
            last=time;
            for(int i=0;i<bays.Length;i++)
            {
                var bay=bays[i];
                float t=(i+.5f)/bays.Length;
                float age=(reach*1.23f-(direction>0?t:1-t))/.23f;
                bool visible=age>0;
                if(bay.Visible!=visible)bay.Visible=visible;
                if(!visible)continue;
                float kick=1-Mathf.SmoothStep(0,1,age);
                bay.Position=bases[i]+P(-kick*direction*.227f,Deck(t)+Pressure(t,time)+kick*.617f,0);
                bay.Rotation=P(.031f*Sin(t*PI)*Sin(time*.148f+i*.32f),0,
                    -direction*kick*1.44f+.692f*(2*t-1)/delta.X);
            }
        }
    }

    readonly Catwalk[] planks=new Catwalk[Province.Crossings.Length];
    readonly bool[] sawn=new bool[Province.Crossings.Length];
    void HangBridges(V camera,int time)
    {
        for(int i=0;i<planks.Length;i++)
        {
            // Warm up outside the widest zoom. Distant regions and siege
            // scenes don't need these meshes at all.
            if(!sawn[i] && Abs(camera.X-Province.Crossings[i].Left.X)<57 && camera.Y<80)
            {
                sawn[i]=true;
                int slot=i;
                Raise(Province.Crossings[i].Left,30,()=>
                {
                    var walk=new Catwalk(Province.Crossings[slot]);
                    return ()=>{walk.Hang(world);planks[slot]=walk;};
                });
            }
            planks[i]?.Step(world,camera,time);
        }
    }

    float FootHeight(V at)
    {
        if(Bellhouse.HouseAt(at) is {} house)return house.Scale*.048f;
        foreach(var bridge in planks)if(bridge!=null && bridge.Walk(at,world.Time) is >0 and var y)return y;
        return 0;
    }
}

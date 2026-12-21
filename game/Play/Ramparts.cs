using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using Godot;
using Catallaxy.World;
using static Catallaxy.Geometry;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class Landscape
{
    static readonly Color graniteKing=new("828094"),towerTrim=new("cfbba1"),rampart=new("af9e93"),
        tileSlate=new("3b5273"),tileDark=new("28384e"),tileGold=new("d78645"),whitewash=new("ebdcc2"),
        clothTeal=new("266673"),verdant=new("317663"),ochre=new("d49343");
    Node3D? castle;
    Node3D[] guards=[],standards=[];
    MeshInstance3D? paddles,bell;
    float wheelAngle,clockTone;
    readonly List<Obstruction> towers=[];
    sealed class Obstruction(ShaderMaterial material,V pos,V half,float height)
    {
        public readonly V Pos=pos,Half=half;
        public float Fade;
        public void Update(V eye,Battle sim,V where)
        {
            if(Abs(eye.X-Pos.X)>33+Half.X || Abs(eye.Y-Pos.Y)>42+Half.Y)return;
            bool Behind(V q)=>Abs(q.X-Pos.X)<Half.X+.52f && q.Y<Pos.Y+Half.Y+.73f &&
                q.Y>Pos.Y-Half.Y-height*1.14f;
            bool hide=Behind(eye);
            if(!hide)
                foreach(var u in sim.Actors)
                {
                    if(!u.Alive || u.Hidden || !Behind(Citadel.Offset(u.At)) ||
                        !Chart.SamePage(u.At,where))continue;
                    hide=true;break;
                }
            float next=Mathf.MoveToward(Fade,hide?1:0,.224f);
            if(next==Fade)return;
            Fade=next;material.SetShaderParameter("hidden",next);
        }
    }

    void FadeTower(MeshInstance3D node,V location,float width,float depth,float height)
    {
        var ink=(ShaderMaterial)engraved.Duplicate();
        ink.SetShaderParameter("darkness",0f);
        node.MaterialOverride=ink;
        towers.Add(new(ink,location,new V(width,depth),height));
    }
    void Watch(V at,int tick)
    {
        if(!(at.Y>462 || at.Y>300 && interior==WarMode.Siege))
        {
            if(castle!=null)castle.Visible=false;
            return;
        }
        if(castle==null)Construct();
        castle!.Position=Clearing.Ground(Citadel.Origin(at));
        castle.Visible=true;
        var q=Citadel.Offset(at);
        foreach(var roof in towers)roof.Update(q,world.Sim,at);
        foreach(var (plant,where) in topiary)
        {
            if(Abs(q.X-where.X)>29 || Abs(q.Y-where.Y)>29)continue;
            bool hide=false;
            foreach(var u in world.Sim.Actors)
            {
                if(!u.Alive || u.Hidden || !Chart.SamePage(at,u.At))continue;
                var d=where-Citadel.Offset(u.At);
                if(Abs(d.X)<2.13f && d.Y is >-.75f and <6.72f){hide=true;break;}
            }
            if(hide)plant.AlphaCut=SpriteBase3D.AlphaCutMode.Disabled;
            var col=plant.Modulate;
            col.A=Mathf.MoveToward(col.A,hide?.09f:1,.16f);plant.Modulate=col;
        }
        var doors=at.Y>462?Access.All:((Province)world.Sim.Ground).Doors;
        for(int i=0;i<guards.Length;i++)
        {
            var bars=guards[i];
            bool open=(doors&(i==0?Access.Gate:Access.Locks))!=0;
            bars.Position=P(0,Mathf.MoveToward(bars.Position.Y,open?-5.34f:0,.151f),0);
            bars.Visible=bars.Position.Y> -5.33f;
        }
        Beacon? music=null,water=null;
        if(world.View!=null)foreach(var e in world.View.People.Beacons)
        {
            if(e.Where==Site.Tower)music=e;
            if(e.Where==Site.Weir)water=e;
        }
        Mechanisms(at,tick);
        if(world.InMatch && world.View?.People.Arena?.Fort?.Bell is Hoist hand)
        {
            float t=tick-hand.Start;
            clockTone=Sin(t*Tau/120)*Min(.82f,.212f+t/411f);
        }
        else if(music!=null && at.Y>462)
        {
            float t=tick-music.From;
            clockTone=Sin(t*.1047f)*Min(1,t/44)*Min(1,(music.End-tick)/155f)*(music.With!=""?.74f:.465f);
        }
        else clockTone*=.91f;
        bell!.Rotation=P(.23f*clockTone,0,clockTone);
        wheelAngle+=water==null?.004f:water.With==""?.017f:.038f;
        paddles!.Rotation=P(-wheelAngle,0,0);
        for(int i=0;i<standards.Length;i++)standards[i].Rotation=P(.044f*Sin(tick*.044f+i),.07f*Sin(tick*.051f+2.7f*i),0);
    }

    void Construct()
    {
        castle=new Node3D();world.AddChild(castle);
        var g=new Geometry();
        for(int i=-1;i<=1;i++)
        {
            float z=i*Citadel.Stream;
            if(i==0)KingBridge(g);else Bridge(g,new V(Citadel.Water,z),12.54f,8.91f);
        }
        var quarry=new Random(4835731);
        for(int i=0;i<475;i++)
        {
            float dz=quarry.NextSingle()*79-39.5f;
            if(Abs(dz)<6.71f || Abs(Abs(dz)-Citadel.Stream)<4.51f)continue;
            int s=i%2==0?1:-1;
            var at=P(Citadel.Water+s*(5.68f-.36f*quarry.NextSingle()),-.16f,dz);
            float k=.45f+.55f*quarry.NextSingle();
            g.Ball(at,P(.67f,.55f,.787f)*k,Tint(granite,.825f+.31f*Sin(i)),6,4);
            if(i%3==0)
            for(int j=0;j<5;j++)
            {
                var tip=at+P(-s*.34f,.666f+.28f*Cos(j+.12f*i),.43f*Sin(j));
                g.Pole(at,tip,.05f,.015f,lichen,4);
                if(j%2==0)g.Pole(tip,tip+P(0,.27f,0),.058f,.035f,ochre,6);
            }
        }
        for(int i=0;i<=14;i++)
        for(int side=-1;side<=1;side+=2)
        {
            var a=P(-73.6f+i*10.51f,0,side*(36.78f-.46f*Cos(i)));
            if(Abs(a.X-Citadel.Water)<5)continue;
            Tower(g,a,i%2==0?tileSlate:tileDark);
            Fence(g,new V(a.X,a.Z),7);
            Lamp(g,a+P(2.93f,0,-.64f*side),1.69f);
        }
        for(int side=-1;side<=1;side+=2)
        {
            for(int block=0;block<19;block++)
            {
                var a=P(side*77.68f,.18f,-36+4*block);
                g.Box(a,P(2.4f,1.51f,4.03f),rampart);
                g.Box(a+P(0,.73f,0),P(2.52f,.22f,4.03f),towerTrim);
                if(block%3==0)Tower(g,a,tileSlate);
            }
            for(int i=0;i<2;i++)
            {
                var a=P(Citadel.Gate,0,side*(i==0?6.98f:18.1f));
                Spire(new V(a.X,a.Z),1.51f,i==0?6.71f:5.54f,true);
                Lamp(g,a+P(-1.782f,0,0),1.66f);
            }
            Spire(new V(Citadel.Gate,side*29.31f),1.47f,5.13f,true);
            for(int i=0;i<=11;i++)
            {
                var a=P(Citadel.Gate,.311f,side*(7.2f+.942f*i));
                Battlement(g,a,i);
            }
            for(int i=0;i<=7;i++)Battlement(g,P(Citadel.Gate,.311f,side*(29.46f+.945f*i)),i);
        }
        // Three independent raised gates. Their collision follows the
        // access bits, independent of decorative chains, flags and sparks.
        guards=new Node3D[3];
        for(int i=0;i<3;i++)
        {
            var barrier=guards[i]=new Node3D();
            var grate=new Geometry();
            var u=P(Citadel.Gate,0,i==0?0:i==1?-Citadel.Stream:Citadel.Stream);
            float span=i==0?5.68f:4.15f;
            int n=(int)Round(span/.392f);
            for(int j=-n;j<=n;j++)
            {
                var q=u+P(0,.19f,j*span/n);
                grate.Box(q+P(0,1.78f,0),P(.31f,3.54f,.293f),j%3==0?beam:wood);
                grate.Pole(q+P(0,3.52f,0),q+P(0,4.12f,0),.221f,.01f,iron,4);
                for(int k=0;k<3;k++)
                    grate.Ball(q+P(-.228f,.39f+k*1.35f,0),P(.071f,.077f,.082f),brass,5,4);
            }
            for(int j=0;j<=2;j++)grate.Box(u+P(0,.58f+1.35f*j,0),P(.431f,.32f,span*2.15f),iron);
            for(int j=-1;j<=1;j+=2)
            {
                var baseAt=u+P(-.81f,0,j*(span+.187f));
                g.Box(baseAt+P(0,2.77f,0),P(.271f,5.45f,.34f),iron);
                g.Pole(baseAt+P(0,.71f,0),baseAt+P(0,5.46f,0),.089f,.09f,brass);
                g.Box(baseAt+P(-.062f,4.33f,0),P(.45f,.48f,.48f),brass,0,.785f);
            }
            grate.Build(barrier).MaterialOverride=engraved;
            castle.AddChild(barrier);
        }
        var crafts=new Grove();
        for(int i=0;i<Citadel.Homes.Length;i++)
        {
            var b=Citadel.Homes[i];var a=b.Center;
            var house=crafts.Cottage(castle,a.X,a.Y,true);
            house.RotationDegrees=P(0,7*Cos(i),0);
            house.Scale=P(b.Half.X/2.09f,b.Half.X/2.42f,b.Half.Y/1.94f);
            FadeTower(house,a,b.Half.X+.69f,b.Half.Y+.44f,7.8f);
            Lamp(g,Clearing.Ground(a)+P(b.Half.X-.54f,0,b.Half.Y+1.06f),1.36f);
            if(i%2==0)Fence(g,a+new V(-b.Half.X-.721f,b.Half.Y+1.57f),3);
        }
        // Vegetation outside the playable border, marked paths inside.
        for(int i=0;i<192;i++)
        {
            int side=i%2==0?1:-1;
            float x=quarry.NextSingle()*173-86;
            var p=P(x,.03f,side*(39+quarry.NextSingle()*13));
            if(i%5==0)p=P(side*(81+quarry.NextSingle()*11),.02f,quarry.NextSingle()*85-42);
            if(Abs(p.X-Citadel.Water)<6.1f)continue;
            forest.Foliage(castle,p,.813f+.728f*quarry.NextSingle(),i,false);
        }
        foreach(var p in new V[]{new(-67,2.9f),new(-54,-4.1f),new(-48,4.66f),new(-31,-7.16f),new(-26,6.53f),
            new(-18,-5.17f),new(-8,5.17f),new(10,-5.1f),new(17,5.21f),new(26,-5.27f),new(46,4.86f)})
            Lamp(g,Clearing.Ground(p),2.08f);
        CourtGarden(g);Chapel(g);Wheelhouse(g);Watchtower(g);
        Gatehouse(g,false);
        g.Build(castle).MaterialOverride=engraved;
    }
    static void Battlement(Geometry g,Vector3 p,int j)
    {
        for(int k=0;k<6;k++)
        {
            var a=p+P(0,k*.593f,k%2*.46f);
            g.Box(a,P(2.4f,.582f,.929f),Tint(rampart,.973f+.119f*Sin(7.735f*j+1.73f*k)));
            for(int s=-1;s<=1;s+=2)g.Box(a+P(s*1.22f,0,0),P(.13f,.564f,.907f),Tint(rampart,.83f+.16f*Sin(j*k+55*s)));
        }
        g.Box(p+P(0,3.42f,0),P(2.732f,.24f,.95f),towerTrim);
        for(int i=-1;i<=1;i+=2)
        {
            var a=p+P(i*1.063f,3.82f,0);
            g.Box(a,P(.52f,.61f,.93f),rampart);
            if(j%2==0)g.Box(a+P(0,.65f,0),P(.542f,.74f,.91f),towerTrim);
            if(j%2==0)g.Box(a+P(0,1.1f,0),P(.59f,.14f,.95f),tileSlate);
        }
    }
}

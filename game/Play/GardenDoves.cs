using System;
using Godot;
using Catallaxy.World;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class Landscape
{
    GardenDoves? doves;
    void GardenLife(V eye,int time)
    {
        if(Abs(eye.X-3)>32 || Abs(eye.Y)>32 || world.Config.Reduced)
        {
            doves?.Hide();
            return;
        }
        if(doves==null)
        {
            var surface=Joinery.Finish(grainTexture);
            surface.SetShaderParameter("reflected",.804f);
            paint.Add(surface);
            doves=new GardenDoves(world,surface,Posies,PosiesYaw);
        }
        int launched=doves.Flights;
        doves.Visit(world,time);
        if(doves.Flights>launched)world.Wings();
    }
    internal int DoveFlights=>doves?.Flights??0;
    internal int DoveReturns=>doves?.Returns??0;
}

internal partial class Playfield
{
    internal void Wings()
    {
        if(Muted || Config.Sound<=0 || Hero.InCombat(Time))return;
        float proximity=1-Mathf.SmoothStep(3,14,V.Distance(Hero.At,new V(2.612f,.569f)));
        if(proximity>.01f)audio.Play(Cue.Wingbeats,.452f*proximity*Config.Sound);
    }
}

internal sealed class GardenDoves
{
    readonly Node3D root=new();
    readonly Dove[] flutter;
    static readonly V feet=new(2.612f,.569f);
    int seen=-1;
    public int Flights{get;private set;}
    public int Returns{get;private set;}
    public GardenDoves(Playfield world,ShaderMaterial surface,V flowers,float tilt)
    {
        world.AddChild(root);
        var apex=Clearing.Ground(flowers)+P(-1.632f,3.297f,-.351f).Rotated(Vector3.Up,tilt);
        flutter=[
            new(root,surface,new(1.698f,.758f),P(2.42f,3.93f,-6.32f),0,1.027f,0),
            new(root,surface,new(3.583f,1.245f),apex,1,.894f,7),
            new(root,surface,new(2.391f,-.254f),P(-4.11f,3.929f,-6.93f),2,.965f,13),
            new(root,surface,new(2.677f,1.479f),P(10,2.868f,-6),3,.824f,17)
        ];
    }
    public void Hide(){if(root.Visible)root.Visible=false;}
    public void Visit(Playfield stage,int now)
    {
        if(!root.Visible)root.Visible=true;
        if(seen==now)return;
        seen=now;
        float danger=float.MaxValue;
        foreach(var u in stage.Sim.Actors)
        {
            if(!u.Player || u.Hidden || !u.Alive || Abs(u.At.X-feet.X)>7 || Abs(u.At.Y-feet.Y)>7)continue;
            if(u!=stage.Hero && !stage.Sim.Sight(stage.Hero,u))continue;
            danger=Min(danger,V.Distance(feet,u.At));
        }
        foreach(var flash in stage.Sim.Events)
            if(flash.Spark is Spark.Cast or Spark.Contact or Spark.Burst && V.DistanceSquared(flash.At,feet)<29)danger=0;
        foreach(var bird in flutter)
        {
            int movement=bird.React(now,danger);
            if(movement>0)Flights++;if(movement<0)Returns++;
            bird.Animate(now);
        }
    }

    sealed class Dove
    {
        readonly Vector3 grain,roost;
        readonly Node3D body=new(),neck=new(),feetNode=new(),tail=new(),rest=new();
        readonly Node3D[] arm=[new(),new()],hand=[new(),new()];
        readonly float seed,bend,scale;
        readonly int latency,duration;
        int began=int.MinValue/2,freeAfter;
        bool atRoof;
        float facing,fromYaw;
        public Dove(Node3D owner,ShaderMaterial surface,V home,Vector3 perch,int number,float size,int pause)
        {
            seed=number*4.238f;
            scale=size;
            grain=Clearing.Ground(home,.014f);
            roost=perch;latency=pause;
            facing=Atan2(GardenDoves.feet.X-home.X,GardenDoves.feet.Y-home.Y);
            bend=number%2==0?1.352f:-1.026f;
            duration=(int)Round(24+roost.DistanceTo(grain)*7.28f);
            owner.AddChild(body);
            body.Scale=Vector3.One*size;
            body.AddChild(neck);body.AddChild(feetNode);body.AddChild(tail);body.AddChild(rest);
            neck.Position=P(0,.224f,.083f);
            feetNode.Position=P(0,.13f,.021f);
            tail.Position=P(0,.204f,-.147f);
            var feathers=new Joinery(House.Guild);
            feathers.Pigeon(body,neck,feetNode,tail,rest,surface,number);
            for(int i=0;i<2;i++)
            {
                int s=i==0?-1:1;
                body.AddChild(arm[i]);arm[i].AddChild(hand[i]);
                arm[i].Position=P(s*.084f,.268f,.028f);
                hand[i].Position=P(s*.253f,0,.052f);
                feathers.FlightFeathers(arm[i],hand[i],s,surface,number);
            }
            SetFlight(false);
        }

        public int React(int now,float distance)
        {
            if(distance<4.76f)freeAfter=now+196+latency*3;
            if(began+duration+15>now)return 0;
            if(atRoof?freeAfter>now:distance>=3.911f)return 0;
            fromYaw=facing;
            atRoof=!atRoof;
            began=now+latency;
            if(atRoof)freeAfter=Math.Max(freeAfter,began+duration+170);
            return atRoof?1:-1;
        }
        void SetFlight(bool flying)
        {
            rest.Visible=!flying;
            arm[0].Visible=arm[1].Visible=flying;
        }

        public void Animate(int now)
        {
            int age=now-began;
            float t=now/60f;
            var land=atRoof?roost:grain;
            var launch=atRoof?grain:roost;
            bool flying=age>=0 && age<duration;
            if(flying==rest.Visible)SetFlight(flying);
            if(!flying)
            {
                bool nearGrain=age<0?atRoof:!atRoof;
                float glance=.71f*Sin(t*2.39f+seed)+.26f*Sin(t*4.728f);
                float peck=nearGrain?Mathf.SmoothStep(.53f,.998f,Sin(t*8.46f+seed))*
                    Mathf.SmoothStep(-.2f,.0f,Sin(t*2.14f+seed)):0;
                float brace=age is <0 and >=-5?(age+5)*.11f:age>=duration && age<duration+8?
                    Sin((age-duration)*PI/8):0;
                float hop=nearGrain?Max(0,Sin(t*6.37f+seed))*.044f:0;
                body.Position=(age<0?launch:land)+Vector3.Up*(hop-brace*.042f);
                float wanted=nearGrain?Atan2(feet.X-grain.X,feet.Y-grain.Z):Atan2(feet.X-roost.X,feet.Y-roost.Z);
                facing=Mathf.LerpAngle(facing,wanted+glance*.46f,.133f);
                body.Rotation=P(.031f*Cos(t*4.19f)+peck*.391f+brace*.29f,facing,.033f*Sin(t*8+seed));
                neck.Rotation=P(1.351f*peck+.137f*Sin(t*8),glance*(1-peck),glance*.166f);
                tail.Rotation=P(.097f*Cos(t*5+seed)+peck*.277f,0,0);
                feetNode.Rotation=P(.084f*glance,0,0);
                return;
            }

            // Shallow, banked climb with a flare over the perch. The elbow
            // leads the wrist on a power stroke. The primaries tuck on return.
            float u=(float)age/duration;
            float r=.391f*u+.609f*Mathf.SmoothStep(0,1,u);
            var delta=land-launch;
            var right=P(delta.Z,0,-delta.X).Normalized();
            float turn=PI*r;
            float climb=2.028f*Sin(turn);
            var offset=right*(bend*Sin(turn))+Vector3.Up*climb;
            var path=launch.Lerp(land,r)+offset;
            var forward=delta+(right*bend+Vector3.Up*2.028f)*(PI*Cos(turn));
            float airborne=Mathf.SmoothStep(0,.22f,u)*(1-Mathf.SmoothStep(.79f,1,u));
            float phase=(age*Tau/11.72f+seed)*scale-.312f*Sin(3*turn);
            float stroke=Sin(phase);
            facing=Mathf.LerpAngle(fromYaw,Atan2(forward.X,forward.Z),Mathf.SmoothStep(0,.14f,u));
            float pitch=-Atan2(forward.Y,forward.Length())*.642f-.307f*(1-airborne);
            body.Position=path+P(0,-.038f*airborne*stroke,0);
            body.Rotation=P(pitch,facing,.259f*bend*Sin(turn));
            neck.Rotation=P(-pitch*.711f,0,0);
            feetNode.Rotation=P(airborne*1.429f,0,0);
            tail.Rotation=P(-.324f*(1-airborne)+.116f*Cos(phase),.063f*Sin(phase+.2f),0);
            for(int j=0;j<2;j++)
            {
                float side=j==0?-1:1;
                float lift=.274f+.921f*stroke;
                float sweep=.201f+.224f*Cos(phase);
                arm[j].Rotation=P(.163f*Cos(phase),side*sweep,side*lift);
                float returning=.5f+.5f*Cos(phase);
                hand[j].Rotation=P(.306f*Sin(phase),side*(.136f+.517f*returning),side*(-.153f-.61f*Cos(phase-.22f)));
            }
        }
    }
}

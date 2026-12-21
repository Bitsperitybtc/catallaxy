using System;
using Godot;
using Catallaxy.World;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal sealed partial class Landscape
{
    Canal? canal;
    void CanalLife(V eye,int time)
    {
        bool close=Abs(eye.X+7)<32 && Abs(eye.Y-8)<32 && !world.Config.Reduced;
        if(!close)
        {
            if(canal is not null)canal.Hide();
            return;
        }
        if(canal==null)
        {
            var watercolour=Joinery.Finish(grainTexture);
            watercolour.SetShaderParameter("reflected",.957f);
            paint.Add(watercolour);
            canal=new Canal(world,watercolour);
        }
        canal.Visit(time,evening);
    }
}

// Scenery is kept out of the roster, picking, sight checks and input.
// Float in a tight bend between the two bridges. When the evening song
// begins, drift under the lower span before the paper lights come through.
internal sealed class Canal
{
    const int steps=196,period=874;
    static readonly V[] course=new V[steps+1];
    static readonly float[] distances=new float[steps+1];
    static readonly Lazy<Shader> ripples=new(()=>ResourceLoader.Load<Shader>("res://Play/ripple.gdshader"));
    readonly Duck[] brood=new Duck[4];
    readonly Node3D bank=new();
    float tide;
    int seen=-1;
    static Canal()
    {
        for(int i=0;i<=steps;i++)
        {
            float a=Tau*i/steps;
            course[i]=new V(.77f*Cos(a)+.11f*Sin(3*a),2.29f*Sin(a));
            if(i!=0)distances[i]=distances[i-1]+V.Distance(course[i-1],course[i]);
        }
    }

    // Use arc length, including on the tight turns. Otherwise the ducklings
    // catch the lead bird and move through it whenever they turn upstream.
    internal static V Along(int now,int index,float drift)
    {
        int age=(now%period+period*2-index*65-(index==0?0:35))%period;
        float d=distances[^1]*age/period;
        int j=Array.BinarySearch(distances,d);
        j=Math.Clamp(j<0?~j:j,1,steps);
        V local=V.Lerp(course[j-1],course[j],(d-distances[j-1])/(distances[j]-distances[j-1]));
        float z=5.163f+local.Y+9.3f*drift;
        float sway=Sin(now*.021f+index*14.134f);
        float x=Province.River(z)+local.X+(index==0?.033f:.042f)*sway;
        return new V(x,z);
    }

    public Canal(Node3D owner,ShaderMaterial surface)
    {
        owner.AddChild(bank);
        for(int i=0;i<brood.Length;i++)brood[i]=new Duck(bank,i,surface,ripples.Value);
    }

    public void Hide(){if(bank.Visible)bank.Visible=false;}
    public void Visit(int tick,float dusk)
    {
        if(!bank.Visible)bank.Visible=true;
        if(seen==tick)return;
        float target=dusk>.05f?1:0;
        bool skip=seen<0 || Abs(tick-seen)>30;
        int span=skip?1:Math.Max(1,tick-seen);
        float last=tide;
        tide=skip?target:Mathf.MoveToward(tide,target,span/382f);
        seen=tick;
        for(int i=0;i<brood.Length;i++)
        {
            V q=Along(tick,i,tide);
            V before=Along(tick-span,i,skip?tide:last);
            V dir=(q-before)*(60f/span);
            brood[i].Swim(q,dir,tick,skip);
        }
    }

    sealed class Duck
    {
        readonly Node3D body=new(),neck=new();
        readonly ShaderMaterial rings=new();
        readonly MeshInstance3D water;
        readonly int index;
        readonly float size;
        float heading;
        public Duck(Node3D owner,int number,ShaderMaterial surface,Shader plume)
        {
            index=number;
            size=index switch {0=>1.009f,1=>.537f,2=>.489f,_=>.461f};
            var mesh=new Joinery(House.Herbalist);
            owner.AddChild(body);
            body.Scale=Vector3.One*size;
            body.AddChild(neck);
            neck.Position=P(0,.134f,.174f);
            mesh.Drake(body,neck,surface,index);
            rings.Shader=plume;
            water=new MeshInstance3D{Mesh=new PlaneMesh{Size=new(2.2f,2.4f)},MaterialOverride=rings,
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,Scale=Vector3.One*size};
            owner.AddChild(water);
        }

        public void Swim(V q,V velocity,int now,bool cut)
        {
            float a=Atan2(velocity.X,velocity.Y);
            heading=cut?a:Mathf.LerpAngle(heading,a,.158f);
            float hit=1-Mathf.SmoothStep(1.11f,1.411f,Abs(q.Y-10));
            bool visible=hit<1;
            if(visible!=body.Visible)body.Visible=water.Visible=visible;
            if(!visible)return;
            float t=now/60f;
            float turn=t*(index==0?2.36f:3.64f)+index*4.371f;
            float paddle=.043f*Sin(turn*4.72f);
            float feed=Mathf.SmoothStep(.877f,.981f,Sin(t*1.684f+index*1.711f))*
                Mathf.SmoothStep(.633f,.927f,Cos(t*.331f+index));
            float dip=feed*(index==0?1.13f:.843f);
            body.Rotation=P(.031f*Cos(turn)+dip*.426f,heading+paddle*.47f,.034f*Cos(.83f*turn)+paddle);
            body.Position=Clearing.Ground(q,.018f+.013f*Cos(turn)-hit*1.075f);
            neck.Rotation=P(.087f*Sin(turn*2.7f)+dip,.349f*Sin(.65f*turn)+.098f*Sin(2.91f*turn),.102f*Cos(turn));
            water.Position=Clearing.Ground(q,.007f);
            water.Rotation=P(0,heading,0);
            rings.SetShaderParameter("drift",new Vector4(t+index*19.7f,Math.Min(1,velocity.Length()),feed,hit));
        }
    }
}

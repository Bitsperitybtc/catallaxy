using Godot;
using System;
using Catallaxy.World;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class Landscape
{
    // Keep the entire footprint inside the original discovery circle.
    internal static V Origin(Landmark stop)=>stop.At-new V(0,2.116f);
    internal static V Approach(Landmark stop)=>stop.At+new V(1.306f,-.814f);
    sealed class Dial(Landmark site,MeshInstance3D jewel,ShaderMaterial enamel,ShaderMaterial gold)
    {
        public readonly Landmark Stop=site;
        public readonly MeshInstance3D Star=jewel;
        int marked=-1;
        float warmth;
        int awake=-500;
        public void Update(Playfield game,int time)
        {
            var caller=game.View?.You.Data;
            int state=caller?.Home==Stop.Id?2:caller?.Visited.Contains(Stop.Id)==true?1:0;
            bool quiet=game.Config.Reduced;
            float target=state*.5f;
            if(state!=marked)
            {
                if(marked==-1 || quiet)warmth=target;
                else if(state>marked)awake=time;
                marked=state;
                gold.SetShaderParameter("recall",target);
            }
            warmth=Mathf.MoveToward(warmth,target,.036f);
            int age=time-awake;
            float flare=quiet || age is <0 or >77?0:Sin(PI*age/77);
            enamel.SetShaderParameter("recall",warmth+flare*.73f);
            var p=Origin(Stop);
            float drift=quiet?0:Sin(time*.041f+p.X)*.061f;
            Star.Position=Clearing.Ground(p,1.596f+drift+flare*.312f);
            float turn=quiet?.29f:(time%460)*Tau/460+flare*PI;
            Star.Rotation=P(.051f,turn,0);
        }
    }

    void Waystones()
    {
        foreach(var place in Province.Places)
        {
            if(!Province.StoneEnabled(place.Id))continue;
            var at=Origin(place);
            var baseP=new Joinery(House.Guild).Plinth(world,place.Id);
            var gold=Dress(baseP,at,false,.47f);
            gold.SetShaderParameter("curb",.166f);
            faces.Add(new(gold,at,.728f));
            var gem=new Joinery(House.Guild).Prism(world,place.Id);
            var glass=Dress(gem,at,false,.446f);
            gem.Position=Clearing.Ground(at,1.596f);
            faces.Add(new(glass,at,.728f));
            stones.Add(new(place,gem,glass,gold));
        }
    }
    public bool Pointed(Vector2 mouse,out Landmark spot)
    {
        spot=default;
        foreach(var stone in stones)
        {
            var a=Origin(stone.Stop);
            if(V.DistanceSquared(a,world.Hero.At)>1200)continue;
            float z=world.ScaleAt(a);
            var crystal=world.Screen(stone.Star.Position);
            var delta=(mouse-crystal)/z;
            bool lens=delta.X*delta.X+.754f*delta.Y*delta.Y<.598f*.598f;
            var baseP=(mouse-world.Screen(a,.37f))/z;
            bool plinth=Abs(baseP.X)<.691f && baseP.Y is >-.481f and <.659f;
            if(!plinth && !lens)continue;
            spot=stone.Stop;
            return true;
        }
        return false;
    }
}

internal sealed partial class Joinery
{
    static Color Glint(string name)=>Paint(name,.014f);
    static string Spectrum(Stone id)=>id switch{
        Stone.Town=>"58f2cd",Stone.Meadow=>"9de375",Stone.Shrine=>"56d8ff",
        Stone.Pines=>"b695ee",Stone.Quarry=>"ff9a57",_=>"91bcff"
    };

    internal MeshInstance3D Plinth(Node3D owner,Stone id)
    {
        var c=Glint(Spectrum(id));
        bool north=id is Stone.Quarry or Stone.Ridge;
        var dark=Paint(north?"4a4960":"62566b",.503f);
        var face=Paint(north?"bcbcc8":"c3b19c",.551f);
        var vein=Paint("4a5368",.472f);
        Band(P(0,0,0),.841f,.077f,dark,12);
        Band(P(0,.074f,0),.736f,.112f,face,12);
        Band(P(0,.184f,0),.654f,.059f,brass,12);
        g.Pole(P(0,.234f,0),P(0,.351f,0),.649f,.522f,slate,12);
        g.Pole(P(0,.339f,0),P(0,.877f,0),.496f,.371f,face,8);
        for(int i=0;i<8;i++)
        {
            float a=Tau*i/8f;
            var side=P(Sin(a),0,Cos(a));
            var foot=side*.516f+P(0,.321f,0);
            var cap=side*.36f+P(0,.871f,0);
            Beam(foot,cap,.076f,vein);
            Beam(foot+side*.041f,cap+side*.063f,.034f,brass);
            float b=a+PI/8;
            var n=P(Sin(b),0,Cos(b));
            var mark=n*.441f+P(0,.582f,0);
            g.Box(mark,P(.159f,.159f,.079f),dark,b,.785f);
            g.Box(mark+n*.024f,P(.102f,.102f,.087f),brass,b,.785f);
            Nail(mark+n*.086f,.048f,c);
            g.Box(side*.681f+P(0,.196f,0),P(.126f,.126f,.071f),brass,a,.785f);
        }
        Band(P(0,.788f,0),.436f,.067f,walnut,8);
        g.Pole(P(0,.861f,0),P(0,.978f,0),.436f,.605f,slate,12);
        Band(P(0,.977f,0),.598f,.057f,brass,12);
        Band(P(0,1.036f,0),.518f,.021f,coal,12);
        Band(P(0,1.057f,0),.396f,.023f,c,12);
        // Old brass meridian, leaning into the sky above the bowl.
        var centre=P(0,1.602f,0);
        var up=P(0,.846f,-.534f);
        Vector3 Star(float a,float r)=>centre+r*(up*Cos(a)+Vector3.Right*Sin(a));
        for(int i=0;i<32;i++)
        {
            float a=Tau*i/32f,b=a+PI/16;
            Line(Star(a,.629f),Star(b,.629f),.029f,i%4==0?straw:brass,6);
            if(i%8==0)
            {
                var point=Star(a,.633f);
                g.Box(point,P(.176f,.176f,.128f),brass,0,.785f);
                Nail(point+P(0,.031f,.094f),.084f,vein);
                Nail(point+P(0,.058f,.156f),.053f,c);
            }
            else if(i%2==0)Line(Star(a,.587f),Star(a,.663f),.018f,oak,4);
        }
        for(int s=-1;s<=1;s+=2)
        {
            // Swept stone wings connect the two pivots to the foundation.
            var a=P(s*.408f,.816f,0);
            for(int i=0;i<8;i++)
            {
                float t=(i+1)/8f;
                var b=P(s*(.408f+.309f*Sin(t*2.35f)),.816f+.79f*t,0);
                g.Pole(a,b,.12f-.062f*(t-.125f),.12f-.062f*t,i<4?dark:brass,7);
                Line(a+P(0,0,.069f),b+P(0,0,.069f),.021f,straw);
                a=b;
            }
        }
        return g.Build(owner);
    }

    internal MeshInstance3D Prism(Node3D owner,Stone id)
    {
        var glass=Glint(Spectrum(id));
        for(int i=0;i<7;i++)
        {
            float a=i*Tau/7,b=(i+1)*Tau/7;
            var left=P(.319f*Sin(a),.024f,.319f*Cos(a));
            var right=P(.319f*Sin(b),.024f,.319f*Cos(b));
            var middle=P(.226f*Sin((a+b)*.5f),.244f,.226f*Cos((a+b)*.5f));
            var outwards=left+right;
            var tint=Tint(glass,i%2==0?.97f:.667f);
            g.Tri(left,right,P(0,-.441f,0),Tint(tint,.76f),outwards);
            g.Tri(left,right,middle,tint,outwards);
            var pale=Glint("fffed0");
            g.Tri(left,middle,P(0,.49f,0),i%3==1?pale:Tint(glass,.849f),outwards);
            g.Tri(middle,right,P(0,.49f,0),Tint(glass,1.295f),outwards);
        }
        return g.Build(owner);
    }
}

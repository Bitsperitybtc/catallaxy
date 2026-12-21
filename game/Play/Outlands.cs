using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using static Catallaxy.Geometry;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class Landscape
{
    static readonly Color marble=new("99a393"),feldspar=new("94aeb8"),moss=new("557753"),granite=new("595671"),
        verdigris=new("2a6769"),bleached=new("e8e4bc"),lichen=new("8ea151"),bronze=new("ad7945"),copper=new("94563a");
    readonly List<(MeshInstance3D Root,V At,float Span)> arches=[];
    float fog,stars,rain;
    bool firstSky=true;
    internal float Fog=>fog;
    internal float Rain=>rain;
    internal float Night=>stars;

    readonly ShaderMaterial distant=new(),engraved=new();
    void Outlands()
    {
        foreach(var material in new[]{distant,engraved})
        {
            material.Shader=ResourceLoader.Load<Shader>("res://Play/stone.gdshader");
            material.SetShaderParameter("grain",ground.GetShaderParameter("grain"));
        }
        distant.SetShaderParameter("aerial",1f);
        var pool=Province.Stop(Site.Pool).At;
        ground.SetShaderParameter("pool",new Vector2(pool.X,pool.Y-3.31f));
        ground.SetShaderParameter("lake",new Vector2(2200,0));
        var g=new Geometry();
        foreach(var rock in Province.Outcrops)
        {
            var a=Clearing.Ground(rock);
            Pixels.Shadow(world,treeShadow,a,3.54f);
            var col=rock.X>554?granite:marble;
            g.Ball(a+P(0,.41f,0),P(1.41f,1.51f,1.36f),Tint(col,.81f),8,5);
            g.Ball(a+P(-.52f,.61f,.071f),P(.96f,.86f,1.31f),col,7,5);
            g.Ball(a+P(.76f,.113f,.73f),P(.68f,.47f,.75f),Tint(col,.873f),6,4);
            var roof=rock.X>554?feldspar:lichen;
            g.Ball(a+P(-.26f,1.68f,0),P(.8f,.256f,.86f),roof,8,4);
            for(int j=0;j<4;j++)
                g.Box(a+P(.28f+.175f*j,.56f,1.1f-j*.118f),P(.037f,.64f-j*.1f,.155f),Tint(iron,.71f),0,.23f);
        }
        foreach(var stop in Province.Sites)
        {
            var site=stop.At;var a=Clearing.Ground(site);
            if(Province.Campfire(stop.Id))Tent(g,site);
            switch(stop.Id)
            {
                case Site.MoonGate:case Site.GladeGate:ForestGate(site);break;
                case Site.Fort:Gatehouse(g,true);break;
                case Site.Antlers:Idol(site);break;
                case Site.Pool:Lotus(g,a);break;
                case Site.Quarry:
                    g.Ball(a+P(0,1.15f,-1.47f),P(1.08f,1.87f,1.17f),stone);
                    for(int i=0;i<7;i++)
                    {
                        float y=.53f+.26f*i;
                        float dx=.3f*Sin(i*1.57f);
                        g.Box(a+P(dx,y,-.365f),P(.15f,.15f,.16f),brass,0,.785f);
                    }
                    break;
                case Site.Rail:case Site.VillageRail:Railcar(site,stop.Id==Site.Rail);break;
                case Site.Lift:Mine(g,site);break;
                case Site.Chimes:
                    for(int j=0;j<4;j++)
                    {
                        var pin=a+P(j*.42f-.71f,2.52f,-.41f);
                        float h=.34f+.11f*j;
                        g.Pole(pin,pin-P(0,h,0),.018f,.018f,brass);
                        g.Pole(pin-P(0,h+.25f,0),pin-P(0,h,0),.129f,.068f,brass);
                        g.Pole(pin-P(0,h+.25f,0),pin-P(.022f,h+.66f,0),.084f,.032f,red,4);
                    }
                    break;
            }
        }
        for(int x=205;x<553;x+=26)
        {
            var q=Province.OnRoad(x,x%4==1?4.7f:-4.7f);
            if(Province.Refuge(q) || !Province.Open(q))continue;
            var a=Clearing.Ground(q);
            g.Pole(a,a+P(0,1.71f,0),.38f,.25f,Tint(marble,.74f),6);
            g.Pole(a+P(0,1.64f,0),a+P(0,1.79f,0),.44f,.414f,moss);
            g.Ball(a+P(0,1.95f,0),P(.21f,.31f,.221f),brass,6,4);
            g.Ball(a+P(0,1.95f,.03f),P(.158f,.182f,.225f),new("a8f7db"),5,4);
            g.Pole(a+P(0,2.187f,0),a+P(0,2.536f,0),.521f,.055f,verdigris,4);
        }
        for(int i=0;i<6;i++)Ruins(Province.OnRoad(209+56*i,(i%2==0?-1:1)*(9+i%3*3)),i);
        var random=new Random(970);
        for(int i=0;i<70;i++)
        {
            var q=Province.OnRoad(200+350*random.NextSingle(),(i%2==0?1:-1)*(2.2f+8*random.NextSingle()));
            if(!Province.Open(q) || Province.Refuge(q) || Province.Ford(q))continue;
            var a=Clearing.Ground(q);
            for(int j=0;j<11;j++)
            {
                var place=a+P(Cos(j*2.43f)*random.NextSingle()*.92f,0,Sin(j*2.43f)*.92f);
                float h=.059f+.42f*random.NextSingle();
                var cap=place+P(.029f,h,0);
                g.Pole(place,cap,.037f,.029f,bleached,4);
                g.Ball(cap,P(.168f,.116f,.172f)*(h*2.83f),j%3==0?new("47d6c6"):new("84b9e8"),6,4);
                g.Ball(cap+P(-.051f,.096f,.044f),P(.049f,.035f,.055f),paper,4,3);
            }
        }
        g.Build(world).MaterialOverride=engraved;
        Highlands();
    }
    void HideBehind(Geometry mesh,V origin,float width)
    {
        var shape=mesh.Build(world);
        shape.MaterialOverride=engraved;
        Pixels.Shadow(world,treeShadow,Clearing.Ground(origin),1.32f*width);
        arches.Add((shape,origin,width));
    }
    void Front(V place,int now)
    {
        var zone=Province.Zone(place);
        var skyNow=Province.Sky(now,zone);
        float change=firstSky?1:.0074f;firstSky=false;
        fog=Mathf.MoveToward(fog,skyNow==Weather.Fog?1:0,change);
        rain=Mathf.MoveToward(rain,skyNow==Weather.Showers?1:0,change);
        stars=Mathf.MoveToward(stars,skyNow==Weather.Stars?1:0,change);
        ground.SetShaderParameter("mist",fog);ground.SetShaderParameter("midnight",stars);
        ground.SetShaderParameter("wet",rain);ground.SetShaderParameter("air",now/60f);
        if(Abs(place.X-804)<38 || Abs(place.X-129)<38)
        {
            undercurrent.SetShaderParameter("night",stars);
            undercurrent.SetShaderParameter("time",now/60f);
        }
        if(evening<=.01f)
        {
            var light=new Color("fff0d3").Lerp(new Color("bccaff"),Max(stars,Max(.68f*fog,.64f*rain)));
            sun.LightColor=light;
            sun.LightEnergy=.54f-.154f*fog-.209f*stars-.064f*rain;
            sky.AmbientLightColor=new Color("cbd8ff").Lerp(new Color("aab1ef"),stars);
        }
        foreach(var (root,at,width) in arches)
        {
            float dx=Abs(place.X-at.X),dz=at.Y-place.Y;
            if(dx>41 || Abs(dz)>37)continue;
            bool overlap=dx<width && dz is >-.75f and <11;
            if(!overlap)foreach(var other in world.Sim.Actors)
            {
                if(!other.Alive || Abs(at.X-other.At.X)>width || at.Y-other.At.Y is <0 or >9)continue;
                overlap=true;break;
            }
            float alpha=overlap?.86f:0;
            if(root.Transparency!=alpha)root.Transparency=Mathf.MoveToward(root.Transparency,alpha,.13f);
        }
        distant.SetShaderParameter("cloud_time",now/60f);
        distant.SetShaderParameter("darkness",stars);
        engraved.SetShaderParameter("darkness",stars*.82f+fog*.11f);
        DistanceView(place,now);
    }

    static void Ivy(Geometry g,Vector3 start,int pieces)
    {
        var old=start;
        for(int i=0;i<pieces;i++)
        {
            var next=start+P(.126f*Sin(i*.85f),-i*.196f,.075f*Cos(i));
            if(i>0)g.Pole(old,next,.024f,.024f,moss,4);
            g.Ball(next+P(.073f*(i%2==0?1:-1),0,.078f),P(.14f,.181f,.064f),i%3==0?lichen:moss,4,3);
            old=next;
        }
    }
    void Idol(V point)
    {
        var g=new Geometry();
        var p=Clearing.Ground(point)-P(0,0,1.78f);
        for(int i=0;i<4;i++)
        {
            var b=p+P(0,.28f*i,0);
            g.Pole(b,b+P(0,.271f,0),2.52f-i*.24f,2.47f-i*.25f,Tint(marble,.74f+i*.052f),10);
        }
        var a=p+P(0,1.06f,0);
        g.Pole(a,a+P(0,2.69f,0),1.46f,.839f,Tint(verdigris,.893f),11);
        g.Ball(a+P(0,2.77f,0),P(1.428f,.85f,.88f),moss,9,6);
        for(int j=-4;j<=4;j++)
        {
            var q=a+P(j*.26f,.1f,1.27f-Abs(j)*.072f);
            g.Pole(q,a+P(j*.136f,2.36f,.59f),.145f,.12f,Tint(marble,.725f+.137f*Sin(j*7.91f)),6);
        }
        var face=a+P(0,3.98f,.385f);
        g.Ball(face,P(1.17f,1.35f,1.077f),marble,13,9);
        g.Ball(face+P(0,-.52f,.687f),P(.624f,.48f,.58f),bleached);
        g.Ball(face+P(0,-.297f,1.193f),P(.22f,.13f,.119f),iron);
        g.Ball(face+P(0,.783f,-.22f),P(1.3f,.71f,1.14f),lichen,11,7);
        foreach(int s in new[]{-1,1})
        {
            var eye=face+P(s*.662f,.08f,.867f);
            g.Pole(eye-P(.29f*s,0,0),eye+P(.25f*s,.1f,-.17f),.066f,.034f,iron);
            g.Ball(eye-P(0,.165f,0),P(.052f,.114f,.057f),brass,5,4);
            g.Pole(face+P(.78f*s,.23f,0),face+P(1.91f*s,.764f,.055f),.32f,.048f,marble);
            var elbow=a+P(1.26f*s,1.84f,.691f);
            var palm=a+P(.561f*s,2.16f,1.76f);
            g.Pole(a+P(.94f*s,2.91f,0),elbow,.54f,.392f,verdigris,8);
            g.Pole(elbow,palm,.356f,.243f,marble,8);
            g.Ball(palm,P(.382f,.231f,.497f),marble);
            var baseP=face+P(.815f*s,.8f,-.3f);
            for(int j=0;j<5;j++)
            {
                var tip=baseP+P(s*(j==2?.794f:.32f),.419f-.062f*Sin(j),-.068f);
                g.Pole(baseP,tip,.202f-j*.032f,.181f-j*.03f,Tint(bronze,1.04f+.038f*j),7);
                if(j>=1)g.Pole(baseP,baseP+P(-s*.23f,.61f+.242f*Sin(j),0),.108f,.018f,brass);
                baseP=tip;
            }
            Ivy(g,face+P(.985f*s,.86f,.685f),s>0?13:7);
            Ivy(g,a+P(1.336f*s,2.74f,.762f),8);
        }
        g.Pole(a+P(0,2.1f,1.76f),a+P(0,2.51f,1.76f),.55f,.81f,bronze,10);
        g.Ball(a+P(0,2.635f,1.77f),P(.37f,.503f,.381f),new("6efce3"),7,4);
        for(int i=0;i<8;i++)g.Ball(face+P(Sin(i*.61f),1.363f-.173f*Sin(i),Cos(i*.61f)*.553f),P(.102f,.087f,.114f),paper,5,4);
        HideBehind(g,point-new V(0,1.71f),3.49f);
    }

    static void Lotus(Geometry g,Vector3 p)
    {
        for(int j=0;j<44;j++)
        {
            float angle=j*2.371f,radius=.75f+3.03f*((j*13)%43)/43;
            var a=p+P(Cos(angle)*radius,.014f,Sin(angle)*radius*.57f-3.12f);
            g.Ball(a,P(.36f,.048f,.26f),Tint(j%3==0?lichen:jade,.81f),7,3);
            if(j%5!=0)continue;
            for(int i=0;i<7;i++)
            {
                var d=P(Cos(i*.896f),0,Sin(i*.896f));
                g.Pole(a+d*.032f,a+P(0,.226f,0)+d*.233f,.087f,.014f,new("f8a5ba"),5);
            }
            g.Ball(a+P(0,.168f,0),P(.089f,.11f,.093f),paper,6,4);
        }
    }
    void ForestGate(V spot)
    {
        var g=new Geometry();
        var a=Clearing.Ground(spot)-P(0,0,1);
        for(int s=-1;s<=1;s+=2)
        {
            var p=a+P(2.42f*s,0,0);
            for(int i=0;i<7;i++)
            {
                var b=p+P(s*(.087f*Sin(i)+.33f*Cos(i*.481f)),.782f*i,Sin(i*.427f)*.6f);
                g.Pole(b,b+P(-s*.26f,.87f,.1f),.766f-i*.032f,.55f,Tint(barkWood,.88f+.12f*Sin(i)),8);
                g.Ball(b+P(.413f*s,.3f,.43f),P(.512f,.21f,.61f),i%2==0?moss:lichen,7,4);
            }
            for(int i=0;i<5;i++)
            {
                var q=p+P(s*.32f,1.63f,0);
                g.Pole(q,p+P(s*1.5f*Cos(i),0,2.26f*Sin(i)),.45f,.13f,wood,7);
            }
            var tip=p+P(-s*.61f,4.56f,.44f);
            g.Pole(tip,a+P(0,5.52f,.41f),.592f,.247f,barkWood,7);
            g.Ball(tip+P(0,.55f,0),P(1.86f,.426f,1.12f),moss);
            Ivy(g,tip+P(-s*.375f,.486f,.59f),6);
        }
        g.Box(a+P(0,4.801f,.784f),P(.94f,.94f,.269f),brass,0,.785f);
        g.Box(a+P(0,4.801f,.931f),P(.644f,.644f,.223f),verdigris,0,.785f);
        HideBehind(g,spot-new V(0,1.475f),3);
    }
    static readonly Color barkWood=new("62463d");
    void Ruins(V spot,int seed)
    {
        var g=new Geometry();
        var random=new Random(72+918*seed);
        var a=Clearing.Ground(spot);
        for(int j=-3;j<=3;j++)
        {
            int height=random.Next(2,7);
            for(int i=0;i<height;i++)
            {
                var q=a+P(j*1.019f+i%2*.51f,i*.47f,.17f*Sin(j));
                g.Box(q,P(.985f,.473f,.95f),Tint(marble,.73f+.35f*random.NextSingle()),.088f*Sin(i+j));
                if(i==height-1)
                {
                    g.Ball(q+P(.024f,.225f,0),P(.658f,.137f,.548f),moss,6,3);
                    if(j%2==0)Ivy(g,q+P(.19f,.32f,.526f),height*2);
                }
            }
        }
        var foot=a+P(-2.51f,0,.553f);
        g.Pole(foot,foot+P(0,5,0),.572f,.437f,Tint(marble,.72f),8);
        g.Box(foot+P(0,4.92f,0),P(1.26f,.419f,1.26f),marble);
        g.Pole(foot+P(0,5.1f,0),foot+P(0,5.712f,0),.922f,.23f,verdigris,4);
        Ivy(g,foot+P(.23f,5.1f,.679f),11);
        HideBehind(g,spot,4.03f);
    }
}

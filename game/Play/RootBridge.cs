using System;
using Catallaxy.World;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal sealed partial class Landscape
{
    bool rootBuilt;
    void ValeRun(V player,int time)
    {
        if(player.X< -6 || player.X>235 || Abs(player.Y)>103)return;
        LeavesFall(player,time);
        if(player.X<76)return;
        if(!rootBuilt)
        {
            rootBuilt=true;
            foreach(int s in new[]{-1,1})
            {
                Raise(Bellvale.Sill(s),40,()=>
                {
                    var j=new Joinery(House.Lodge);
                    j.FallenCrossing(s);
                    return ()=>WallFinish(j,Bellvale.Sill(s),new(4.5f,3.8f),0);
                });
            }
            Raise(Bellvale.MouthOfWood,40,()=>
            {
                var crown=new Joinery(House.Lodge);
                crown.FernGarland();
                return ()=>WallFinish(crown,Bellvale.MouthOfWood,new(3,5.3f),-.222f,1.076f);
            });
            var center=Province.Place(Stone.Shrine).At;
            Raise(center,40,()=>
            {
                var bell=new Joinery(House.Gauges);
                bell.SilverShrine();
                return ()=>WallFinish(bell,center,new(6.6f,6.17f),0);
            });
        }
    }
}

internal sealed partial class Joinery
{
    void AerialRoot(Vector3 root,Vector3 tip,float r,int turns,float lift)
    {
        var last=root;
        for(int i=1;i<=turns;i++)
        {
            float t=(float)i/turns;
            var p=root.Lerp(tip,t);
            float sag=Sin(PI*t);
            float turn=PI*t*2.711f;
            p+=P(.137f*Sin(turn),sag*(lift+.153f*Cos(turn*2)),.32f*sag*Sin(turn));
            float radii=r*(1.096f-.733f*t);
            g.Pole(last,p,radii+r*.749f/turns,radii,i%4==0?barkRidge:rot,8);
            Line(last+P(0,radii*.747f,radii*.558f),p+P(0,radii*.77f,radii*.671f),r*.142f,frond,5);
            if(i%3==1)
            {
                for(int l=0;l<4;l++)
                    Leaf(p,p+P(R(-.531f,.57f),R(.087f,.441f),R(-.44f,.414f)),.177f,l%3==0?leaves:fern);
            }
            if(i%6==2)Tumble(p+P(.037f,.075f,.294f),6,.021f);
            last=p;
        }
    }
    internal void FallenCrossing(int side)
    {
        int s=-side;
        // The last beam is splintered and hanging over the gorge. Close
        // the actual cliff lip with a low cut rail on the traversable face.
        for(int k=-5;k<=5;k++)
        {
            float z=k*.328f;
            float x=R(1.693f,2.724f);
            Box(s*.377f,.053f,z,2.593f,.112f,.309f,k%2==0?cedar:pine);
            Box(s*(.827f+x*.5f),-.12f,z,x-.418f,.128f,.308f,k%3==0?bottle:walnut,
                -s*R(.144f,.291f),.038f*Cos(k));
            var p=P(1.537f*s,.102f,z);
            var tip=p+P(s*R(.52f,1.113f),R(-.409f,-.161f),R(-.114f,.092f));
            g.Pole(p,tip,.171f,.018f,iShade(k),5);
            for(int j=0;j<3;j++)
                g.Pole(p+P(0,.01f,j*.063f),tip+P(-.214f*s,.121f,.07f*j),.037f,.001f,pith,4);
        }
        Color iShade(int k)=>k%2==0?oak:wharf;
        for(int t=-1;t<2;t+=2)
        {
            var a=P(s*.37f,1.837f,t*2.274f);var b=P(2.072f*s,-.418f,1.858f*t);
            Beam(a-P(0,.53f,0),b,.113f,bottle);
            AerialRoot(a+P(0,.57f,.061f),b+P(s*.866f,-1.426f,-.486f*t),.331f,13,.157f);
            AerialRoot(a+P(0,.076f,.281f),b+P(s*1.03f,-2.116f,.12f*t),.218f,15,.346f);
            Tumble(a+P(.13f*s,.084f,.334f),17,-.057f*s);
            var iron=P(s*1.421f,0,t*1.526f);
            TrawlCap(iron,.66f,bottle,.092f);
            if(t==1)SpanRope(iron+P(0,.45f,0),iron+P(0,.475f,-3.052f),.171f,.051f);
            var anchor=P(s*1.834f,-.284f,t*1.254f);
            Beam(anchor,anchor+P(s*1.707f,-2.714f,.265f),.226f,wharf);
            for(int j=0;j<9;j++)
            {
                var p0=anchor+P(s*.19f*j,-.296f*j,.236f);
                g.Box(p0,P(.261f,.172f,.496f),j%3==0?inkBlue:spar,0,-s*.414f);
            }
        }
        var sidePost=P(-2.342f,.022f,2.451f);
        for(int k=0;k<6;k++)Brake(sidePost,1.033f*k,.83f,k%5);
    }

    internal void SillStone(Pitch w)
    {
        bool far=Abs(w.Variant)==3;
        float h=far?4.387f:Abs(w.Variant)==2?3.826f:2.938f;
        int s=Sign(w.Variant);
        float width=w.Half.X*1.64f;
        Box(0,.108f,0,width*1.173f,.417f,width*1.07f,salt);
        for(int j=0;j<8;j++)
        {
            float y=.226f+(j+.5f)*h/8;
            float spread=j%5==1?1.061f:1;
            var tint=Tint(j%3==0?tracery:chalkBlue,R(.722f,.991f));
            Box(.024f*Sin(j),y,.023f*Cos(j),width*spread,h/8-.026f,width*.914f,tint,
                .037f*Sin(j*21),R(-.083f,.074f));
        }
        Box(0,h+.197f,0,width*1.143f,.32f,width*1.043f,inkBlue);
        Box(0,h+.353f,0,width*1.162f,.071f,width*1.061f,brass);
        Box(0,h+.527f,0,width*1.203f,.287f,width*1.085f,chalkBlue);
        MossCrown(P(0,h+.668f,0),width*.794f,Math.Abs(w.Variant));
        float r=.563f*width;
        var a=P(.168f*s,h+.473f,.25f);
        var b=P(.367f*s,-.131f,r+.432f);
        var start=P(-.301f*s,h+.674f,.11f);
        AerialRoot(start,P(-r*s,.04f,r),.232f,19,.063f);
        AerialRoot(a,b,.334f,16,-.224f);
        for(int j=0;j<9;j++)
        {
            var p=P(R(-.612f,.554f),h+.694f,R(-.172f,.446f));
            Brake(p,j*.844f,.812f,j%5);
        }
        for(int j=0;j<4;j++)Tumble(P((.273f*j-.434f)*width,h+.612f,.537f*width),10+j*3,-.033f);
        if(far)
        {
            var q=P(0,3.17f,.544f*width);
            g.Box(q,P(.84f,1.398f,.161f),wharf,0,.131f);
            g.Box(q+P(.026f,.017f,.094f),P(.76f,1.19f,.126f),bottle,0,.131f);
            GateMark(q+Vector3.Back*.164f,Ward.Ferns,.89f);
        }
        Lantern(P(.71f,.938f,r+.03f),1.299f,far?tideBlue:wine);
    }

    internal void FernGarland()
    {
        var p=P(0,4.581f,0);
        for(int i=-1;i<2;i+=2)
        {
            var start=p+P(0,0,i*4.516f);
            AerialRoot(start,p+P(-.377f,-.517f,i*.071f),.218f,23,-.297f);
            SpanRope(start,p+P(.118f,-1.368f,0),.691f,.031f);
            for(int j=1;j<=6;j++)
            {
                float t=j/6f;
                var top=start.Lerp(p+P(.118f,-1.368f,0),t)-P(0,4*t*(1-t)*.691f,0);
                var tail=top-P(.069f,.433f+.162f*Cos(j*1.731f),.068f);
                Nail(top,.057f,brass);
                Leaf(top,tail,.134f,j%2==0?tea:buoyRed);
                if(j%2==0)Tumble(top+P(-.118f,.164f,0),5,.027f);
            }
        }
        RiverKite(p-P(0,1.394f,0),1.321f);
    }

    internal void SilverShrine()
    {
        // The old gate and the surrounding paths remain in place. A new
        // comb of individually hung wires takes its rhythm from the wheel.
        var centre=P(0,3.577f,-3.479f);
        for(int s=-1;s<2;s+=2)
        {
            var beamEnd=centre+P(s*3.823f,1.146f,0);
            AerialRoot(P(s*4.27f,-.139f,-4.182f),beamEnd,.238f,15,.543f);
            SpanRope(beamEnd,centre+P(s*.19f,1.22f,0),.374f,.037f);
            MossCrown(beamEnd+P(.03f,.043f,0),.812f,2);
            for(int i=0;i<8;i++)
            {
                var high=centre+P(s*(.674f+.226f*i),-.058f+.031f*i,.275f);
                var low=high-P(0,.561f+.293f*Sin(i+1.311f*s)+.053f*i,0);
                Line(high,low,.013f,brass,4);
                Line(low+P(0,-.353f,0),low,.041f,i%3==0?inlay:brass);
                Nail(low-P(0,.379f,0),.047f,cream);
            }
            Lantern(centre+P(s*2.789f,-.694f,.478f),1.064f,buoyRed);
            var ground=P(4.137f*s,.02f,-3.972f);
            MossCrown(ground,.811f,2);
            for(int k=0;k<7;k++)Brake(ground,.885f*k,1.383f,k%5);
        }
        for(int i=0;i<37;i++)
        {
            float t=i*Tau/37;
            float r=3.543f+R(-.12f,.18f);
            var q=P(Sin(t)*r,.037f,Cos(t)*r);
            g.Box(q,P(.563f,.087f,.27f),Tint(i%4==2?inlay:tracery,R(.652f,1.07f)),t);
        }
    }
}

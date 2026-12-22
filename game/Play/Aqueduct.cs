using System;
using Catallaxy.World;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class Landscape
{
    readonly System.Collections.Generic.List<ShaderMaterial> channels=[];
    readonly bool[] archesBuilt=new bool[Bellvale.Flumes.Length];
    void Arcades(V player,int tick)
    {
        if(player.X is < -89 or >128 || player.Y is >19 or < -140)return;
        bool busy=false;
        for(int i=0;i<archesBuilt.Length;i++)
        {
            if(archesBuilt[i])continue;
            var flow=Bellvale.Flumes[i];
            float d=V.DistanceSquared(player,flow.Center);
            if(d>57*57 || d>37*37 && busy)continue;
            archesBuilt[i]=busy=true;
            int arch=i;
            Raise(flow.Center,37,()=>
            {
                var a=new Joinery(House.Gauges);
                a.HighArch(flow,arch);
                return ()=>
                {
                    var extent=V.Abs(flow.B-flow.A)*.5f+new V(1.46f);
                    var surface=WallFinish(a,flow.Center,extent,flow.Angle,1.072f,.73f);
                    surface.SetShaderParameter("conduit",true);channels.Add(surface);
                };
            });
        }
        foreach(var stream in channels)stream.SetShaderParameter("breeze",tick/60f);
        WaterNotes(player,tick);
    }
}

internal sealed partial class Joinery
{
    static readonly Color
        chalkBlue=Paint("b2c5bd",.536f),clayWhite=Paint("e5e3c9",.549f),tracery=Paint("91a6a7",.532f),
        inlay=Paint("369a96",.442f),salt=Paint("73868b",.526f),oxblood=Paint("9c5650",.519f),
        alabaster=Paint("fff3d4",.496f),inkBlue=Paint("314156",.428f),poolGreen=Paint("48aeae",.415f);

    internal void ColumnFoot(Pitch w)
    {
        float h=w.Variant*.001f;
        void Base(float height,float width,float depth,Color c)=>Box(0,height,0,width,depth,width,c);
        Base(.06f,2.788f,.28f,salt);
        Base(.235f,2.624f,.212f,tracery);
        Base(.47f,2.483f,.33f,clayWhite);
        Base(.62f,2.292f,.084f,inlay);
        Base(.763f,2.356f,.184f,chalkBlue);
        float shaftTop=h-.866f;
        Base((shaftTop+.8f)*.5f,1.782f,shaftTop-.801f,salt);
        // Dress every face. The viewer can walk around either abutment.
        const int steps=12;
        float rise=(shaftTop-.844f)/steps;
        for(int k=0;k<4;k++)
        {
            float angle=k*PI/2;
            Vector3 Face(float x,float y,float z)=>P(x,y,z).Rotated(Vector3.Up,angle);
            for(int j=0;j<steps;j++)
            {
                float y=.87f+(j+.5f)*rise;
                float split=j%2==0?.211f:-.242f;
                bool whole=j%4==0;
                Color tone=j switch{0=>tracery,5 or 9=>clayWhite,_=>chalkBlue};
                var c=Tint(tone,R(.861f,1.044f));
                if(whole)g.Box(Face(0,y,.912f),P(1.985f,rise-.023f,.17f),c,angle);
                else
                {
                    g.Box(Face(-.5f+split*.5f,y,.911f),P(.984f+split,rise-.019f,.161f),c,angle);
                    g.Box(Face(.5f+split*.5f,y,.916f),P(.983f-split,rise-.016f,.164f),Tint(c,R(.872f,1.117f)),angle);
                }
            }
            Line(Face(-.909f,.811f,.989f),Face(-.909f,shaftTop,.989f),.136f,clayWhite,7);
            Line(Face(-.909f,.93f,1.051f),Face(-.909f,shaftTop,1.051f),.042f,inlay,6);
            for(int i=0;i<4;i++)g.Box(Face(-.884f,1.143f+i*1.623f,.949f),P(.323f,.152f,.344f),tracery,angle);
            g.Box(Face(0,1.849f,.995f),P(.663f,1.911f,.067f),inkBlue,angle);
            g.Box(Face(0,1.808f,1.03f),P(.483f,1.795f,.064f),inlay,angle);
            for(int i=0;i<3;i++)
                g.Box(Face(0,1.224f+.541f*i,1.077f),P(.308f,.308f,.039f),i==1?brass:clayWhite,angle,PI/4);
            var cress=Face(.914f,3.126f,1.042f);
            if(k==0 && w.At.Y< -47)
            {
                Beam(cress-P(.266f,.264f,.233f),cress+P(.174f,0,.423f),.122f,slate);
                Lantern(cress+P(.024f,-.41f,.313f),.862f,inlay);
            }
            if(k==0 || k==1)
            {
                var place=Face(.44f,.692f,1.134f);
                for(int i=0;i<12;i++)
                {
                    var q=place+Face(R(-.45f,.411f),0,R(-.12f,.09f));
                    Leaf(q,q+P(R(-.26f,.279f),R(.19f,.686f),R(.101f,.274f)),R(.072f,.163f),i%2==0?leaves:fern);
                }
            }
        }
        Base(2.922f,2.146f,.218f,clayWhite);
        Base(3.179f,2.313f,.196f,tracery);
        Base(3.314f,2.382f,.058f,brass);
        Base(shaftTop,2.091f,.161f,salt);
        Base(shaftTop+.171f,2.126f,.207f,clayWhite);
        Base(shaftTop+.368f,2.296f,.192f,inkBlue);
        Base(shaftTop+.469f,2.321f,.074f,brass);
        Base(shaftTop+.62f,2.129f,.214f,chalkBlue);
        Base(shaftTop+.773f,2.139f,.096f,inlay);
        Base(shaftTop+.868f,1.951f,.101f,poolGreen);
        foreach(int s in new[]{-1,1})
        foreach(int t in new[]{-1,1})
        {
            float x=.947f*s,z=.955f*t;
            Box(x,h+.192f,z,.522f,.551f,.524f,clayWhite);
            Box(x,h+.486f,z,.596f,.125f,.574f,tracery);
            Box(x,h+.561f,z,.486f,.11f,.501f,inkBlue);
            g.Pole(P(x,h+.599f,z),P(x,h+1.106f,z),.335f,.016f,inlay,4);
            Nail(P(x,h+1.113f,z),.092f,brass);
        }
        if(w.At.X<4 || w.At.Y< -59)
        {
            Tumble(P(-.914f,h+.472f,1.316f),21,.012f);
            Tumble(P(.922f,3.356f,1.209f),13,-.023f);
        }
    }

    // Half-ellipse in a vertical plane. Every voussoir has a separate
    // intrados, reveal and top edge. A missing keystone leaves real space.
    internal void HighArch(Conduit flow,int index)
    {
        float half=flow.Length*.5f;
        float h=flow.Height;
        const int n=23;
        float w=half-1.024f,baseY=3.294f;
        float rise=h-baseY-1.56f;
        bool gap=flow.Broken;
        int brokenAt=gap && half>7?3:5;
        Vector3 Edge(float i,float r,float z)
        {
            float angle=PI*i/n;
            return P((w+r)*Cos(angle),baseY+(rise+r)*Sin(angle),z);
        }
        for(int j=0;j<n;j++)
        {
            if(gap && j>=brokenAt && j<17)continue;
            bool key=j==n/2;
            Color color=Tint(key?alabaster:j%4==0?chalkBlue:clayWhite,R(.834f,1.107f));
            float a=j+.018f,b=j+.982f;
            float depth=key?1.236f:.99f;
            var left=Edge(a,0,depth);var right=Edge(b,0,depth);
            var toward=-Edge(j+.5f,0,0)+P(0,baseY,0);
            g.Quad(left,right,right-P(0,0,2*depth),left-P(0,0,2*depth),Tint(color,.747f),toward);
            foreach(int s in new[]{-1,1})
            {
                var side=Vector3.Back*s;
                void Course(float l,float r,float d,Color c)
                {
                    var start=Edge(a,l,d*s);var end=Edge(b,l,d*s);
                    var high=Edge(b,r,d*s);var low=Edge(a,r,d*s);
                    g.Quad(start,end,high,low,c,side);
                    g.Quad(low,high,high-side*.119f,low-side*.119f,Tint(c,1.09f),-toward);
                    g.Quad(start,low,low-side*.196f,start-side*.196f,Tint(c,.73f),low-high);
                }
                Course(-.039f,.086f,depth+.065f,inlay);
                Course(.081f,.672f,depth,color);
                Course(.67f,.81f,depth+.076f,quartz);
                Course(.807f,.926f,depth+.038f,salt);
                Vector3 c=Edge(a,.689f,.814f*s),d=Edge(b,.689f,.814f*s);
                g.Quad(c,d,P(d.X,h-.561f,d.Z),P(c.X,h-.561f,c.Z),Tint(chalkBlue,.931f+.042f*Sin(j)),side);
                if(key || j%4==1)
                {
                    var at=Edge(j+.5f,.393f,(depth+.04f)*s);
                    Nail(at,key?.211f:.096f,key?brass:tracery);
                }
            }
        }
        if(gap)
        {
            for(int s=-1;s<2;s+=2)
            {
                var face=Edge(s>0?brokenAt:17,0,.981f);
                var back=face-P(0,0,1.962f);
                var cap=P(face.X,h-.56f,.981f);
                g.Quad(face,back,cap-P(0,0,1.962f),cap,Tint(salt,.91f),s*Vector3.Left);
                for(int t=0;t<6;t++)
                    g.Box(face+P(.101f*s,t*.287f,-.977f),P(.46f,.288f,1.877f),Tint(chalkBlue,R(.762f,1.127f)),0,.14f*s);
            }
        }
        const int stones=18;
        float length=2*(half-.882f)/stones;
        for(int i=0;i<stones;i++)
        {
            if(gap && i>=3 && i<18-(half>7?1:3))continue;
            float x=(i+.5f-.5f*stones)*length;
            Box(x,h-.433f,0,length+.008f,.788f,1.85f,grout);
            Box(x,h+.031f,0,length+.011f,.067f,1.309f,Mark(poolGreen,.207f));
            foreach(int s in new[]{-1,1})
            {
                float z=s*.86f;
                Color shade=i%5==1?tracery:i%2==0?chalkBlue:clayWhite;
                Box(x,h-.602f,z,length-.009f,.231f,.352f,inkBlue);
                Box(x,h-.477f,z,length+.01f,.061f,.398f,brass);
                Box(x,h-.222f,z,length-.011f,.421f,.324f,shade);
                Box(x,h+.156f,z,length-.008f,.364f,.364f,tracery);
                Box(x,h+.347f,z,length+.002f,.083f,.406f,clayWhite);
                if(i%3==index%3)Box(x,h-.226f,z+s*.196f,.222f,.224f,.043f,blueTile,PI/4);
                if(s>0 && (i+index)%6==0)
                {
                    var point=P(x,h+.391f,1.07f);
                    Tumble(point,6+index%7,.034f);
                    Tumble(point+P(-.175f,0,0),5,-.057f);
                }
            }
        }
        if(!gap && index%2==0)
        {
            var bell=P(0,baseY+rise-.806f,0);
            Line(bell,bell+P(0,.881f,0),.041f,brass);
            Lantern(bell-P(0,.076f,0),.814f,inkBlue);
            RiverKite(bell+P(0,-.839f,0),.809f);
            Line(bell-P(0,.397f,0),bell-P(0,.817f,0),.016f,oak,4);
        }
    }
}

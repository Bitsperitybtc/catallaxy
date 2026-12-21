#nullable enable
using System;
using Catallaxy.World;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal sealed partial class Landscape
{
    Gull[]? gulls;
    internal int Departures{get;private set;}
    internal int Landings{get;private set;}
    void Shorebirds(V eye,int now)
    {
        if(eye.Y<46 || Abs(eye.X-13)>39)return;
        gulls??=[
            new(world,new(10.456f,92.779f),.802f,-1,0),
            new(world,new(15.544f,92.779f),.802f,1,1),
            new(world,new(8.099f,89.876f),1.231f,-1,2),
            new(world,new(17.901f,89.876f),1.231f,1,3)];
        foreach(var bird in gulls)
        {
            var gap=V.DistanceSquared(eye,bird.Perch);
            foreach(var u in world.Sim.Actors)
            {
                if(u==world.Hero || u.Wild || u.Hidden || !u.Alive || Abs(u.At.Y-eye.Y)>24)continue;
                gap=Min(gap,V.DistanceSquared(u.At,bird.Perch));
            }
            int action=bird.Stir(now,gap,world.Config.Reduced);
            if(action==1)Departures++;
            if(action==-1)Landings++;
        }
    }

    sealed class Gull
    {
        public readonly V Perch;
        readonly Node3D body=new(),head=new(),folded=new(),feet=new();
        readonly Node3D[] arms=[new(),new()],hands=[new(),new()];
        readonly float top;
        readonly int side,index;
        readonly int length;
        int began=int.MinValue/2,circle;
        bool flying,keepTurning;
        public Gull(Node3D world,V p,float h,int bank,int id)
        {
            Perch=p;top=h;side=bank;index=id;
            length=506+91*id;
            world.AddChild(body);
            body.AddChild(head);body.AddChild(folded);body.AddChild(feet);
            head.Position=P(0,.134f,.141f);
            var g=new Geometry();
            Color pearl=new("fff4db"),ash=new("8ea1b3"),ink=new("25364d"),beak=new("ea8b42");
            g.Ball(P(0,.026f,.014f),P(.171f,.167f,.316f),pearl,11,7);
            g.Ball(P(0,.092f,-.051f),P(.154f,.137f,.283f),ash,9,5);
            g.Ball(P(0,.109f,.154f),P(.136f,.138f,.166f),pearl,9,6);
            for(int i=-2;i<=2;i++)
            {
                var a=P(.045f*i,.052f,-.187f);
                var b=a+P(i*.036f,.027f,-.244f+.033f*Abs(i));
                g.Pole(a,b,.055f,.029f,ash,5);
                g.Pole(b,b+P(.012f*i,.027f,-.122f),.041f,.005f,ink,5);
            }
            g.Build(body);
            g.Clear();
            g.Ball(P(0,.131f,.086f),P(.119f,.127f,.138f),pearl,11,7);
            g.Pole(P(0,.114f,.174f),P(0,.092f,.395f),.06f,.012f,beak,7);
            g.Pole(P(0,.076f,.228f),P(0,.077f,.361f),.038f,.014f,beak,6);
            for(int s=-1;s<2;s+=2)
            {
                g.Ball(P(.114f*s,.149f,.157f),Vector3.One*.026f,ink,6,4);
                g.Ball(P(.105f*s,.174f,.067f),Vector3.One*.043f,ash,6,4);
            }
            g.Build(head);
            g.Clear();
            for(int s=-1;s<2;s+=2)
            {
                var a=P(.061f*s,-.056f,.008f);var b=P(.076f*s,-.241f,.052f);
                g.Pole(a,b,.018f,.012f,beak,6);
                g.Ball(b+P(0,-.013f,.031f),P(.038f,.019f,.089f),beak,6,3);
            }
            g.Build(feet);
            g.Clear();
            for(int s=-1;s<2;s+=2)
            {
                var start=P(.121f*s,.091f,.138f);
                var end=P(.094f*s,.082f,-.226f);
                g.Pole(start,end,.083f,.097f,ash,8);
                g.Pole(end,end+P(-.016f*s,.017f,-.211f),.1f,.041f,ink,7);
                g.Pole(start+P(.048f*s,-.041f,0),end+P(.048f*s,-.05f,-.083f),.043f,.036f,pearl,5);
            }
            g.Build(folded);
            for(int i=0;i<2;i++)
            {
                int s=i==0?-1:1;
                body.AddChild(arms[i]);arms[i].AddChild(hands[i]);
                arms[i].Position=P(.126f*s,.117f,.084f);
                var joint=P(.389f*s,0,.134f);hands[i].Position=joint;
                g.Clear();
                for(int k=0;k<8;k++)
                {
                    float f=k*.125f;
                    var start=joint*f;
                    var stop=joint*(f+.148f);
                    var a=start-P(0,.034f,.352f-.079f*f);
                    var b=stop-P(0,.021f,.317f-.083f*f);
                    foreach(float face in new[]{-1f,1f})
                    {
                        var normal=Vector3.Up*face;
                        g.Quad(start,stop,b,a,face>0?ash:pearl,normal);
                        g.Tri(a,b,(a+b)*.5f-P(0,.018f,.087f),pearl,normal);
                    }
                }
                g.Pole(Vector3.Zero,joint,.051f,.042f,pearl,6);
                g.Build(arms[i]);
                g.Clear();
                for(int j=0;j<7;j++)
                {
                    var q=P(j*.019f*s,-.019f,-.041f*j);
                    var b=P(s*(.55f-j*.042f),-.021f,-.291f-.028f*j);
                    g.Pole(q,b,.053f,.031f,ash,5);
                    g.Pole(b,b+P(.128f*s,-.024f,-.077f),.044f,.006f,j==6?pearl:ink,5);
                }
                g.Build(hands[i]);
            }
            body.Scale=Vector3.One*(index%2==0?.946f:1.034f);
            KeepStill(0);
        }

        void KeepStill(float age)
        {
            float turn=Sin(.939f*age+2.67f*index);
            body.Position=Clearing.Ground(Perch,top+.248f+.009f*Sin(4.47f*age));
            body.Rotation=P(0,side*(.91f+.448f*turn),0);
            feet.Rotation=Vector3.Zero;
            head.Rotation=P(.031f+.459f*Pow(Max(0,Sin(3.43f*age+.7f)),9),turn*.761f,.03f);
            folded.Visible=true;
            foreach(var arm in arms)arm.Visible=false;
        }

        Vector3 Air(float progress)
        {
            float t=progress*Tau;
            float lift=Sin(PI*progress);
            float across=side*((5.471f+.844f*index)*Sin(t)+3.142f*(1-Cos(t)));
            float rise=lift*(2.831f+.474f*index)+1.146f*Sin(PI*1.93f*progress)*lift;
            if(keepTurning && progress>.56f || circle>0 && progress<.5f)
                rise=Max(rise,2.117f+.296f*index+.273f*Sin(t));
            return Clearing.Ground(Perch+new V(across,(1-Cos(t))*(3.348f+.431f*index)+.664f*Sin(2*t)),
                top+.248f+rise);
        }

        internal int Stir(int now,float gap,bool quiet)
        {
            float age=now/60f;
            int action=0;
            if(quiet){flying=false;KeepStill(age);return 0;}
            if(!flying && gap<12.93f && now-began>length+227)
            {
                began=now+index*5;circle=0;keepTurning=false;flying=true;action=1;
            }
            int step=now-began;
            if(flying && step<length*.57f)keepTurning=gap<12.57f && circle<2;
            if(flying && step>length)
            {
                if(keepTurning){circle++;began=now;step=0;}
                else{flying=false;action=-1;}
            }
            if(!flying || step<0){KeepStill(age);return action;}
            float f=step/(float)length;
            float phase=(step+index*9)*.2618f;
            float outside=Max(Mathf.SmoothStep(.61f,.93f,f),1-Mathf.SmoothStep(.11f,.36f,f));
            float flutter=.167f+.733f*outside;
            var tangent=Air(f+.005f)-Air(f-.005f);
            float ang=Atan2(tangent.X,tangent.Z);
            var b=Air(f);
            b.Y+=.058f*flutter*Cos(phase);
            body.Position=b;
            body.Rotation=P(-.069f-.187f*Cos(PI*f),ang,-side*Sin(f*PI)*.37f);
            head.Rotation=P(.066f,.067f*Sin(age),0);
            feet.Rotation=P(Mathf.SmoothStep(.013f,.147f,Min(circle>0?1:f,keepTurning?1:1-f))*1.41f,0,0);
            folded.Visible=false;
            for(int i=0;i<2;i++)
            {
                float s=i==0?-1:1;
                arms[i].Visible=true;
                arms[i].Rotation=P(0,-.087f*s,s*(.147f+flutter*Sin(phase)));
                hands[i].Rotation=P(0,.023f*s,s*(-.271f+.536f*flutter*Sin(phase-1.446f)));
            }
            return action;
        }
    }
}

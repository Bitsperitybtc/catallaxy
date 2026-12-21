using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class SpellArt
{
    MeshInstance3D? ember;
    readonly List<MeshInstance3D> sparks=[];
    void Cinders(Playfield game)
    {
        int count=0;
        if(!game.Config.Reduced && game.InMatch && game.View?.People.Arena?.Fort!=null)
        {
            foreach(var e in game.Feedback)
            {
                if(e.Slot!=Slot.R || e.Spark!=Spark.Burst || game.Sim.At(e.Actor)?.Kind!=Kind.Iven)continue;
                int age=game.Time-e.Tick;
                if(age<1 || age>49)continue;
                V source=Abs(e.At.X-Citadel.Gate)<Abs((e.At+e.Direction).X-Citadel.Gate)?e.At:e.At+e.Direction;
                if(Abs(source.X-Citadel.Gate)>8 || V.DistanceSquared(source,game.Hero.At)>24*24)continue;
                if(ember==null)
                {
                    var g=new Geometry();
                    g.Pole(Vector3.Down*.49f,Vector3.Zero,.001f,.071f,new("ee942e"),4);
                    g.Pole(Vector3.Zero,Vector3.Up*.53f,.072f,.003f,new("fff7a4"),4);
                    ember=g.Build(root,false);ember.Visible=false;
                }
                // Follow the outward line of the towers once the wave
                // reaches the walls. No particles before the contact frame.
                for(int i=0;i<16 && count<48;i++)
                {
                    float t=(age-i%7)/42f;
                    if(t<=0 || t>=1)continue;
                    float q=i*2.39f,spread=2.7f*t;
                    float y=1.81f+(13.9f+3.45f*Cos(q))*t-12.72f*t*t;
                    var point=new V(Mathf.Lerp(source.X,Citadel.Gate+1.23f,t)+Sin(q)*spread,
                        source.Y+(Cos(q)*1.8f+Math.Sign(source.Y-War.Center.Y)*4.7f)*t);
                    var star=Take(sparks,ember,count++);
                    star.Position=Clearing.Ground(point,y);
                    star.Rotation=new(.36f*Cos(q),.5f*Sin(q),-.4f-t*1.65f);
                    star.Scale=new Vector3(1,.67f,1)*Max(.13f,1.08f-t);
                }
            }
        }
        for(int i=count;i<sparks.Count;i++)sparks[i].Visible=false;
    }
}

using System;
using Catallaxy.World;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class Landscape
{
    static bool OrchardCountry(V q)=>q.X< -31.5f && q.X> -126 && Abs(q.Y)<Min(68,-q.X*.862f+6);
    static bool KeepView(V p)
    {
        foreach(var part in Bellvale.Works)
        {
            if(part.Type==Work.Terrace)continue;
            var d=p-part.At;
            if(Abs(d.X)<part.Half.X+2.86f && d.Y>=-part.Half.Y-1 && d.Y<part.Half.Y+7.61f)return true;
        }
        return false;
    }
    static void GroveRow(Planting plan,int tx,int ty)
    {
        if(tx< -6 || tx>=-1 || Math.Abs(ty)>3)return;
        // Jitter along one set of furrows, allocated to a single ground
        // cell each. Crossing the corner cannot duplicate an apple tree.
        Random dice=new(unchecked(tx*34721+ty*9119+918293));
        float F()=>dice.NextSingle();
        var drift=plan.Petals;
        for(int i=0;i<4;i++)
        for(int j=0;j<3;j++)
        {
            float x=tx*Width+1.684f+i*6+.68f*j+(F()-.5f)*1.865f;
            float z=ty*Width+4.02f+j*8+1.81f*Sin(.096f*x-.017f*ty)+(F()-.5f)*1.54f;
            var q=new V(x,z);
            if(!OrchardCountry(q) || !Bellvale.Bounds(q) || !Province.Open(q) ||
                InFurrow(x,z) || KeepView(q) || V.DistanceSquared(q,new(-77,-41))<36 ||
                V.DistanceSquared(q,new(-84,33))<168 || V.DistanceSquared(q,new(-62,-22))<32)continue;
            float s=.781f+.344f*F();
            int choice=dice.Next(12);
            if((i+j+ty*17)%3==0)choice=choice/4*4;
            var basePos=P(x,.013f,z);
            plan.Grove.Add(new(Tree.Apple,q,s,choice));
            if(choice%4!=0)
            {
                var r=new Random((int)(x*9186+z*10262));
                float B()=>r.NextSingle();
                for(int j2=0;j2<7;j2++)
                {
                    var color=new Color(j2%3==0?"ffd0ae":"fff3df");
                    PatchBlossom(drift,basePos+P(B()*3.018f-1.6f,3.239f+B()*2.832f,B()*3.62f-1.62f)*s,
                        .051f+B()*.052f,new Color(color,.012f+B()*.974f));
                }
            }
            else for(int t=0;t<5;t++)
            {
                float a=F()*Tau,r=.48f+F()*2.75f*s;
                plan.Gravel.Ball(basePos+P(Cos(a)*r,.05f,r*Sin(a)),P(.1f,.1f,.1f),t%3==0?new("dea338"):new("b93127"),6,4);
            }
        }
        static bool InFurrow(float x,float z)=>ValeInk.Road(x,z)<2.477f || Bellvale.Built(new(x,z),1.473f);
    }
}

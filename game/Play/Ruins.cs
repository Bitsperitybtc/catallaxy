using System;
using Catallaxy.World;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Playfield
{
    Node3D? ruins;
    // Broken walls of the yard and the court, built on the very rectangles that the rules
    // use for walking, sight, ricochets and Nyra's hook.
    void ShowRuins()
    {
        bool wanted=Room is {Battle.Ground:Ring{Ruins.Length:>0}};
        if(!wanted){if(ruins!=null)ruins.Visible=false;return;}
        if(ruins!=null){ruins.Visible=true;return;}
        ruins=new Node3D();AddChild(ruins);
        BuildRuins(ruins,Ring.Yard,Ring.YardPonds);
    }
    internal static void BuildRuins(Node3D owner,Barrier[] walls,Reach[] ponds)
    {
        var g=new Geometry();var dice=new Random(91);
        float R(float a,float b)=>a+(b-a)*dice.NextSingle();
        Color[] stone=[new("a09b8d"),new("b0ab9b"),new("8a877f"),new("c0b9a5")];
        foreach(var wall in walls)
        {
            bool wide=wall.Half.X>wall.Half.Y;
            float half=wide?wall.Half.X:wall.Half.Y,thick=(wide?wall.Half.Y:wall.Half.X)*2;
            Vector3 At(float along,float up,float across)=>wide?P(wall.Center.X+along,up,wall.Center.Y+across):P(wall.Center.X+across,up,wall.Center.Y+along);
            Vector3 Size(float l,float h,float d)=>wide?P(l,h,d):P(d,h,l);
            g.Box(At(0,.09f,0),Size(half*2+.16f,.18f,thick+.14f),new Color("6d6a64"));
            float broken=R(-.5f,.5f)*half;
            for(int row=0;row<5;row++)
            {
                float y=.18f+.34f*row+.17f,x=-half-(row%2)*.28f;
                while(x<half-.05f)
                {
                    float l=R(.5f,.78f),a=Max(x,-half),b=Min(x+l,half);x+=l;
                    if(b-a<.12f)continue;
                    float mid=(a+b)/2,height=5-2.6f*Exp(-Abs(mid-broken)*1.5f)-1.1f*Abs(mid)/half+R(-.5f,.5f);
                    if(row>=height)continue;
                    var tone=Tint(stone[dice.Next(4)],R(.82f,1.06f));
                    g.Box(At(mid,y,R(-.02f,.02f)),Size(b-a-.03f,.32f,thick-R(.02f,.1f)),tone,R(-.02f,.02f));
                    if(row>=height-1 && dice.Next(3)>0)g.Ball(At(mid+R(-.1f,.1f),y+.17f,R(-.1f,.1f)),P(R(.12f,.26f),.05f,R(.12f,.22f)),new Color("5c7443"),7,3);
                }
            }
            for(int i=0;i<9;i++)
            {
                float side=dice.Next(2)*2-1,s=R(.07f,.2f);
                g.Ball(At(R(-half,half),s*.4f,side*(thick/2+R(.08f,.3f))),P(s,s*.72f,s*.86f),Tint(stone[dice.Next(4)],.9f),6,4);
            }
            for(int i=0;i<14;i++)
            {
                float side=dice.Next(2)*2-1;var p=At(R(-half,half),0,side*(thick/2+R(.02f,.16f)));
                g.Tri(p+P(-.03f,0,0),p+P(.03f,0,0),p+P(R(-.08f,.08f),R(.18f,.42f),0),new Color("5f7b41"),P(0,1,1));
            }
        }
        // The pond: clear water inside a rim of pebbles.
        var water=new Geometry();
        foreach(var pond in ponds)
        {
            var mid=(pond.A+pond.B)*.5f;V run=Battle.Normal(pond.B-pond.A,V.UnitX);
            float along=pond.Radius+V.Distance(pond.A,pond.B)*.5f;
            const int n=44;
            Vector3 Rim(int i,float s,float h)
            {
                float a=Tau*i/n;V d=run*Cos(a)+Battle.Side(run)*Sin(a);
                V foot=V.Dot(d,run)>0?pond.B:pond.A;
                return P(foot.X+d.X*pond.Radius*s,h,foot.Y+d.Y*pond.Radius*s);
            }
            var centre=P(mid.X,.045f,mid.Y);
            for(int i=0;i<n;i++)
            {
                water.Tri(centre,Rim(i,1,.045f),Rim(i+1,1,.045f),Vector3.Up,Colors.Red,Colors.Black,Colors.Black);
                float s=R(.09f,.2f);
                g.Ball(Rim(i,1.04f,.03f),P(s,s*.6f,s),Tint(stone[dice.Next(4)],R(.75f,1)),6,4);
            }
            for(int i=0;i<9;i++)g.Ball(P(mid.X+R(-.5f,.5f)*along,.06f,mid.Y+R(-.7f,.7f)),P(R(.12f,.22f),.012f,R(.1f,.18f)),new Color("5d8f55"),8,3);
        }
        g.Build(owner);
        if(water.Filled)
        {
            var surface=water.Build(owner,true,new ShaderMaterial{Shader=ResourceLoader.Load<Shader>("res://Play/pool.gdshader")});
            surface.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        }
    }
}

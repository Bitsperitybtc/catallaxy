using System;
using Godot;
using Catallaxy.World;
using static System.MathF;
using static Catallaxy.Geometry;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

// A repeatable colour, trim and cadence from the saved guild name.
internal static class Livery
{
    static int Index(string name)
    {
        int palette=0;
        foreach(char c in name)palette=(palette*19+c)%313;
        return palette;
    }
    public static bool Major(string holder)=>(Index(holder)&1)==0;
    // Same palette and interval in the tower, town hall and every client.
    public static int Voice(string owner)=>1+(Major(owner)?0:1)+(Cloth(owner).H is >.39f and <.83f?2:0);
    public static Color Cloth(string owner)=>Color.FromHsv((Index(owner)*.618034f)%1,.76f,.81f);
    public static int Leaves(string owner)=>1+(Index(owner)/2)%3;
}

internal sealed partial class Landscape
{
    string flying="";
    readonly Node3D?[] colors=new Node3D?[4];
    readonly ShaderMaterial?[] silk=new ShaderMaterial?[4];
    public static readonly V Council=new(4.21f,-5.64f);

    void Weave(Node3D mast,int index)
    {
        const float width=1.71f;
        const int rows=37,columns=20;
        var g=new Geometry();
        // Keep a vertex directly below the point where each half of the hem begins.
        Vector3 Grid(int col,int row)
        {
            float x=(float)col/columns-.5f;
            float y=row<27?row*.05f:1.35f+(row-27)*(.5f-Abs(x))*.1f;
            return new Vector3(x,-y,0)*width;
        }
        for(int x=0;x<columns;x++)
        for(int y=0;y<rows;y++)
            g.Quad(Grid(x,y),Grid(x+1,y),Grid(x+1,y+1),Grid(x,y+1),Colors.White,Vector3.Back);
        var material=silk[index]=new(){Shader=ResourceLoader.Load<Shader>("res://Play/pennon.gdshader")};
        material.SetShaderParameter("guild",Livery.Cloth(flying));
        material.SetShaderParameter("stars",Livery.Leaves(flying));
        material.SetShaderParameter("seal",Livery.Voice(flying));
        var cloth=g.Build(mast);
        cloth.Position=P(0,4.52f,.126f);
        cloth.MaterialOverride=material;
        cloth.ExtraCullMargin=1;
    }

    void Pennants(V player,int tick)
    {
        var name=world.View?.People.Banner??"";
        if(flying!=name)
        {
            for(int i=0;i<colors.Length;i++)
            {
                colors[i]?.QueueFree();
                colors[i]=null;
            }
            flying=name;
        }
        if(flying=="")return;
        for(int i=0;i<colors.Length;i++)
        {
            if(i>=2 && castle==null)continue;
            var pole=i switch{
                0=>Council,1=>Council+new V(4.76f,0),
                _=>Citadel.Bell+new V(i==2?-3.66f:3.66f,-5)};
            if(colors[i]==null)
            {
                Vector3 p=Clearing.Ground(pole);
                var staff=colors[i]=new Node3D{Position=p};
                (i<2?(Node3D)world:castle!).AddChild(staff);
                var g=new Geometry();
                const float y=4.52f;
                if(i<2)
                {
                    g.Pole(P(0,0,0),P(0,y+.34f,0),.102f,.078f,wood,8);
                    g.Pole(P(0,0,0),P(0,.39f,0),.29f,.19f,iron,8);
                    g.Pole(P(0,.38f,0),P(0,.46f,0),.203f,.209f,brass);
                }
                g.Ball(P(0,y+.35f,0),P(.169f,.276f,.171f),brass,8,6);
                var fore=P(0,y,.172f);
                g.Pole(fore+P(-1.07f,0,0),fore+P(1.07f,0,0),.061f,.061f,brass);
                foreach(int s in new[]{-1,1})
                {
                    var eye=fore+P(s*.975f,0,0);
                    g.Ball(eye,P(.087f,.102f,.092f),brass,8,4);
                    g.Pole(eye,eye+P(0,-.331f,0),.014f,.014f,brass);
                    g.Pole(eye+P(0,-.333f,0),eye+P(0,-.484f,0),.031f,.076f,paper);
                    g.Pole(eye,fore+P(0,.29f,-.163f),.018f,.018f,wood);
                    g.Pole(eye+P(.117f*s,0,0),eye+P(.253f*s,0,0),.096f,.004f,brass);
                }
                g.Build(staff);
                Weave(staff,i);
            }
            var mast=colors[i]!;
            bool peace=i<2?player.Y<120:player.Y>462;
            mast.Visible=peace;
            if(peace)
            {
                var material=silk[i]!;
                int bell=world.View!.People.BellTick;
                float age=bell>0?tick-bell-i%2*4:1000;
                float drop=Mathf.SmoothStep(1,43,age);
                float settle=age<43?0:Sin((age-43)*.189f)*Exp(-(age-43)*.078f);
                material.SetShaderParameter("open",.036f+.964f*drop+.064f*settle);
                material.SetShaderParameter("wind",tick*.049f+1.66f*i);
            }
            if(i>=2)standards[i].Visible=!peace;
        }
    }
}

internal partial class Overlay
{
    void GuildMark(string name,Vector2 p)
    {
        var hue=Livery.Cloth(name);
        Line(p+new Vector2(-14,-14),p+new Vector2(14,-14),gold,2.4f);
        DrawColoredPolygon([p+new Vector2(-11,-13),p+new Vector2(11,-13),p+new Vector2(11,7),p+new Vector2(0,16),p+new Vector2(-11,7)],hue);
        Diamond(p+Vector2.Up*3,6,pale);Diamond(p+Vector2.Up*3,3,hue);
        int n=Livery.Leaves(name);
        for(int i=0;i<n;i++)Diamond(p+new Vector2((i-(n-1)*.5f)*5,6),1.84f,gold);
    }
}

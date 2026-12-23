using Godot;
using System;
using System.Collections.Generic;
using Catallaxy.World;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Playfield
{
    internal Puppet Illusion(Node3D parent)=>new(parent,bank,Kind.Nyra);
}
internal sealed partial class SpellArt
{
    readonly List<MeshInstance3D> lines=[];
    readonly List<Puppet> apparitions=[];
    readonly List<Unit> echoes=[];
    MeshInstance3D shield=null!;
    void ShieldPanel()
    {
        var g=new Geometry();
        Color bronze=new("9c5621"),gold=new("ffbd39"),glow=new("fffece"),blue=new("0f3463"),ice=new("56fcff");
        var c=P(0,.84f,0);var front=Vector3.Back;
        Vector2[] rim=[new(0,.97f),new(.23f,.72f),new(.74f,.74f),new(.827f,.33f),new(.65f,-.41f),
            new(0,-.8f),new(-.65f,-.41f),new(-.827f,.33f),new(-.74f,.74f),new(-.23f,.72f)];
        for(int i=0;i<rim.Length;i++)
        {
            var a=c+P(rim[i].X,rim[i].Y,0);
            var b=c+P(rim[(i+1)%rim.Length].X,rim[(i+1)%rim.Length].Y,0);
            g.Tri(c+front*.122f,a,b,(i&1)==0?blue:new Color("11538b"),front);
            g.Tri(c-front*.092f,a,b,new Color("362350"),-front);
            g.Pole(a,b,.055f,.05f,gold,5);
            g.Pole(c.Lerp(a,.83f)+front*.038f,c.Lerp(b,.83f)+front*.038f,.02f,.02f,ice,5);
            if(i%2==0)g.Ball(a,Vector3.One*.058f,glow,6,3);
        }
        var center=c+front*.157f;
        g.Ball(center,P(.28f,.295f,.078f),bronze,10,5);
        for(int i=0;i<12;i++)
        {
            var d=P(Cos(i*PI/6),Sin(i*PI/6),0);
            var e=d.Cross(front);
            var a=center+d*.19f;
            g.Tri(a+e*.072f,a-e*.072f,center+d*(i%2==0?.56f:.41f),i%2==0?glow:gold,front);
        }
        g.Ball(center+front*.036f,P(.193f,.26f,.114f),ice,7,5);
        g.Pole(c-front*.208f+P(-.42f,0,0),c-front*.208f+P(.42f,0,0),.049f,.049f,bronze);
        shield=g.Build(root,false);shield.Visible=false;
    }

    void Battlements(Playfield game)
    {
        int tiles=0,ghosts=0;
        var sim=game.Sim;int now=sim.Now;
        foreach(var f in sim.Fields)
        {
            if(f.End<=now || V.DistanceSquared(f.A,game.Hero.At)>24*24)continue;
            if(f.Kind==FieldKind.Wall)
            {
                float lift=Mathf.SmoothStep(-5,5,now-f.Start);
                if(lift<.01f)continue;
                var obj=Take(lines,shield,tiles++);
                obj.Position=Clearing.Ground((f.A+f.B)*.5f+f.Move*.34f,.19f+.095f*Sin((now-f.Start)*.073f));
                obj.Rotation=P(-.558f,Atan2(f.Move.X,f.Move.Y),.15f*(1-lift)*f.Power);
                float y=(.56f+.44f*f.Health/172f)*Min(lift,Mathf.SmoothStep(-4,21,f.End-now));
                obj.Scale=P(.99f,Max(.01f,y),.92f);
                continue;
            }
            if(f.Kind is not (FieldKind.Shadow or FieldKind.Mirage))continue;
            if(ghosts==echoes.Count)
            {
                var shade=game.Illusion(root);
                shade.Body!.Phantom();
                apparitions.Add(shade);
                echoes.Add(new(ghosts,Kind.Nyra,1,default,Loadout.Template(0)));
            }
            var owner=sim.Actors[f.Owner];var cast=owner.Action;
            var model=apparitions[ghosts];var echo=echoes[ghosts++];
            // The shade throws together with her.
            bool twin=f.Kind==FieldKind.Shadow && !cast.Ready && Battle.Casting(owner)==Art.Cut && cast.Step!=ActionStep.Follow;
            // A mirrored shade looks and gathers the way she would in a glass.
            bool mirrored=f.Sort==1;
            echo.At=f.A;echo.Face=mirrored?-owner.Face:Battle.Normal(f.Move,owner.Face);
            echo.Build=owner.Build;echo.Holding=owner.Holding;echo.DrawFrom=owner.DrawFrom;
            if(echo.Holding!=Slot.None && game.Hero==owner)echo.Face=Battle.Normal(game.Aim-f.A,echo.Face);
            if(twin)echo.Face=Battle.Normal(cast.Goal-f.A,echo.Face);
            echo.Action=twin?cast:default;
            model.Parent.Visible=true;
            model.Update(echo,now,false);
            var k=Mathf.SmoothStep(-2,8,now-f.Born)*Mathf.SmoothStep(-4,20,f.End-now);
            model.Body!.Intensity(.36f+.6f*k);
        }
        for(int i=tiles;i<lines.Count;i++)lines[i].Visible=false;
        for(int i=ghosts;i<apparitions.Count;i++)apparitions[i].Parent.Visible=false;
    }
}

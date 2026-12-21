using Godot;
using System;
using Catallaxy.World;
using static System.MathF;
using static Catallaxy.Geometry;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class Landscape
{
    Node3D? fort;
    WarMode interior;
    public void SetupArena(WarMode mode)
    {
        if(interior==mode)return;
        interior=mode;
        ground.SetShaderParameter("arena",(int)mode);
        fort?.QueueFree();fort=null;
        if(mode is WarMode.Peace or WarMode.Siege)return;
        fort=new Node3D();world.AddChild(fort);
        var g=new Geometry();
        var r=new Random(21833);
        float R(float a,float b)=>a+(b-a)*r.NextSingle();
        bool bridge=mode==WarMode.Bridge;
        if(bridge)
        {
            // A broad, unobstructed central span and curved stone abutments.
            Bridge(g,War.Center,10.06f,10.82f);
            for(int s=-1;s<=1;s+=2)
            for(int j=0;j<20;j++)
            {
                var a=P(s*4.62f,.178f,350+j);
                if(Abs(a.Z-360)<6)continue;
                for(int l=0;l<3;l++)
                    g.Box(a+P(0,l*.317f,j%2==0?.097f:0),P(1.13f,.29f,.95f),Tint(stone,R(.72f,1.12f)));
            }
        }
        foreach(int s in new[]{-1,1})
        {
            var cloth=s==-1?new Color("d64a3a"):new Color("438dd0");
            for(int k=-1;k<=1;k+=2)
            {
                var baseP=Clearing.Ground(War.Center+new V(s*(bridge?16:12),k*(bridge?8:7)));
                Tower(g,baseP,cloth);
                for(int j=0;j<5;j++)
                    Lamp(g,baseP+P(-s*(2.5f+j*1.72f),0,k*.73f),.63f);
                for(int i=0;i<32;i++)
                {
                    var p=P(s*R(5.2f,31),0,360+k*R(10.3f,21));
                    forest.Foliage(fort,p,R(.7f,1.23f),i,i%3==0);
                }
            }
            var b=Clearing.Ground(War.Center+new V((bridge?22.5f:15.5f)*s,0));
            for(int block=-10;block<=10;block++)
                for(int i=0;i<5;i++)
                {
                    var p=b+P(0,.27f+i*.53f,block+(i%2==0?.5f:0));
                    if(i==4 && block%2==1)continue;
                    g.Box(p,P(.91f,.506f,.96f),Tint(stone,R(.61f,1.23f)));
                }
        }
        g.Build(fort);
    }
    static void Tower(Geometry g,Vector3 foot,Color flag)
    {
        g.Pole(foot,foot+P(0,3.54f,0),1.01f,.75f,stone,10);
        for(int i=0;i<6;i++)g.Pole(foot+P(0,i*.526f,0),foot+P(0,.066f+i*.526f,0),1.073f-.038f*i,1.073f-.038f*i,iron,10);
        g.Pole(foot+P(0,2.81f,0),foot+P(0,3.13f,0),1.16f,1.13f,beam,9);
        g.Pole(foot+P(0,3.33f,0),foot+P(0,4.87f,0),1.36f,.01f,flag,9);
        g.Pole(foot+P(0,3.29f,0),foot+P(0,3.39f,0),1.39f,1.37f,brass,9);
        g.Pole(foot+P(0,4.79f,0),foot+P(0,5.96f,0),.084f,.087f,brass);
        g.Tri(foot+P(0,5.93f,0),foot+P(1.19f,5.47f,.09f),foot+P(0,5.07f,0),flag,Vector3.Back);
        g.Box(foot+P(0,2.18f,.89f),P(.631f,1.82f,.12f),flag);
        g.Box(foot+P(0,2.13f,.971f),P(.351f,.351f,.043f),paper,0,.785f);
    }
}

internal partial class Playfield
{
    long observed;
    int lastArena,arenaDone,duelSide;
    Order Contest(Order cmd)
    {
        var scene=View!;
        if(Clock>22200 && arenaDone==0)
        {
            GD.PushError($"ARENA_TIMEOUT {Hero.Kind} @ {Time} {Hero.At} {scene.You.Hint}");
            GetTree().Quit(1);
        }
        var active=scene.People.Arena;
        if(observed==0 && !InMatch && Clock>65 && (lastArena==0 || Time-lastArena>145))
        {
            lastArena=Time;
            duelSide=Options.Number("--side",Hero.Kind==Kind.Kael?War.West:War.East);
            Send(new(Options.Has("--duel")?Verb.Duel:Verb.JoinBridge,Index:duelSide,Build:Loadout.Template(0)));
        }
        if(InMatch && active!=null)
        {
            if(observed==0)
            {
                observed=active.Id;
                GD.Print($"ARENA_ENTRY {Hero.Kind} {active.Id} · {active.Mode} · {Hero.Build} · side {Hero.Side}");
            }
            int age=Time-active.Start;
            if(age>0)
            {
                if(age is 167 or 232 or 315 or 741 or 1260 or 1902)Snap("gefecht-"+age);
                return Tactics.Objective(Sim,Hero,active.Mode,0,83) with {Number=cmd.Number};
            }
        }
        else if(observed!=0 && scene.People.Report is MatchReport report && report.Id==observed)
        {
            if(arenaDone==0)
            {
                arenaDone=Time;Snap("bericht");
                GD.Print($"ARENA_RESULT {Hero.Kind} id={report.Id} winner={report.Winner} ticks={report.Ticks} score={report.Left}/{report.Right} fighters={report.Lines.Length} bots={System.Array.FindAll(report.Lines,x=>x.Bot).Length}");
            }
            if(Time-arenaDone>167)CloseGame();
        }
        return cmd;
    }
}

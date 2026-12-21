using Godot;
using System;
using System.Collections.Generic;
using static Catallaxy.Geometry;
using static System.MathF;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class SpellArt
{
    readonly List<MeshInstance3D> bells=[],wings=[];
    MeshInstance3D bell=null!,wing=null!;
    void Sculpt()
    {
        Color glaze=new("e6972a"),edge=new("fff0a1"),glow=new("8affd4"),red=new("99304a");
        var g=new Geometry();
        var y=Vector3.Up;
        g.Pole(-y*.44f,-y*.32f,.45f,.46f,edge,12);
        g.Pole(-y*.32f,-y*.18f,.46f,.29f,glaze,12);
        g.Pole(-y*.18f,-y*.079f,.295f,.263f,red,12);
        g.Pole(-y*.079f,y*.211f,.27f,.24f,glaze,12);
        g.Pole(y*.21f,y*.36f,.25f,.08f,edge,12);
        g.Ball(-y*.46f,y*.04f+Vector3.One*.115f,glow);
        g.Ball(y*.46f,y*.068f+Vector3.One*.101f,glow);
        for(int i=0;i<8;i++)
        {
            Vector3 axis=P(Cos(i*PI/4),0,Sin(i*PI/4));
            g.Pole(axis*.27f,axis*.26f+y*.141f,.041f,.014f,edge,4);
            g.Pole(y*.317f+axis*.119f,y*.477f+axis*.307f,.058f,.003f,i%2==0?glow:edge,4);
        }
        bell=g.Build(root,false);bell.Visible=false;
        g=new();
        g.Pole(y*-.742f,y*.785f,.018f,.012f,edge,6);
        for(int j=0;j<8;j++)
        for(int sign=-1;sign<=1;sign+=2)
        {
            float h=-.564f+j*.14f;
            Vector3 a=y*h;
            var span=new Vector3(.195f*sign*(1-.07f*j),.242f,.03f);
            var col=j>=6?edge:sign==1?glow:new Color("26ac90");
            g.Tri(a,a+span,a+y*.153f,col,Vector3.Back);
            g.Tri(a,a+y*.153f,a+span,col,Vector3.Forward);
        }
        wing=g.Build(root,false);wing.Visible=false;
    }

    void Ornaments(Playfield game)
    {
        int chimes=0,flight=0;
        var sim=game.Sim;
        foreach(var u in sim.Actors)
        {
            if(u.Action.Slot!=Slot.R || !game.Figures.TryGetValue(u.Id,out var model) || !model.Parent.Visible)continue;
            var a=u.Action;
            int age=sim.Now-a.Start,until=a.End-sim.Now;
            float before=Mathf.SmoothStep(0,1,(sim.Now-a.Start)/(float)(a.Impact-a.Start));
            bool sparse=game.Config.Reduced || u!=game.Hero && V.DistanceSquared(u.At,game.Hero.At)>156;
            if(u.Kind==Kind.Sera)
            {
                var point=u.Build.C==4?u.At:a.Goal;
                float r=(u.Build.C==4?2.54f:4.15f)*(.23f+.77f*before);
                int n=sparse?3:6;
                float dt=sim.Now-a.Impact;
                float beat=dt<0?0:dt%(u.Build.A==4?61:42);
                float strike=dt<0?0:1-Mathf.SmoothStep(0,16,beat);
                for(int j=0;j<n;j++)
                {
                    float q=j*Tau/n+.0142f*age;
                    V along=new(Cos(q),Sin(q));
                    var obj=Take(bells,bell,chimes++);
                    obj.Position=Clearing.Ground(point+along*r,1.3f+before*1.76f+.38f*Sin(q*3.1f+age*.092f)-strike*1.61f);
                    obj.Rotation=P(.315f*Cos(q),q,Sin(beat*.27f-.8f)*(.328f+strike*.66f));
                    float size=Mathf.SmoothStep(0,12,Min(age,until));
                    obj.Scale=Vector3.One*Max(.01f,size*(sparse?.52f:.83f+.305f*strike));
                    if(!sparse && dt>=0)
                    {
                        float phase=beat/Battle.ChorusInterval(u);
                        for(int h=0;h<3;h++)
                        {
                            float lift=(phase+h/3f)%1;
                            var pos=Clearing.Ground(point+along*(r-.48f*lift),.15f+3.03f*lift);
                            Chip(pos,q,lift,.131f*Sin(lift*PI));
                        }
                    }
                }
            }
            if(u.Kind!=Kind.Liora || sparse || model.Body==null)continue;
            var tip=model.Body.Grip;
            var dir=Clearing.Ground(a.Direction);
            var right=Clearing.Ground(Battle.Side(a.Direction));
            float shot=Max(0,sim.Now-a.Impact);
            for(int j=0;j<13;j++)
            {
                float q=Tau*j/13+age*.073f;
                var side=right*Sin(q)+Vector3.Up*Cos(q);
                float distance=.21f+(1-before)*(2.54f+.083f*j);
                var p=tip+side*(distance+shot*.071f)+dir*(.54f*(1-before)+shot*.387f);
                var obj=Take(wings,wing,flight++);
                obj.Position=p;
                var axis=(dir+side*(.58f-before)).Normalized();
                obj.Quaternion=new Quaternion(Vector3.Up,axis)*new Quaternion(Vector3.Up,q);
                obj.Scale=Vector3.One*Max(.001f,Mathf.SmoothStep(0,11,Min(age,until))*(.473f+.376f*(1-before)));
            }
        }
        foreach(var f in sim.Fields)
        {
            if(f.Kind!=FieldKind.Resonance || !f.Active(sim.Now) || V.DistanceSquared(f.A,game.Hero.At)>24*24 ||
               !sim.Live(f.Owner,out var owner) || owner.Kind!=Kind.Sera)continue;
            int age=sim.Now-f.Start;
            var obj=Take(bells,bell,chimes++);
            float recall=owner.Action is {Slot:Slot.E,Step:ActionStep.Follow} recallAction?
                Mathf.SmoothStep(0,13,sim.Now-recallAction.Start):0;
            obj.Position=Clearing.Ground(f.A,AnchorHeight(age)+recall*.62f);
            obj.Rotation=P(.192f*Sin(age*.064f),age*.047f,Sin(age*.127f)*(.377f+recall));
            float enter=.12f+.88f*Mathf.SmoothStep(0,7,age);
            obj.Scale=Vector3.One*((owner==game.Hero?1.27f:.98f)*enter*(.89f+recall*.34f));
        }
        for(int i=chimes;i<bells.Count;i++)bells[i].Visible=false;
        for(int i=flight;i<wings.Count;i++)wings[i].Visible=false;
    }
}

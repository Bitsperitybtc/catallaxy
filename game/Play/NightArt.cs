using System;
using System.Collections.Generic;
using Catallaxy.World;
using Godot;
using static System.MathF;
using V=System.Numerics.Vector2;
using static Catallaxy.Play.Strokes;

namespace Catallaxy.Play;

// Nyra's techniques. Black glass, cold moonlight, steel. Red belongs to
// opponents and to an execution, nothing else. Every shape takes its
// measurements from the simulation, its richness from the rank of the event.
internal sealed partial class SpellArt
{
    static readonly Color[] dusk=[new("7f9cd0"),new("9dbdf0"),new("c4dbff"),new("eef6ff")];
    static readonly Color[] scarlet=[new("d8324a"),new("e8374a"),new("f2493f"),new("ff7a5c")];
    static readonly Color moonGold=new("f3e6bf"),silkRose=new("8796b8"),toxic=new("7fcf4a"),toxicPale=new("d9ffb0"),plunder=new("6fd8e8"),abyss=new("070a13"),blood=new("c4122c"),frost=new("e6f0ff"),glassBlack=new("0f1422");
    static int Tier(int rank)=>rank>=10?3:rank>=7?2:rank>=4?1:0;
    static Color Hue(int rank,bool foe)=>(foe?scarlet:dusk)[Tier(rank)];
    static float Soft(float a,float b,float x)=>Mathf.SmoothStep(a,b,x);
    static Color Shadow(Color hue)=>abyss.Lerp(hue.Darkened(.75f),.3f);

    // A straight cut. The head runs ahead within three ticks, the tail follows.
    void Cutline(V from,V to,float y,float age,float life,float width,Color hue,bool low,float strength=1,float bow=0)
    {
        if(age<0 || age>=life)return;
        float head=Soft(-1,3,age),tail=.94f*Soft(3,life,age),fade=(1-Soft(life*.45f,life,age))*strength;
        var a=Clearing.Ground(V.Lerp(from,to,tail),y);var b=Clearing.Ground(V.Lerp(from,to,head),y);
        if((b-a).LengthSquared()<.002f)return;
        var bend=Axis(Battle.Side(Battle.Normal(to-from,V.UnitX)))*bow*(head-tail);
        // Ink first. Without it light has nothing to stand on in the grass.
        ink.Stroke(a,b,bend,width*2.3f,Shadow(hue),.72f*fade,Nib.Petal);
        if(!low)ink.Stroke(a,b,bend,width*3.4f,hue,.4f*fade,Nib.Mist);
        ink.Stroke(a,b,bend,width*1.5f,hue,fade,Nib.Silk);
        ink.Stroke(a,b,bend,width*.3f,cream,.9f*fade,Nib.String);
    }
    void Star(Vector3 at,float size,Color hue,float alpha)
    {
        ink.Put(Nib.Glint,at-glassUp*size*.5f,at+glassUp*size*.5f,Vector3.Zero,glassRight*size,hue,alpha);
    }
    // A crescent in the plane that faces the camera.
    void Moon(Vector3 at,float r,float full,float turn,Color hue,float alpha,bool low)
    {
        if(alpha<.01f)return;
        Vector3 Spot(float a,float k)=>at+(glassRight*Cos(a)+glassUp*Sin(a))*r*k;
        float span=PI*(1.25f+.75f*full);
        int parts=low?6:12;
        for(int i=0;i<parts;i++)
        {
            float t=(i+.5f)/parts,a0=turn+span*(i/(float)parts-.5f),a1=turn+span*((i+1f)/parts-.5f);
            float body=full>=1?1:Pow(Sin(PI*t),.8f);
            var a=Spot(a0,1);var b=Spot(a1,1);
            var mid=Spot((a0+a1)*.5f,1);
            float w=r*(.1f+.34f*body);
            var side=(mid-at).Normalized()*w;
            ink.Put(Nib.String,a-side*.5f*body,b-side*.5f*body,(mid-(a+b)*.5f),side,hue,alpha*.8f);
            ink.Stroke(a,b,mid-(a+b)*.5f,.05f+.04f*r,cream,alpha,Nib.String);
        }
        if(!low)Star(at,r*3.4f,hue,alpha*.33f);
    }

    // ------------------------------------------------------------ real steel
    readonly List<MeshInstance3D> glaives=[];
    MeshInstance3D? steel;
    int forged;
    void Forge()
    {
        const int n=22;
        var tool=new SurfaceTool();tool.Begin(Mesh.PrimitiveType.Triangles);
        Color back=new("1a2130"),mid=new("6d7b92"),edge=new("f6fbff");
        Vector3 At(int i,float k,float y)
        {
            float t=i/(float)n,a=Mathf.Lerp(-1.35f,1.2f,t),w=.23f*Pow(Sin(PI*Mathf.Lerp(.1f,1,t)),.7f);
            float r=.66f-w*(1-k);
            return new(Cos(a)*r-.3f,y*(1-Abs(k-.45f)*1.6f),Sin(a)*r);
        }
        for(int side=-1;side<=1;side+=2)for(int i=0;i<n;i++)
        {
            float[] ks=[0,.45f,1];
            for(int j=0;j<2;j++)
            {
                var a=At(i,ks[j],.035f*side);var b=At(i+1,ks[j],.035f*side);var c=At(i,ks[j+1],.035f*side);var d=At(i+1,ks[j+1],.035f*side);
                Color p=j==0?back:mid,q=j==0?mid:edge;
                foreach(var (v,col) in new[]{(a,p),(b,p),(c,q),(b,p),(d,q),(c,q)}){tool.SetColor(col);tool.AddVertex(v);}
            }
        }
        var paint=new StandardMaterial3D{ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,CullMode=BaseMaterial3D.CullModeEnum.Disabled};
        steel=new MeshInstance3D{Mesh=tool.Commit(),MaterialOverride=paint,Visible=false,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        root.AddChild(steel);
    }
    void Glaive(Vector3 at,Basis turn,float size)
    {
        if(steel==null)Forge();
        if(forged==glaives.Count)
        {
            var copy=(MeshInstance3D)steel!.Duplicate();
            root.AddChild(copy);glaives.Add(copy);
        }
        var g=glaives[forged++];
        g.Visible=true;g.Transform=new(turn*Basis.FromScale(Vector3.One*size),at);
    }

    // ------------------------------------------------------------ traces that stay
    // The place remembers the fight for a few seconds.
    readonly record struct Scar(Vector3 At,V Direction,float Size,int Tick,bool Line);
    readonly Queue<Scar> scars=[];
    int scarred=-1;
    void Remember(Flash e,Unit u)
    {
        V d=Battle.Normal(e.Direction,u.Face);
        void Mark(V at,float size,bool line)=>scars.Enqueue(new(Clearing.Ground(at,.05f),d,size,e.Tick,line));
        switch(e.Spark)
        {
            case Spark.Burst:Mark(e.At,2.3f,false);break;
            case Spark.Stick:Mark(e.At,.45f,false);break;
            case Spark.Doom:Mark(e.At,1.5f,true);break;
            case Spark.Hooked when e.Amount==(int)Battle.Snag.Wall:Mark(e.At,.6f,false);break;
            case Spark.Riposte:Mark(e.At,.8f,true);break;
        }
        while(scars.Count>42)scars.Dequeue();
    }

    // ------------------------------------------------------------ afterimages
    sealed class Imprint{public Unit Body=null!;public int Tick=-1000,Owner;}
    readonly List<Imprint> imprints=[];
    readonly List<Puppet> ghosts=[];
    int stamped;
    const int Ghosts=8;
    void Afterimages(Playfield game)
    {
        int now=game.Sim.Now;
        if(!game.Config.Reduced)
            foreach(var u in game.Sim.Actors)
            {
                if(u.Kind!=Kind.Nyra || !u.Alive || V.DistanceSquared(u.At,game.Hero.At)>400 || u.Invisible>now && game.Sim.Enemies(game.Hero,u))continue;
                var a=u.Action;
                bool fast=Battle.Flying(u) || a.Step==ActionStep.Counter && now-a.Start<7 || Battle.Casting(u)==Art.Rift && !a.Landed && now-a.Start<Battle.LeapRise+3 ||
                    a.Slot==Slot.Dodge && now-a.Start<9;
                if(!fast || (now-a.Start)%3!=1 || imprints.Exists(i=>i.Owner==u.Id && i.Tick==now))continue;
                int slot=stamped++%Ghosts;
                if(slot==imprints.Count)
                {
                    var shade=game.Illusion(root);shade.Body!.Phantom();
                    ghosts.Add(shade);imprints.Add(new(){Body=new(slot,Kind.Nyra,1,default,Loadout.Template(0))});
                }
                var print=imprints[slot];
                print.Owner=u.Id;print.Tick=now;print.Body.At=u.At;print.Body.Face=u.Face;print.Body.Action=a;
            }
        for(int i=0;i<imprints.Count;i++)
        {
            int age=now-imprints[i].Tick;
            bool live=age is >0 and <15;
            ghosts[i].Parent.Visible=live;
            if(!live)continue;
            ghosts[i].Update(imprints[i].Body,imprints[i].Tick,false);
            ghosts[i].Body!.Intensity(.62f*(1-age/15f)-.3f*(age/15f));
        }
    }

    void NightWeave(Playfield game)
    {
        var sim=game.Sim;int now=sim.Now;var me=game.Hero;
        bool busy=game.InMatch && game.View?.People.Arena?.Fort is {Small:false};
        bool Near(V at)=>V.DistanceSquared(at,me.At)<25*25;
        forged=raised=0;
        if(now<scarred){scars.Clear();scarred=-1;}
        foreach(var s in scars)
        {
            int age=now-s.Tick;
            if(age>330)continue;
            float fade=.85f*(1-Soft(200,330,age));
            if(s.Line)ink.Stroke(s.At-Axis(s.Direction)*s.Size*1.4f,s.At+Axis(s.Direction)*s.Size*1.4f,Vector3.Zero,.3f,blood.Darkened(.55f),fade,Nib.Crack);
            else el.Flat(Puff.Crack,s.At,s.Size,abyss,fade,Chance(s.Tick,3),.02f);
        }
        if(me.Kind==Kind.Nyra && me.Alive)Guide(game,sim,me,now);
        foreach(var f in sim.Fields)
        {
            if(f.End<=now || !Near(f.A) && !Near(f.B) || sim.At(f.Owner) is not {Kind:Kind.Nyra} u)continue;
            bool foe=sim.Enemies(me,u),low=game.Config.Reduced || busy && u!=me && !foe;
            switch(f.Kind)
            {
                case FieldKind.Moonblade:Resting(f,u,now,foe,low,u==me);break;
                case FieldKind.Dusk:Dome(f,u,now,foe,low,me);break;
                case FieldKind.Venom:
                    if(sim.At(f.Target) is {Alive:true} sick && (sick.Invisible<=now || !sim.Enemies(me,sick)))Poisoned(f,sick,now,low);
                    break;
                case FieldKind.Reel:
                    if(game.Figures.TryGetValue(u.Id,out var fisher) && fisher.Body is {} hand)Thread(hand.Grip,Clearing.Ground(f.A,.8f),foe,1,now,low);
                    break;
                case FieldKind.Phase:
                    if(sim.At(f.Target) is {Alive:true} v && (u==me || v==me) && !(foe && u.Invisible>now))Phases(f,v,now,foe,low,u==me);
                    break;
                case FieldKind.Shadow:
                    float grow=Soft(-1,9,now-f.Start),left=Soft(0,22,f.End-now);
                    var foot=Clearing.Ground(f.A,.08f);
                    int n=u.Build.Rank(Art.Shade);
                    ink.Arc(foot,.78f,0,now*.03f,Tau,.1f,abyss,.9f*left*grow,Nib.Ink,low?6:10);
                    ink.Arc(foot,.78f,0,now*.05f,PI*(.6f+.12f*n),.05f,Hue(n,foe),.9f*left*grow,Nib.String,8);
                    if(!low)for(int i=0;i<4;i++)
                    {
                        float t=(now*.012f+i*.25f)%1;
                        el.Mote(Puff.Smoke,foot+Around(i*1.6f+now*.01f,.35f)+Vector3.Up*(.2f+1.6f*t),.9f,.9f,abyss,.5f*Sin(PI*t)*left,i*.3f,t*.6f);
                    }
                    break;
            }
        }
        foreach(var u in sim.Actors)
        {
            if(u.Kind!=Kind.Nyra || !u.Alive || !Near(u.At) || !game.Figures.TryGetValue(u.Id,out var model) ||
                !model.Parent.Visible || model.Body is not {} body)continue;
            bool foe=sim.Enemies(me,u),low=game.Config.Reduced || busy && u!=me;
            TwinTrails(model,u,now,foe,low);
            Presence(sim,u,body,now,foe,low,u==me);
        }
        foreach(var s in sim.Shots)
        {
            if(s.Kind!=ShotKind.Thread || !Near(s.At) || sim.At(s.Owner) is not {} thrower)continue;
            bool foe=sim.Enemies(me,thrower);
            var from=game.Figures.TryGetValue(thrower.Id,out var caster) && caster.Body is {} arm?arm.Grip:Clearing.Ground(thrower.At,1.1f);
            var tip=Clearing.Ground(s.At,1.0f);var way=Axis(Battle.Normal(s.Velocity,V.UnitX));var flank=new Vector3(-way.Z,0,way.X);
            Thread(from,tip,foe,1,now,game.Config.Reduced);
            // Three barbs, folded back.
            for(int i=-1;i<=1;i++)ink.Stroke(tip+way*.24f,tip-way*.16f+flank*i*.24f+(i==0?loft*.2f:Vector3.Zero),Vector3.Zero,.1f,frost,1,Nib.Gleam);
            Star(tip,1.1f,Hue(thrower.Build.Rank(Art.Hook),foe),.9f);
        }
        foreach(var s in sim.Shots)
        {
            if(s.Kind is not (ShotKind.Crescent or ShotKind.Homing) || !Near(s.At) || sim.At(s.Owner) is not {} u)continue;
            bool foe=sim.Enemies(me,u),low=game.Config.Reduced || busy && u!=me;
            int n=u.Build.Rank(Art.Cut);var hue=Hue(n,foe);
            V d=Battle.Normal(s.Velocity,V.UnitX);var dir=Axis(d);var side=Axis(Battle.Side(d));
            var p=Clearing.Ground(s.At,.95f);
            float spin=now*1.15f+s.Id,size=(1+.035f*n)*(s.Child?.85f:1);
            bool home=s.Kind==ShotKind.Homing;
            if(!s.Child)Glaive(p,Basis.FromEuler(new(.24f,-spin,0)),size);
            // Ink under it, a ring of light where the edge passes, a long wake.
            float run=Min(V.Distance(s.At,s.At-s.Velocity*(now-s.Start)),home?4.2f:3);
            ink.Stroke(p-dir*run,p,Vector3.Zero,.62f*size,abyss,.78f,Nib.Ink);
            ink.Stroke(p-dir*run*.9f+side*.2f,p+side*.2f,side*.12f,.13f*size,hue,.85f,Nib.Gleam);
            ink.Stroke(p-dir*run*.8f-side*.2f,p-side*.2f,-side*.12f,.1f*size,hue,.7f,Nib.Gleam);
            ink.Arc(p,.52f*size,.24f,spin,PI*1.35f,.17f,s.Child?abyss.Lerp(hue,.35f):hue,.95f,Nib.Gleam,low?4:8);
            if(s.Child)ink.Arc(p,.4f*size,.24f,spin+PI,PI*1.2f,.3f,abyss,.9f,Nib.Ink,6);
            if(!low)
            {
                el.Flat(Puff.Glow,Clearing.Ground(s.At,.06f),.85f,hue,.4f);
                ink.Arc(p,.55f*size,.24f,spin+.2f,PI*.7f,.035f,frost,1,Nib.String,6);
            }
        }
        // Newest first, so a crowded frame drops the oldest decoration.
        for(int i=game.Feedback.Count-1;i>=0;i--)
        {
            var e=game.Feedback[i];
            int age=now-e.Tick;
            if(e.Spark==Spark.Rise && e.Amount>0 && Near(e.At))LevelUp(sim.At(e.Actor)?.At??e.At,age,game.Config.Reduced);
            if(!Near(e.At) || sim.At(e.Actor) is not {Kind:Kind.Nyra} u)continue;
            if(e.Tick>scarred)Remember(e,u);
            if(age>=0)NightFlash(e,u,age,sim.Enemies(me,u),game.Config.Reduced || busy && u!=me);
        }
        scarred=now;
        Afterimages(game);
        for(int i=forged;i<glaives.Count;i++)glaives[i].Visible=false;
        for(int i=raised;i<domes.Count;i++)domes[i].Visible=false;
    }
    static readonly Color mintGlide=new("bfe0ff");

    // Taut silver between her hand and whatever the hook holds.
    void Thread(Vector3 a,Vector3 b,bool foe,float alpha,int now,bool low)
    {
        var hue=foe?scarlet[2]:dusk[2];
        ink.Stroke(a,b,Vector3.Zero,.2f,abyss,.55f*alpha,Nib.Ink);
        ink.Stroke(a,b,Vector3.Zero,.1f,hue,.9f*alpha,Nib.Silk);
        ink.Stroke(a,b,Vector3.Zero,.03f,frost,alpha,Nib.String);
        if(low)return;
        for(int i=0;i<3;i++)Star(a.Lerp(b,(now*.045f+i*.33f)%1),.42f,frost,.8f*alpha);
    }

    // ------------------------------------------------------------ the bell of night
    static readonly Shader nightShader=new(){Code=System.IO.File.ReadAllText(ProjectSettings.GlobalizePath("res://Play/nightdome.gdshader"))};
    static readonly ShaderMaterial nightPaint=new(){Shader=nightShader,RenderPriority=7};
    static readonly SphereMesh vault=new(){Radius=1,Height=1,IsHemisphere=true,RadialSegments=64,Rings=24};
    readonly List<MeshInstance3D> domes=[];
    int raised;
    void Dome(Field f,Unit u,int now,bool foe,bool low,Unit me)
    {
        if(raised==domes.Count)
        {
            var node=new MeshInstance3D{Mesh=vault,MaterialOverride=nightPaint,ExtraCullMargin=6,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
            root.AddChild(node);domes.Add(node);
        }
        float grow=Soft(-2,12,now-f.Start),left=Soft(0,16,f.End-now),r=f.Radius*(.2f+.8f*grow);
        bool within=f.Contains(me.At),open=within || u==me;
        var dome=domes[raised++];
        dome.Visible=true;
        dome.Transform=new(Basis.FromScale(new(r,r*1.02f,r)),Clearing.Ground(f.A,.02f));
        dome.SetInstanceShaderParameter("state",new Vector4(left*grow,open?1:0,foe?1:0,Chance(f.Id)));
        // Standing inside, the world beyond the bell goes out.
        if(within && !low)el.Dusk((u==me?.34f:.62f)*left*grow);
        var foot=Clearing.Ground(f.A,.08f);
        for(int i=0;i<(low?8:26);i++)
        {
            float q=Chance(i,f.Id),a=i*2.39996f+now*.006f*(q+.5f);
            el.Mote(Puff.Smoke,foot+Around(a,r*(.94f+.1f*q))+Vector3.Up*(.15f+.35f*q),2.7f,1.5f,abyss.Lerp(foe?scarlet[0]:dusk[0],.07f),.42f*left*grow,q,.3f+.2f*Sin(now*.02f+i),0,i*.7f,i%2==0);
        }
        if(!open || low)return;
        for(int i=0;i<9;i++)
        {
            float t=(now*.006f+Chance(i,f.Id+4))%1;
            Star(foot+Around(i*2.4f,r*.85f*Sqrt(Chance(i+9,f.Id)))+loft*(.3f+2.4f*t),.34f,frost,.8f*Sin(PI*t)*left);
        }
    }
    void Poisoned(Field f,Unit v,int now,bool low)
    {
        float pop=1+.6f*Exp(-(now-f.Exposed)*.22f),left=Soft(0,20,f.End-now),wide=v.Radius+.22f;
        var foot=Clearing.Ground(v.At,.1f);
        for(int i=0;i<f.Health;i++)
        {
            // One drop per stack, circling the chest.
            float a=now*.035f+i*Tau/Battle.VenomCap;
            var p=foot+Around(a,wide)+Vector3.Up*(1.05f+.08f*Sin(now*.09f+i));
            el.Mote(Puff.Drop,p,.2f*pop,.26f*pop,toxic,left);
            el.Mote(Puff.Glow,p,.42f*pop,.42f*pop,toxic,.35f*left);
            float t=(now*.03f+i*.21f)%1;
            if(!low)el.Mote(Puff.Drop,p+Vector3.Down*(.95f*t*t),.08f,.13f,toxicPale,.8f*(1-t)*left);
        }
        if(f.Health<Battle.VenomCap)return;
        for(int i=0;i<(low?2:5);i++)
        {
            float t=(now*.018f+Chance(i,v.Id))%1;
            el.Mote(Puff.Smoke,foot+Around(i*2.4f,wide*.6f)+Vector3.Up*(.4f+1.5f*t),.9f,.9f,toxic.Darkened(.45f),.45f*Sin(PI*t)*left,Chance(i),t);
        }
    }

    // Where the thread would take her, drawn with the rules' own answer. A
    // held key shows the whole way, otherwise only a wall in reach answers.
    void Guide(Playfield game,Battle sim,Unit me,int now)
    {
        BladeWay(game,sim,me,now);
        MirrorWay(game,sim,me,now);
        if(Battle.Flying(me) && me.Action.Step==ActionStep.Swat)
        {
            // Bright: where she will land. Faint: where a second press sends her.
            var wall=Clearing.Ground(me.Action.To,.12f);
            V sure=me.LinkAt,wish=sim.Exit(me,game.Aim);
            ink.Stroke(wall,Clearing.Ground(sure,.12f),loft*.6f,.09f,frost,.9f,Nib.String);
            Trace(Reach.Circle(sure,.5f),0,false,frost,1,false,game.Config.Reduced);
            if(V.Distance(sure,wish)>.5f)Trace(Reach.Circle(wish,.5f),0,false,dusk[2],.5f,false,game.Config.Reduced);
            return;
        }
        if(Battle.Casting(me)==Art.Rift && !me.Action.Landed || Battle.Flying(me))return;
        var key=me.Build.Key(Art.Hook);
        bool aiming=key!=Slot.None && game.Pad.Aiming==key;
        if(key!=Slot.None && me.Build.Rank(Art.Hook)>0 && (aiming || me.Timers[(int)key]<=now+6 || me.Window>now))
        {
            var way=sim.Stride(me,game.Aim);
            // Everything that throws her on: a wall, her blade, her shadow.
            bool wall=way.Grip is Battle.Snag.Wall or Battle.Snag.Blade or Battle.Snag.Shade;
            float loud=aiming?1:.6f,beat=(.75f+.25f*Sin(now*.13f))*loud;
            if(wall)
            {
                var hold=Clearing.Ground(way.Anchor,1);
                Star(hold,aiming?1.5f:1,frost,beat);
                ink.Arc(hold,.24f,1.3f,now*.03f,Tau,.04f,dusk[2],beat,Nib.String,8);
            }
            // Her own anchors are easy to miss in a fight, so they answer early.
            bool shown=aiming || way.Grip is Battle.Snag.Blade or Battle.Snag.Shade;
            if(shown)
            {
                var a=Clearing.Ground(me.At,.1f);var b=Clearing.Ground(way.Grip is Battle.Snag.Ground?way.End:way.Anchor,.1f);
                ink.Stroke(a,b,Vector3.Zero,.3f,abyss,.5f*loud,Nib.Silk);
                ink.Stroke(a,b,Vector3.Zero,.12f,dusk[3],loud,Nib.Silk);
            }
            if(wall && V.Distance(way.Stand,way.End)>.4f)
            {
                var a=Clearing.Ground(way.Stand,.12f);var b=Clearing.Ground(way.End,.12f);
                ink.Stroke(a,b,loft*(aiming?1.1f:.6f),.14f,frost,.9f*beat,Nib.Silk);
                Trace(Reach.Circle(way.End,.5f),0,false,frost,loud,false,game.Config.Reduced);
            }
            else if(shown && way.Grip!=Battle.Snag.Prey)Trace(Reach.Circle(way.End,.5f),0,false,dusk[2],loud,false,game.Config.Reduced);
            if(way.Target>=0 && sim.At(way.Target) is {} held)Trace(Reach.Circle(held.At,held.Radius+.35f),0,false,frost,loud,false,game.Config.Reduced);
        }
        if(me.Window>now)
        {
            float left=(me.Window-now)/110f;
            ink.Arc(Clearing.Ground(me.At,.1f),.95f,0,-PI/2,Tau*left,.09f,frost,.95f,Nib.String,14);
        }
    }
    // The way of the blade, taken from the flight itself. A held key shows the
    // bend and the spot where the steel will lie, for the shadow as well.
    void BladeWay(Playfield game,Battle sim,Unit me,int now)
    {
        var key=me.Build.Key(Art.Cut);
        if(key==Slot.None || sim.Next(me,key)!=ActionStep.First)return;
        float reach=sim.Description(me,key,ActionStep.First).Reach;
        bool held=me.Holding==key && now-me.DrawFrom>=Battle.TapTime;
        var twin=sim.Shadow(me);
        if(held)
        {
            V goal=Battle.Limit(me.At,game.Aim,14);
            float slant=Battle.Slant(me.At,me.Lead,goal);
            Way(sim.Flight(me,me.At,Battle.Curve(me.At,goal,slant,reach),reach),frost,1);
            if(twin!=null)Way(sim.Flight(me,twin.A,Battle.Curve(twin.A,goal,-slant,reach),reach),dusk[2],.7f);
            return;
        }
        if(Battle.Flying(me) || game.Config.Reduced || me.Timers[(int)key]>now+4 || game.Room==null && game.Pad.Aiming!=key)return;
        V dir=Battle.Normal(game.Aim-me.At,me.Face);
        // Straight ahead needs no line. Only what a wall makes of it.
        if(sim.Surface(me.At,dir,reach,out _,out _))Way(sim.Flight(me,me.At,new(dir,0,0),reach),frost,.45f,false);

        void Way(System.Collections.Generic.List<V> line,Color hue,float loud,bool lies=true)
        {
            for(int i=1;i<line.Count;i++)
            {
                float k=i/(float)line.Count;
                var a=Clearing.Ground(line[i-1],.08f);var b=Clearing.Ground(line[i],.08f);
                if(lies)ink.Stroke(a,b,Vector3.Zero,.3f+.2f*k,abyss,.55f*loud,Nib.Silk);
                ink.Stroke(a,b,Vector3.Zero,.1f+.12f*k,hue,loud*(.5f+.5f*k),Nib.Silk);
            }
            if(lies)Trace(Reach.Circle(line[^1],.5f),0,false,hue,loud,false,game.Config.Reduced);
        }
    }
    // The mirror: the point between both, and where the other one will stand.
    void MirrorWay(Playfield game,Battle sim,Unit me,int now)
    {
        var key=me.Build.Key(Art.Shade);
        bool held=key!=Slot.None && me.Holding==key && now-me.DrawFrom>=Battle.TapTime;
        var twin=sim.Shadow(me);
        if(!held && twin is not {Sort:1})return;
        V centre=held?sim.Centre(me,game.Aim):me.Anchor,far=held?sim.Landing(me,2*centre-me.At,true):twin!.A;
        float loud=held?1:.4f*Soft(0,22,twin!.End-now);
        var c=Clearing.Ground(centre,.1f);
        foreach(V end in new[]{me.At,far})
        {
            var from=Clearing.Ground(V.Lerp(end,centre,.18f),.08f);
            ink.Stroke(from,c,Vector3.Zero,.3f,abyss,.5f*loud,Nib.Silk);
            ink.Stroke(from,c,Vector3.Zero,.1f,dusk[3],loud,Nib.Silk);
        }
        // The glass itself, across the line between them.
        V side=Battle.Side(Battle.Normal(centre-me.At,me.Face));
        ink.Stroke(Clearing.Ground(centre-side*.7f,.1f),Clearing.Ground(centre+side*.7f,.1f),Vector3.Zero,.24f,frost,loud,Nib.Gleam);
        if(held)Trace(Reach.Circle(far,.6f),0,false,frost,1,false,game.Config.Reduced);
    }

    // The pillar every adventurer waits for, for all classes.
    void LevelUp(V at,int age,bool low)
    {
        if(age is <0 or >48)return;
        float q=age/48f,fade=1-Soft(.6f,1,q);
        var p=Clearing.Ground(at,.1f);
        ink.Stroke(p,p+loft*6,Vector3.Zero,2.1f*Soft(-4,10,age),moonGold,.85f*fade,Nib.Organ);
        for(int k=0;k<(low?1:3);k++)
        {
            float t=(q*1.5f+k*.33f)%1;
            ink.Arc(p+loft*t*3.2f,1.15f-.3f*t,0,age*.12f+k,Tau,.15f,k==1?mintGlide:moonGold,Sin(PI*t)*fade,Nib.Silk,8);
        }
        for(int i=0;i<(low?4:12);i++)
        {
            float a=i*2.39f,t=(q*1.3f+i*.17f)%1;
            Star(p+new Vector3(Cos(a),0,Sin(a))*(.5f+.5f*Abs(Sin(i)))+loft*t*3.6f,.55f,i%2==0?moonGold:cream,Sin(PI*t)*fade);
        }
    }

    void Resting(Field f,Unit u,int now,bool foe,bool low,bool mine)
    {
        int age=now-f.Start;var hue=Hue(u.Build.Rank(Art.Cut),foe);
        float left=f.End-now,sway=age<16?Sin(age*1.6f)*.24f*Exp(-age*.2f):0;
        float yaw=Atan2(f.Move.X,f.Move.Y);
        var at=Clearing.Ground(f.A,f.Flipped?1.05f:.42f);
        Glaive(at,Basis.FromEuler(new(f.Flipped?.1f:1.15f+sway,yaw+PI/2+(f.Flipped?sway:0),f.Flipped?PI/2:.25f)),1.12f);
        var foot=Clearing.Ground(f.A,.07f);
        float blink=left<60?.4f+.6f*Abs(Sin(left*.18f)):1;
        if(mine)ink.Arc(foot,.5f,0,now*.02f,Tau,.035f,hue,.6f*blink,Nib.String,10);
        el.Flat(Puff.Glow,foot,.95f,hue,.32f*blink);
        if(mine && !low)ink.Stroke(at+loft*.35f,at+loft*(1.5f+.1f*Sin(now*.08f)),Vector3.Zero,.16f,hue,.5f*blink,Nib.Gleam);
    }

    // Three phases over the victim's head. Full means strike now.
    void Phases(Field f,Unit v,int now,bool foe,bool low,bool mine)
    {
        float pop=1+.7f*Exp(-(now-f.Exposed)*.22f),left=f.End-now;
        bool full=f.Health>=Battle.FullMoon;
        float blink=left<50?.4f+.6f*Abs(Sin(left*.2f)):1;
        var tone=foe?scarlet[2]:full?frost:dusk[2];
        var at=Clearing.Ground(v.At,v.Boss?7.4f:v.Elite?6.4f:v.Player?4.35f:3.95f);
        if(!full)
        {
            el.Mote(Puff.Luna,at,1.05f*pop,1.05f*pop,tone,blink,0,0,f.Health<=1?.12f:.42f);
            return;
        }
        float beat=1+.08f*Sin(now*.3f);
        el.Mote(Puff.Luna,at,1.36f*pop*beat,1.36f*pop*beat,foe?scarlet[3]:frost,blink,0,0,1);
        var foot=Clearing.Ground(v.At,.08f);
        for(int i=0;i<3;i++)ink.Arc(foot,.92f*beat,0,-now*.05f+i*Tau/3,1.5f,.12f,tone,.9f*blink,Nib.Gleam,4);
    }

    void TwinTrails(Puppet model,Unit u,int now,bool foe,bool low)
    {
        int edge=u.Build.Rank(Art.Edge);
        bool strong=u.Action.Step is ActionStep.Third or ActionStep.Lunge && u.Action.Slot==Slot.Basic;
        var hue=strong && !foe?frost:Hue(edge,foe);
        (Vector3 Grip,Vector3 Tip,int Born,int Contact) old=default;
        bool any=false;
        foreach(var k in model.Trail)
        {
            if(any && k.Contact==old.Contact && k.Born-old.Born<4 &&
                k.Tip.DistanceTo(old.Tip)>.04f && k.Grip.DistanceTo(old.Grip)<.9f) // no streak across a jump
            {
                float a0=1-Soft(1,7,now-old.Born),a1=1-Soft(1,7,now-k.Born);
                var r0=old.Tip-old.Grip;var r1=k.Tip-k.Grip;var c=(r0+r1)*.5f;
                var bow=c.Normalized()*Max(0,(r0.Length()+r1.Length())*.5f-c.Length());
                float reach=1.06f+.012f*edge+(strong?.12f:0);
                if(!low)ink.Edge(old.Grip+r0*.2f,old.Grip+r0*reach*1.05f,k.Grip+r1*.2f,k.Grip+r1*reach*1.05f,bow*reach,abyss,a0*.6f,a1*.6f,true);
                ink.Edge(old.Grip+r0*.35f,old.Grip+r0*reach,k.Grip+r1*.35f,k.Grip+r1*reach,bow*reach,hue,a0,a1,true);
                if(!low)ink.Stroke(old.Grip+r0*reach,k.Grip+r1*reach,bow*reach,.06f+.006f*edge,frost,a1,Nib.String);
            }
            old=k;any=true;
        }
    }

    // Standing effects on her body.
    void Presence(Battle sim,Unit u,Body body,int now,bool foe,bool low,bool mine)
    {
        var a=u.Action;
        var foot=Clearing.Ground(u.At,.1f);
        if(mine && u.Invisible>now)
        {
            // Mist while hidden. It tears open while a blow betrays her.
            bool seen=u.Revealed>now;
            for(int i=0;i<(low?3:9);i++)
            {
                float t=(now*.016f+i*.137f)%1,q=i*2.39f+now*.02f;
                el.Mote(Puff.Smoke,foot+Around(q,(seen?1.15f:.75f)-.25f*t)+Vector3.Up*(t*1.7f+.1f),1.3f,1.3f,abyss.Lerp(dusk[0],seen?.6f:.35f),(seen?.16f:.24f)*Sin(PI*t),i*.31f,t*.7f,back:i%2==0);
            }
            ink.Arc(foot,.8f,0,-PI/2,Tau*Math.Clamp((u.Invisible-now)/(float)Battle.VeilTime(u.Build.Rank(Art.Veil)),0,1),.05f,seen?scarlet[3]:dusk[2],.8f,Nib.Gleam,12);
        }
        if(u.Coated>now && (mine || u.Invisible<=now))
        {
            float fade=Soft(0,30,u.Coated-now);
            ink.Stroke(body.Grip,body.Tip,Vector3.Zero,.2f,toxic,.8f*fade,Nib.Silk);
            for(int i=0;i<(low?1:4);i++)
            {
                float t=(now*.03f+i*.25f)%1;
                el.Mote(Puff.Drop,body.Grip.Lerp(body.Tip,.35f+.6f*Chance(i,(int)(now*.03f+i*.25f)))+Vector3.Down*(1.1f*t*t),.1f,.15f,toxic,(1-t)*fade);
            }
        }
        if(u.Parry>now)
        {
            // Crossed steel. The arc runs out with the time that is left.
            float left=(u.Parry-now)/(float)Battle.ParryTime(u.Build.Rank(Art.Parry)),yaw=Atan2(u.Face.Y,u.Face.X);
            var chest=foot+Vector3.Up*1.05f;var ahead=Axis(u.Face);var flank=Axis(Battle.Side(u.Face));
            for(int i=-1;i<=1;i+=2)
                ink.Stroke(chest+ahead*.55f+flank*i*.75f-loft*.55f,chest+ahead*.7f-flank*i*.6f+loft*.75f,ahead*.3f,.16f,foe?scarlet[2]:frost,.95f,Nib.Gleam);
            ink.Arc(chest,1.05f,.1f,yaw-1.35f*left,2.7f*left,.12f,foe?scarlet[3]:dusk[3],.95f,Nib.Gleam,10);
            if(!low)ink.Arc(chest,1.05f,.1f,yaw-1.4f,2.8f,.5f,Shadow(Hue(5,foe)),.5f,Nib.Ink,8);
        }
        if(u.Ambush>now && (mine || u.Invisible<=now))
        {
            Star(body.Tip,.8f+.2f*Sin(now*.3f),foe?scarlet[3]:frost,.95f);
            if(!low)ink.Stroke(body.Grip,body.Tip,Vector3.Zero,.26f,foe?scarlet[3]:dusk[2],.6f,Nib.Mist);
        }
        var art=Battle.Casting(u);
        if(art==Art.Hook && a.Step is ActionStep.Swat or ActionStep.Lunge or ActionStep.Retreat && now<=a.Impact+4)
        {
            int n=u.Build.Rank(Art.Hook);var hue=Hue(n,foe);
            var dir=Axis(a.Direction);var side=Axis(Battle.Side(a.Direction));
            float fade=1-Soft(0,5,now-a.Impact);
            var start=Clearing.Ground(a.Origin,.7f);var head=body.RootPosition+loft*.95f;
            if(a.Step!=ActionStep.Retreat && !a.Landed)Thread(body.Grip,Clearing.Ground(a.Goal,1),foe,1,now,low);
            if((head-start).LengthSquared()>.1f)
            {
                var bend=a.Step==ActionStep.Retreat?loft*.7f:Vector3.Zero;
                ink.Stroke(start,head,bend,1.05f,abyss,.72f*fade,Nib.Ink);
                int bands=low?2:3+Tier(n);
                for(int i=0;i<bands;i++)
                {
                    float k=bands==1?0:i/(bands-1f)*2-1;
                    ink.Stroke(start+side*k*.14f+loft*.3f*k,head+side*k*.34f+loft*k*.35f,bend+side*k*.2f,.1f+.05f*(i%2),i%2==0?hue:frost,.8f*fade,Nib.Gleam);
                }
                if(!low)for(int i=0;i<4;i++)
                {
                    float r=Chance(i,a.Start);
                    el.Mote(Puff.Smoke,Clearing.Ground(V.Lerp(a.Origin,u.At,r),.18f),.7f,.5f,new("8c8f94"),.35f*fade,r,.3f+.1f*(now-a.Start)/10f);
                }
            }
        }
        if(art==Art.Rift && !a.Landed)
        {
            // Night falls for a moment. She hangs in front of her own moon.
            int n=u.Build.Rank(Art.Rift),t=now-a.Start;
            float show=Soft(2,11,t),drop=Soft(Battle.LeapTime-6,Battle.LeapTime,t);
            if(!low)el.Dusk(.8f*show*(1-drop*.35f));
            var heart=body.RootPosition+loft*1.2f;
            var disc=heart-glassRight.Cross(glassUp)*2.2f+glassUp*.2f;
            float r=(1.7f+.1f*n)*show*(1-drop);
            if(r>.05f)
            {
                el.Mote(Puff.Luna,disc,r*3.7f,r*3.7f,foe?scarlet[3]:frost,1-drop,0,0,1,back:true);
                // Thin clouds drift across it.
                if(!low)for(int i=0;i<4;i++)
                    el.Mote(Puff.Smoke,disc+glassRight*((i-1.5f)*r*.9f+t*.02f)+glassUp*(r*(-.75f+.4f*Chance(i,2))),r*1.7f,r*.55f,new("26304a"),.7f*(1-drop),i*.27f,.35f,back:true);
            }
            if(drop>0)
            {
                ink.Stroke(Clearing.Ground(a.Goal,7),heart,Vector3.Zero,1.3f,abyss,.85f,Nib.Ink);
                ink.Stroke(Clearing.Ground(a.Goal,7.5f),heart,Vector3.Zero,.34f,foe?scarlet[3]:frost,1,Nib.Gleam);
            }
        }
    }

    // A burst of thin sparks thrown into one direction.
    void Sparks(Vector3 at,V d,int n,float speed,float age,float life,int seed,Color hue)
    {
        if(age>=life)return;
        float q=age/life;
        for(int i=0;i<n;i++)
        {
            float r=Chance(i,seed),turn=(Chance(i+20,seed)-.5f)*2.4f;
            var ray=Axis(Battle.Rotate(d,turn))+loft*(.2f+1.1f*r);
            float s=speed*(.4f+r)*Soft(-.3f,1,q)*1.2f;
            var p=at+ray*s-loft*q*q*1.1f;
            el.Beam(Puff.Spark,p-ray*.42f*(1-q),p,.07f,i%3==0?frost:hue,1-q*q,r,.6f);
        }
    }
    void Ink(Vector3 p,int n,float spread,float q,int seed,float size=1.3f)
    {
        for(int i=0;i<n;i++)
        {
            float r=Chance(i,seed),a=i*2.39f+seed;
            el.Mote(Puff.Smoke,p+Around(a,spread*(.25f+.75f*r)*Sqrt(q))+Vector3.Up*(.2f+1.1f*r*q+.5f*Chance(i+3,seed)),size*(.7f+.6f*q),size*(.7f+.6f*q),
                abyss.Lerp(dusk[0],.45f),.3f*(1-q),r,q);
        }
    }
    void Ring(Vector3 p,float r,float width,float q,Color hue,bool low)
    {
        // One torn shock front instead of a clean hoop.
        el.Flat(Puff.Ring,p,r*1.22f,hue,1-q,r,q*.75f,.2f);
        ink.Arc(p,r,0,q*2,Tau,width*2.4f*(1-q)+.01f,abyss,.75f*(1-q),Nib.Ink,low?5:9);
    }

    void NightFlash(Flash e,Unit u,int age,bool foe,bool low)
    {
        int n=e.Amount,seed=e.Tick*7+e.Actor;
        var hue=Hue(n,foe);
        V d=Battle.Normal(e.Direction,u.Face),side=Battle.Side(d);
        float turn=Atan2(d.Y,d.X);
        var art=Battle.Skilled(u,e.Slot);
        switch(e.Spark)
        {
            case Spark.Cut when art==Art.Cut && age<11:
            {
                float q=age/11f;
                ink.Arc(Clearing.Ground(e.At,1.05f),1.25f+.4f*q,.2f,turn-1.5f+q*.5f,2.6f,.55f*(1-q),abyss,.8f*(1-q),Nib.Ink,8);
                ink.Arc(Clearing.Ground(e.At,1.05f),1.3f+.4f*q,.2f,turn-1.4f+q*.5f,2.5f,(.2f+.02f*n)*(1-q),hue,1-q,Nib.Gleam,8);
                break;
            }
            case Spark.Cut when art==Art.Dance && age<=12:
            {
                float q=age/12f,reach=2.5f+.03f*n;
                bool last=e.Step==Battle.DanceHits(n)-1,left=e.Step%2==0;
                float span=(last?3.1f:2.4f)*Soft(-1,3,age)*(left?1:-1),tilt=(.28f+.2f*Chance(e.Step,3))*(left?1:-1);
                var c=Clearing.Ground(e.At,.6f+.25f*(e.Step%3));
                ink.Arc(c,reach*(.72f+.28f*q),tilt,turn-span*.5f,span,(last?1.25f:.7f)*(1-q)+.02f,abyss,.85f*(1-q),Nib.Ink,low?4:8);
                ink.Arc(c,reach*(.74f+.28f*q),tilt,turn-span*.5f,span,(last?.6f:.26f)*(1-q)+.02f,e.Target==-2?dusk[0].Darkened(.35f):hue,1-q,Nib.Gleam,low?4:8);
                if(!low)ink.Arc(c,reach*(.8f+.28f*q),tilt,turn-span*.5f,span,.06f*(1-q)+.01f,frost,1-q,Nib.String,8);
                break;
            }
            case Spark.Ricochet:
                if(age<16)Star(Clearing.Ground(e.At,.95f),2.4f*(1-age/16f),frost,1-age/16f);
                Sparks(Clearing.Ground(e.At,.95f),d,low?5:14,2.2f,age,18,seed,hue);
                if(age<14)ink.Arc(Clearing.Ground(e.At,.95f),.2f+.09f*age,1.3f,0,Tau,.08f,hue,1-age/14f,Nib.String,8);
                break;
            case Spark.Stick:
                Sparks(Clearing.Ground(e.At,n>0?.95f:.2f),-d,low?3:9,1.4f,age,15,seed,hue);
                if(age<15)el.Mote(Puff.Smoke,Clearing.Ground(e.At,.25f),.9f+.05f*age,.7f+.04f*age,new("8b8a88"),.55f*(1-age/15f),.3f,age/15f);
                break;
            case Spark.Grasp when age<16:
            {
                float q=age/16f;var p=Clearing.Ground(u.At,.95f);
                Star(p,(n>0?3.2f:1.6f)*(1-q),frost,1-q);
                break;
            }
            case Spark.Beckon when e.Step==0 && age<20:
            {
                float q=age/20f;var p=Clearing.Ground(e.At,.12f);
                ink.Arc(p,1.9f*(1-Soft(0,1,q))+.3f,0,q*4,PI*1.2f,.16f*(1-q)+.02f,hue,1-q,Nib.Gleam,8);
                break;
            }
            case Spark.Beckon when age<12:
                Star(Clearing.Ground(e.At,1.1f)+Axis(d)*.5f,1.8f*(1-age/12f),frost,1-age/12f);
                Sparks(Clearing.Ground(e.At,1.1f),d,low?2:6,1.8f,age,12,seed,hue);
                break;
            case Spark.Hooked when age<20:
            {
                float q=age/20f;bool ground=e.Amount==(int)Battle.Snag.Ground;
                var p=Clearing.Ground(e.At,ground?.2f:1);
                Star(p,(ground?1.2f:2.8f)*(1-q),frost,1-q);
                ink.Arc(p,.25f+.9f*Sqrt(q),ground?0:1.25f,0,Tau,.14f*(1-q)+.01f,frost,1-q,Nib.Gleam,10);
                Sparks(p,-d,low?4:12,2,age,18,seed,hue);
                if(e.Amount!=(int)Battle.Snag.Wall)break;
                for(int i=0;i<(low?3:8);i++)
                {
                    float t=age/60f,x=Chance(i,seed);
                    el.Rock(Rubble.Boulder,p-Axis(Battle.Rotate(d,(x-.5f)*2))*(3*t)+loft*(2*x*t-8*t*t),Vector3.One*(.05f+.07f*x),new(age*.2f,i,0),new Color("6a6a70"),0,0,x);
                }
                break;
            }
            case Spark.Vault when age<22:
            {
                // The slingshot lets go: a torn ring and long speed lines.
                float q=age/22f,far=e.Direction.Length();var p=Clearing.Ground(e.At,.9f);
                ink.Arc(p,.35f+1.3f*Sqrt(q),1.15f,0,Tau,.2f*(1-q)+.01f,frost,1-q,Nib.Gleam,10);
                ink.Arc(p,.3f+1.1f*Sqrt(q),1.15f,0,Tau,.5f*(1-q)+.01f,abyss,.7f*(1-q),Nib.Ink,8);
                for(int i=0;i<(low?3:9);i++)
                {
                    float x=Chance(i,seed);var off=Axis(side)*((x-.5f)*1.5f)+Vector3.Up*(1.2f*Chance(i+7,seed)-.3f);
                    ink.Stroke(p+off+Axis(d)*far*.15f*q,p+off+Axis(d)*Min(far,1.2f+far*q),Vector3.Zero,.07f*(1-q),i%3==0?frost:hue,.8f*(1-q),Nib.Gleam);
                }
                for(int i=0;i<5;i++)el.Mote(Puff.Smoke,p+Around(i*1.3f,.6f*q)-Vector3.Up*.6f,.9f+q,.7f+q,new("8f9094"),.5f*(1-q),i*.2f,q);
                break;
            }
            case Spark.Step when art==Art.Hook && age<16:
                for(int i=0;i<(low?3:7);i++)
                    el.Mote(Puff.Smoke,Clearing.Ground(e.At-d*.25f*i,.15f),.8f+.05f*age,.45f+.03f*age,new("85878d"),.5f*(1-age/16f),Chance(i,seed),age/16f);
                break;
            case Spark.Riposte when age<26:
            {
                float q=age/26f;var old=Clearing.Ground(e.At+e.Direction,1.1f);var now=Clearing.Ground(e.At,1.1f);
                Star(old,3.4f*(1-Soft(0,14,age)),moonGold,1-Soft(0,14,age));
                Sparks(old,-d,low?6:18,2.6f,age,22,seed,moonGold);
                Ink(old-Vector3.Up,low?3:8,.9f,q,seed);
                Cutline(e.At+e.Direction,e.At,.9f,age,16,.16f,hue,low);
                if(age>=2 && age<18)
                {
                    float k=1-(age-2)/16f;var cut=(glassRight+glassUp*.45f).Normalized()*(1.6f+.05f*n);
                    var hit=now+Axis(u.Face)*1.1f;
                    ink.Stroke(hit-cut,hit+cut,Vector3.Zero,.9f*k,abyss,.9f*k,Nib.Ink);
                    ink.Stroke(hit-cut,hit+cut,Vector3.Zero,.34f*k+.01f,foe?scarlet[3]:frost,k,Nib.Gleam);
                }
                break;
            }
            case Spark.Steal when age<34:
            {
                // What was theirs runs along the arm into her hand.
                float q=age/34f;var from=Clearing.Ground(e.At,1.2f);var to=Clearing.Ground(u.At,1.2f);
                ink.Arc(from,1.1f+.5f*q,.15f,q*3,PI*1.5f,.16f*(1-q)+.01f,plunder,1-q,Nib.Gleam,10);
                for(int i=0;i<(low?2:6);i++)
                {
                    float t=Math.Clamp((age-i*2)/22f,0,1);if(t is <=0 or >=1)continue;
                    Vector3 Way(float k)=>from.Lerp(to,k*k*(3-2*k))+Axis(side)*(Sin(PI*k)*(i-2.5f)*.45f)+loft*Sin(PI*k)*(.35f+.12f*i);
                    ink.Stroke(Way(Max(0,t-.2f)),Way(t),Vector3.Zero,.14f,plunder,1-q*.5f,Nib.Silk);
                    Star(Way(t),.6f,cream,.9f);
                }
                if(age<14)Star(from,2.4f*(1-age/14f),plunder,1-age/14f);
                break;
            }
            case Spark.Coat when age<28:
            {
                float q=age/28f;var p=Clearing.Ground(e.At,.1f);
                ink.Arc(p,.6f+(e.Step==1?Battle.CoatRange-.6f:.8f)*Soft(-2,14,age),0,q*3,Tau,.14f*(1-q)+.01f,toxic,1-q,Nib.Gleam,12);
                for(int i=0;i<(low?4:12);i++)
                {
                    float t=age/60f,x=Chance(i,seed);
                    el.Mote(Puff.Drop,p+Around(i*2.4f,(1+2.5f*x)*t+.35f)+Vector3.Up*Max(.05f,1+(3+2*x)*t-10*t*t),.14f,.18f,i%3==0?toxicPale:toxic,1-q);
                }
                break;
            }
            case Spark.Envenom when age<14:
                for(int i=0;i<(low?2:5);i++)
                {
                    float t=age/60f;
                    el.Mote(Puff.Drop,Clearing.Ground(e.At,1.2f)+Around(i*2.4f+seed,2.6f*t+.2f)+Vector3.Up*(2.4f*t-9*t*t),.13f,.17f,toxic,1-age/14f);
                }
                break;
            case Spark.Nightfall when age<30:
            {
                float q=age/30f,R=Battle.DuskRadius(n);var p=Clearing.Ground(e.At,.12f);
                Ink(p,low?6:18,R*.9f,q,seed,2);
                Ring(p,R*Soft(-2,14,age),.5f,q,hue,low);
                if(age<10)ink.Stroke(p,p+loft*5,Vector3.Zero,1.1f*(1-age/10f),abyss,.9f,Nib.Ink);
                break;
            }
            case Spark.Break when age<18:
                Ink(Clearing.Ground(e.At,.12f),low?3:10,1,age/18f,seed,1.4f);break;
            case Spark.Knot when age<30:
            {
                // The moon over the victim breaks in two.
                float q=age/30f;
                var v=Clearing.Ground(e.At,1.35f);var up=Clearing.Ground(e.At,3.9f-2.2f*Soft(0,6,age));
                for(int i=-1;i<=1;i+=2)
                    el.Mote(Puff.Luna,up+glassRight*i*(.12f+1.5f*Soft(5,26,age))-loft*1.4f*q*q,2f*(1-q*.4f),2f*(1-q*.4f),foe?scarlet[3]:frost,1-q*q,0,0,.45f,(i<0?PI:0)+i*q*1.6f);
                if(age<16)
                {
                    float k=1-age/16f;
                    var cut=(glassRight*.55f+glassUp).Normalized()*(2.6f+.1f*n);
                    ink.Stroke(v-cut,v+cut,Vector3.Zero,1.1f*k,abyss,.9f*k,Nib.Ink);
                    ink.Stroke(v-cut,v+cut,Vector3.Zero,.42f*k+.02f,foe?scarlet[3]:frost,k,Nib.Gleam);
                    el.Mote(Puff.Glow,v,5*k,5*k,hue,.8f*k);
                }
                Ring(Clearing.Ground(e.At,.12f),(n>=10?3.2f:1.9f)*Soft(-2,12,age),.35f,q,hue,low);
                Sparks(v,d,low?6:20,2.8f,age,24,seed,hue);
                break;
            }
            case Spark.Moonfall when age<18:
                Ink(Clearing.Ground(e.At==default?u.At:u.Action.Origin,.1f),low?4:9,1.4f,age/18f,seed);
                Ring(Clearing.Ground(u.Action.Origin,.1f),.5f+.1f*age,.2f,age/18f,hue,low);
                break;
            case Spark.Answer when age<26:
            {
                float q=age/26f;var p=Clearing.Ground(e.At,.1f);
                if(e.Step==1)
                {
                    // The shadow comes down like she does, only darker.
                    if(age<8)
                    {
                        ink.Stroke(p,p+loft*6,Vector3.Zero,1.2f*(1-age/8f),abyss,.9f,Nib.Ink);
                        ink.Stroke(p,p+loft*6,Vector3.Zero,.3f*(1-age/8f),dusk[2],.9f,Nib.Gleam);
                    }
                    Ring(p,Battle.ShadeFall*Soft(-2,7,age),.4f,q,hue,low);
                    Ink(p,low?4:12,Battle.ShadeFall,q,seed,1.5f);
                    break;
                }
                // The blade leaps out of the ground: a cut around it, one through the air.
                float turn1=turn+age*.55f,r1=Battle.BladeLeap;
                ink.Arc(p+loft*(.3f+1.1f*Sin(PI*q)),r1*(.7f+.3f*q),.35f,turn1-2.2f,4.4f*Soft(-1,5,age),.7f*(1-q),abyss,.85f*(1-q),Nib.Ink,low?6:12);
                ink.Arc(p+loft*(.3f+1.1f*Sin(PI*q)),r1*(.74f+.3f*q),.35f,turn1-2.1f,4.2f*Soft(-1,5,age),.3f*(1-q)+.02f,foe?scarlet[3]:frost,1-q,Nib.Gleam,low?6:12);
                if(age<12)ink.Stroke(p,p+loft*3.4f*Soft(-1,6,age),Vector3.Zero,.3f*(1-age/12f),hue,1-age/12f,Nib.Gleam);
                Sparks(p+loft*.5f,d,low?4:14,2.6f,age,20,seed,hue);
                break;
            }
            case Spark.Burst when age<40:
            {
                float q=age/40f,r=(1.8f+.04f*n);
                var p=Clearing.Ground(e.At,.1f);
                if(age<8)
                {
                    float k=1-age/8f;
                    ink.Stroke(p,p+loft*8,Vector3.Zero,1.5f*k,abyss,.9f*k,Nib.Ink);
                    ink.Stroke(p,p+loft*8,Vector3.Zero,.7f*k,foe?scarlet[3]:frost,k,Nib.Gleam);
                    el.Mote(Puff.Glow,p+loft*.8f,7*k,5*k,hue,k);
                }
                Ring(p,r*Soft(-2,7,age),.6f,q,foe?scarlet[2]:frost,low);
                if(n>=4)Ring(p,r*1.55f*Soft(2,16,age),.3f,q,hue,low);
                Ink(p,low?6:16,r*1.3f,q,seed,1.7f);
                int stones=low?6:12+n;
                for(int i=0;i<stones;i++)
                {
                    float a=i*2.39f,s=Chance(i,seed),t=Min(1,q*1.5f);
                    var fly=p+Around(a,r*(.5f+1.1f*s*t))+Vector3.Up*(4.4f*s*t*(1-t)+.1f);
                    el.Rock(i%3==0?Rubble.Crystal:Rubble.Boulder,fly,Vector3.One*(.08f+.15f*s)*(1-Soft(.7f,1,q)),new(t*8*s,a,t*6),i%3==0?glassBlack.Lerp(hue,.3f):new Color("4a4c52"),0,0,s,i%3==0?1:0);
                }
                // Glass teeth frame the crater for a moment.
                for(int i=0;i<(low?5:11);i++)
                {
                    float a=Tau*i/(low?5:11)+seed,s=Chance(i+60,seed),up=Soft(0,4,age)*(1-Soft(20,34,age));
                    el.Rock(Rubble.Crystal,p+Around(a,r*.92f)-Vector3.Up*.1f,new(.15f,(.8f+.7f*s)*up,.14f),new(Sin(a)*.5f,0,-Cos(a)*.5f),glassBlack.Lerp(hue,.14f),0,0,s,1);
                }
                break;
            }
            case Spark.Doom when age<44:
            {
                float q=age/44f;var v=Clearing.Ground(e.At,1.4f);
                if(!low)el.Dusk(.7f*(1-Soft(4,26,age)));
                for(int i=-1;i<=1;i+=2)
                {
                    float k=1-Soft(3,21,age-(i>0?4:0)),head=Soft(-1,3,age-(i>0?4:0));
                    if(age<(i>0?4:0))continue;
                    var cut=(glassRight*i+glassUp*.72f).Normalized()*3.6f;
                    ink.Stroke(v-cut,(v-cut).Lerp(v+cut,head),Vector3.Zero,.62f*k,abyss,k,Nib.Ink);
                    ink.Stroke(v-cut,(v-cut).Lerp(v+cut,head),Vector3.Zero,.24f*k+.01f,blood,k,Nib.Ink);
                    ink.Stroke(v-cut,(v-cut).Lerp(v+cut,head),Vector3.Zero,.07f*k*k+.01f,scarlet[3],k*k,Nib.Ink);
                }
                Sparks(v,d,low?8:26,3.6f,age,34,seed,blood.Lightened(.2f));
                Ink(Clearing.Ground(e.At,.4f),low?4:10,1.6f,q,seed,1.6f);
                break;
            }
            case Spark.Reap when age<40 && age>4:
                for(int i=0;i<(low?2:5);i++)
                {
                    // What is left of the opponent flies to her blades.
                    float t=Math.Clamp((age-4-i*2)/28f,0,1);
                    if(t is <=0 or >=1)continue;
                    var from=Clearing.Ground(e.At,1.2f)+Around(i*1.4f,.5f);var to=Clearing.Ground(u.At,1.3f);
                    Vector3 Way(float k)=>from.Lerp(to,k*k)+loft*(1.8f+.4f*i)*Sin(PI*k)+Around(i*2f,1)*.7f*Sin(PI*k);
                    ink.Stroke(Way(Max(0,t-.16f)),Way(t),Vector3.Zero,.22f,abyss,.9f,Nib.Ink);
                    ink.Stroke(Way(Max(0,t-.12f)),Way(t),Vector3.Zero,.09f,dusk[3],1,Nib.Gleam);
                    Star(Way(t),.7f,frost,.9f);
                }
                break;
            case Spark.Pinned when age<24:
                Ring(Clearing.Ground(e.At,1.1f),.4f+.05f*age,.3f,age/24f,frost,low);Sparks(Clearing.Ground(e.At,1.1f),-d,10,2,age,20,seed,hue);break;
            case Spark.Swap when age<24:
            {
                float q=age/24f;
                foreach(var place in new[]{e.At,e.At+e.Direction})
                {
                    var p=Clearing.Ground(place,.12f);
                    Ink(p,low?3:8,1.1f,q,seed,1.35f);
                    int arms=low?2:3+Tier(n);
                    for(int i=0;i<arms;i++)
                    {
                        float a=Tau*i/arms+q*5;
                        ink.Stroke(p+Around(a,1.1f*(1-q*.5f)),p+Around(a+1.7f,.25f)+loft*(1+2*q),Around(a+.9f,.5f)+loft*.2f,.3f*(1-q)+.02f,i%2==0?hue:abyss,1-q,i%2==0?Nib.Gleam:Nib.Ink);
                    }
                }
                Cutline(e.At+e.Direction,e.At,.9f,age,16,.13f,hue,low);
                if(n>=4)Ring(Clearing.Ground(e.At+e.Direction,.12f),2*Soft(-1,9,age),.35f,q,hue,low);
                break;
            }
            case Spark.Ping when age<18:
                Ink(Clearing.Ground(e.At,.12f),low?3:9,.9f,age/18f,seed);
                Cutline(u.At,e.At,.8f,age,14,.12f,hue,low);break;
            case Spark.Unveil when age<34:
                Ink(Clearing.Ground(e.At,.3f),low?6:14+n,2,age/34f,seed,1.8f);
                break;
            case Spark.Contact when age<10 && e.Target>=0:
            {
                float q=age/10f,s=.75f+.9f*Soft(25,140,e.Amount),a=(Chance(seed,3)-.5f)*1.5f+(seed%2==0?.6f:-.6f);
                var p=Clearing.Ground(e.At,1.25f);
                var cut=(glassRight*Cos(a)+glassUp*Sin(a))*s*(1+.35f*q);
                ink.Stroke(p-cut,p+cut,Vector3.Zero,.5f*(1-q),abyss,.9f*(1-q),Nib.Ink);
                ink.Stroke(p-cut*.9f,p+cut*.9f,Vector3.Zero,.2f*(1-q)+.01f,foe?scarlet[3]:frost,1-q,Nib.Gleam);
                Sparks(p,d,low?2:5,1.2f*s,age,10,seed,foe?scarlet[2]:dusk[2]);
                break;
            }
            case Spark.Critical when age<15:
            {
                float q=age/15f;var p=Clearing.Ground(e.At,1.25f);
                Star(p,3.2f*(1-q),foe?scarlet[3]:frost,1-q);
                var cut=(glassRight*(e.Tick%2==0?1:-1)+glassUp*.5f).Normalized()*2;
                ink.Stroke(p-cut,p+cut,Vector3.Zero,.8f*(1-q),abyss,.85f*(1-q),Nib.Ink);
                ink.Stroke(p-cut,p+cut,Vector3.Zero,.26f*(1-q)+.01f,foe?scarlet[3]:frost,1-q,Nib.Gleam);
                break;
            }
            case Spark.Elude when age<18:
                for(int i=-1;i<=1;i+=2)
                {
                    float q=age/18f;var p=Clearing.Ground(e.At+side*i*(.3f+.9f*q),.3f);
                    ink.Stroke(p,p+loft*1.9f,Axis(side)*i*.35f,.5f*(1-q)+.02f,dusk[1],.8f*(1-q),Nib.Gleam);
                }
                break;
        }
    }

    // The contour is the hit area.
    void NightMarks(Playfield game)
    {
        var sim=game.Sim;int now=sim.Now;
        foreach(var u in sim.Actors)
        {
            var a=u.Action;
            if(u.Kind!=Kind.Nyra || !u.Alive || Battle.Casting(u)!=Art.Dark || a.Landed || now>a.Impact)continue;
            bool danger=sim.Enemies(game.Hero,u);
            Trace(Reach.Circle(a.Goal,sim.Description(u,a.Slot,a.Step).Width),(now-a.Start)/(float)Math.Max(1,a.Impact-a.Start),danger,danger?scarlet[1]:dusk[1],.8f,false,game.Config.Reduced);
        }
        foreach(var f in sim.Fields)
            if(f.Kind==FieldKind.Dusk && f.Active(now) && sim.At(f.Owner) is {} u)
                seals.Put(f.A,f.A,f.Radius,new Color(sim.Enemies(game.Hero,u)?scarlet[1]:dusk[2],.9f),SealStyle.Range);
    }
    void MoonMarks(Playfield game,Unit u,float progress,bool danger)
    {
        var tone=danger?scarlet[1]:dusk[2];
        float r=game.Sim.Description(u,u.Action.Slot,u.Action.Step).Width;
        Trace(Reach.Circle(u.Action.Goal,r),progress,danger,tone,danger?1:.8f,false,game.Config.Reduced);
        Trace(Reach.Circle(u.Action.Goal,.95f),progress,danger,tone,danger?.8f:.6f,false,game.Config.Reduced);
        // Whatever will answer shows the ground it is going to strike.
        foreach(var f in game.Sim.Answering(u,u.Action.Goal))
        {
            Trace(Reach.Circle(f.A,Battle.AnswerRadius(f)),progress,danger,tone,danger?.9f:.7f,false,game.Config.Reduced);
            var from=Clearing.Ground(f.A,.1f);var to=Clearing.Ground(u.Action.Goal,.1f);
            ink.Stroke(from,from.Lerp(to,progress),Vector3.Zero,.16f,danger?scarlet[3]:frost,.85f,Nib.Silk);
            // The steel already trembles, the shadow rises into its own moon.
            float up=progress*progress;
            Star(from+loft*(.4f+1.2f*up),.6f+1.6f*up,danger?scarlet[3]:frost,.5f+.5f*up);
            if(f.Kind==FieldKind.Shadow && progress>.85f)
                ink.Stroke(from+loft*7,from,Vector3.Zero,1.1f*(progress-.85f)/.15f,abyss,.85f,Nib.Ink);
        }
    }
}

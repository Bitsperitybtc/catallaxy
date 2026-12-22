using Godot;
using System;
using static System.MathF;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class SpellArt
{
    readonly Seals seals;
    void Trace(Reach shape,float progress,bool danger,Color color,float density,bool projectile,bool reduced,V? heading=null,float arc=0)=>
        seals.Put(shape.A,shape.B,shape.Radius,new Color(color,density),danger?SealStyle.Foe:projectile?SealStyle.Flight:SealStyle.Own,progress,heading,arc);

    void FloorMarks(Playfield game)
    {
        var sim=game.Sim;int now=sim.Now;
        LoomMarks(game);
        SongMarks(game);
        NightMarks(game);
        ElementMarks(game);
        foreach(var u in sim.Actors)
        {
            var a=u.Action;
            if(!u.Alive || (Catalog.Sheeted(u.Kind)?(int)Battle.Casting(u)!=3:a.Slot!=Slot.R) || a.Impact<=now || a.Landed ||
               !game.Figures.TryGetValue(u.Id,out var model) || !model.Parent.Visible)continue;
            bool danger=sim.Enemies(game.Hero,u);
            float progress=Math.Clamp((now-a.Start)/(float)Max(1,a.Impact-a.Start),0,1);
            bool mine=u==game.Hero || u.Owner==game.Hero.Id;
            bool crowded=game.InMatch && game.View?.People.Arena?.Fort is {Small:false};
            float ink=mine || danger?1:crowded?.68f:.91f;
            void Shape(Reach band,string tint,bool projectile=false,float strength=1)
            {
                Trace(band,progress,danger,new Color(danger?"ff5138":tint),ink*strength,projectile,game.Config.Reduced);
            }
            void Cone(V from,float distance,float angle,string tint)
            {
                Trace(Reach.Circle(from,distance),progress,danger,new Color(danger?"ff6941":tint),
                    ink*.9f,false,game.Config.Reduced,a.Direction,angle);
            }
            switch(u.Kind)
            {
                case Kind.Kael when a.Step==ActionStep.Follow:
                    Shape(new Reach(a.Origin,a.Goal,Battle.VerdictWidth),"ffbd57");
                    break;
                case Kind.Iven: break; // counted together with the delayed fall below
                case Kind.Liora: Shape(sim.ArrowPath(u),"7ffff2",true);break;
                case Kind.Fenna when u.Build.B!=4 && u.Build.C!=4:
                case Kind.Lynx:
                    Shape(new Reach(a.Origin,a.Goal,Battle.HuntBand),u.Pet?"65ffbc":"caff69");
                    Shape(Reach.Circle(a.Goal,Sqrt(Battle.HuntEndSquared)),"baff7c",false,.86f);
                    break;
                case Kind.Orren when u.Build.B!=4:
                    Cone(u.At,3.8f,1.55f,"7ea8ff");
                    break;
                case Kind.Sera:break; // each beat is drawn with its own deadline
                case Kind.Tamo when sim.Follower(u) is {} device:
                    if(u.Build.A==4)
                    {
                        var skill=sim.Description(u,Slot.R,a.Step);
                        Shape(sim.FlightPath(device.At,a.Direction,.83f,skill.Reach,skill.Width),"ffcc5e",true);
                    }
                    else if(u.Build.B!=4 && u.Build.C!=4)Cone(device.At,Battle.MechanismReach,Battle.MechanismArc,"ffcc72");
                    break;
                case Kind.Nyra: MoonMarks(game,u,progress,danger);break;
                case Kind.Thessa when Battle.Casting(u)==Art.Rock && (a.Step==ActionStep.Follow || a.Charge>0): Shape(Reach.Circle(u.At,a.Step==ActionStep.Follow?Battle.SunderReach:Battle.GirdReach),"ffb02a");break;
                case Kind.Thessa: Shape(Reach.Circle(a.Goal,sim.Description(u,a.Slot,a.Step).Width),"ffb02a");break;
            }
        }
        foreach(var f in sim.Fields)
        {
            if(f.End<=now || f.Start<=now || f.Kind!=FieldKind.Fissure || !sim.Live(f.Owner,out var owner))continue;
            bool danger=sim.Enemies(game.Hero,owner);
            Trace(new(f.A,f.B,f.Radius),(now-f.Born)/(float)(f.Start-f.Born),danger,
                new Color(danger?"ff6644":"ffd16e"),1,false,game.Config.Reduced);
        }
    }
}

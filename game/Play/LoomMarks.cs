using System;
using Catallaxy.World;
using Godot;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class SpellArt
{
    void LoomMarks(Playfield game)
    {
        var sim=game.Sim;int now=sim.Now;
        bool low=game.Config.Reduced;
        foreach(var u in sim.Actors)
        {
            var a=u.Action;
            if(u.Kind!=Kind.Iven || !u.Alive || a.Impact<=now || a.Landed ||
               !game.Figures.TryGetValue(u.Id,out var model) || !model.Parent.Visible)continue;
            bool danger=sim.Enemies(game.Hero,u);
            int hang=a.Slot==Slot.R && u.Build.A==4 && a.Step!=ActionStep.Follow?26:0;
            float phase=(now-a.Start)/(float)Max(1,a.Impact+hang-a.Start);
            var col=danger?roseFire:glacier;
            switch(a.Slot)
            {
                case Slot.W:
                    Trace(Reach.Circle(a.Goal,1.55f),phase,danger,col,.92f,false,low);
                    break;
                case Slot.E:
                    Trace(new(a.Origin,a.Goal,Battle.ThreadWidth(a.Charge)),phase,danger,col,1,false,low);
                    break;
                case Slot.R:
                    Trace(Battle.Weave(u),phase,danger,danger?roseFire:u.Build.C==4?jade:glacier,1,false,low);
                    break;
            }
        }
        foreach(var f in sim.Fields)
        {
            if(f.End<=now || f.Silenced>now || !sim.Live(f.Owner,out var owner) || owner.Kind!=Kind.Iven ||
                V.DistanceSquared((f.A+f.B)*.5f,game.Hero.At)>30*30)continue;
            bool danger=sim.Enemies(game.Hero,owner);
            var color=danger?roseFire:glacier;
            float density=owner==game.Hero || danger?.91f:.49f;
            float phase=(now-f.Born)/(float)Max(1,f.End-f.Born);
            var area=new Reach(f.A,f.B,f.Radius);
            switch(f.Kind)
            {
                case FieldKind.Strand:
                    if(f.Source==Slot.E)Trace(area,phase,danger,color,density*(danger?.85f:.58f),false,low);
                    break;
                case FieldKind.Surge:
                    Trace(area,phase,danger,color,density,false,low);
                    break;
                case FieldKind.Convergence when f.Start>now:
                    Trace(area,(48f+now-f.Born)/(48+f.Start-f.Born),danger,color,1,false,low);
                    break;
                case FieldKind.Dome:
                    if(owner.Action is not {Slot:Slot.R,Step:ActionStep.Follow})
                        Trace(area,phase,danger,danger?roseFire:jade,density*.53f,false,true);
                    break;
                case FieldKind.Ward or FieldKind.Crosswind:
                    Trace(area,phase,danger,color,density*.62f,false,true);
                    break;
            }
        }
    }
}

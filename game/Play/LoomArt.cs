using System;
using Catallaxy.World;
using Godot;
using static System.MathF;
using V=System.Numerics.Vector2;
using static Catallaxy.Play.Strokes;

namespace Catallaxy.Play;
internal sealed partial class SpellArt
{
    void Meridian(Playfield game)
    {
        var sim=game.Sim;int now=sim.Now;var user=game.Hero;
        bool low=game.Config.Reduced;
        bool busy=game.InMatch && game.View?.People.Arena?.Fort is {Small:false};
        foreach(var u in sim.Actors)
        {
            if(u.Kind!=Kind.Iven || !u.Alive || !game.Figures.TryGetValue(u.Id,out var model) ||
               !model.Parent.Visible || model.Body==null || V.DistanceSquared(user.At,u.At)>27*27)continue;
            QuartzTrail(model,u,now,sim.Enemies(user,u),low || busy && u!=user);
        }
        foreach(var s in sim.Shots)
        {
            if(!sim.Live(s.Owner,out var owner) || owner.Kind!=Kind.Iven || V.DistanceSquared(user.At,s.At)>27*27)continue;
            IceMissile(game,s,now,sim.Enemies(user,owner),low || busy && owner!=user);
        }
        foreach(var f in sim.Fields)
        {
            if(f.End<=now || f.Silenced>now || !sim.Live(f.Owner,out var owner) || owner.Kind!=Kind.Iven ||
                V.DistanceSquared(f.A,user.At)>30*30)continue;
            bool foe=sim.Enemies(user,owner);
            bool spare=low || busy && owner!=user;
            var shade=foe?roseFire:glacier;
            var spot=Clearing.Ground(f.A,.119f);
            float time=(now-f.Born)*.04f;
            switch(f.Kind)
            {
                case FieldKind.Rune:
                    RisingStone(f,owner,now,foe,spare,sim.Owned(owner,FieldKind.Prism)?.A==f.A);
                    break;
                case FieldKind.Strand when f.Source==Slot.E:
                case FieldKind.Surge:
                    ThreadArt(f,now,foe,spare);
                    break;
                case FieldKind.Convergence when f.Start>now:
                    FallingStar(f,now,foe,spare);
                    break;
                case FieldKind.Dome:
                    FacetedDome(f,owner,now,foe,spare);
                    break;
                case FieldKind.Prism:
                    var dye=foe?roseFire:electrum;
                    Dial(spot+loft,glassRight,glassUp,f.Power>=79?1.26f:.94f,-time*1.72f,dye,.94f);
                    Glint(spot+loft,.87f,dye,.89f);
                    break;
                case FieldKind.Ward:
                    Dial(spot,glassRight,Vector3.Back,f.Radius,time,shade,.88f);
                    for(int i=0;i<3;i++)
                    {
                        var dir=Axis(Battle.Rotate(V.UnitX,i*Tau/3+time));
                        var center=spot+dir*f.Radius*.51f+loft*.92f;
                        Dial(center,dir.Cross(loft),loft,.714f,0,shade,.85f);
                    }
                    break;
                case FieldKind.Crosswind:
                    var axis=Axis(f.Move);
                    for(int i=-1;i<=1;i++)
                    {
                        var basePoint=spot+axis.Cross(loft)*i*.56f;
                        ink.Stroke(basePoint-axis*1.47f,basePoint+axis*1.47f,loft*(.49f+.31f*Sin(time+i)),.313f,shade,.8f,Nib.StringVibration);
                    }
                    break;
            }
        }
        foreach(var e in game.Feedback)
        {
            if(sim.At(e.Actor) is not {Kind:Kind.Iven} mage || V.DistanceSquared(e.At,user.At)>29*29)continue;
            LoomBurst(e,mage,now,mage.Side!=user.Side,low || busy && mage!=user);
        }
    }
}

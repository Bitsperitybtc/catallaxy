using System.Numerics;

namespace Catallaxy;

// The replay goes through exactly the same input and collision code as a player.
public static class Sparring
{
    public static Command Input(Duel d,int tick)
    {
        if(tick<20)return default;
        var k=d.Kael;
        var f=d.Veyra;
        var delta=f.Position-k.Position;
        float range=delta.Length();
        bool ready=d.Stop==0 && k.Action==Act.Idle;
        bool soon=f.Winding && f.Motion.Impact-f.Frame<=7;
        var key=Ability.None;
        if(soon && d.Cooldown[2]==0 && !d.Guarding)key=Ability.Guard;
        else if(soon && !d.Guarding && d.Cooldown[5]==0)key=Ability.Dash;
        else if(ready && d.Momentum>=100)key=Ability.Awaken;
        else if(ready && range>=3.55f && (d.Link>0 || d.Cooldown[3]==0))key=Ability.Chain;
        else if(ready && range<3.36f && d.Cooldown[1]==0)key=Ability.Q;
        var move=range>2.12f?delta:default;
        if(key==Ability.Dash) move=new(-delta.Y,delta.X);
        return new(move,f.Position,key,range<2.66f && key==Ability.None);
    }
}

using System;
using Godot;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Playfield
{
    // One uninterrupted round, no respawns, edits to life, or injected
    // statuses. A normal healer produces the only shield in the scene.
    int seenGuard,seenDodge,seenShell,seenDamage,seenHeal,seenMiss;
    bool sidestepped;
    void BeginResponses()
    {
        Sim=new Battle();
        Hero=Sim.Spawn(Kind.Liora,1,new(-2.8f,0),Loadout.Template(0));
        var knight=Sim.Spawn(Kind.Kael,2,new(2.8f,0),Loadout.Template(0));
        var singer=Sim.Spawn(Kind.Sera,2,new(5,3.8f),Loadout.Template(0));
        knight.Face=singer.Face=-V.UnitX;
        if(Options.Has("--close"))Lens.Size=11.2f;
        Demo=true;
        ClearView();Present(true);
    }

    void Responses()
    {
        var knight=Sim.Actors[1];
        var singer=Sim.Actors[2];
        int t=Sim.Now+1;
        V aim=knight.At;
        if(t is 20 or 91 or 164)
            Hero.Input=new(default,aim,Attack:true,Number:t,Selected:knight.Id,Edge:InputEdge.Attack);
        if(t==107)knight.Input=new(default,Hero.At,Slot.W,Number:t);
        if(t>168 && !sidestepped)
        {
            foreach(var s in Sim.Shots)
            {
                if(Battle.LineDistance(knight.At,s.At,s.At+s.Velocity)>s.Radius)continue;
                knight.Input=new(V.UnitY,knight.At+V.UnitY,Slot.Dodge,Number:t);
                sidestepped=true;break;
            }
        }
        if(t==225)singer.Input=new(default,aim,Slot.W,Number:t);
        if(t is >=234 and <=274)Hero.Input=new(default,aim,Number:t,Drawing:true);
        if(t==275)Hero.Input=new(default,aim,Slot.Q,Number:t);
        if(t==345)Hero.Input=new(default,Hero.At-V.UnitY,Attack:true,Number:t,Edge:InputEdge.Attack);
        Sim.Advance();
        foreach(var f in Sim.Events)
        {
            if(f.Spark==Spark.Contact)seenDamage++;
            if(f.Spark==Spark.Guard && f.Target==Hero.Id)seenGuard++;
            if(f.Spark==Spark.Heal)seenHeal++;
            if(f.Spark==Spark.Miss && f.Actor==Hero.Id)seenMiss++;
            if(f.Spark==Spark.Slipped)seenDodge++;
            if(f.Spark==Spark.Absorbed)seenShell++;
            GD.Print($"EXCHANGE {t} {f.Spark} {f.Slot} {f.Actor}>{f.Target} amount={f.Amount} hp={knight.Hp} shield={knight.Shield}");
        }
        Present(false);
        string? still=t switch
        {
            46=>"Treffer",116=>"Parade",188=>"Rolle",246=>"Heilung",296=>"Schutz",386=>"Vorbei",_=>null
        };
        if(still!=null)Snap(still);
        if(t<409)return;
        bool pass=seenDamage==2 && seenDodge==1 && seenShell==1 && seenGuard==1 && seenMiss==1 && seenHeal>0;
        GD.Print($"EXCHANGE_END {(pass?"pass":"fail")} damage={seenDamage} rolls={seenDodge} absorbed={seenShell} parries={seenGuard} missed={seenMiss} healed={seenHeal} hp={knight.Hp}");
        if(pass)CloseGame();else GetTree().Quit(1);
    }
}

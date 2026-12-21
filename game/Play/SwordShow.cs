using System;
using Catallaxy.World;
using Godot;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Playfield
{
    static readonly V positionBow=new(2.94f,-1.37f);
    int steelCuts,steelSeals,steelReturn,steelFalls,steelPull,steelRush,steelSide,steelTotal;
    void BeginSteel()
    {
        Sim=new();
        Hero=Sim.Spawn(Kind.Kael,1,new(-4.42f,-1.37f),Loadout.Template(0));
        Hero.Gauge=100;
        Sim.Spawn(Kind.Liora,2,positionBow,Loadout.Template(0)).Face=-V.UnitX;
        if(Options.Has("--close"))Lens.Size=11.2f;
        Demo=true;
        Pad=new(new Keymap(Profile.Wasd,Layout.Direct));
        ClearView();Present(true);
    }
    void SwordShow()
    {
        int t=Sim.Now+1;
        var rival=Sim.Actors[1];
        Aim=t<200?positionBow:positionBow+V.UnitY*4.42f;
        Pointer=Screen(Aim);
        void Key(Button button,bool start)
        {
            var key=Pad.Keys.Keys[button];
            GD.Print($"STEEL_KEY {t} {key.Code} {(start?"down":"up")} cursor={Aim}");
            if(start)Pad.Down(key,Aim,t,Hero.Kit!,Hero.Build,rival.Id);
            else Pad.Up(key.Code,Aim,t,rival.Id);
        }
        void Tap(Button button){Key(button,true);Key(button,false);}
        switch(t)
        {
            case 12:case 218:Tap(Button.R);break;
            case 46:case 68:Tap(Button.W);break;
            case 93:Tap(Button.E);break;
            case 99:case 129:case 157:case 185:Tap(Button.Q);break;
            case 142:Key(Button.Down,true);break;
            case 150:Key(Button.Down,false);break;
            case 279:case 306:Tap(Button.F);break;
        }
        Hero.Input=Pad.Next(Pad.Direction,Aim);
        if(t is 32 or 276)rival.Input=new(default,Hero.At,Slot.Q,Number:t);
        if(t==135)rival.Input=new(default,Hero.At,Attack:true,Number:t);
        if(t==200)rival.Input=new(default,positionBow+V.UnitY*5.7f,Slot.E,Number:t);
        if(Hero.Input.Ordered)GD.Print($"STEEL_ORDER {t} {Hero.Input.Cast} {Hero.Input.Edge} move={Hero.Input.Move} aim={Aim}");
        Sim.Advance();
        foreach(var f in Sim.Events)
        {
            if(f.Actor==Hero.Id)switch(f.Spark.ToString())
            {
                case "Seal":steelSeals++;break;
                case "Verdict":steelFalls++;break;
                case "Capture":steelReturn++;break;
                case "Lunge" when f.Slot==Slot.E:steelPull++;break;
                case "Crossstep":steelSide++;break;
                case "Rush":steelRush++;break;
                case "Contact":
                    steelTotal+=f.Amount;
                    if(f.Slot==Slot.Q)steelCuts++;
                    break;
            }
            GD.Print($"STEEL {t} {f.Spark} {f.Slot} {f.Actor}>{f.Target} step={f.Step} amount={f.Amount} hp={rival.Hp} at={Hero.At}");
        }
        Present(false);
        string? still=t switch
        {
            17=>"Erwachen",50=>"Abwehr",79=>"Gegenwurf",90=>"Verbunden",101=>"Zug",112=>"Hieb",
            138=>"Ruecken",148=>"Schritt",174=>"Hoch",195=>"Stich",227=>"Schwur",240=>"Vorboten",
            245=>"Urteil",254=>"Spalt",263=>"Nachhall",286=>"Fang",317=>"Ende",_=>null
        };
        if(still!=null)Snap(still);
        if(t<367)return;
        bool pass=steelCuts==4 && steelSeals==3 && steelFalls==2 && steelReturn==2 && steelPull==1 &&
            steelSide==1 && steelRush==1 && steelTotal==rival.MaxHp-rival.Hp && rival.Hp==0;
        GD.Print($"STEEL_END {(pass?"pass":"fail")} cuts={steelCuts} seals={steelSeals} guards={steelReturn} verdict={steelFalls} pull={steelPull} side={steelSide} early={steelRush} damage={steelTotal} hp={rival.Hp}");
        if(pass)CloseGame();else GetTree().Quit(1);
    }
}

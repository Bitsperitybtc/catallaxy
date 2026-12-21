using System;
using Catallaxy.World;
using Godot;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Playfield
{
    static readonly V firstPoint=new(2.56f,-4.25f),lastPoint=new(2.56f,3.37f);
    static readonly V loomTarget=new(2.56f,-.57f),loomRoute=new(-1.36f,.42f);
    int inscriptions,threads,refractions,chains,aftershots,loomTotal,discharges,escapes;
    void BeginLoom()
    {
        Sim=new();
        Hero=Sim.Spawn(Kind.Iven,1,new(-4.46f,-.57f),Loadout.Template(0));
        Sim.Spawn(Kind.Liora,2,loomTarget,Loadout.Template(0)).Face=-V.UnitX;
        if(Options.Has("--close"))Lens.Size=13.1f;
        Demo=true;
        Pad=new(new Keymap(Profile.Wasd,Layout.Direct));
        ClearView();Present(true);
    }
    void LoomShow()
    {
        int t=Sim.Now+1;
        var rival=Sim.Actors[1];
        Aim=t<24?firstPoint:t<58?lastPoint:t<90?firstPoint:t<151?loomTarget:loomRoute;
        Pointer=Screen(Aim);
        void Key(Button button,bool start)
        {
            var key=Pad.Keys.Keys[button];
            GD.Print($"LOOM_KEY {t} {key.Code} {(start?"down":"up")} cursor={Aim}");
            if(start)Pad.Down(key,Aim,t,Hero.Kit!,Hero.Build,rival.Id);
            else Pad.Up(key.Code,Aim,t,rival.Id);
        }
        void Tap(Button button){Key(button,true);Key(button,false);}
        switch(t)
        {
            case 10:Tap(Button.W);break;
            case 29:case 160:Tap(Button.E);break;
            case 55:Tap(Button.D);break;
            case 63:Key(Button.Down,true);break;
            case 68:case 102:Tap(Button.Q);break;
            case 94:Key(Button.Down,false);break;
            case 191:Tap(Button.F);break;
            case 234:Tap(Button.R);break;
        }
        Hero.Input=Pad.Next(Pad.Direction,Aim);
        if(t==63)rival.Input=new(default,new(-4.46f,-.57f),Slot.Q,Number:t);
        if(t==149)rival.Input=new(default,loomRoute,Slot.E,Number:t);
        if(t==198)rival.Input=new(default,new(-4.46f,2),Slot.Q,Number:t);
        if(Hero.Input.Ordered)GD.Print($"LOOM_ORDER {t} {Hero.Input.Cast} {Hero.Input.Edge} move={Hero.Input.Move} aim={Aim}");
        Sim.Advance();
        foreach(var f in Sim.Events)
        {
            if(f.Actor==Hero.Id)switch(f.Spark.ToString())
            {
                case "Carve":inscriptions++;break;
                case "Chain" when f.Slot==Slot.E:threads++;break;
                case "Refraction":refractions++;break;
                case "Pin":chains++;break;
                case "Reprise":aftershots++;break;
                case "Contact":
                    loomTotal+=f.Amount;
                    if(f.Slot==Slot.R)discharges+=f.Amount;
                    break;
            }
            if(f.Actor==rival.Id && f.Spark==Spark.Miss)escapes++;
            GD.Print($"LOOM {t} {f.Spark} {f.Slot} {f.Actor}>{f.Target} step={f.Step} amount={f.Amount} hp={rival.Hp} at={f.At} hero={Hero.At}");
        }
        Present(false);
        string? still=t switch
        {
            18=>"Stein",39=>"Faden",49=>"Linie",65=>"Prisma",79=>"Flanke",93=>"Sprung",
            98=>"Echo",109=>"Schuss",118=>"Schloss",160=>"Salto",171=>"Drehung",181=>"Schwenk",
            209=>"Sammlung",222=>"Zentrum",248=>"Aufstieg",268=>"Bogen",280=>"Fall",290=>"Sog",
            303=>"Komet",311=>"Einschlag",321=>"Bruch",357=>"Ruhe",_=>null
        };
        if(still!=null)Snap(still);
        if(t<367)return;
        bool pass=inscriptions==2 && threads==2 && refractions>0 && chains==1 && aftershots==1 &&
            discharges==305 && loomTotal==rival.MaxHp-rival.Hp && escapes>0;
        GD.Print($"LOOM_END {(pass?"pass":"fail")} stones={inscriptions} threads={threads} echoes={refractions} pins={chains} aftershots={aftershots} falls={discharges} sidesteps={escapes} damage={loomTotal} hp={rival.Hp}");
        if(pass)CloseGame();else GetTree().Quit(1);
    }
}

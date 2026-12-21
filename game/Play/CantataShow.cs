using System;
using Catallaxy.World;
using Godot;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Playfield
{
    static readonly V bellStart=new(-4.46f,-.57f),bellPoint=new(3.84f,-.57f);
    static readonly V bellEnemy=new(2.56f,-.57f),bellEscape=new(6.7f,-.37f);
    int blossoms,anchors,batons,concerts,bellRoots,choirLoss,choirCare,choirDodge;
    void BeginCantata()
    {
        Sim=new();
        Hero=Sim.Spawn(Kind.Sera,1,bellStart,Loadout.Template(0));
        Sim.Spawn(Kind.Liora,2,bellEnemy,Loadout.Template(0)).Face=-V.UnitX;
        var partner=Sim.Spawn(Kind.Kael,1,new(1.34f,.34f),Loadout.Template(1));
        partner.Hp=236;partner.Face=V.UnitX;
        if(Options.Has("--close"))Lens.Size=14.75f;
        Demo=true;
        Pad=new(new Keymap(Profile.Wasd,Layout.Direct));
        ClearView();Present(true);
    }

    void CantataShow()
    {
        int t=Sim.Now+1;
        var foe=Sim.Actors[1];var partner=Sim.Actors[2];
        Aim=t<41?new(1.91f,-.57f):t<95?bellEnemy:t<143?bellPoint:t<301?bellEnemy:bellEscape;
        Pointer=Screen(Aim);
        void Key(Button button,bool start)
        {
            var key=Pad.Keys.Keys[button];
            GD.Print($"SONG_KEY {t} {key.Code} {(start?"down":"up")} cursor={Aim}");
            if(start)Pad.Down(key,Aim,t,Hero.Kit!,Hero.Build,foe.Id);
            else Pad.Up(key.Code,Aim,t,foe.Id);
        }
        void Tap(Button button){Key(button,true);Key(button,false);}
        switch(t)
        {
            case 10:Tap(Button.W);break;
            case 47:Key(Button.Down,true);break;
            case 60:Tap(Button.Q);break;
            case 71:Key(Button.Down,false);break;
            case 110:case 163:Tap(Button.E);break;
            case 126:Key(Button.Up,true);break;
            case 145:Key(Button.Up,false);break;
            case 185:Key(Button.Right,true);break;
            case 216:Key(Button.Right,false);break;
            case 217:case 260:case 324:Tap(Button.R);break;
        }
        Hero.Input=Pad.Next(Pad.Direction,Aim);
        if(t is 49 or 209)foe.Input=new(default,t==49?bellStart:partner.At,Slot.Q,Number:t);
        if(t==286)foe.Input=new(default,bellEscape,Slot.E,Number:t);
        if(Hero.Input.Ordered)GD.Print($"SONG_ORDER {t} {Hero.Input.Cast} {Hero.Input.Edge} move={Hero.Input.Move} aim={Aim}");
        Sim.Advance();
        foreach(var f in Sim.Events)
        {
            if(f.Actor==Hero.Id)switch(f.Spark.ToString())
            {
                case "Daybreak":blossoms++;break;
                case "RecallBell":anchors++;break;
                case "PerfectReturn":bellRoots++;break;
                case "Conduct" when f.Amount>0:batons++;break;
                case "Anthem":concerts++;break;
                case "Contact":choirLoss+=f.Amount;break;
                case "Heal" when f.Target==partner.Id:choirCare+=f.Amount;break;
            }
            if(f.Actor==foe.Id && f.Spark==Spark.Miss)choirDodge++;
            GD.Print($"SONG {t} {f.Spark} {f.Slot} {f.Actor}>{f.Target} step={f.Step} amount={f.Amount} hp={foe.Hp} ally={partner.Hp} at={f.At} hero={Hero.At}");
        }
        Present(false);
        string? still=t switch
        {
            19=>"Knospe",31=>"Morgen",49=>"Lauf",63=>"Takt",72=>"Welle",80=>"Bluete",
            86=>"Licht",96=>"Frieden",115=>"Gelenk",124=>"Glocke",150=>"Winkel",168=>"Bahn",
            179=>"Rueckruf",189=>"Fessel",215=>"Heim",239=>"Himmel",254=>"Spannung",264=>"Dirigent",
            274=>"Fluegel",282=>"Gesang",289=>"Sonne",300=>"Sprung",318=>"Weiter",330=>"Ziel",
            342=>"Finale",351=>"Nachklang",376=>"Ruhe",_=>null
        };
        if(still!=null)Snap(still);
        if(t<390)return;
        bool pass=blossoms==1 && anchors==1 && bellRoots==1 && batons==2 && concerts==2 &&
            choirCare>470 && choirLoss==foe.MaxHp-foe.Hp && choirLoss>=620 && choirDodge>=1;
        GD.Print($"SONG_END {(pass?"pass":"fail")} flowers={blossoms} bells={anchors} binds={bellRoots} aims={batons} accents={concerts} ally={choirCare} loss={choirLoss} sidesteps={choirDodge} hp={foe.Hp}");
        if(pass)CloseGame();else GetTree().Quit(1);
    }
}

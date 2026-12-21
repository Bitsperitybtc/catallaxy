using System;
using Catallaxy.World;
using Godot;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Playfield
{
    int kitIndex,kitCases,songMarks;
    static readonly V kitPosition=new(-3.1f,-1.32f);
    void StartEquipment()
    {
        Sim=new();
        Hero=Sim.Spawn(Options.Hero,1,kitPosition,Loadout.Template(kitIndex));
        float distance=kitIndex switch {0=>3.13f,1=>7.42f,_=>5.08f};
        Sim.Spawn(Kind.Liora,2,kitPosition+V.UnitX*distance,Loadout.Template(0)).Face=-V.UnitX;
        if(Hero.Kind==Kind.Sera)
        {
            songMarks=0;
            if(kitIndex==0)
            {
                Hero.Slow=150;
                var ally=Sim.Spawn(Kind.Kael,1,kitPosition+new V(1.71f,.72f),Loadout.Template(1));
                ally.Face=V.UnitX;ally.Hp=279;
            }
            if(kitIndex==2)Hero.Hp-=218;
        }
        if(Options.Has("--close"))Lens.Size=11.2f;
        Demo=true;
        Pad=new(new Keymap(Profile.Mouse,Layout.Direct));
        ClearView();Present(true);
    }

    void EquipmentShow()
    {
        int t=Sim.Now+1;
        var enemy=Sim.Actors[1];
        Aim=enemy.At;
        void Tap(Button button)
        {
            var key=Pad.Keys.Keys[button];
            var slot=(Slot)button;
            Pad.Down(key,Aim,t,Hero.Kit!,Hero.Build,enemy.Id,Sim.Description(Hero,slot,Sim.Next(Hero,slot)));
            Pad.Up(key.Code,Aim,t,enemy.Id);
        }
        V move=default;
        if(Hero.Kind==Kind.Kael)
        {
            switch(kitIndex)
            {
                case 0:
                    if(t==12)Tap(Button.D);
                    if(t==38)Tap(Button.Q);
                    if(t==65)Tap(Button.F);
                    if(t==68)enemy.Input=new(default,Hero.At,Slot.Q,Number:t);
                    if(t==91)Tap(Button.F);
                    break;
                case 1:
                    if(t is 12 or 101)Tap(Button.D);
                    if(t is >=27 and <=64)move=V.UnitX;
                    if(t is 67 or 88)Tap(Button.F);
                    if(t==66)enemy.Input=new(default,Hero.At,Slot.Q,Number:t);
                    break;
                case 2:
                    if(t==12){Aim=kitPosition+V.UnitX*6.28f;Tap(Button.F);}
                    if(t==57)Tap(Button.D);
                    if(t==86)Tap(Button.Q);
                    break;
            }
        }
        if(Hero.Kind==Kind.Iven)
        {
            switch(kitIndex)
            {
                case 0:
                    if(t==11)Tap(Button.D);
                    if(t==23)Tap(Button.Q);
                    if(t==55)Tap(Button.F);
                    if(t==103){Aim+=V.UnitX*3.59f;Tap(Button.E);}
                    if(t==143){Aim+=V.UnitY*4;Tap(Button.E);}
                    if(t==198)Tap(Button.Q);
                    break;
                case 1:
                    if(t==10){Aim=kitPosition+new V(3.1f,.4f);Tap(Button.D);}
                    if(t is 26 or 55)Tap(Button.Q);
                    if(t==80){Aim+=V.UnitX*1.12f;Tap(Button.E);}
                    if(t==110)Tap(Button.F);
                    if(t==142){Aim=kitPosition+new V(8.54f,-3.6f);Tap(Button.R);}
                    break;
                case 2:
                    if(t==12){Aim=kitPosition+V.UnitX*1.7f;Tap(Button.D);}
                    if(t is 13 or 150)enemy.Input=new(default,Hero.At,Slot.Q,Number:t);
                    if(t==38)Tap(Button.Q);
                    if(t==64){Aim=kitPosition-V.UnitX*5;Tap(Button.F);}
                    if(t is 90 or 176)Tap(Button.R);
                    break;
            }
        }
        if(Hero.Kind==Kind.Sera)
        {
            switch(kitIndex)
            {
                case 0:
                    if(t==9){Aim=Hero.At;Tap(Button.D);}
                    if(t==12)enemy.Input=new(default,Hero.At,Slot.Q,Number:t);
                    if(t==28){Aim+=V.UnitX*1.35f;Tap(Button.E);}
                    if(t==52){Aim=Sim.Actors[2].At;Tap(Button.F);}
                    if(t==65)Tap(Button.E);
                    if(t==94){Aim-=V.UnitX*.67f;Tap(Button.W);}
                    if(t==144)Tap(Button.Q);
                    if(t==169)enemy.Input=new(default,Sim.Actors[2].At,Slot.Q,Number:t);
                    break;
                case 1:
                    if(t==3)enemy.Input=new(default,Hero.At,Slot.R,Number:t);
                    if(t==13)Tap(Button.D);
                    if(t==36){Aim+=new V(-1.44f,2.52f);Tap(Button.F);}
                    if(t==59)Tap(Button.W);
                    if(t==109)Tap(Button.Q);
                    if(t==136)Tap(Button.E);
                    if(t is 158 or 179 or 220)Tap(Button.R);
                    break;
                case 2:
                    if(t is >=1 and <=26)enemy.Input=new(-V.UnitX,Hero.At);
                    if(t==9){Aim=kitPosition+V.UnitX*7.13f;Tap(Button.E);}
                    if(t==32)Tap(Button.F);
                    if(t==60){Aim=kitPosition+V.UnitX*7.13f;Tap(Button.D);}
                    if(t is 98 or 116 or 160 or 200)Tap(Button.R);
                    if(t is >=103 and <=132)move=V.UnitY;
                    if(t is >=136 and <=170)move=-V.UnitY;
                    if(t is >=180 and <=211)move=V.UnitX;
                    break;
            }
        }
        Pointer=Screen(Aim);
        Hero.Input=Pad.Next(move,Aim);
        Sim.Advance();
        foreach(var f in Sim.Events)
        {
            if(f.Actor==Hero.Id && Hero.Kind==Kind.Sera)
                songMarks|=f.Spark switch
                {
                    Spark.March when f.Amount==117 && f.Target==2=>1, Spark.PerfectReturn=>2,
                    Spark.Daybreak=>4, Spark.BreakVoice when f.Amount>0=>8, Spark.Canon when f.Amount>0=>16,
                    Spark.Harmony=>32, Spark.Refrain when f.Amount>0=>64, Spark.March when f.Amount==2=>128,
                    Spark.Anthem=>256, Spark.Break when f.Slot==Slot.D && f.Target==Hero.Id=>512,_=>0
                };
            GD.Print($"KIT {kitIndex+1} {t} {f.Spark} {f.Slot} {f.Actor}>{f.Target} value={f.Amount} me={Hero.At} enemy={enemy.At}");
        }
        Present(false);
        var snap=(kitIndex,t) switch
        {
            (0,20)=>"Schulter",(0,69)=>"Fangfenster",(0,97)=>"Antwort",
            (1,58)=>"Wimpel",(1,78)=>"Halten",(1,105)=>"Rueckweg",
            (2,47)=>"Fessel",(2,66)=>"Haken",(2,73)=>"Gefangen",_=>""
        };
        if(Hero.Kind==Kind.Iven)snap=(kitIndex,t) switch
        {
            (0,15)=>"Teilen",(0,34)=>"Spitzen",(0,87)=>"Verdichtung",(0,157)=>"Hebel",
            (1,19)=>"Wind",(1,41)=>"Versatz",(1,97)=>"Stoss",(1,120)=>"Rueckfluss",
            (1,169)=>"Warnung",(1,204)=>"Gezeiten",
            (2,18)=>"Wacht",(2,27)=>"Antwort",(2,66)=>"Riss",(2,121)=>"Schild",
            (2,156)=>"Kuppel",(2,169)=>"Speicher",(2,187)=>"Bruch",(2,207)=>"Aufloesung",_=>""
        };
        if(Hero.Kind==Kind.Sera)snap=(kitIndex,t) switch
        {
            (0,15)=>"Atemzug",(0,55)=>"Auftakt",(0,63)=>"Gold",(0,84)=>"Fesseln",
            (1,18)=>"Stille",(1,27)=>"Abbruch",(1,51)=>"Echo",(1,121)=>"Kanon",
            (1,128)=>"Doppelklang",(1,172)=>"Schweigen",(1,200)=>"SchwarzeSonne",
            (2,47)=>"Refrain",(2,65)=>"Pilger",(2,76)=>"Abschied",
            (2,119)=>"Aufstieg",(2,148)=>"Wanderchor",(2,184)=>"Pilgerlied",(2,220)=>"Heimkehr",_=>""
        };
        if(snap!="")Snap(snap);
        if(t!=(Hero.Kind is Kind.Iven or Kind.Sera?240:138))return;
        bool pass=kitIndex switch
        {
            0=>enemy.At.Y>kitPosition.Y+1.9f && Hero.Stats.Damage==47+61+81 && Hero.Hp==Hero.MaxHp,
            1=>Hero.At==kitPosition && Hero.Guard<100 && Hero.Hp==Hero.MaxHp-35 &&
               Sim.Owned(Hero,FieldKind.Standard)==null,
            _=>enemy.Rooted>=89 && enemy.At.X<.31f && Hero.Stats.Damage>=103
        };
        if(Hero.Kind==Kind.Iven)pass=kitIndex switch
        {
            0=>Hero.TagEnd==0 && Sim.Stones(Hero)==2 && Hero.Stats.Damage>=210,
            1=>Hero.Stats.Controls>=12 && Hero.Stats.Damage>=260 && Sim.Stones(Hero)==0,
            _=>Hero.Hp==Hero.MaxHp && Hero.At.X<kitPosition.X-3 && Hero.Stats.Absorbed>=70 &&
                Hero.Stats.Damage>=210 && Sim.Owned(Hero,FieldKind.Dome)==null
        };
        if(Hero.Kind==Kind.Sera)
        {
            pass=kitIndex switch
            {
                0=>(songMarks&519)==519 && Hero.Slow==0 && Hero.Stats.Absorbed>=58 && Sim.Actors[2].Hp>385,
                1=>(songMarks&316)==316 && Hero.Hp==Hero.MaxHp && Hero.Stats.Damage>=540,
                _=>(songMarks&448)==448 && Hero.At.X>kitPosition.X+5 && enemy.At.X>kitPosition.X+3.45f &&
                    Hero.Hp>Hero.MaxHp-140 && Hero.Stats.Damage>=198
            };
            GD.Print($"KIT_VOICE {kitIndex+1} marks={songMarks} blocked={Hero.Stats.Absorbed} ally={(kitIndex==0?Sim.Actors[2].Hp:0)}");
        }
        if(pass)kitCases++;
        GD.Print($"KIT_END {Hero.Kind} {kitIndex+1} {(pass?"pass":"fail")} damage={Hero.Stats.Damage} cost={Hero.MaxHp-Hero.Hp} root={enemy.Rooted} until={Hero.Guard}");
        if(++kitIndex<3)StartEquipment();
        else if(kitCases==3)CloseGame();
        else GetTree().Quit(1);
    }
}

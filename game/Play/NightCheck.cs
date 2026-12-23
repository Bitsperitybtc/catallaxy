using System;
using Catallaxy.World;
using Godot;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Playfield
{
    // --night-check --rank N --trace dir. Casts every technique of Nyra through
    // the ordinary keys at one rank, photographs it and checks that the event
    // which carries the picture really happened.
    int nightSteps;
    static bool NightCue(Flash f,out Cue? cue)
    {
        (bool mine,cue)=f.Spark switch
        {
            Spark.Cut when f.Target==-1 && f.Slot==Slot.None=>(true,(Cue?)Cue.Crescent),
            Spark.Cut when f.Target==-2=>(true,null),
            Spark.Cut when f.Slot is >=Slot.Q and <=Slot.S=>(true,Cue.Hurl),
            Spark.Ricochet=>(true,Cue.Ricochet),Spark.Stick=>(true,Cue.Lodge),Spark.Beckon=>(true,f.Step==1?Cue.Barb:Cue.Homing),
            Spark.Hooked=>(true,f.Amount==(int)Battle.Snag.Ground?null:Cue.Lodge),Spark.Vault=>(true,Cue.Kickoff),
            Spark.Grasp=>(true,Cue.Clasp),Spark.Nightfall=>(true,Cue.Nightfall),Spark.Riposte=>(true,Cue.Riposte),
            Spark.Steal=>(true,Cue.Pilfer),Spark.Coat or Spark.Envenom=>(true,Cue.Venom),Spark.Doom=>(true,Cue.Execute),
            Spark.Answer=>(true,Cue.Crescent),Spark.Knit=>(true,Cue.Phase),Spark.Reap=>(true,Cue.Slip),Spark.Pinned=>(true,Cue.Lodge),_=>(false,null)
        };
        return mine;
    }
    float NightQuake(Flash f)
    {
        if(Sim.At(f.Actor)?.Kind!=Kind.Nyra)return 0;
        float force=f.Spark switch {Spark.Burst=>.24f,Spark.Doom=>.34f,Spark.Knot=>.13f,Spark.Riposte=>.09f,Spark.Answer=>.07f,Spark.Nightfall=>.07f,Spark.Vault=>.04f,Spark.Pinned=>.09f,_=>0};
        return force*Math.Clamp(1.25f-V.Distance(f.At,Hero.At)/14,0,1);
    }
    // --solo --hero Nyra --learn-check on a profile with free skill points.
    // One click on the + above Q has to travel through the world and back.
    int learnFrom=-1,learnClock;
    void LearnOnTheRoad()
    {
        if(Clock<90)return;
        if(learnFrom<0)
        {
            learnFrom=Hero.Build.Rank(Art.Cut);learnClock=Clock;Snap("Lernen");
            return;
        }
        if(Clock==learnClock+8)
            foreach(bool down in new[]{true,false})
            {
                var place=new Vector2(720+(52-ui.Wing)*Config.Scale,790-118*Config.Scale);
                using var tap=new InputEventMouseButton{Position=place,ButtonIndex=MouseButton.Left,Pressed=down};
                GetViewport().PushInput(tap,true);
            }
        if(Clock!=learnClock+60)return;
        bool ok=Hero.Build.Rank(Art.Cut)==learnFrom+1;
        Snap("Gelernt");
        GD.Print($"LEARN_{(ok?"OK":"FAIL")} {learnFrom} -> {Hero.Build.Rank(Art.Cut)} hero={Hero.Build}");
        if(ok)CloseGame();else GetTree().Quit(1);
    }
    static Loadout NightKit(int rank)
    {
        var kit=Sheet.Veteran(Kind.Nyra);
        ulong ranks=0;
        for(int i=0;i<Sheet.Count(kit);i++)ranks|=(ulong)Math.Max(1,rank)<<(4*i);
        return kit with {Ranks=ranks};
    }
    void InspectNight()
    {
        int rank=Options.Number("--rank",10),c=Clock+Options.Number("--from",0);
        void Tap(Key k)
        {
            foreach(bool down in new[]{true,false})
            {
                using var ev=new InputEventKey{Keycode=k,PhysicalKeycode=k,Pressed=down};
                GetViewport().PushInput(ev,true);
            }
        }
        void Point(V at)
        {
            using var ev=new InputEventMouseMotion{Position=Screen(at)};
            GetViewport().PushInput(ev,true);
        }
        void Cast(Key k,V at){Point(at);Tap(k);}
        void Stroke(Key k,bool down,V at)
        {
            Point(at);
            using var ev=new InputEventKey{Keycode=k,PhysicalKeycode=k,Pressed=down};
            GetViewport().PushInput(ev,true);
        }
        void Need(Spark spark,string what)
        {
            bool ok=feedback.Exists(f=>f.Actor==Hero.Id && f.Spark==spark && Time-f.Tick<50);
            GD.Print($"NIGHT {rank} {Clock+Options.Number("--from",0)} {(ok?"pass":"fail")} {what}");
            nightSteps++;
            if(!ok)GetTree().Quit(1);
        }
        void Lay(V at)=>Sim.Make(Hero,FieldKind.Moonblade,at,at,.5f,600).Move=V.UnitX;
        void Same(bool ok,string what)
        {
            GD.Print($"NIGHT {rank} {c} {(ok?"pass":"fail")} {what}");
            nightSteps++;
            if(!ok)GetTree().Quit(1);
        }
        void Fresh(V at)
        {
            Hero.Build=NightKit(rank);
            Hero.At=at;Hero.Face=V.UnitX;Hero.Action=default;Hero.Gauge=Hero.Traits.Sp;
            Array.Clear(Hero.Timers);Hero.Invisible=Hero.Ambush=Hero.Hush=Hero.Parry=Hero.Coated=Hero.Window=Hero.AltEnd=0;
            foreach(var f in Sim.Fields)f.End=Sim.Now;
            var foe=Room!.Rival;foe.Hp=foe.MaxHp=9000;foe.Action=default;foe.Shield=0;foe.At=new(2.8f,0);foe.Face=-V.UnitX;
        }
        var rival=Room!.Rival;
        if(Options.Has("--film") && Clock%3==0)Snap($"f{Clock:000}");
        // The ruin at the lower edge of the yard: center (1.6,5.6), 1.9 wide.
        // --from and --until play one part, so that several can run side by side.
        if(c==Options.Number("--until",1010)){GD.Print($"NIGHT_OK rank={rank} checks={nightSteps}");CloseGame();return;}
        switch(c)
        {
            case 1:Fresh(new(-.2f,0));break;
            // Held keys: the bent throw, alone and mirrored, then the thread to it.
            case 700:Fresh(new(-2.4f,0));Stroke(Key.Q,true,new(.4f,3.2f));break;
            case 712:Point(new(1.8f,1.2f));break;
            case 722:Point(rival.At);break;
            case 726:Snap("Bogen-Ziel");break;
            case 728:Stroke(Key.Q,false,rival.At);break;
            case 734:Snap("Bogen");break;
            case 752:Snap("Bogen-Ende");Need(Spark.Cut,"bent throw");
                Same(Sim.Owned(Hero,FieldKind.Moonblade) is {} lying && V.Distance(lying.A,rival.At)<.6f,"lies at the pointer");rival.At=new(2.6f,-3);break;
            case 753:Point(new(2.8f,0));break;
            case 756:Snap("Anker-Ziel");break;
            case 757:Stroke(Key.E,true,new(2.8f,0));break;
            case 758:Stroke(Key.E,false,new(2.8f,0));break;
            case 768:Snap("Anker-Flug");break;
            case 792:Snap("Anker");Need(Spark.Hooked,"blade holds");Same(V.Distance(Hero.At,new(2.8f,0))<.7f && Sim.InHand(Hero)==2,"she is there");break;
            case 800:Fresh(new(-.4f,1));Stroke(Key.W,true,new(2.8f,0));break;
            case 818:Snap("Spiegel-Ziel");break;
            case 820:Stroke(Key.W,false,new(2.8f,0));break;
            case 838:Snap("Spiegel");Same(Sim.Shadow(Hero) is {Sort:1} far && V.Distance((far.A+Hero.At)*.5f,Hero.Anchor)<.3f,"opposite");Stroke(Key.Q,true,new(1,3.6f));break;
            case 852:Point(rival.At);break;
            case 855:Snap("Zange-Ziel");break;
            case 856:Stroke(Key.Q,false,rival.At);break;
            case 863:Snap("Zange");break;
            case 874:Snap("Zange-Treffer");Need(Spark.Contact,"caught between");break;
            case 8:Cast(Key.Q,new(4,0));break;
            case 18:Snap("Q");break;
            case 40:Cast(Key.Q,new(4,.6f));break;
            case 62:Snap("Klingen");Need(Spark.Stick,"blade stays");break;
            case 66:Cast(Key.Q,new(4,0));break;
            case 74:Snap("Heimruf");Need(Spark.Beckon,"recall");break;
            case 104:Need(Spark.Grasp,"caught");Need(Spark.Knit,"phase");break;
            case 120:Fresh(new(-.6f,3));rival.At=new(3.7f,3.4f);Cast(Key.Q,new(1.6f,5.4f));break;
            case 136:Snap("Abpraller");Need(Spark.Ricochet,"ricochet");break;
            // The thread: a wall, a foe, and blades thrown on the way.
            case 170:Fresh(new(.2f,1.6f));rival.At=new(4.6f,1.4f);Point(new(1.4f,5.2f));break;
            case 173:Stroke(Key.E,true,new(1.4f,5.2f));break;
            case 175:Snap("Faden-Ziel");break;
            case 178:Stroke(Key.E,false,new(1.4f,5.2f));break;
            case 185:Snap("Faden");Need(Spark.Beckon,"thread");Point(rival.At);break;
            case 192:Snap("Faden-Flug");Need(Spark.Hooked,"wall holds");Cast(Key.Q,rival.At);break;
            case 197:Snap("Faden-Wurf");break;
            case 204:Snap("Schwung");Need(Spark.Vault,"slingshot");break;
            case 230:Fresh(new(-3,0));Cast(Key.E,rival.At);break;
            case 246:Snap("Haken-Gegner");Need(Spark.Hooked,"foe holds");break;
            case 270:Fresh(new(-2.6f,0));Cast(Key.W,new(3.6f,1.8f));break;
            case 290:Snap("Schatten");Need(Spark.Ping,"shadow");Cast(Key.Q,rival.At);break;
            case 298:Snap("Zwilling");break;
            case 316:Cast(Key.W,rival.At);break;
            case 322:Snap("Tausch");Need(Spark.Swap,"swap");break;
            case 350:Fresh(new(1,0));Cast(Key.D,new(4,0));break;
            case 360:case 371:Snap("Tanz"+c);break;
            case 380:Need(Spark.Cut,"dance");break;
            case 400:Fresh(new(1.1f,0));Cast(Key.F,rival.At);break;
            case 408:Snap("Gift");Need(Spark.Coat,"venom");Cast(Key.Q,rival.At);break;
            case 430:Snap("Gift-Treffer");Need(Spark.Envenom,"poisoned");break;
            case 450:Fresh(new(-2,0));Cast(Key.A,rival.At);break;
            case 462:Snap("Nebel");Need(Spark.Unveil,"mist");break;
            case 490:Fresh(new(1,0));break;
            case 494:
                rival.Action=new(){Start=Sim.Now,Slot=Slot.Q,Step=ActionStep.Lunge,Impact=Sim.Now+14,End=Sim.Now+40,Direction=-V.UnitX,Origin=rival.At,Goal=rival.At-V.UnitX*6.9f,To=rival.At,Target=Hero.Id};break;
            case 499:Cast(Key.S,rival.At);break;
            case 504:Snap("Parade");break;
            case 511:Snap("Gegenschnitt");Need(Spark.Riposte,"riposte");break;
            case 530:Fresh(new(-.4f,0));Hero.Build=Hero.Build.Put(Slot.A,Art.Dark).Put(Slot.S,Art.Steal);Cast(Key.A,new(2.2f,0));break;
            case 552:Snap("Finsternis");Need(Spark.Nightfall,"darkness");rival.Shield=90;rival.ShieldEnd=Sim.Now+200;Cast(Key.S,rival.At);break;
            case 562:Snap("Diebesgriff");Need(Spark.Steal,"theft");break;
            // The fall with everything: two blades, the shadow, and one blade left outside.
            case 900:Fresh(new(-1.8f,1.4f));Cast(Key.W,new(3.4f,1.5f));break;
            case 920:Lay(new(2,-1));Lay(new(3.7f,-.7f));break;
            case 922:Cast(Key.R,new(1,.4f));break;
            case 930:Point(rival.At);break;
            case 940:case 956:case 968:Snap("Ruf"+c);break;
            case 975:Snap("Ruf975");break;
            case 979:Snap("Ruf979");Need(Spark.Answer,"anchors answer");Same(Sim.Phase(Hero,rival)?.Health==Battle.FullMoon,"the moon is full");break;
            case 988:Snap("Ruf988");break;
            case 600:Fresh(new(-1.6f,0));rival.Hp=300;Cast(Key.R,rival.At);break;
            case 612:case 626:case 640:case 652:case 656:Snap("R"+c);break;
            case 660:Need(Spark.Burst,"moonfall");Need(Spark.Doom,"execution");break;
        }
    }
}

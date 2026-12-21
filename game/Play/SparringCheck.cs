using System;
using Catallaxy.World;
using Godot;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Playfield
{
    int boutPhase,boutHold,boutHp,boutEnd;
    Flash peakHit;
    void InspectBout()
    {
        if(Clock<8)return;
        void Tap(Key key)
        {
            foreach(bool down in new[]{true,false})
            {
                using var k=new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=down};
                GetViewport().PushInput(k,true);
            }
        }
        void Click(float x,float y,float anchor,float height)
        {
            var a=new Vector2(anchor,height);var p=a+(new Vector2(x,y)-a)*Config.Interface;
            foreach(bool down in new[]{true,false})
            {
                using var e=new InputEventMouseButton{Position=p,ButtonIndex=MouseButton.Left,Pressed=down};
                GetViewport().PushInput(e,true);
            }
        }
        void Check(bool ok,string reason)
        {
            if(ok)return;
            GetTree().Quit(1);
            throw new InvalidOperationException($"SPAR_FAIL phase={boutPhase} clock={Clock} t={Time} {reason}");
        }
        bool window=DisplayServer.GetName()!="headless";
        bool film=Options.Has("--spar-film");
        if(boutPhase==0)
        {
            if(Room!.Duel==null)Tap(Key.F9);
            Check(Room!.Duel is {Waiting:true},"start");
            Snap("Beginn");
            boutPhase++;boutHold=Clock+(film?80:12);
            return;
        }
        if(Clock<boutHold)return;
        var duel=Room!.Duel!;
        if(boutPhase==1)
        {
            Check(Time==0 && Hero.Kind==Kind.Kael && Room.Rival.Kind==Kind.Liora,"waiting for first input");
            if(window)Click(732,116,720,20);else Tap(Key.V);
            Check(!duel.Waiting,"go");
            boutPhase++;return;
        }
        if(boutPhase==2)
        {
            if(!duel.Over)return;
            Check(!Hero.Alive && duel.Hardest!=null,"battle completed");
            peakHit=duel.Hardest!.Value;
            boutEnd=Time;
            GD.Print($"SPAR_END t={Time} shot={peakHit.Tick} slot={peakHit.Slot} amount={peakHit.Amount}");
            Snap("Verloren");
            boutHold=Clock+(film?142:26);boutPhase++;return;
        }
        if(boutPhase==3)
        {
            if(window)Click(574,160,720,20);
            else TakeBack(Math.Max(0,peakHit.Tick-91));
            Check(retryAdvice.Contains(Breakdown(peakHit).counter) && Room.Duel!.Waiting && Time==Math.Max(0,peakHit.Tick-91),"return before strongest hit");
            Snap("Davor");boutHold=Clock+(film?120:18);boutPhase++;return;
        }
        if(boutPhase==4)
        {
            Tap(Key.V);
            Check(!duel.Waiting,"continue");
            boutPhase++;return;
        }
        if(boutPhase==5)
        {
            if(Time<peakHit.Tick)return;
            Check((duel.Last==peakHit || duel.Hardest==peakHit) && duel.Difference==0,"exact same hit");
            boutHp=Hero.Hp;
            Snap("Treffer");boutHold=Clock+(film?43:3);boutPhase++;
            return;
        }
        if(boutPhase==6)
        {
            int before=Time;
            Tap(Key.F9);
            Check(Time==Math.Max(0,before-PracticeDuel.Back) && Room.Duel!.Repeats==2 && Room.Duel!.Waiting,"second rewind");
            Tap(Key.F8);Check(LessonSlow,"half tempo");
            Tap(Key.V);boutPhase++;return;
        }
        if(boutPhase==7)
        {
            if(Time<peakHit.Tick-6)return;
            using var motion=new InputEventMouseMotion{Position=Screen(Hero.At+V.UnitY*4.82f)};
            GetViewport().PushInput(motion,true);
            Tap(Key.Space);
            boutPhase++;return;
        }
        if(boutPhase==8)
        {
            if(Time<peakHit.Tick)return;
            Check(duel.Difference==Hero.Hp-boutHp && Hero.Hp>boutHp && Hero.Safe>Time && duel.Last!=peakHit,"evaded shot in alternate take");
            GD.Print($"SPAR_EVASION same={boutHp} side={Hero.Hp} t={Time} delta={Hero.Hp-boutHp} rewinds={duel.Repeats}");
            Snap("Schritt");boutHold=Clock+(film?120:20);boutPhase++;
            return;
        }
        Tap(Key.F8);Tap(Key.F5);
        Check(Room.Mode==Exercise.Free && !InMatch && !LessonSlow,"return");
        GD.Print($"SPAR_OK full={boutEnd} hit={peakHit.Tick} side={peakHit.Amount} profile={Pad.Keys.Profile}");
        CloseGame();
    }
}

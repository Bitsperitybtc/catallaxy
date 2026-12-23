using System;
using Catallaxy.World;
using Godot;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Playfield
{
    // What an elemental event sounds like. True means that nothing else may
    // answer for it, also when the answer is silence.
    bool ElementCue(Flash f,out Cue? cue)
    {
        (bool mine,cue)=f.Spark switch
        {
            Spark.Explode=>(true,(Cue?)Cue.Blast),
            Spark.Erupt=>(true,(Element)f.Step switch {Element.Water=>f.Target>=0?Cue.Glass:Cue.Geyser,Element.Earth=>Cue.Quake,_=>Cue.Blast}),
            Spark.Raise or Spark.Crumble=>(true,Cue.Quake),
            Spark.Strike=>(true,Cue.Whirl),
            Spark.Whirl=>(true,Cue.Whirl),
            Spark.Orb=>(true,null),
            Spark.Orbhit=>(true,(Element)f.Step switch {Element.Fire=>Cue.Ignite,Element.Water=>Cue.Geyser,Element.Air=>Cue.Whirl,_=>Cue.Shards}),
            Spark.Spring=>(true,Cue.Shield),
            Spark.Gust=>(true,Cue.Whirl),
            Spark.Roll or Spark.Pinned=>(true,Cue.Quake),
            Spark.Freeze=>(true,Cue.Glass),
            Spark.Thaw=>(true,Cue.Shards),
            Spark.Shiver=>(true,Cue.Blast),
            Spark.Steam=>(true,Cue.Hiss),
            Spark.Splash=>(true,Cue.Geyser),
            Spark.Chord=>(true,Cue.Overture),
            Spark.Burst=>(true,f.Step>=Battle.CometKinds?Cue.Comet:Cue.Whirl),
            Spark.Answer=>(true,(Element)f.Step switch {Element.Water=>Cue.Geyser,Element.Earth=>Cue.Quake,Element.Fire=>Cue.Blast,_=>Cue.Whirl}),
            Spark.Kindle=>(true,f.Target<0 && f.Amount>0?Cue.Inferno:Cue.Ignite),
            Spark.Zap=>(true,Cue.Mote),
            Spark.Discharge=>(true,Cue.Thunder),
            Spark.Gird=>(true,Cue.Quake),
            Spark.Sunder=>(true,Cue.Blast),
            Spark.Sip=>(true,Cue.Shield),
            Spark.Suck=>(true,Cue.Suction),
            Spark.Encase=>(true,Cue.Icebound),
            Spark.Release=>(true,f.Step==0?Cue.Whirl:Cue.Shards),
            Spark.Cast=>(true,Spelling(f) switch {Art.None or Art.Orbs or Art.Gale=>Cue.Mote,Art.Ember=>Cue.Ignite,_=>null}),
            Spark.Windup=>(true,Spelling(f)==Art.Concord?Cue.RuneRise:null),
            _=>(false,null)
        };
        return mine;
    }
    Art Spelling(Flash f)=>Sim.At(f.Actor) is {} u && f.Slot is >=Slot.Q and <=Slot.S?Battle.Skilled(u,f.Slot):Art.None;
    // Heavy magic moves the ground for everybody who stands close.
    float Quake(Flash f)
    {
        if(Sim.At(f.Actor)?.Kind!=Kind.Thessa)return 0;
        float force=f.Spark switch
        {
            Spark.Burst=>f.Step>=Battle.CometKinds?.42f:.08f+.06f*f.Step,Spark.Answer=>.08f,Spark.Explode=>.02f+.08f*f.Step/100f,Spark.Shiver=>.12f,Spark.Pinned=>.16f,Spark.Thaw=>.08f,Spark.Gust=>.05f,Spark.Zap=>.02f,Spark.Discharge=>.16f,Spark.Gird=>.05f,Spark.Sunder=>.17f,Spark.Release=>.07f,
            Spark.Erupt=>.1f,Spark.Raise=>.09f,Spark.Crumble=>.11f,Spark.Orbhit=>.045f,_=>0
        };
        return force*Math.Clamp(1.25f-V.Distance(f.At,Hero.At)/14,0,1);
    }

    // --element-check --rank N --trace dir. Every spell, tapped and held, and
    // the ways they work together, cast through the ordinary keys.
    int elementSteps;
    static Loadout ElementKit(int rank)
    {
        ulong ranks=0;
        for(int i=0;i<Sheet.Count(Sheet.Veteran(Kind.Thessa));i++)ranks|=(ulong)Math.Max(1,rank)<<(4*i);
        return Sheet.Veteran(Kind.Thessa) with {Ranks=ranks};
    }
    void InspectElements()
    {
        int rank=Options.Number("--rank",10);
        void Point(V at)
        {
            using var ev=new InputEventMouseMotion{Position=Screen(at)};
            GetViewport().PushInput(ev,true);
        }
        void Stroke(Key k,bool down,V at)
        {
            Point(at);
            using var ev=new InputEventKey{Keycode=k,PhysicalKeycode=k,Pressed=down};
            GetViewport().PushInput(ev,true);
        }
        void Cast(Key k,V at){Stroke(k,true,at);Stroke(k,false,at);}
        void Need(Spark spark,string what,int step=-1)
        {
            bool ok=feedback.Exists(f=>f.Actor==Hero.Id && f.Spark==spark && Time-f.Tick<50 && (step<0 || f.Step==step));
            GD.Print($"ELEMENT {rank} {Clock+Options.Number("--from",0)} {(ok?"pass":"fail")} {what}");
            elementSteps++;
            if(!ok)GetTree().Quit(1);
        }
        void Fresh(V at,V enemy)
        {
            Hero.Build=ElementKit(rank);
            Hero.At=at;Hero.Face=V.UnitX;Hero.Action=default;Hero.Gauge=Hero.Traits.Sp;Hero.Hp=Hero.MaxHp;
            Array.Clear(Hero.Timers);Hero.CritMeter=0;Hero.Stones=0;Hero.Well=0;Hero.Eager=false;Hero.Holding=Slot.None;Hero.DrawFrom=0;Hero.OrbCount=0;Hero.OrbRow=0;Hero.WishEnd=0;Hero.VolleyLeft=0;
            foreach(var f in Sim.Fields)f.End=Sim.Now;
            var foe=Room!.Rival;foe.Hp=foe.MaxHp=9000;foe.At=enemy;foe.Stunned=foe.Rooted=foe.Immune=foe.ControlHits=foe.ShoveHits=foe.Jolt=foe.Wet=foe.Frozen=foe.ChillEnd=foe.Blind=0;
        }
        void Orbs(int count)
        {
            Hero.OrbCount=(byte)count;Hero.OrbRow=(ushort)(0b00_11_10_01_00&(1<<2*count)-1);
        }
        Field Seed(Element e,V at)
        {
            // An element without the spell in front of it keeps each picture short.
            var f=Sim.Make(Hero,e==Element.Earth?FieldKind.Boulder:FieldKind.Essence,at,at,e==Element.Earth?Battle.StoneRadius:1.8f,500,60);
            f.Sort=e==Element.Earth?(byte)0:(byte)e;f.Health=e==Element.Earth?200:0;
            return f;
        }
        // --from and --until play one part, so that several can run side by side.
        int c=Clock+Options.Number("--from",0);
        if(c==Options.Number("--until",1720)){GD.Print($"ELEMENT_OK rank={rank} checks={elementSteps}");CloseGame();return;}
        if(Options.Has("--film") && c%3==0)Snap($"f{c:0000}");
        V foe=new(2.6f,0),me=new(-3.2f,0);
        switch(c)
        {
            case 1:Fresh(me,foe);break;
            case 10:Cast(Key.Q,foe);break;
            case 24:Snap("Q1-Tipp");break;
            case 34:Need(Spark.Explode,"tap explodes");break;
            case 50:Fresh(new(-6,0),new(4,0));Stroke(Key.Q,true,new(4,0));break;
            case 90:Snap("Q2-Laden");break;
            case 100:Snap("Q3-Moment");break;
            case 104:Stroke(Key.Q,false,new(4,0));break;
            case 116:case 126:Snap("Q"+c);break;
            case 134:Need(Spark.Explode,"lance hits");Snap("Q134");break;

            case 160:Fresh(me,foe);Cast(Key.W,foe);break;
            case 174:Need(Spark.Splash,"pool");Snap("W1-Teich");break;
            case 200:Need(Spark.Splash,"still wet");Snap("W2-Nass");break;
            case 204:Fresh(me,foe);Stroke(Key.W,true,foe);break;
            case 226:Snap("W3-Halten");break;
            case 246:Stroke(Key.W,false,foe);break;
            case 262:Snap("W4-Warnung");break;
            case 275:Snap("W5-Hoch");break;
            case 280:Need(Spark.Erupt,"jet",(int)Element.Water);Snap("W5-Strahl");break;
            case 292:Snap("W6-Strahl");break;

            case 300:Fresh(me,foe);Cast(Key.E,foe);break;
            case 314:Snap("E1-Staub");break;
            case 332:Need(Spark.Erupt,"boulder");Snap("E2-Fels");break;
            case 350:Snap("E3-Steht");break;
            case 360:Fresh(me,new(-1.6f,0));Stroke(Key.E,true,foe);break;
            case 408:Stroke(Key.E,false,foe);break;
            case 417:Need(Spark.Gird,"ring");Snap("E4-Ring");break;
            case 423:Snap("E4-Ring2");break;
            case 424:Hero.Timers[(int)Slot.Q]=0;Cast(Key.Q,foe);break;
            case 434:Snap("E5-Glutstein");break;
            case 440:Cast(Key.E,foe);break;
            case 452:Need(Spark.Sunder,"ring breaks");Snap("E6-Zerbricht");break;

            case 470:Fresh(me,new(1.6f,0));Seed(Element.Earth,new(-1.4f,0));break;
            case 474:Cast(Key.Space,new(1.6f,0));break;
            case 482:Need(Spark.Gust,"gust");Snap("X1-Windstoss");break;
            case 492:case 502:Snap("X1-Rollt"+c);if(c==502)Need(Spark.Roll,"boulder rolls");break;
            case 530:Fresh(new(-6,0),new(3.4f,0));Seed(Element.Earth,new(0,0));Stroke(Key.Q,true,new(3.4f,0));break;
            case 584:Stroke(Key.Q,false,new(3.4f,0));break;
            case 602:Need(Spark.Shiver,"splinters");Snap("X2-Splitter");break;
            case 610:Snap("X2-Splitter2");break;
            case 640:Fresh(new(-4,0),foe);Seed(Element.Water,foe);Stroke(Key.Q,true,foe);break;
            case 694:Stroke(Key.Q,false,foe);break;
            case 715:Need(Spark.Steam,"steam");Snap("X3-Dampf");break;
            case 740:Snap("X3-Dampf2");break;

            case 752:Fresh(me,foe);Orbs(5);break;
            case 756:Snap("D1-Bereit");Stroke(Key.D,true,foe);break;
            case 770:Snap("D2-Halten");Stroke(Key.D,false,foe);break;
            case 784:case 790:case 797:Snap("D3-Salve"+c);if(c==797)Need(Spark.Orbhit,"volley");break;
            case 800:Fresh(me,foe);Cast(Key.F,new(.6f,0));break;
            case 812:Need(Spark.Whirl,"gale");Snap("F1");break;
            case 840:Fresh(me,foe);Hero.Build=Hero.Build.Put(Slot.F,Art.Spring);Cast(Key.F,me);break;
            case 854:Need(Spark.Spring,"spring");Snap("S1");break;
            case 880:Fresh(new(-4.4f,0),new(1.4f,0));Cast(Key.R,new(1.6f,0));break;
            case 940:Snap("R1");break;
            case 976:Need(Spark.Burst,"gust");Snap("R2");break;
            // Three elements around one opponent: everything answers, the comet comes.
            case 1600:Fresh(new(-4.4f,0),new(1.4f,0));Seed(Element.Water,new(2.4f,.6f)).Radius=1.5f;Seed(Element.Earth,new(.2f,1.3f));
                Sim.Make(Hero,FieldKind.Blaze,new(.2f,-1.3f),new(2.6f,-1.3f),.5f,500);Cast(Key.R,new(1.6f,0));break;
            case 1640:case 1665:case 1682:Snap("K"+c);break;
            case 1692:Snap("K1692");Need(Spark.Answer,"everything answers");Need(Spark.Burst,"comet");break;
            case 1700:case 1712:Snap("K"+c);break;
            // Clicked from too far away, it goes off at the end of the leap.
            case 1040:Fresh(new(-6.4f,0),new(5,0));Orbs(3);break;
            case 1044:Cast(Key.D,new(5,0));break;
            case 1052:Snap("D4-Gemerkt");Cast(Key.F,new(5,0));break;
            case 1078:Need(Spark.Orbhit,"remembered click");Snap("D5-Ankunft");break;

            case 1100:Fresh(me,foe);Hero.Build=Hero.Build.Put(Slot.A,Art.Blaze).Put(Slot.D,Art.Vortex).Put(Slot.F,Art.Shell);Stroke(Key.A,true,new(.4f,0));break;
            case 1127:Snap("N1-Feuerwand-Ziel");break;
            case 1130:Stroke(Key.A,false,new(.4f,0));break;
            case 1146:Need(Spark.Kindle,"fire wall");Snap("N1-Feuerwand");break;
            case 1180:Snap("N1-Feuerwand2");break;
            case 1200:Fresh(me,foe);Hero.Build=Hero.Build.Put(Slot.D,Art.Vortex).Put(Slot.F,Art.Shell);Cast(Key.D,foe);break;
            case 1226:Need(Spark.Suck,"vortex");Snap("N2-Sog");break;
            case 1250:Snap("N2-Sog2");break;
            // From the prey over the boulder to the pool, then let go.
            case 1270:Fresh(me,foe);Seed(Element.Earth,new(4.4f,2.6f));Seed(Element.Water,new(7.4f,-.6f));break;
            case 1276:Cast(Key.S,foe);break;
            case 1282:Point(new(4.4f,2.6f));break;
            case 1296:Need(Spark.Zap,"lightning");Snap("N3-Blitz");break;
            case 1312:Snap("N3-Blitz2");Cast(Key.S,new(4.4f,2.6f));break;
            case 1316:Need(Spark.Discharge,"discharge");Snap("N3-Entladung");break;
            case 1340:Fresh(me,foe);Hero.Build=Hero.Build.Put(Slot.F,Art.Shell);Cast(Key.F,me);break;
            case 1360:Need(Spark.Encase,"ice shell");Snap("N4-Huelle");break;
            // Wall, orbs that bite, orbs that are drunk, wind on water.
            case 1380:Fresh(me,foe);Stroke(Key.A,true,new(.6f,0));break;
            case 1420:Snap("M1-Breite");break;
            case 1426:Stroke(Key.A,false,new(.6f,0));break;
            case 1440:Need(Spark.Raise,"wall");Snap("M1-Mauer");break;
            case 1460:Fresh(me,new(-1.9f,0));Orbs(4);break;
            case 1466:Need(Spark.Orbhit,"guard");Snap("O1-Beruehrt");break;
            case 1480:Fresh(me,foe);Orbs(4);Hero.Hp/=2;break;
            case 1484:Cast(Key.D,me);break;
            case 1496:Need(Spark.Sip,"drinks");Snap("O2-Trinkt");break;
            case 1510:Fresh(me,new(-.9f,0));Room!.Rival.Wet=9999;Seed(Element.Water,new(-.9f,0));break;
            case 1540:Cast(Key.Space,new(-.9f,0));break;
            case 1550:Need(Spark.Freeze,"wind on water");Snap("O3-Gefriert");break;
        }
    }
}

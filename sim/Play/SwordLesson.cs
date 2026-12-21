#nullable enable
using System;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
internal sealed class SwordLesson:CombatLesson
{
    int shot,jump,verdict,impacts,release;
    bool caught,hooked,launched,rushed,slipped,returned,moved;
    V pivot,axis,launchSite;
    public SwordLesson(Practice room,int index):base(room,index)
    {
        float gap=index==2?3.04f:7.36f;
        hero.Prev=hero.At=new(-gap*.5f,-1.37f);
        rival.Prev=rival.At=new(gap*.5f,-1.37f);
        hero.Gauge=index is 0 or 3?100:0;
    }

    public override string Title=>Index switch
    {
        0=>"Pfeil und Gegenwurf",1=>"Im Flug",2=>"Der freie Schritt",_=>"Drei Siegel"
    };
    public override string Aim(Keymap keys)
    {
        string K(Button b)=>keys.Label(b);
        return (Index,Stage) switch
        {
            (1,0)=>$"{K(Button.E)} auf Liora richten und die Kette werfen.",
            (2,0)=>$"{K(Button.Q)} auf Liora. Setze das Schwertzeichen.",
            (2,1)=>$"{K(Button.Q)} erneut auf Liora. Bereite den Seitenschritt vor.",
            (2,_) when slipped=>"Halt Abstand von der Schussbahn.",
            (2,_) when keys.Profile==Profile.Wasd=>$"Mit {K(Button.Down)} oder {K(Button.Up)} sofort seitlich laufen!",
            (2,_)=>$"Mit {K(Button.Move)} auf eine der grünen Spuren klicken!",
            (_,0)=>$"{K(Button.R)} weckt die Klinge. Liora schießt gleich.",
            (_,1) when shot>sim.Now=>$"Auf den Pfeil warten. Dann {K(Button.W)} kurz vor dem Treffer.",
            (_,1) when hero.Parry>sim.Now=>"Die Parade steht. Beobachte die Klinge.",
            (_,1)=>$"Pfeil mit {K(Button.W)} parieren!",
            (_,2)=>$"{K(Button.W)} erneut drücken und auf Liora zielen.",
            (_,3)=>"Die Klinge fliegt. Bleib vorerst stehen.",
            (_,4)=>"Die Kette fliegt. Warte auf die Verbindung.",
            (_,5)=>$"{K(Button.E)} zum Nachziehen. Im Flug sofort {K(Button.Q)} auf Liora.",
            (_,6) when hero.Queue?.Order.Cast==Slot.Q=>"Der Hieb ist vorbereitet.",
            (_,6)=>$"Jetzt {K(Button.Q)} auf Liora!",
            (_,7)=>"Der erste Hieb kommt bei der Landung.",
            (_,8) when !moved=>"Drei Siegel. Warte auf Lioras Sprung.",
            (_,8)=>$"Jetzt {K(Button.R)} auf den neuen Standort richten!",
            (_,9)=>"Die Linie steht. Liora muss aus dem Spalt.",
            _=>"Warte auf den zweiten Bruch."
        };
    }

    public override string Help(Keymap keys)
    {
        if(Index==2)
            return "Triff das Zeichen mit dem Rückschwung. Laufe dann quer aus der Schussbahn.";
        if(Index==1 || Stage is >=4 and <=7)
            return $"Nachziehen und Hieb dicht hintereinander. Mit {keys.Shortcut("F8")} kannst du das Tempo halbieren.";
        if(Stage>=8)return "Der zweite Bruch trifft nur Gegner, die noch im Spalt stehen.";
        if(Index==3 && Stage==0)return "Parade, Gegenwurf, Nachzug, Hieb. Urteil erst nach dem Sprung.";
        return $"Die Parade fängt nur kurz. Der Gegenwurf bleibt 2,35 s auf {keys.Label(Button.W)}.";
    }

    public override (V a,V b)? Guide
    {
        get
        {
            if(Done)return null;
            if(Index==2 && Stage>=2 && !slipped)
            {
                var off=pivot+Battle.Side(axis)*2.58f;
                return (off+axis*3.86f,off-axis*3.86f);
            }
            if(Index==1 && Stage==0 || Index!=2 && (Stage==2 || Stage==6 || Stage==8 && moved))
                return (rival.At,rival.At);
            return null;
        }
    }

    public override void Prepare()
    {
        // The archer uses ordinary skills. Once fired, neither her aim nor
        // the collision test tracks a sidestepping player.
        int t=sim.Now+1;
        if(t==shot)rival.Input=new(default,hero.At,Slot.Q,Number:t);
        if(t==jump)rival.Input=new(default,rival.At+V.UnitY*4.42f,Slot.E,Number:t);
    }

    public override void Observe()
    {
        if(Stage==0 && !hero.Action.Ready && hero.Action.Slot!=(Index switch {1=>Slot.E,2=>Slot.Q,_=>Slot.R}))
        {
            Finish(false,Index switch {1=>"Beginne mit der Kette.",2=>"Beginne mit dem ersten Hieb.",_=>"Wecke zuerst die Klinge."});return;
        }
        if(hero.Hp<hero.MaxHp)
        {
            Finish(false,Index==2?"Pfeiltreffer. Nach dem zweiten Hieb gleich quer laufen.":
                hero.Parry>0?"Parade zu früh. Lass Liora erst schießen.":"Pfeil verpasst. Pariere unmittelbar vor dem Treffer.");
            return;
        }
        if(Index==2){Footwork();return;}
        foreach(var f in sim.Events)
        {
            if(f.Actor!=hero.Id)continue;
            if(f.Spark==Spark.Windup)
            {
                if(Stage==0 && Index==1)Step(4,sim.Now+38);
                else if(Stage==0){shot=sim.Now+41;Step(1,shot+31);}
                else if(Stage==2 && f.Slot==Slot.W && f.Step==(int)ActionStep.Follow)
                    Step(3,sim.Now+32);
                else if(f.Slot==Slot.R && f.Step==(int)ActionStep.Follow)
                {
                    if(Stage!=8 || hero.Action.Charge!=7){Finish(false,"Urteil zu früh. Erst alle drei Siegel verdienen.");return;}
                    if(!moved){Finish(false,"Erst abwarten, wohin Liora springt.");return;}
                    Step(9,hero.Action.Impact+19);
                }
            }
            if(f.Spark==Spark.Capture && f.Slot==Slot.W && Stage==1)
            {
                caught=true;Step(2,hero.ReturnEnd);
            }
            if(f.Spark==Spark.Contact && f.Slot==Slot.W && caught && Stage==3 && f.Target==rival.Id)
            {
                returned=true;
                if(Index==0){Finish(true,"Aus der Ferne pariert und zurückgetroffen.");return;}
            }
            if(f.Spark==Spark.Chain && f.Target==rival.Id && (Stage==4 || Stage==3 && returned))
            {hooked=true;Step(5,hero.LinkEnd);}
            if(f.Spark==Spark.Lunge && f.Slot==Slot.E && Stage==5 && hooked)
            {launched=true;Step(6,hero.Action.Impact+2);}
            if(f.Spark==Spark.Rush && Stage==6 && launched)
            {rushed=true;Step(7,hero.Action.Impact+1);}
            if(f.Spark==Spark.Contact && f.Slot==Slot.Q && f.Target==rival.Id && Stage==7 && rushed)
            {
                if(Index==1){Finish(true,"Im Flug gezielt. Der Hieb trifft vier Schritte früher.");return;}
                launchSite=rival.At;jump=sim.Now+17;
                Step(8,hero.Empowered);
            }
            if(f.Spark==Spark.Verdict && f.Amount==3 && Stage==9)verdict=sim.Now;
            if(f.Spark==Spark.Contact && f.Slot==Slot.R && f.Target==rival.Id &&
                verdict>0 && sim.Now>=verdict)impacts++;
        }
        if(Stage==8 && sim.Now>=jump+9 && V.DistanceSquared(launchSite,rival.At)>16)moved=true;
        if(Stage==9 && impacts==1)Step(10,verdict+18);
        if(Stage==10 && impacts==2){Finish(true,"Drei Siegel und beide Bodenbrüche getroffen.");return;}
        if(!IsLate)return;
        Finish(false,Stage switch
        {
            1=>"Verteidige dich aus der Ferne mit der Parade.",
            2=>"Die gefangene Klinge ist erloschen. Wirf sie früher.",
            3=>"Der Gegenwurf ging vorbei. Ziele auf Lioras Füße.",
            4=>"Kette verfehlt. Ziele direkt auf Liora.",
            5=>"Die Kette ist gelöst. Erneut drücken, sobald sie sitzt.",
            6=>"Der Hieb muss während des Nachzugs kommen.",
            7=>"Im Flug auf Liora zielen. Der Hieb muss sie treffen.",
            8=>"Der Eid ist erloschen. Ziele gleich nach dem Sprung neu.",
            9=>"Urteil verfehlt. Ziele auf die Landestelle.",
            _=>"Der zweite Bruch traf sie nicht."
        });
    }

    void Footwork()
    {
        foreach(var f in sim.Events)
        {
            if(f.Actor!=hero.Id)continue;
            if(Stage==0 && f.Spark==Spark.Windup)Step(0,hero.Action.Impact+2);
            if(f.Spark==Spark.Contact && f.Slot==Slot.Q && f.Target==rival.Id)
            {
                if(Stage==0 && f.Step==0)Step(1,hero.Window);
                else if(Stage==1 && f.Step==1 && hero.StepWindow>sim.Now)
                {
                    axis=Battle.Side(hero.StepAxis);pivot=hero.At;
                    Step(2,sim.Now+41);shot=sim.Now+3;
                }
            }
            if(Stage==1 && f.Spark==Spark.Windup && f.Slot==Slot.Q && f.Step==1)
                Deadline=hero.Action.Impact+2;
            if(f.Spark==Spark.Crossstep && Stage==2)slipped=true;
        }
        if(Stage==2)
        {
            foreach(var f in sim.Events)
                if(f.Actor==rival.Id && f.Spark==Spark.Cast && f.Slot==Slot.Q)release=sim.Now;
            if(slipped && release>0 && sim.Now-release>=12 && MathF.Abs(V.Dot(hero.At-pivot,axis))>1.17f)
            {Finish(true,"Sauber ausgewichen. Der Pfeil ging vorbei.");return;}
        }
        if(IsLate)Finish(false,Stage switch
        {
            0=>"Der erste Hieb muss Liora zeichnen.",
            1=>"Wieder auf Liora zielen und das Zeichen treffen.",
            _=>"Einen der beiden Pfeile am Boden entlanglaufen."
        });
    }
}

#nullable enable
using System;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
internal sealed class WindLesson:CombatLesson
{
    bool fired,wrongAngle;
    int drawn,released,channel;
    public WindLesson(Practice room,int index):base(room,index)
    {
        if(index==1)Step(2);
    }
    public override string Title=>Index switch
    {
        0=>"Der neue Winkel",1=>"Spannsprung",2=>"Doppelter Kreuzwind",_=>"Kurskorrektur"
    };
    public override string Aim(Keymap keys)
    {
        string Key(Button b)=>keys.Label(b);
        return (Index,Stage) switch
        {
            (3,0)=>$"{Key(Button.R)} auf Iven richten. Er wird seitlich ausweichen.",
            (3,1)=>$"{Key(Button.R)} erneut auf das bewegte Ziel richten.",
            (3,_)=>"Die Bahn steht. Beobachte den Einschlag.",
            (_,0)=>$"{Key(Button.W)} unter Iven legen. Die Schlinge setzt eine Feder.",
            (_,1)=>"Warte, bis die Schlinge zuschnappt.",
            (_,2) when hero.DrawFrom==0=>$"{Key(Button.Q)} halten. Bei etwa ¾ Spannung abspringen.",
            (_,2) when hero.Gauge<68=>$"{Key(Button.Q)} halten. Springe bei ¾ Spannung mit {Key(Button.E)}.",
            (_,2) when keys.Profile==Profile.Wasd=>$"Jetzt {Key(Button.Down)} + {Key(Button.E)}. Ziel auf Iven halten!",
            (_,2)=>$"Jetzt {Key(Button.E)} seitwärts! Dann zurück auf Iven zielen.",
            (_,3) when hero.Gauge<100=>$"Auf Iven zielen. {Key(Button.Q)} bei Gold loslassen!",
            (_,3)=>$"Jetzt {Key(Button.Q)} auf Iven lösen!",
            (_,4)=>"Der Pfeil fliegt.",
            (_,5) when Ready=>$"Federn gekreuzt! Mit {Key(Button.Basic)} auf Iven schießen.",
            (_,5) when keys.Profile==Profile.Wasd=>$"Mit {Key(Button.Down)} oder {Key(Button.Up)} zu einer grünen Spur laufen.",
            (_,5)=>$"Mit {Key(Button.Move)} zu einer grünen Spur laufen.",
            _=>"Warte auf den Treffer."
        };
    }

    bool Ready=>sim.Feather(hero,rival) is Field mark && Battle.Flanks(mark,rival.At-hero.At);
    public override string Help(Keymap keys)
    {
        if(Index==3)
            return Stage switch
            {
                0=>"Zwei Eingaben, ein Schuss. Du darfst höchstens 15° nachziehen.",
                1=>"Die Linie friert 0,45 Sekunden vor dem Schuss ein.",
                _=>"Die Gegner sehen die endgültige Bahn."
            };
        if(Stage==5)return Ready?"Der neue Winkel gibt dir Zusatzschaden. Triff vor Ablauf der Feder.":"Die zwei Federn über Iven kreuzen sich ab 30°.";
        if(Index==0)return "Die Falle muss Iven treffen. Wechsle dann die Seite für den Grundangriff.";
        if(Stage==2)return keys.Profile==Profile.Wasd?
            $"Ziele auf Iven. Halte beim Absprung {keys.Label(Button.Up)} oder {keys.Label(Button.Down)} für die Richtung.":
            "Zeige schon jetzt auf einen grünen Pfeil. Nach dem Sprung zurück auf Iven.";
        if(Stage==3)return "Gold zeigt volle Spannung. Sobald du landest, ist das Fenster vorbei.";
        if(Stage==4)return "Der Sprung hat dich aus Ivens Schussbahn gebracht.";
        return keys.Profile==Profile.Wasd?
            $"Halte beim Sprung {keys.Label(Button.Q)} weiter. Lass erst in der Luft los.":
            $"Halte {keys.Label(Button.Q)} im Sprung und zieh die Maus sofort zurück zu Iven.";
    }

    public override (V a,V b)? Guide
    {
        get
        {
            if(Done || Index==3)return null;
            if(Stage==0)return (rival.At,rival.At);
            if(Stage==2)
            {
                var off=Battle.Side(Battle.Normal(rival.At-hero.At,V.UnitX))*4.42f;
                return (hero.At+off,hero.At-off);
            }
            if(Stage==5 && !Ready && sim.Feather(hero,rival) is Field f)
            {
                V Stop(float angle)=>rival.At-Battle.Rotate(f.Move,angle)*5.29f;
                return (Stop(.838f),Stop(-.838f));
            }
            return null;
        }
    }

    public override void Prepare()
    {
        if(Index==3 && channel!=0 && sim.Now-channel is >=0 and <16)
            rival.Input=new(V.UnitY,hero.At);
        if(Index is 1 or 2 && drawn!=0 && !fired && sim.Now-drawn>=20)
        {
            rival.Input=new(default,hero.At,Attack:true,Selected:hero.Id);
            fired=true;
        }
    }

    void Turn()
    {
        foreach(var f in sim.Events)
        {
            if(f.Actor!=hero.Id || f.Slot!=Slot.R)continue;
            if(f.Spark==Spark.Windup)
            {
                channel=sim.Now;
                Step(1,hero.Action.Impact-Battle.FinalAim);
            }
            if(f.Spark==Spark.Reaim)Step(2,hero.Action.Impact+27);
            if(f.Spark==Spark.Contact && f.Target==rival.Id && Stage==2)
                Finish(true,"Einmal nachgezogen und getroffen.");
            if(f.Spark==Spark.Miss)Finish(false,"Vorbeigezogen. Nach dem Seitenschritt auf Ivens Füße zielen.");
        }
        if(!Done && IsLate)Finish(false,Stage==1?"Zu spät. Korrigiere im ersten Teil des Spannens.":"Die Himmelsfeder ging vorbei.");
    }

    public override void Observe()
    {
        if(Stage==0 && (hero.DrawFrom>0 || !hero.Action.Ready && hero.Action.Slot!=(Index==3?Slot.R:Slot.W)))
        {
            Finish(false,Index==3?"Eröffne mit der Himmelsfeder auf Iven.":"Lege zuerst die Schlinge unter Iven.");return;
        }
        if(Index==3){Turn();return;}
        if(Stage==2 && (hero.Action is {Slot:Slot.E} && drawn==0 && hero.DrawFrom==0 ||
            hero.Action.Slot is Slot.Basic or Slot.W && hero.Action.Start==sim.Now ||
            hero.Action.Slot is Slot.D or Slot.F or Slot.R or Slot.Dodge))
        {
            Finish(false,"Spanne zuerst den Bogen. Halte bis in den Sprung.");return;
        }
        if(Index!=0 && hero.Hp<hero.MaxHp)
        {
            Finish(false,"Iven hat dich getroffen. Spring quer zu seiner Schussbahn.");return;
        }
        if(Stage==2 && hero.DrawFrom>0)
        {
            if(drawn==0){drawn=hero.DrawFrom;Step(2,drawn+56);}
            if(hero.Action.Slot==Slot.E)Step(3,hero.Action.End);
            else if(hero.Peak>0 && hero.Gauge<100)
            {
                Finish(false,"Überzogen. Spring schon vor dem goldenen Signal.");return;
            }
        }
        foreach(var f in sim.Events)
        {
            if(f.Actor!=hero.Id || Done)continue;
            if(Stage==0 && f is {Slot:Slot.W,Spark:Spark.Windup})Step(1,sim.Now+59);
            if(Stage==1 && f is {Slot:Slot.W,Spark:Spark.Feather} && f.Target==rival.Id)
            {
                if(Index==0)Step(5,sim.Now+f.Amount);else Step(2,sim.Now+f.Amount);
            }
            if(Stage is 2 or 3 && f is {Spark:Spark.Cast,Slot:Slot.Q})
            {
                if(f.Step!=(int)ActionStep.Airshot)
                    Finish(false,"Vom Boden geschossen. Löse im Sprung vor der Landung.");
                else if(hero.Action.Charge<100)
                    Finish(false,hero.Action.Charge==86?"Überzogen. Löse direkt bei Gold.":"Zu früh. Warte im Sprung auf die goldene Sehne.");
                else {released=sim.Now;Step(4,released+26);}
            }
            if(Stage==4 && f is {Spark:Spark.Feather,Slot:Slot.Q} && f.Target==rival.Id)
            {
                if(Index==1)Finish(true,$"Gold im Flug. Treffer nach {(sim.Now-released)*1000/60} ms.");
                else if(wrongAngle)Finish(false,"Zu kleiner Winkel. Spring weiter zur Seite.");
                else Step(5,sim.Now+f.Amount);
            }
            if(Stage==4 && f is {Spark:Spark.Contact,Slot:Slot.Q} && f.Target==rival.Id)wrongAngle=true;
            if(Stage==4 && f is {Spark:Spark.Crosscut,Slot:Slot.Q} && f.Target==rival.Id)wrongAngle=false;
            if(Stage==5 && f is {Spark:Spark.Cast,Slot:Slot.Basic})Step(6,sim.Now+24);
            if(Stage==6 && f is {Spark:Spark.Crosscut,Slot:Slot.Basic} && f.Target==rival.Id)
                Finish(true,Index==0?"Aus dem neuen Winkel getroffen.":"Zwei Federn in einer Bewegung eingelöst.");
            if(f.Spark==Spark.Miss && Stage is 4 or 6)
                Finish(false,"Der Pfeil ging vorbei. Ziele auf Iven, sobald der Sprung beginnt.");
        }
        if(Done)return;
        if(Stage==2 && drawn!=0 && hero.DrawFrom==0 && hero.Action.Slot!=Slot.Q)
            Finish(false,"Spannen abgebrochen. Halte den Bogen bis in den Sprung.");
        else if(IsLate)Finish(false,Stage switch
        {
            1=>"Daneben. Die Schlinge direkt unter Ivens Füße setzen.",
            3=>"Gelandet. Lass los, solange Liora in der Luft ist.",
            4=>"Ziel verfehlt. Beim Loslassen wieder auf Iven zeigen.",
            5=>"Die Feder ist abgelaufen. Wechsle den Winkel früher.",
            6=>"Zu frontal. Die Federn müssen sich vor dem Schuss kreuzen.",
            _=>"Die erste Feder ist weg. Spanne den Bogen früher."
        });
    }
}

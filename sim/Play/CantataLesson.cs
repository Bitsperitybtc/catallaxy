#nullable enable
using System;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
internal sealed class CantataLesson:CombatLesson
{
    readonly V flower=new(1.91f,-.57f),bell=new(3.84f,-1.7f),step=new(-4.46f,2.2f);
    readonly V memory=new(1.07f,3.04f),landing=new(5.43f,.09f);
    readonly Unit? friend;
    int response,launch,hits,wards,heals,accents;
    bool opened,returning,interrupted,reply;
    public CantataLesson(Practice room,int index):base(room,index)
    {
        hero.Prev=hero.At=index switch {1=>new(-4.46f,-1.7f),3=>new(-2.87f,-.57f),_=>new(-4.46f,-.57f)};
        rival.Prev=rival.At=index==1?new(.25f,-1.7f):new(2.56f,-.57f);
        if(index is 0 or 3)
        {
            friend=sim.Spawn(Kind.Kael,1,new(1.34f,.34f),Loadout.Template(1));
            friend.Hp=236;friend.Face=V.UnitX;friend.Partner=true;
        }
    }

    public override string Title=>Index switch
    {
        0=>"Zwischen zwei Fronten",1=>"Die Glocke zurückrufen",2=>"Die zweite Stimme",_=>"Den Chor dirigieren"
    };

    public override string Aim(Keymap keys)
    {
        string K(Button b)=>keys.Label(b);
        bool gold=Battle.OnBeat(hero,sim.Now+1);
        bool strong=Battle.StrongCue(hero,sim.Now+1);
        if(Index==2 && keys.Variant==Layout.Reference)return "Wähle unter Esc die Belegung A oder B.";
        return (Index,Stage) switch
        {
            (0,0)=>$"{K(Button.W)} zwischen Kael und Liora setzen.",
            (0,1)=>$"Ziele mit {K(Button.Q)} durch die Knospe auf Liora.",
            (0,_)=>"Kael hält die Linie. Der Pfeil kommt!",
            (1,0)=>$"Setze die Glocke mit {K(Button.E)} hinter Liora.",
            (1,1) when V.DistanceSquared(hero.At,step)>1.65f=>$"Laufe nach unten in den Kreis.",
            (1,1) when gold=>$"Jetzt {K(Button.E)}! Hol die Glocke durch Liora.",
            (1,1)=>$"Bei Gold mit {K(Button.E)} zurückrufen.",
            (1,_)=>"Die Rückbahn steht jetzt fest.",
            (2,0)=>$"Mit {K(Button.F)} das Echo neben Liora setzen.",
            (2,1) when sim.Now<response=>"Achte auf Lioras Bogen.",
            (2,1)=>$"Unterbrich Liora mit {K(Button.D)}!",
            (2,_)=>$"Ziele mit {K(Button.Q)} genau auf Liora.",
            (3,0)=>$"Beginne mit {K(Button.R)} den Chor bei dir.",
            (3,1) when strong=>$"Jetzt {K(Button.R)} nach rechts zu Liora!",
            (3,1)=>$"Zeige auf Liora. Bei Gold {K(Button.R)} drücken.",
            (3,2)=>"Warte auf den ersten Schlag.",
            (3,3) when sim.Now<response+13=>"Liora springt. Warte die Landung ab.",
            (3,3) when strong=>$"Jetzt {K(Button.R)} zur neuen Position!",
            (3,3)=>$"Liora verfolgen. Bei Gold noch einmal {K(Button.R)}.",
            _=>"Der zweite Schlag ist gesetzt."
        };
    }

    public override string Help(Keymap keys)
    {
        string slow=keys.Shortcut("F8")+" verlangsamt die Übung.";
        return Index switch
        {
            0=>Stage==0?"Der Kreis heilt Freunde und verwundet Gegner.":"Die geöffnete Blüte fängt den nächsten Pfeil ab.",
            1 when Stage==0=>"Mit dem Standort veränderst du die Richtung des Rückrufs.",
            1 when Stage==1=>"Die gestrichelte Bahn muss Liora schneiden. "+slow,
            1=>"Der goldene Treffer bindet sie für gut eine halbe Sekunde.",
            2 when Stage==0=>"Vom Echo fliegt eine zweite Welle auf dein Ziel zu.",
            2 when Stage==1=>"Stimmbruch stoppt einen Zauber, solange er noch anläuft.",
            2=>"Die erste Note markiert. Die zweite löst die Marke aus.",
            3 when Stage==0=>"Rücke zweimal nach rechts. Beide Wellen sollen beide Figuren erreichen.",
            3 when Stage is 2 or 4=>"Bei Gold verstärkt sich der Schlag und Freunde bekommen einen Schild.",
            _=>"Die gestrichelte Linie zeigt den neuen Rand. "+slow
        };
    }

    public override (V a,V b)? Guide
    {
        get
        {
            if(Done)return null;
            V? at=(Index,Stage) switch
            {
                (0,0)=>flower,(0,1)=>rival.At,(1,0)=>bell,(1,1)=>step,(2,0)=>memory,
                (2,1) or (2,2) or (3,1) or (3,3)=>rival.At,(3,0)=>hero.At,_=>null
            };
            return at.HasValue?(at.Value,at.Value):null;
        }
    }

    public override void Prepare()
    {
        int now=sim.Now+1;
        if(response==0 || now<response)return;
        if(Index==1 && now-response<16)rival.Input=new(V.UnitY,hero.At);
        if(now!=response)return;
        if(Index==0)rival.Input=new(default,friend!.At,Slot.Q,Number:now);
        if(Index==2)rival.Input=new(default,hero.At,Slot.R,Number:now);
        if(Index==3)rival.Input=new(default,landing,Slot.E,Number:now);
    }

    public override void Observe()
    {
        int now=sim.Now;
        var a=hero.Action;
        bool start=!a.Ready && a.Start==now;
        if(Stage==0 && start)
        {
            Slot expected=Index switch {0=>Slot.W,1=>Slot.E,2=>Slot.F,_=>Slot.R};
            if(a.Slot!=expected)
            {
                Finish(false,Index switch {0=>"Erst Morgenrot zwischen die beiden setzen.",1=>"Beginne mit der Glocke.",
                    2=>"Beginne mit dem Echo.",_=>"Beginne mit dem Chor."});return;
            }
            launch=now;
        }
        if(Index!=3 && Stage==0 && launch>0 && a.Impact==now)
        {
            if(Index==0)
            {
                if(friend!.Hp<=236 || rival.Hp==rival.MaxHp)
                {Finish(false,"Kael und Liora müssen beide im äußeren Kreis stehen.");return;}
                Step(1,now+Battle.FlowerLife);
            }
            if(Index==1)
            {
                if(V.Distance(a.Goal,bell)>.91f){Finish(false,"Setze die Glocke in den Kreis hinter Liora.");return;}
                response=now+3;
                Step(1,hero.AltEnd);
            }
            if(Index==2)
            {
                if(sim.Owned(hero,FieldKind.Echo) is not {} echo || V.Distance(echo.A,memory)>.91f)
                {Finish(false,"Das Echo braucht den zweiten Winkel im Kreis.");return;}
                response=now+27;
                Step(1,response+51);
            }
            return;
        }
        if(Index==3 && Stage==0 && start)Step(1,a.Impact);
        if(Stage==0)return;
        if(start && now!=launch)
        {
            if(Index==0 && (Stage!=1 || a.Slot!=Slot.Q))
            {Finish(false,"Schieße den Klangbogen durch die Knospe.");return;}
            if(Index==1)
            {
                if(a.Slot!=Slot.E || a.Step!=ActionStep.Follow){Finish(false,"Der zweite Anschlag muss die Glocke holen.");return;}
                if(a.Charge!=2){Finish(false,"Zu früh oder zu spät. Drücke erst bei Gold.");return;}
                Step(2,a.Impact+1);
            }
            if(Index==2 && (Stage==1?a.Slot!=Slot.D:a.Slot!=Slot.Q))
            {Finish(false,Stage==1?"Unterbrich erst den Schuss mit Stimmbruch.":"Jetzt den Klangbogen auf Liora richten.");return;}
        }
        foreach(var f in sim.Events)
        {
            if(Index==0 && f.Actor==rival.Id && f.Spark==Spark.Absorbed && f.Target==friend!.Id)
            {
                bool pass=opened && hits>0 && f.Amount==58;
                Finish(pass,pass?"Kael geheilt und 58 Schaden abgefangen.":"Die Welle muss auch Liora treffen.");return;
            }
            if(f.Actor!=hero.Id)continue;
            if(Index==0)
            {
                if(f.Spark==Spark.Daybreak){opened=true;response=now+18;Step(2,now+47);}
                if(f.Spark==Spark.Contact && f.Slot==Slot.Q && f.Target==rival.Id)hits++;
                if(f.Spark==Spark.Miss && !opened){Finish(false,"Schieße durch den kleinen inneren Kreis.");return;}
            }
            if(Index==1)
            {
                if(f.Spark==Spark.RecallBell)returning=true;
                if(f.Spark==Spark.PerfectReturn && f.Target==rival.Id)
                {Finish(true,"Winkel und Takt stimmen. Liora ist gebunden.");return;}
            }
            if(Index==2)
            {
                if(f.Spark==Spark.BreakVoice && f.Amount>0 && f.Target==rival.Id)
                {
                    interrupted=true;
                    Step(2,sim.Owned(hero,FieldKind.Echo)?.End??now+1);
                }
                if(f.Spark==Spark.Canon && f.Amount>0)reply=true;
                if(f.Spark==Spark.Harmony && f.Target==rival.Id && interrupted && reply)
                {Finish(true,"Schuss gestoppt. Beide Stimmen haben getroffen.");return;}
            }
            if(Index==3)
            {
                if(f.Spark==Spark.Conduct)
                {
                    if(f.Amount==0){Finish(false,"Zu früh gelenkt. Die Punkte müssen golden sein.");return;}
                    Step(Stage==1?2:4,Deadline);
                }
                if(f.Spark==Spark.Anthem)accents++;
                if(f.Spark==Spark.Contact && f.Slot==Slot.R && f.Target==rival.Id)hits++;
                if(f.Spark==Spark.Shield && f.Target==friend!.Id)wards++;
                if(f.Spark==Spark.Heal && f.Target==friend!.Id)heals++;
            }
        }
        if(Index==1 && returning){Finish(false,"Der Takt stimmte. Laufe weiter in den unteren Kreis.");return;}
        if(Index==2 && a.Slot==Slot.D && a.Impact==now && !interrupted)
        {Finish(false,now<response?"Warte, bis Liora den Bogen hebt.":"Ziele mit Stimmbruch direkt auf Liora.");return;}
        if(Index==3)
        {
            if(a.Slot!=Slot.R){Finish(false,"Bleib im Gesang bis zum zweiten Schlag.");return;}
            if(IsLate)
            {
                int n=Stage<=2?1:2;
                if(accents!=n){Finish(false,"Verstärke jeden Schlag bei Gold.");return;}
                if(hits!=n || wards!=n || heals!=n)
                {Finish(false,"Beide Figuren müssen im neuen Kreis stehen.");return;}
                if(n==2){Finish(true,"Beide Wellen trafen Liora und retteten Kael.");return;}
                response=now+6;
                Step(3,now+Battle.ChorusInterval(hero));
            }
        }
        else if(IsLate)Finish(false,Index switch
        {
            0 when opened=>"Schütze Kael mit der Blüte direkt bei ihm.",
            0=>"Die Blüte ist verblüht. Ziele früher durch die Mitte.",
            1=>"Die Rückrufzeit ist abgelaufen.",
            _ when interrupted=>"Beide Wellen müssen Liora treffen.",
            _=>"Lioras Pfeil ist schon unterwegs."
        });
    }
}

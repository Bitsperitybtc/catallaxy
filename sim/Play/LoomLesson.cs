#nullable enable
using System;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
internal sealed class LoomLesson:CombatLesson
{
    readonly V station=new(2.56f,-.57f);
    readonly V start=new(-4.46f,-.57f);
    readonly V landing=new(-1.36f,.42f);
    V first,second;
    int jump;
    bool charged;
    public LoomLesson(Practice room,int index):base(room,index)
    {
        hero.Prev=hero.At=start;
        rival.Prev=rival.At=station;
        first=station-new V(0,3.68f);
        second=station+new V(0,3.68f);
        if(index==2)
        {
            first=start+new V(2.84f,-1.7f);
            second=start+new V(6.7f,-3.85f);
        }
    }
    public override string Title=>Index switch
    {
        0=>"Der erste Faden",1=>"Vom Stein aus",2=>"Doppelte Brechung",_=>"Nach dem Sprung"
    };
    public override string Aim(Keymap keys)
    {
        string K(Button b)=>keys.Label(b);
        return (Index,Stage) switch
        {
            (0,_)=>$"Mit {K(Button.E)} durch Liora bis zum Kreis zielen.",
            (_,0)=>$"Setze mit {K(Button.W)} einen Stein in den Kreis.",
            (2,1)=>$"Mit {K(Button.W)} die zweite Ladung im neuen Kreis setzen.",
            (_,1)=>$"Ziehe mit {K(Button.E)} den Faden durch Liora bis zum Kreis.",
            (_,2)=>$"Schieße {K(Button.Q)} durch den ersten Stein.",
            (2,3) when !charged=>"Warte, bis der zweite Stein gold leuchtet.",
            (_,3)=>$"Jetzt {K(Button.Q)} auf Liora richten und erneut schießen!",
            (_,4)=>"Dein Nachbild ist unterwegs.",
            (_,5)=>"Halten. Liora springt gleich seitlich weg.",
            (_,6)=>$"Mit {K(Button.E)} auf Liora den Faden drehen.",
            (_,7)=>$"Jetzt {K(Button.R)}. Der Komet trifft die neue Mitte.",
            _=>"Beobachte den Boden bis zum Einschlag."
        };
    }

    public override string Help(Keymap keys)
    {
        if(Index==0)return "Die Linie trifft auch ohne Vorbereitung. Der erste Stein bleibt am Ende.";
        if(Index==2)
        {
            if(Stage==0)return "Zwei Steine, zwei Ablenkungen. Lass den zweiten Stein das Nachbild aufladen.";
            if(Stage==1)return "Der zweite Stein lässt sich schon beim Setzen des ersten vorwählen.";
            if(Stage==2)return "Der Splitter wendet sich beim ersten Stein dem zweiten zu.";
            return "Eine Raute gibt 52 Grundschaden, zwei geben 79. Das Nachbild musst du selbst zielen.";
        }
        if(Index==3 && Stage>=5)
            return "Drehe erst am Landepunkt. Der erste Stein bleibt der Drehpunkt.";
        if(Stage==2 && !hero.Action.Ready && !hero.Action.Landed)return "Lass die Verbindung erst entstehen.";
        if(Stage<=1)return "Ein Treffer am Faden bereitet die Fessel vor. Die Linie hält knapp 2,5 s.";
        return $"Die zweite Bahn beginnt am goldenen Stein. {keys.Shortcut("F8")} halbiert das Tempo.";
    }

    public override (V a,V b)? Guide
    {
        get
        {
            if(Done)return null;
            V spot=(Index,Stage) switch
            {
                (0,_)=>station+V.UnitX*1.76f,
                (_,0)=>first,(_,1)=>second,
                (_,2)=>sim.Stone(hero)?.A??first,
                (2,3) when !charged=>second,
                (_,3) or (_,6)=>rival.At,
                _=>new(float.NaN,0)
            };
            return float.IsFinite(spot.X)?(spot,spot):null;
        }
    }

    public override void Prepare()
    {
        if(jump>0 && sim.Now+1==jump)
            rival.Input=new(default,landing,Slot.E,Number:jump);
    }

    public override void Observe()
    {
        int now=sim.Now;
        var a=hero.Action;
        bool start=!a.Ready && a.Start==now;
        if(Index==0)
        {
            if(start && a.Slot!=Slot.E){Finish(false,"Beginne direkt mit dem Faden.");return;}
            if(a.Slot==Slot.E && a.Impact==now)
            {
                bool pass=sim.ActiveThread(hero) is {} f && f.Seen.Contains(rival.Id) && rival.Hp<rival.MaxHp &&
                    sim.Stone(hero) is {} stone && V.Distance(stone.A,station+V.UnitX*1.76f)<.95f;
                Finish(pass,pass?"Liora getroffen und einen Stein gesetzt.":"Ziehe den Faden bis auf den Boden hinter Liora.");
            }
            return;
        }

        if(start && Stage<=1 && a.Slot!=(Stage==0 || Index==2?Slot.W:Slot.E))
        {
            Finish(false,Stage==0?"Beginne mit der Steinschrift.":Index==2?"Setze zuerst den zweiten Stein.":"Ziehe jetzt die Verbindung.");
            return;
        }
        if(Stage==0 || Stage==1 && Index==2)
        {
            if(a.Slot==Slot.W && a.Impact==now)
            {
                if(V.Distance(a.Goal,Stage==0?first:second)>.81f)
                {Finish(false,"Der Stein muss in den markierten Kreis.");return;}
                if(Stage==0 && Index!=2)second=station+(station-a.Goal);
                Step(Stage+1,now+500);
            }
            if(IsLate)Finish(false,"Der erste Stein geht aus. Bereite die Linie zügiger vor.");
            return;
        }
        if(Stage==1 && a.Slot==Slot.E && a.Impact==now)
        {
            if(sim.ActiveThread(hero) is not {} f || !f.Seen.Contains(rival.Id) || sim.Stones(hero)<2 || rival.Hp==rival.MaxHp)
            {Finish(false,"Der Faden muss Liora schon beim Setzen treffen.");return;}
            Step(2,Math.Min(f.End,hero.AltEnd));
            return;
        }
        if(start && Stage is 2 or 3 && a.Slot!=Slot.Q)
        {Finish(false,"Schieße erst durch den Stein und dann von dort auf Liora.");return;}
        if(Stage==2 && start)Step(2,Math.Min(Deadline,now+49));
        foreach(var f in sim.Events)
        {
            if(f.Actor!=hero.Id)continue;
            if(f.Spark==Spark.Refraction && Stage is 2 or 3)
            {
                if(Stage==2 && sim.Stone(hero)?.A!=f.At)
                {Finish(false,"Falscher Stein. Ziele auf die erste Markierung.");return;}
                charged=f.Amount==79;
                Step(3,Math.Min(Deadline,sim.Owned(hero,FieldKind.Prism)!.End));
            }
            if(f.Spark==Spark.Reprise)
            {
                if(Index==2 && f.Amount!=79)
                {Finish(false,"Zu früh. Lass den zweiten Stein das Nachbild übernehmen.");return;}
                Step(4,now+26);
            }
            if(Stage==4 && f.Spark==Spark.Contact && f.Target==rival.Id && f.Slot==Slot.Q &&
                f.Step==(int)ActionStep.Follow && Index==2)
            {
                Finish(f.Amount==79,f.Amount==79?"Zweite Brechung. 79 aus dem äußeren Stein.":"Zu früh abgefeuert.");return;
            }
            if(Stage==4 && f.Spark==Spark.Pin && f.Target==rival.Id)
            {
                if(Index==1){Finish(true,"Aus dem Stein geschossen. Liora ist festgewebt.");return;}
                jump=rival.Rooted+2;
                Step(5,hero.AltEnd);
            }
        }

        if(Stage==3 && start && a is {Slot:Slot.Q,Step:ActionStep.Follow})
            Step(3,a.Impact+1);
        if(Stage==5)
        {
            if(start && a.Slot==Slot.E){Finish(false,"Zu früh gedreht. Warte auf die Landung.");return;}
            if(jump>0 && now>=jump+13)
            {
                if(V.DistanceSquared(rival.At,landing)>.04f)
                {Finish(false,"Lass Liora erst aus dem Faden springen.");return;}
                Step(6,hero.AltEnd);
            }
        }
        if(Stage==6)
        {
            if(start && a.Slot!=Slot.E){Finish(false,"Drehe zuerst den Faden über die Landung.");return;}
            if(start && a is {Slot:Slot.E,Step:ActionStep.Follow})Step(6,now+14);
            if(a is {Slot:Slot.E,Step:ActionStep.Follow} && a.Impact==now)
            {
                if(sim.ActiveThread(hero) is not {} line || !line.Seen.Contains(rival.Id))
                {Finish(false,"Faden daneben. Ziele vom ersten Stein aus auf Liora.");return;}
                Step(7,now+264);
            }
        }
        if(Stage==7 && start)
        {
            if(a.Slot!=Slot.R || a.Charge!=2){Finish(false,"Nutze die beiden Steine für den Kometen.");return;}
            Step(8,a.Impact+27);
        }
        if(Stage==8)
            foreach(var e in sim.Events)
                if(e.Actor==hero.Id && e.Spark==Spark.Contact && e.Target==rival.Id && e.Slot==Slot.R && e.Amount==305)
                {Finish(true,"Fessel, Drehung und voller Sternfall am Landepunkt.");return;}
        if(!IsLate)return;
        Finish(false,Stage switch
        {
            1=>"Der erste Stein geht aus. Schließe die Linie früher.",
            2=>"Keine Brechung. Ziele mit dem Splitter durch den markierten Stein.",
            3=>"Das Nachbild verblasst. Schieße beim goldenen Signal.",
            4=>Index==2?"Zweiter Schuss vorbei. Ziele vom äußeren Stein auf Liora.":
                "Die Fessel fehlt. Triff Liora, solange sie auf dem Faden steht.",
            5 or 6=>"Drehung verpasst. Hole das Nachbild früher und nutze die Landung.",
            7=>"Beide Steine lagen bereit. Schließe mit dem Kometen ab.",
            _=>"Der Einschlag verfehlt Liora. Achte auf die Mitte der Linie."
        });
    }
}

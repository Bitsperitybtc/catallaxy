#nullable enable
using System;
using System.Text;
using System.Globalization;
namespace Catallaxy.World;

// These are display notes only. Keep the actual timings, resource checks,
// target shape and state transitions in Battle.
public static partial class FieldNotes
{
    // One pass. In WASD, W becomes F and F becomes 2. A second substitution
    // would send the player to the wrong button.
    public static string Bind(string text,Keymap keys)
    {
        StringBuilder? result=null;
        int from=0;
        for(int i=0;i<text.Length;i++)
        {
            Button b=text[i] switch
            {
                'Q'=>Button.Q,'W'=>Button.W,'E'=>Button.E,'R'=>Button.R,
                'D'=>Button.D,'F'=>Button.F,'V'=>Button.Use,_=>Button.None
            };
            if(b==Button.None || i>0 && char.IsLetterOrDigit(text[i-1]) ||
               i+1<text.Length && char.IsLetterOrDigit(text[i+1]))continue;
            string label=keys.Label(b);
            if(label.Length==1 && label[0]==text[i])continue;
            result??=new();
            result.Append(text,from,i-from).Append(label);
            from=i+1;
        }
        return result==null?text:result.Append(text,from,text.Length-from).ToString();
    }

    public static string Seconds(int ticks)=>Math.Max(0,ticks/60f).ToString("0.##",CultureInfo.InvariantCulture).Replace('.',',')+" s";
    static string Meters(float length)=>length.ToString("0.#",CultureInfo.InvariantCulture).Replace('.',',')+" m";
    public static string Range(Skill s)=>s switch
    {
        {Shape:Shape.Self,Width:>0} when s.Reach==s.Width || s.Reach==0=>"Umkreis "+Meters(s.Width),
        {Shape:Shape.Self}=>"Bei dir",
        {Reach:0,Width:>0}=>"Umkreis "+Meters(s.Width),
        {Reach:0}=>"Bei dir",
        {Shape:Shape.Dash}=>"Bis "+Meters(s.Reach),
        _=>Meters(s.Reach)+" Reichweite"
    };

    // An equipped talent can replace the original spell. A lesson for a
    // charged arrow would be actively misleading on the three-shot branch.
    public static Skill Reading(Unit u,Slot slot,ActionStep step,Skill spec)
    {
        var b=u.Build;
        string? text=(u.Kind,slot,step) switch
        {
            (Kind.Kael,Slot.Q,ActionStep.First) when b.A==4=>"Drei Hiebe neu ausrichten. Nach dem dritten bleibt 0,82 s für einen langen Stich.",
            (Kind.Kael,Slot.Q,ActionStep.First) when b.A>=2=>"Erst markieren, dann dieselbe Figur treffen. Seitlich laufen und den dritten Hieb neu zielen.",
            (Kind.Kael,Slot.Q,ActionStep.First)=>"Dreimal neu zielen. Der dritte Hieb hebt den Gegner an.",
            (Kind.Kael,Slot.E,ActionStep.First) when b.C==4=>"Erneut drücken und 6,2 m nachziehen. Der Aufprall stößt das Ziel weg.",
            (Kind.Kael,Slot.D or Slot.F,_) when b.Technique(slot)==4=>"Ziehe das erste getroffene Ziel zu dir. Du kannst es dabei über Fallen ziehen.",
            (Kind.Iven,Slot.R,ActionStep.First) when b.A==4=>"Ein Komet trifft nach 1,23 s. Zwei Steine legen die Mitte fest und verstärken den Einschlag.",
            (Kind.Liora,Slot.D or Slot.F,_) when b.C==4 && b.Technique(slot)==0=>"Rückenwind für die ganze Gruppe. In Pfeilrichtung schneller laufen.",
            (Kind.Liora,Slot.Q,_) when b.C==4=>"Drei einzelne Schüsse antippen. Der dritte setzt die Feder. Jeder Schuss lässt einen Schritt zu.",
            (Kind.Liora,Slot.E,_) when b.C==4=>"Springe quer zum Ziel. Die Spannung aus dem Lauf bleibt für deinen nächsten Schuss erhalten.",
            (Kind.Liora,Slot.W,ActionStep.Follow)=>"Den zweiten Endpunkt setzen. Wer die Linie kreuzt, wird festgehalten.",
            (Kind.Liora,Slot.W,_) when b.B==4=>"Lege eine Schlinge. Für eine Stolperlinie vor Ablauf noch einmal auf eine zweite Stelle zielen.",
            (Kind.Liora,Slot.R,_) when b.A==4=>"Durchdringt die ganze Reihe. Die schmale Bahn lässt sich einmal um bis zu 15° drehen.",
            (Kind.Orren,Slot.R,_) when b.A==4=>"Die Schildreihe folgt dir. Dabei läufst du mit 54 % Tempo.",
            (Kind.Orren,Slot.R,_) when b.B==4=>"Zerstört Deckung und Schilde in einem breiten Streifen und trifft Gegner auf der Bahn.",
            (Kind.Nyra,Slot.W,ActionStep.Follow)=>"Zweiten Schatten setzen. Beide verschwinden gemeinsam mit dem ersten.",
            (Kind.Nyra,Slot.E,ActionStep.Follow)=>"Täusche den Tausch an. Du bleibst stehen und behältst den Schatten.",
            (Kind.Nyra,Slot.R,_) when b.A==4=>"Jage ein verwundetes Einzelziel. Ein Fehlschlag sperrt deinen Schattentausch.",
            (Kind.Nyra,Slot.R,_) when b.C==4=>"Schaltet Geräte und Fallen im Einschlag aus. Gegen Gruppen im Wettkampf weniger Schaden.",
            (Kind.Fenna,Slot.D or Slot.F,_) when b.A<1 && b.Technique(slot)==1=>"Naher Stoß. Mit dem ersten Rang von Rudel kannst du das Ziel zusätzlich fesseln.",
            (Kind.Fenna,Slot.R,_) when b.B==4=>"Der Luchs sucht 4,6 s lang ein weites Gebiet ab. Solange ruht die Jagd.",
            (Kind.Fenna,Slot.R,_) when b.C==4=>"Der Luchs bewacht 4,6 s lang einen Ort und schützt dort die Gruppe.",
            (Kind.Tamo,Slot.R,_) when b.A==4=>"Vom Wächter aus einen durchdringenden Strahl abfeuern. Danach muss er auskühlen.",
            (Kind.Tamo,Slot.R,_) when b.B==4=>"Eine Barrikade vor der Wacht sperrt Geschosse und Gegner. Halte die Seiten frei.",
            (Kind.Tamo,Slot.R,_) when b.C==4=>"Der Wächter beendet das Feuer und heilt 5,47 s lang die Gruppe in seinem Umkreis.",
            _=>null
        };
        string? name=(u.Kind,slot,step) switch
        {
            (Kind.Iven,Slot.R,ActionStep.First) when b.A==4=>"Komet",
            (Kind.Nyra,Slot.W,ActionStep.Follow)=>"Zweiter Schemen",
            _=>null
        };
        string? counter=(u.Kind,slot,step) switch
        {
            (Kind.Kael,Slot.W,_) when b.B==4=>"Von hinten angreifen",
            (Kind.Iven,Slot.R,ActionStep.First) when b.A==4=>"Die Mitte zwischen den Steinen verlassen",
            (Kind.Iven,Slot.R,ActionStep.First) when b.C==4=>"Den Kern treffen und Abstand halten",
            (Kind.Fenna,Slot.R,_) when b.B==4=>"Die Suche abwarten",
            (Kind.Fenna,Slot.R,_) when b.C==4=>"Die Gruppe aus dem Kreis locken",
            (Kind.Tamo,Slot.R,_) when b.A==4=>"Quer aus der Linie gehen",
            (Kind.Tamo,Slot.R,_) when b.B==4=>"Seitlich umlaufen oder zerstören",
            (Kind.Tamo,Slot.R,_) when b.C==4=>"Die Station angreifen",
            (Kind.Orren,Slot.R,_) when b.B==4=>"Seitlich aus dem Streifen treten",
            _=>null
        };
        return text==null && name==null && counter==null?spec:
            spec with{Name=name??spec.Name,Action=text??spec.Action,Counter=counter??spec.Counter};
    }
}

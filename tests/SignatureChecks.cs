#nullable enable
using System;
using System.Collections.Generic;
using Catallaxy.World;

internal static partial class Checks
{
    internal static void Signatures()
    {
        var fails=new List<string>();
        for(int i=0;i<Catalog.Available;i++)
        foreach(bool counter in new[]{false,true})
        {
            var j=new Signature((Kind)i,counter);
            string label=$"{j.Hero.Kind} {(counter?"Nadel":"Frei")}";
            void Check(bool ok,string reason)
            {
                if(!ok)fails.Add($"{label} {reason}");
            }
            int attacks=0,basic=0,casts=0,shot=0;
            var events=new List<string>();
            for(int t=1;t<=Signature.End;t++)
            {
                j.Next();
                foreach(var e in j.Sim.Events)
                {
                    if(e.Spark==Spark.Windup && e.Actor==j.Hero.Id && e.Slot==Slot.Basic)attacks++;
                    if(e.Spark==Spark.Contact && e.Actor==j.Hero.Id && t<=120)basic++;
                    if(e.Spark==Spark.Windup && e.Actor==j.Hero.Id && e.Slot==Slot.R)casts++;
                    if(e.Spark==Spark.Cast && e.Actor==j.Archer.Id && t>=j.Shot)shot=t;
                    if(e.Spark is Spark.Break or Spark.Burst or Spark.Heal or Spark.Cast or Spark.Contact)
                        events.Add($"{t}/{e.Actor}/{e.Spark}/{e.Slot}");
                }
                if(t==Signature.Cast)Check(j.Hero.Action.Slot==Slot.R,"R fehlt "+j.Hero.LastAttempt.Result);
            }
            Console.WriteLine($"{label} result={j.Released} goal={j.Planned} stop={j.Interrupted} shots={shot} "
                +$"hits={j.Contacts} LP={j.Hero.Hp}/{j.Archer.Hp} patient={j.Patient?.Hp} {string.Join(" ",events)}");
            Check(attacks==2 && basic==2,$"Angriff {attacks}, Kontakt {basic}");
            Check(casts==1 && shot==j.Shot+5,$"Zauber {casts}, Abschuss {shot} statt {j.Shot+5}");
            Check(!counter?j.Interrupted==0:j.Interrupted>Signature.Cast && j.Interrupted<(j.Hero.Kind is Kind.Sera or Kind.Nyra?j.Planned+42:j.Planned),
                $"Unterbrechung {j.Interrupted}");
            Check(j.Released==(!counter || j.Hero.Kind is Kind.Sera or Kind.Nyra?j.Planned:0),$"Ausführung {j.Released}");
        }
        // Same arrow, different command for the companion. Whoever was
        // struck has to lose their own part of the joint attack only.
        var screen=new Signature(Kind.Fenna,true,true);
        int petStopped=0,petAttacks=0;
        for(int i=1;i<=Signature.End;i++)
        {
            screen.Next();
            foreach(var e in screen.Sim.Events)
            {
                if(e.Target==screen.Hero.MateId && e.Spark==Spark.Break)petStopped=i;
                if(e.Actor==screen.Hero.MateId && e.Spark==Spark.Burst && e.Slot==Slot.R)petAttacks++;
            }
        }
        Console.WriteLine($"Fenna Deckung stopped={petStopped} hero={screen.Released} pet={petAttacks}");
        if(petStopped<=Signature.Cast || screen.Released!=screen.Planned || petAttacks!=0)
            fails.Add("Bei der gemeinsamen Jagd wurde das falsche Ziel gestoppt");
        foreach(string miss in fails)Console.WriteLine("MISS "+miss);
        Test(fails.Count==0,"Einzelaktionen, Kontakt, Unterbrechung");
        Console.WriteLine($"SIGNATURES_OK {Catalog.Available*2} Übungen");
    }
}

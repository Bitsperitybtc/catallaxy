#nullable enable
using System;
using Catallaxy.World;
internal static partial class Checks
{
    internal static void Tooltips()
    {
        int initial=checks;
        string original="Mit W starten. Dann E, Q und W. V setzt fort. E-Taste. Wache und Echo.";
        var wasd=new Keymap(Profile.Wasd);
        Test(FieldNotes.Bind(original,wasd)=="Mit F starten. Dann E, Q und F. V setzt fort. E-Taste. Wache und Echo.","no substitution cascade");
        wasd.Keys[Button.Use]=new("Key9");
        wasd.Keys[Button.E]=new("W",true);
        Test(FieldNotes.Bind("W / E / F / V",wasd)=="F / ⇧ W / 2 / 9","all physical labels, no cascade");
        Test(FieldNotes.Seconds(36)=="0,6 s" && FieldNotes.Seconds(114)=="1,9 s","use elapsed time");
        for(int k=0;k<Catalog.Available;k++)
        for(int path=0;path<3;path++)
        for(int i=0;i<6;i++)
        {
            var kind=(Kind)k;
            var sheet=Loadout.Template(path) with {First=(byte)i,Second=(byte)((i+1)%6)};
            if(Catalog.Sheeted(kind))sheet=Sheet.Veteran(kind);
            var sim=new Battle();
            var u=sim.Spawn(kind,1,default,sheet);
            for(Slot slot=Slot.Q;slot<=Slot.Dodge;slot++)
            {
                if(slot is Slot.A or Slot.S && !sheet.Sheet)continue;
                var baseSkill=sim.Description(u,slot,ActionStep.First);
                var skill=FieldNotes.Reading(u,slot,ActionStep.First,baseSkill);
                Test((skill with{Name=baseSkill.Name,Action=baseSkill.Action,Counter=baseSkill.Counter})==baseSkill,"descriptive changes only");
                int index=slot==Slot.Dodge?-1:sheet.Sheet?(int)sheet.On(slot):slot>=Slot.D?4+sheet.Technique(slot):(int)slot-1;
                string idea=FieldNotes.Drill(kind,sheet,index);
                Test(idea.Length>16 && skill.Action.Length>=10 && skill.Counter.Length>5,kind+" "+slot+" instruction");
                Test(!FieldNotes.Range(skill).StartsWith("0 m",StringComparison.Ordinal),"no zero range");
                if(kind==Kind.Liora && sheet.C==4)
                    Test(!idea.Contains("spannen") && !skill.Action.Contains("Halten") && !idea.Contains("Spannen"),"three independent shots");
                if(slot!=Slot.R)continue;
                if(kind==Kind.Sera && sheet.B==4)Test(skill.Action.Contains("Keine Heilung"),"offensive song");
                if(kind==Kind.Iven && sheet.A==4)Test(skill.Action.Contains("1,23") && skill.Name=="Komet","delayed centre");
                if(kind==Kind.Orren && sheet.B==4)Test(skill.Action.Contains("Zerstört"),"break defences");
                if(kind==Kind.Fenna && sheet.B==4)Test(skill.Action.Contains("sucht"),"scout replaces pounce");
                if(kind==Kind.Tamo && sheet.C==4)Test(skill.Action.Contains("heilt"),"resupply replaces salvo");
            }
        }
        var cage=new Loadout(2,1,4,4,5);
        Test(FieldNotes.Drill(Kind.Kael,cage,8).Contains("Fesselkreis") && !FieldNotes.Drill(Kind.Kael,cage with{Second=2},8).Contains("Fesselkreis"),"combos match equipped partner");
        Console.WriteLine($"FIELD_NOTES_OK checks={checks-initial}");
    }
}

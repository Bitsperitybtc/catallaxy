#nullable enable
using System;
using System.Collections.Generic;
using Catallaxy.World;
internal static partial class Checks
{
    internal static void StudyProposals()
    {
        int initial=checks,artOptions=0,worldPairs=0;
        var empty=new Loadout(0,0,0,0,1);
        for(int k=0;k<Catalog.Available;k++)
        {
            var names=new HashSet<string>();
            var kind=(Kind)k;
            if(Catalog.Sheeted(kind))continue;
            for(int p=0;p<3;p++)
            {
                var design=FieldNotes.Path(kind,p);
                Test(design.Slots.Length==4 && design.Titles.Length==4,"four thresholds");
                Test(design.Opening.Length>25 && design.Mastery.Length>25 && design.Goal.Length>=10,"examples");
                for(int r=1;r<=4;r++)
                {
                    Test(names.Add(design.Titles[r-1]) && design.Titles[r-1].Length>2,"unique name in class");
                    Test(design.Affects(r) is >=Slot.None and <=Slot.R && Catalog.Prior(kind,p,r).Length>12,"basic ability and previous mode");
                }
                var sheet=Loadout.Template(p);
                Test(FieldNotes.Style(kind,sheet)==Catalog.Get(kind).Paths[p].Name,"readable name");
                if(!Catalog.Sheeted(kind))Test(FieldNotes.Summary(kind,sheet).Contains(Catalog.Get(kind).SkillAt(Slot.F,sheet).Name),"summary includes second art");
            }
        }
        var training=new StudyPlan(null);
        var pvp=new StudyPlan(null,true);
        Test(training.CanSave(empty) && !pvp.CanSave(empty),"PvP requires all seven");
        for(int p=0;p<3;p++)
        {
            var sheet=Loadout.Template(p);
            Test(training.Choose(empty,p)==sheet && pvp.CanSave(sheet),"all unlocked");
            Test(pvp.Rank(sheet,p,3) is {} draft && !pvp.CanSave(draft) && training.CanSave(draft),"incomplete PvP draft");
            Test(pvp.Rank(sheet,(p+2)%3,2)==null,"no eighth point");
            Test(pvp.Swap(sheet) is {} flipped && pvp.Swap(flipped)==sheet,"explicit swap");
        }
        // Every possible mask, including delayed study and a partially
        // filled book. Compare every offered button with the server rule.
        for(int level=1;level<=8;level++)
        for(int mask=0;mask<=63;mask++)
        {
            int steps=Progress.Steps[level-1];
            var d=new Character {Experience=steps,Learned=mask};
            if(Mastery.Open(d)<0)continue;
            var plan=new StudyPlan(d);
            for(byte i=0;i<6;i++)for(byte j=0;j<6;j++)
            {
                var sheet=empty with {First=i,Second=j};
                if(i==j || mask!=0 && (!plan.Knows(i) || !plan.Knows(j)) || !Mastery.CanLearn(d,sheet,out _))continue;
                worldPairs++;
                Test(plan.Budget==level-1 && plan.Known==mask,"correct budget");
                for(int p=0;p<3;p++)
                {
                    var path=plan.Choose(sheet,p);
                    var pair=Mastery.Suggest(p,level-1);
                    Test(Mastery.CanLearn(d,path,out int after) && path.Points==level-1,"every suggested path saves");
                    Test(plan.NewArts(path)==(after&~mask),"confirm the exact new techniques");
                    if(level==1)Test(path==sheet && !plan.CanSave(sheet) && plan.Swap(sheet)==null,"preview only");
                    else if(Mastery.CanLearn(d,pair,out _))Test(path==pair,"recommendation as advertised");
                    else Test(path==pair with {First=i,Second=j},"keep both occupied slots");
                    for(int rank=0;rank<=4;rank++)
                    {
                        var changed=plan.Rank(path,p,rank);
                        var expected=path.Spend(p,rank-path[p]);
                        Test(changed==(expected!=path && expected.Points<level?(Loadout?)expected:null),"rank cost is exact");
                    }
                }
                for(int slot=0;slot<=1;slot++)
                for(byte art=0;art<6;art++)
                {
                    var choice=plan.Equip(sheet,slot,art);
                    if(art==i || art==j || level==1)
                    {
                        Test(choice==null,"no accidental swap");continue;
                    }
                    var target=slot==0?sheet with {First=art}:sheet with {Second=art};
                    if(plan.FirstPair)target=slot==0?target with {Second=(byte)(art^1)}:target with {First=(byte)(art^1)};
                    bool possible=Mastery.CanLearn(d,target,out int learned);
                    Test(choice==(possible?(Loadout?)target:null),"preview equals authoritative result");
                    if(!possible)continue;
                    artOptions++;
                    Test(plan.CanSave(target) && plan.NewArts(target)==(learned&~mask),"no silent learning");
                    Test(plan.Swap(target) is {} swapped && plan.NewArts(swapped)==(learned&~mask),"swapping teaches nothing extra");
                }
                Test(d.Learned==mask && d.Experience==steps && d.Pages.Count==0 && d.Build==empty,"preview is read only");
            }
        }
        Test(worldPairs>2000 && artOptions>3000,"real coverage");
        Console.WriteLine($"STUDY_OK checks={checks-initial} pairs={worldPairs} offers={artOptions}");
    }
}

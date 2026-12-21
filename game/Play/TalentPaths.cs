using System;
using Godot;
using Catallaxy.World;
using static System.MathF;
namespace Catallaxy.Play;

internal partial class Overlay
{
    void TalentPaths()
    {
        for(int p=0;p<3;p++)
        {
            int branch=p,current=page[p];float x=144+p*248;
            var style=FieldNotes.Path(Me.Kind,p);
            bool on=p==selectedBranch;
            Color thread=p==0?gold:p==1?aqua:mint;
            Color mutedLine=new("3b5261");
            var more=Study.Rank(page,p,current+1);
            var less=Study.Rank(page,p,current-1);
            Btn(x,197,38,38,"−",()=>{
                MarkDraft(less!.Value);selectedBranch=branch;selectedRank=current;
            },false,23,less==null);
            Btn(x+195,197,38,38,"+",()=>{
                MarkDraft(more!.Value);selectedBranch=branch;selectedRank=current+1;
            },false,23,more==null);
            LabelAt(Kit.Paths[p].Name,x+116,207,18,on?pale:muted,true,1,147);
            for(int j=1;j<=4;j++)
            {
                var point=new Vector2(x+116+(j-2.5f)*19,231);
                Diamond(point,6,j<=current?thread:mutedLine,1);
                if(j>current)Diamond(point,4,ink,1);
            }
            for(int j=1;j<=4;j++)
            {
                int depth=j;
                float y=250+(j-1)*69;
                bool taken=j<=current,marked=on && depth==selectedRank;
                var r=new Rect2(x,y,233,59);
                bool over=r.HasPoint(Cursor);
                Register(r,()=>{selectedRank=depth;selectedBranch=branch;Game.LeafSound();});
                var ring=over?pale:marked?gold:taken?thread:mutedLine;
                if(j>1)Line(new(x+29,y-13),new(x+29,y+2),taken?thread:mutedLine,taken?3.2f:2);
                Box(r,marked?new("253f4c"):taken?new("17303d"):new("0f2132"),ring,j==4?11:5,marked?2.3f:1.04f);
                var center=new Vector2(x+29,y+29.5f);
                var slot=style.Affects(j);
                if(slot!=Slot.None)ArtTile(center,37,(int)slot-1,ring,taken || over || marked?1:.56f);
                else
                {
                    Diamond(center,17,ring);
                    Diamond(center,13,ink);
                    Diamond(center,9,thread);
                }
                LabelAt(style.Titles[j-1],x+58,y+19,17,taken||marked?white:muted,false,0,162);
                string key=slot==Slot.None?"Passiv":Keys.Label((Button)slot);
                string state=taken?opened[p]>=j?"Gewählt":"Neu":opened[p]>=j?"Entfernt":"Rang "+j;
                LabelAt(key+"   ·   "+state,x+58,y+41,15,taken?thread:opened[p]>=j?rose:muted,false,0,139);
                if(taken)TickMark(new(x+211,y+41),thread,.78f);
                else if(depth==current+1 && more!=null)Diamond(new(x+212,y+41),5,mint);
            }
        }
        DescribeRank();
    }

    void DescribeRank()
    {
        int p=selectedBranch,d=selectedRank,spent=page[p];
        var path=Kit.Paths[p];var style=FieldNotes.Path(Me.Kind,p);
        var slot=style.Affects(d);
        string label=slot==Slot.None?"Passiver Effekt":Keys.Label((Button)slot)+"    "+Kit.SkillAt(slot,page).Name;
        const int x=922,w=350;
        Box(new(901,194,395,325),new("102534"),border,9,1.3f);
        LabelAt(style.Titles[d-1],x,223,21,pale,true,0,w);
        LabelAt(label+"    ·    "+path.Name+" "+d,x,252,16,gold,false,0,w);
        var before=Bound(Catalog.Prior(Me.Kind,p,d));var after=Bound(path.Steps[d-1]);
        int size=17;
        while(size>14 && Rows(before,w,size).Length+Rows(after,w,size).Length>6)size--;
        var a=Rows(before,w,size);var b=Rows(after,w,size);
        CheckInk($"rank {p}.{d} rows {a.Length}+{b.Length}",a.Length+b.Length<=6);
        LabelAt("Davor",x,284,15,muted);
        Prose(a,x,306,size,muted,20);
        float y=315+a.Length*20;
        LabelAt("Mit diesem Punkt",x,y,15,mint);
        Prose(b,x,y+22,size,white,20);

        int target=spent>=d?d-1:d,amount=Math.Abs(target-spent);
        var choice=Study.Rank(page,p,target);
        bool refund=spent>=d;
        string cost=amount==1?"1 Punkt":$"{amount} Punkte";
        string text=refund?cost+" zurücknehmen":choice!=null?cost+" einsetzen":
            Budget<d?"Erreichbar ab Stufe "+(d+1):"Mit − erst "+(amount-(Budget-page.Points)==1?"1 Punkt":(amount-(Budget-page.Points))+" Punkte")+" lösen";
        if(refund && amount>1)text="Ab hier "+cost+" lösen";
        Btn(x,459,353,42,text,()=>MarkDraft(choice!.Value),true,17,choice==null);
    }

    void TechniqueCase()
    {
        bool newPair=Study.FirstPair;
        int hovered=-1;
        for(int i=0;i<6;i++)
        {
            int id=i;
            int x=144+372*(i%2),y=194+111*(i/2);
            var r=new Rect2(x,y,359,103);
            bool chosen=selectedArt==id,over=r.HasPoint(Cursor);
            if(over)hovered=id;
            bool known=Study.Knows(i);
            bool active=(page.First==id || page.Second==id) && Budget>0;
            bool possible=false;
            Box(r,chosen?new("1c3a45"):over?slate:leather,chosen?gold:active?mint:new("415967"),8,chosen?1.9f:1);
            Register(r,()=>{selectedArt=id;Game.LeafSound();});
            ArtTile(new(x+45,y+51),62,id,chosen?gold:active?mint:muted);
            LabelAt(Kit.Skills[4+i].Name,x+92,y+26,18,pale,true,0,188);
            for(int t=0;t<2;t++)
            {
                int side=t;
                var change=Study.Equip(page,side,id);
                bool placed=(t==0?page.First:page.Second)==id && Budget>0;
                possible|=change!=null;
                string key=Keys.Label(t==0?Button.D:Button.F);
                if(Keys.Variant==Layout.Reference)key="Platz "+(t+1);
                string prompt=key+" belegen";
                if(active && !placed)continue;
                if(change!=null)Btn(x+92+131*t,y+49,122,39,prompt,()=>{
                    MarkDraft(change.Value);selectedArt=id;
                },false,16);
                else if(placed)
                {
                    TickMark(new(x+99,y+69),mint,.92f);
                    LabelAt("Auf "+key+" ausgerüstet",x+120,y+69,17,mint,false,0,223);
                }
            }
            if(!possible && !active)
                LabelAt(Budget==0?"Erstes Paar ab Stufe 2":"Kein Lernplatz im Entwurf frei",x+92,y+69,16,muted,false,0,250);
            if(!known && Budget>0)
                LabelAt(active?"Neu":newPair?"Paar "+(1+i/2):"Lernen",x+344,y+25,15,active?mint:gold,false,-1,64);
        }
        // The text stays on the last card the player pointed to when moving
        // out of the grid. A press on an icon never changes the assigned key.
        if(hovered>=0 && confirmMask==0)selectedArt=hovered;
        ExplainArt();
    }

    void ExplainArt()
    {
        int id=selectedArt;
        const int x=922,w=350;
        var sample=page with {First=(byte)id,Second=page.Second==id?page.First:page.Second};
        preview.Build=sample;
        var s=FieldNotes.Reading(preview,Slot.D,ActionStep.First,Sim.Description(preview,Slot.D,ActionStep.First));
        preview.Build=page;
        Box(new(901,194,395,325),new("102534"),border,9,1.3f);
        LabelAt(s.Name,x,223,21,pale,true,0,w);
        string rest=FieldNotes.Seconds(s.Rest);
        LabelAt(FieldNotes.Range(s)+"    ·    Abklingen "+rest,x,252,16,gold,false,0,w);
        var description=Bound(s.Action);var idea=Bound(FieldNotes.Drill(Me.Kind,sample,id+4));
        int size=17;
        while(size>14 && Rows(description,w,size).Length+Rows(idea,w,size).Length>6)size--;
        var a=Rows(description,w,size);var b=Rows(idea,w,size);
        CheckInk($"technique {id} rows {a.Length}+{b.Length}",a.Length+b.Length<=6);
        Prose(a,x,286,size,white,20);
        float y=294+a.Length*20;
        LabelAt("Ausprobieren",x,y,16,mint);
        Prose(b,x,y+22,size,pale,20);
        var swap=Study.Swap(page);
        string keys=Keys.Variant==Layout.Reference?"Plätze":Keys.Label(Button.D)+" und "+Keys.Label(Button.F);
        Btn(x,459,353,42,keys+" tauschen",()=>MarkDraft(swap!.Value),true,17,swap==null);
    }

    void Remembered()
    {
        if(Study.Student is not {} d)return;
        if(d.Pages.Count==0)
        {
            LabelAt("Noch keine frühere Ausbildung",720,321,25,pale,true,1);
            LabelAt("Nach dem ersten Wechsel am Wegstein findest du hier deine letzten drei Ausbildungen.",720,365,18,muted,false,1);
            Btn(590,413,260,46,"Spielweise wählen",()=>leafTab=Leaf.Styles,true,17);
        }
        for(int j=0;j<Math.Min(d.Pages.Count,3);j++)
        {
            var entry=d.Pages[j];
            if(!entry.Valid())continue;
            int p=FieldNotes.Dominant(entry);
            float y=194+111*j;
            Box(new(144,y,1152,103),leather,entry==page?mint:border,6);
            Chapter(new Rect2(149,y+4,246,95),p);
            LabelAt(FieldNotes.Summary(Me.Kind,entry),424,y+35,20,pale,true,0,654);
            string Levels(int i)=>Kit.Paths[i].Name+" "+entry[i];
            LabelAt(Levels(0)+"    ·    "+Levels(1)+"    ·    "+Levels(2),424,y+70,17,muted,false,0,630);
            Btn(1100,y+29,169,45,entry==page?"Gewählt":"Als Entwurf",()=>{
                Recall(entry);leafTab=Leaf.Talents;
            },entry==page,17,!Study.Fits(entry));
        }
    }
}

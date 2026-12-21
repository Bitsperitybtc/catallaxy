#nullable enable
using System;
using Catallaxy.World;
using Godot;

namespace Catallaxy.Play;
internal partial class Overlay
{
    int notebook;
    void Findings(int tab){mapTab=1;notebook=tab;}
    void FindingTabs()
    {
        Btn(203,585,208,39,"Glockenauen",()=>Findings(0),notebook==0);
        Btn(423,585,203,39,"Hängender See",()=>Findings(1),notebook==1);
        Btn(638,585,195,39,"Weitere Orte",()=>Findings(2),notebook==2);
        LabelAt("Erinnerungen deiner Figur",1232,605,16,muted,false,-1,353);
    }
    void Locate(string place)
    {
        var site=Array.Find(Bellvale.Places,x=>x.Id==place);
        int index=Array.FindIndex(destinations,5,x=>x.Aim==site.At);
        if(index<0 || !Lake.Surface(Me.At))return;
        mapTab=3;districtTab=2;choice=destinations[index];placePage=(index-5)/pageLength;
    }
    void WalkDiary(Character hero)
    {
        for(int i=0;i<Bellwalk.Leaves.Length;i++)
        {
            var leaf=Bellwalk.Leaves[i];
            bool known=leaf.Known(hero);
            int y=225+i*44;
            var ward=Bellvale.Name(Bellvale.Part(leaf.Site.At));
            bool click=known && Lake.Surface(Me.At);
            var row=new Rect2(191,y-20,1055,40);
            if(click)
            {
                if(row.HasPoint(Cursor))Box(row,new Color("1f4147"),gold,5);
                Register(row,()=>Locate(leaf.PlaceId));
            }
            Diamond(new(209,y),6,known?mint:border);
            if(!known)Diamond(new(209,y),3.7f,ink);
            LabelAt(known?leaf.Title:ward,229,y,17,known?gold:pale,true,0,209);
            LabelAt(known?leaf.Story:leaf.Clue,453,y,16,known?pale:muted,false,0,click?645:758);
            if(click)LabelAt("Zur Karte  ›",1224,y,16,mint,true,-1,111);
            Line(new(201,y+22),new(1235,y+22),Fade(border,.39f));
        }
    }
    void LakeDiary(Character hero)
    {
        void Page(int row,string memory,string chapter,string hint,string after)
        {
            bool found=hero.Memories.Contains(memory);
            int y=243+row*94;
            Diamond(new(212,y),7,found?gold:border);
            if(!found)Diamond(new(212,y),4.7f,ink);
            LabelAt(found?memory:chapter,237,y,19,found?gold:pale,true,0,303);
            LabelAt(found?after:hint,236,y+32,17,found?pale:muted,false,0,952);
            Line(new(205,y+63),new(1230,y+63),Fade(border,.39f));
        }
        Page(0,Lake.Fold,"Im Garten","Was sich im Westen hinter dem Wasserfall verbirgt, ist einmal in der Mühle gewesen.",
            "Auf der Flosse steht ein Name. Tessa kennt die Geschichte des Papierfisches.");
        Page(1,Lake.Victory,"Über der Glocke","Zwei Ströme öffnen das Gewölbe. Das Seil führt hoch ins Wasser.",
            "Als Iria wieder aufstieg, zitterten die blauen Glasplättchen ein letztes Mal.");
        Page(2,Lake.Homecoming,"Hinter dem Glas","Wenn die zweite Glocke antwortet, fällt Licht auf einen alten Weg.",
            "Das Wasser trägt dich bis nach Brückenhain. Mit der Glocke am Mühlrad kommst du zurück.");
        if(Lake.Surface(Me.At))
        {
            if(hero.Memories.Contains(Lake.Homecoming))
                Btn(205,514,242,42,"Zum Mühlrad",()=>
                {
                    mapTab=3;districtTab=1;placePage=0;choice=homes[(int)HomeId.Mill];
                },false,16);
            else Btn(205,514,242,42,"Eingang auf der Karte",()=>Locate("arch"),false,16);
        }
        else if(Lake.Below(Me.At))Btn(205,514,242,42,"Zur Wasserkarte",OpenSoundings,false,16);
    }
}

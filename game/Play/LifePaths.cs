using System;
using Godot;
using Catallaxy.World;
using static System.MathF;
namespace Catallaxy.Play;

internal partial class Overlay
{
    static readonly Lazy<ImageTexture> illuminated=new(()=>{
        using var img=Image.LoadFromFile("res://emblem/Paths.png");
        if(img==null || img.GetSize()!=new Vector2I(2184,2304))
            throw new InvalidOperationException("Pfadbilder fehlen · emblem/Paths.png");
        img.GenerateMipmaps();
        return ImageTexture.CreateFromImage(img);
    });

    // Decode the art sheets, build mip levels and upload them once during
    // startup. They are shared with the HUD and survive character changes.
    // Never block a live world step on the first opening of the talent book.
    internal static void PreparePages()
    {
        _=paintings.Value;
        _=illuminated.Value;
        _=plate.Value;
    }

    void Chapter(Rect2 r,int branch,float brightness=1)
    {
        DrawTextureRectRegion(illuminated.Value,r,new(4+728*branch,4+(int)Me.Kind*288,720,280),
            new(brightness,brightness,brightness));
    }

    void TickMark(Vector2 p,Color tone,float factor=1)
    {
        Line(p+new Vector2(-7,-1)*factor,p+new Vector2(-2,4)*factor,tone,2.7f*factor);
        Line(p+new Vector2(-2,4)*factor,p+new Vector2(8,-6)*factor,tone,2.7f*factor);
    }
    void CardStamp(float x,string caption,bool selected)
    {
        float w=Length(caption,15)+(selected?46:32);
        var r=new Rect2(x,206,w,28);
        Box(r,selected?gold:Fade(ink,.91f),selected?pale:border,5);
        if(selected)TickMark(new(x+17,220),ink,.89f);
        LabelAt(caption,x+(selected?34:16),220,15,selected?ink:gold);
    }
    void StyleCards()
    {
        for(int p=0;p<3;p++)
        {
            int path=p;float x=144+388*p;
            var target=Study.Choose(page,p);
            var pair=Mastery.Suggest(p,Math.Max(1,Budget));
            bool active=Budget>0 && page==target;
            bool complete=pair.First==target.First && pair.Second==target.Second && Budget>0;
            var r=new Rect2(x,194,376,325);
            bool over=r.HasPoint(Cursor);
            var edge=active?gold:over?pale:new Color("42606c");
            Box(r,active?new("183a43"):over?new("193642"):new("102534"),edge,5,active?2.45f:over?1.9f:1.15f);
            Chapter(new Rect2(x+3,197,370,135),path,active||over?1:.81f);
            Line(new(x+3,333),new(x+373,333),edge);
            if(active)CardStamp(x+11,opened==page && Study.NewArts(page)==0?"Aktiv":"Gewählt",true);
            else if(Budget==0)CardStamp(x+11,"Ab Stufe 2",false);
            else if(!complete)CardStamp(x+11,"Nur Talente",false);
            else if(over)CardStamp(x+11,"Auswählen",false);
            var design=FieldNotes.Path(Me.Kind,p);
            LabelAt(Kit.Paths[p].Name,x+188,355,23,active?gold:pale,true,1,333);
            string goal=target[p]==4?design.Goal:"Ausbauziel   ·   "+design.Goal;
            LabelAt(goal,x+188,380,17,active?mint:aqua,false,1,347);
            var copy=Bound(target[p]==4?design.Mastery:design.Opening);
            int size=17;
            while(Rows(copy,342,size).Length>3 && size>14)size--;
            var lines=Rows(copy,342,size);
            CheckInk($"style {p} rows {lines.Length}",lines.Length<=3);
            Prose(lines,x+188,427-(lines.Length-1)*10.25f,size,white,20.5f,1);
            Line(new(x+14,466),new(x+362,466),Fade(edge,.45f),1);
            if(!complete && Budget!=0)
            {
                LabelAt("Du behältst deine beiden Techniken.",x+188,492,16,muted,false,1,335);
            }
            else
            {
                for(int k=0;k<2;k++)
                {
                    int id=4+p*2+k;
                    float left=x+17+k*177;
                    ArtTile(new(left+15,492),29,id,edge);
                    LabelAt(Kit.Skills[id].Name,left+39,492,16,active?pale:muted,false,0,131);
                }
            }
            if(Budget>0)Register(r,()=>{
                MarkDraft(target,complete?"":"Die Talente wechseln. Das zugehörige Technikpaar ist noch nicht frei.");
                SelectPath(path);selectedArt=page.First;
            });
        }
    }

    void PlannedKeys()
    {
        int hovered=0;
        for(int k=1;k<=6;k++)
        {
            int key=k;
            var slot=(Slot)key;
            float x=144+(k-1)*194;
            var r=new Rect2(x,537,182,68);
            var over=r.HasPoint(Cursor);
            bool locked=Budget==0 && key>4;
            int id=ArtId(slot,page);
            var spell=Sim.Description(preview,slot,ActionStep.First);
            bool changed=key>4?ArtId(slot,opened)!=id || !Study.Knows(id-4) && !locked:
                Altered(key);
            var borderTone=changed?mint:new Color("40565f");
            Box(r,over?slate:leather,over?pale:borderTone,6,changed?1.54f:1);
            ArtTile(new(x+35,571),47,id,over?pale:borderTone,locked?.52f:1);
            string label=key>4 && Keys.Variant==Layout.Reference?"Gesperrt":Keys.Label((Button)key);
            LabelAt(locked?"Ab Stufe 2":label,x+70,557,16,changed?mint:gold,false,0,104);
            LabelAt(spell.Name,x+70,582,16,locked?muted:white,false,0,107);
            if(changed)Diamond(new(x+166,557),4,mint);
            if(over)hovered=k;
            if(key>4)Register(r,()=>{selectedArt=id-4;leafTab=Leaf.Techniques;remark="";});
            else Register(r,()=>{
                for(int offset=0;offset<3;offset++)
                {
                    int branch=(selectedBranch+offset)%3;
                    var path=FieldNotes.Path(Me.Kind,branch);
                    for(int j=4;j>0;j--)
                        if(path.Affects(j)==slot)
                        {
                            leafTab=Leaf.Talents;selectedBranch=branch;selectedRank=j;remark="";return;
                        }
                }
            });
        }
        if(hovered==0 || hoveredKey>=0 && hoveredKey!=hovered)idlePointer=false;
        if(hovered!=hoveredKey){hoveredKey=hovered;hoverBegan=Game.Clock;}
        if(hovered>0 && confirmMask==0 && !idlePointer &&
           Game.Clock-hoverBegan>=9)PlannedSkill((Slot)hovered);
    }

    bool Altered(int key)
    {
        for(int p=0;p<3;p++)
        {
            if(page[p]==opened[p])continue;
            var path=FieldNotes.Path(Me.Kind,p);
            for(int j=Math.Min((int)page[p],opened[p])+1;j<=Math.Max((int)page[p],opened[p]);j++)
                if((int)path.Affects(j)==key)return true;
        }
        return false;
    }

    void PlannedSkill(Slot slot)
    {
        int id=ArtId(slot,page);
        var s=FieldNotes.Reading(preview,slot,ActionStep.First,Sim.Description(preview,slot,ActionStep.First));
        string technique="";
        if(id>=4 && id<10 && ArtId(slot,opened)!=id && Study.Knows(ArtId(slot,opened)-4))
            technique="Ersetzt "+Kit.SkillAt(slot,opened).Name+" auf "+Keys.Label((Button)slot);
        var how=Rows(Bound(s.Action),594,18);
        var use=Rows(Bound(FieldNotes.Drill(Me.Kind,page,id)),594);
        float h=127+how.Length*22+use.Length*21+(technique==""?0:29);
        float top=528-h;
        CheckInk($"hover {slot}",top>175);
        int x=Math.Clamp(144+194*((int)slot-1)-223,144,650);
        Framed(new(x,top,646,h));
        ArtTile(new(x+53,top+49),53,id,gold);
        LabelAt(s.Name,x+100,top+35,23,pale,true,0,388);
        Binding(new(x+572,top+35),Keys.Label((Button)slot),white,100);
        LabelAt(SkillTimes(Me.Kind,page,slot,s),x+100,top+63,16,muted,false,0,523);
        Prose(how,x+26,top+100,18,white,22);
        Prose(use,x+26,top+111+how.Length*22,17,gold,21);
        if(technique!="")LabelAt(technique,x+26,500,17,mint);
    }
}

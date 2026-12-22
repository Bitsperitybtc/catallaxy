using System;
using System.Collections.Generic;
using System.Linq;
using Catallaxy.World;
using Godot;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Overlay
{
    static readonly Color peach=new("ffcca2"),iceWard=new("90dbff"),sprout=new("9affcc");

    void LostHealth(Unit u,Vector2 left,float w,float h)
    {
        if(Now-u.LastHit>=26 || u.MaxHp<=0)return;
        float amount=0;
        var entries=Game.Feedback;
        for(int i=entries.Count-1;i>=0;i--)
        {
            var f=entries[i];
            if(f.Target==u.Id && f.Spark==Spark.Contact)
                amount+=f.Amount*(1-Mathf.SmoothStep(6,26,Now-f.Tick));
        }
        float extent=w*Math.Clamp(amount/u.MaxHp,0,1-u.Hp/(float)u.MaxHp);
        if(extent<.26f)return;
        var p=left+Vector2.Right*(w*u.Hp/u.MaxHp);
        DrawRect(new Rect2(p,new(extent,h)),u==Me?peach:gold);
        DrawRect(new Rect2(p,new(Min(1.42f,extent),h)),white);
    }

    // One label for contacts that happen on the same step. A blocked
    // portion is named separately from the damage that reached health.
    readonly record struct Mark(Flash Entry,int Loss,int Stopped,int Restored,int Ward);
    readonly record struct Word(Flash F,Vector2 Offset,V Position,int Seen);
    List<Word> movingWords=new(20),lastWords=new(20);
    float maxWordShift;
    int wordShifts;
    readonly List<Mark> hitMarks=new(20);
    readonly List<Rect2> markRects=new(20);
    readonly bool inspectMarks=Options.Has("--impact-bounds");
    int wordFrames,wordSamples,wordPairs,badWords,rejectedWords,platePairs,plateCollisions;
    internal void WordReport()
    {
        if(!inspectMarks)return;
        bool pass=wordSamples>0 && badWords==0 && plateCollisions==0 && rejectedWords==0;
        GD.Print($"WORDS_END {(pass?"pass":"fail")} frames={wordFrames} samples={wordSamples} pairs={wordPairs} overlaps={badWords} rejected={rejectedWords} names={platePairs} nameOverlaps={plateCollisions} adjustments={wordShifts} maxPx={maxWordShift:0.0}");
        if(!pass)Game.GetTree().Quit(1);
    }
    void ImpactWords()
    {
        (movingWords,lastWords)=(lastWords,movingWords);
        movingWords.Clear();
        markRects.Clear();hitMarks.Clear();
        var list=Game.Feedback;
        for(int i=list.Count-1;i>=0;i--)
        {
            var f=list[i];int age=Now-f.Tick;
            if(age<0 || age>49)continue;
            bool involved=f.Actor==Me.Id || f.Target==Me.Id || Sim.At(f.Actor)?.Owner==Me.Id;
            if(!involved && (Crowded || V.DistanceSquared(f.At,Me.At)>13*13))continue;
            if(f.Spark is not (Spark.Contact or Spark.Absorbed or Spark.Heal or Spark.Guard or Spark.Slipped
                or Spark.Miss or Spark.Obstructed or Spark.Shield or Spark.Elude))continue;
            if(f.Spark is Spark.Obstructed or Spark.Miss && (age>30 || f.Actor!=Me.Id))continue;
            if(f.Spark==Spark.Shield && (f.Target<0 || !involved && (Crowded || f.Amount==0)))continue;
            if(f.Spark==Spark.Guard && (f.Target<0 || !involved && f.Amount==0))continue;
            if(!OnScreen(f.At,70))continue;
            bool hit=f.Spark is Spark.Contact or Spark.Absorbed;
            int match=-1;
            for(int j=0;j<hitMarks.Count;j++)
            {
                var h=hitMarks[j].Entry;
                if(h.Actor!=f.Actor || h.Target!=f.Target || Math.Abs(h.Tick-f.Tick)>4)continue;
                bool care=f.Spark is Spark.Heal or Spark.Shield && h.Spark is Spark.Heal or Spark.Shield && h.Tick==f.Tick;
                if(care || h.Spark==f.Spark || hit && h.Spark is Spark.Contact or Spark.Absorbed){match=j;break;}
            }
            if(match<0 && hitMarks.Count>=(Crowded?9:16))continue;
            var old=match<0?new Mark(f,0,0,0,-1):hitMarks[match];
            var mark=new Mark(old.Entry,old.Loss+(f.Spark==Spark.Contact?f.Amount:0),
                old.Stopped+(f.Spark==Spark.Absorbed?f.Amount:0),old.Restored+(f.Spark==Spark.Heal?f.Amount:0),
                f.Spark==Spark.Shield?Math.Max(0,old.Ward)+f.Amount:old.Ward);
            if(match<0)hitMarks.Add(mark);
            else hitMarks[match]=mark;
        }
        // Reserve locations for contacts in the order they arrived.
        for(int i=hitMarks.Count-1;i>=0;i--)HitWord(hitMarks[i]);
        if(!inspectMarks)return;
        wordFrames++;wordSamples+=markRects.Count;
        for(int i=0;i<tagPlaces.Count;i++)
        for(int j=0;j<i;j++)
        {
            platePairs++;
            if(tagPlaces[i].Intersects(tagPlaces[j]))plateCollisions++;
        }
        foreach(var word in markRects)
        {
            foreach(var figure in silhouettes)if(figure.Intersects(word))badWords++;
            foreach(var place in tagPlaces)if(place.Intersects(word))badWords++;
        }
        for(int i=0;i<markRects.Count;i++)
        for(int j=0;j<i;j++)
        {
            wordPairs++;
            if(markRects[i].Intersects(markRects[j]))badWords++;
        }
    }
    void HitWord(Mark hit)
    {
        var f=hit.Entry;
        bool ours=f.Actor==Me.Id || Sim.At(f.Actor)?.Owner==Me.Id;
        bool personal=ours || f.Target==Me.Id;
        bool enemy=Sim.At(f.Actor)?.Side!=Me.Side;
        bool harm=hit.Loss>0,heavy=hit.Loss>=88 || harm && f.Slot==Slot.R;
        bool shield=hit.Stopped>0 || hit.Ward>=0 && hit.Restored==0;
        int age=Now-f.Tick;
        bool critical=harm && Game.Feedback.Any(e=>e.Spark==Spark.Critical && e.Actor==f.Actor && e.Target==f.Target && Abs(e.Tick-f.Tick)<=4);
        heavy|=critical;
        bool small=f.Spark is Spark.Miss or Spark.Obstructed;
        int end=small?31:personal?50:34;
        if(age>=end)return;
        float u=age/(float)end;
        float fade=(1-Mathf.SmoothStep(.61f,1,u))*(personal?1:.96f);
        string text=harm?(enemy?"−":"")+hit.Loss:hit.Restored>0?"+"+hit.Restored:
            hit.Stopped>0?"Schild "+hit.Stopped:f.Spark switch
            {
                Spark.Guard when Sim.At(f.Actor)?.Kind==Kind.Kael && f.Slot==Slot.W=>"Pariert",
                Spark.Guard=>"Geblockt",
                Spark.Slipped=>"Ausgewichen",
                Spark.Obstructed=>"Deckung",
                Spark.Elude=>"MISS",
                Spark.Shield=>hit.Ward==0?"Verlängert":"+"+hit.Ward,
                _=>"Verfehlt"
            };
        float pulse=Config.Reduced?0:Sin(PI*Mathf.SmoothStep(-1,11,age));
        int size=(int)((harm?heavy?26:21:small?16:19)+(heavy?7:4)*pulse)-(personal?0:2);
        Color tint=harm?enemy?rose:heavy?gold:pale:shield?iceWard:hit.Restored>0?sprout:f.Spark switch
        {
            Spark.Heal=>sprout,Spark.Guard=>gold,Spark.Slipped or Spark.Elude=>mint,_=>peach
        };
        bool cross=false;
        if(harm && personal && Sim.At(f.Actor)?.Kind==Kind.Liora)
            foreach(var e in Game.Feedback)
                if(e.Actor==f.Actor && e.Target==f.Target && e.Spark==Spark.Crosscut && Abs(e.Tick-f.Tick)<=4)
                    {cross=true;break;}
        bool together=harm && shield;
        string detail=together?"Schild "+hit.Stopped:cross?"Kreuzwind":"";
        if(ours && (hit.Restored>0 || hit.Ward>=0))
        {
            if(f.Target!=Me.Id && Sim.At(f.Target) is {Player:true} recipient)detail=recipient.Name;
            if(hit.Restored>0 && hit.Ward>=0)
                detail+=(detail!=""?" · ":"")+(hit.Ward>0?"Schild +"+hit.Ward:"Verlängert");
        }
        if(harm && personal && !together && Sim.At(f.Actor) is {Kind:Kind.Iven} mage)
        {
            if(f.Slot==Slot.Q)
            {
                if((ActionStep)f.Step==ActionStep.Follow)detail="Nachbild";
                foreach(var e in Game.Feedback)
                    if(e.Spark==Spark.Pin && e.Target==f.Target && e.Actor==f.Actor && e.Tick==f.Tick)
                        {detail="Festgewebt";break;}
            }
            if(f.Slot==Slot.E && (ActionStep)f.Step==ActionStep.Follow)detail="Drehung";
            if(f.Slot==Slot.R)detail=mage.Build.C==4?"Kuppelbruch":mage.Build.A==4?"Sternfall":mage.Build.B==4?"Flut":"Musterbruch";
        }
        if(harm && personal && !together && Sim.At(f.Actor) is {Kind:Kind.Sera})
        {
            foreach(var e in Game.Feedback)
            {
                if(e.Actor!=f.Actor || Abs(e.Tick-f.Tick)>4)continue;
                if(e.Spark==Spark.PerfectReturn && e.Target==f.Target){detail="Gebunden";break;}
                if(e.Spark==Spark.Harmony && e.Target==f.Target)detail="Zusammenklang";
                else if(e.Spark==Spark.Anthem && f.Slot==Slot.R)detail="Akzent";
                else if(e.Spark==Spark.Daybreak && detail=="")detail="Morgenblüte";
                else if(e.Spark==Spark.BreakVoice && e.Amount>0 && e.Target==f.Target)detail="Unterbrochen";
            }
        }
        int maximum=(harm?heavy?33:25:small?20:23)-(personal?0:2);
        // Keep enough room for both the outline and the largest pulse,
        // even on the first frame of a hit. Positions then drift with the
        // target's screen projection instead of swapping sides every frame.
        float width=Length(text,maximum)+12+(shield && !together?19:0);
        if(detail!="")width=Max(width,Min(120,Length(detail,14))+12);
        var dir=Battle.Normal(f.Direction,V.UnitX);
        int side=dir.X<-.13f?-1:dir.X>.13f?1:f.Actor%2==0?1:-1;
        Vector2? prior=null;
        V previous=f.At;
        int seen=f.Tick;
        foreach(var old in lastWords)
        {
            var k=old.F;
            if(k.Actor!=f.Actor || k.Target!=f.Target || Math.Abs(k.Tick-f.Tick)>4)continue;
            if(k.Spark==f.Spark || k.Spark is Spark.Contact or Spark.Absorbed && f.Spark is Spark.Contact or Spark.Absorbed)
            {prior=old.Offset;previous=old.Position;seen=old.Seen;break;}
        }
        var target=Sim.At(f.Target);
        bool follow=hit.Restored>0 || hit.Ward>=0 || harm || hit.Stopped>0;
        var location=previous;
        if(follow && target is {Alive:true,Hidden:false} && (target==Me || Sim.Sight(Me,target)))
        {
            // Let a dash carry a number but never reveal a concealed
            // opponent, snap back on expiry or follow a portal across town.
            var goal=Battle.Limit(f.At,target.At,6);
            location=Battle.Limit(previous,goal,.52f*Math.Clamp(Now-seen,0,3));
        }
        if(hit.Restored>0 || hit.Ward>=0 || f.Actor==Me.Id && f.Spark==Spark.Guard)
            side=f.Target==Me.Id || f.Actor==Me.Id && f.Spark==Spark.Guard?-1:location.X<Me.At.X?-1:1;
        if(harm && ours && target!=Me)
            side=location.X<Me.At.X?-1:1;
        float offset=Max(61,Game.Zoom*.79f+9)+width*.5f+(Config.Reduced?3:12*Sqrt(u));
        float rise=Config.Reduced?6:5+64*Sqrt(u)-25*u*u;
        var anchor=Point(location,small?.38f:1.75f)+Vector2.Up*rise;
        float height=maximum+(detail!=""?27:9);
        Rect2 Obstacle(Rect2 r)
        {
            foreach(var other in markRects)if(other.Intersects(r))return other;
            if(Keep!=null)
            {
                foreach(var name in armySlots)if(name.Intersects(r))return name;
            }
            else
            {
                foreach(var name in tagPlaces)if(name.Intersects(r))return name;
                foreach(var figure in silhouettes)if(figure.Intersects(r))return figure;
            }
            return default;
        }
        Rect2 rect=default;
        bool placed=false;
        var half=new Vector2(width*.5f,height*.5f);
        // Follow the impact point as the camera moves. When a nameplate or
        // another number enters this space, slide to the nearest free edge.
        // Re-running a left/right preference on every frame can teleport
        // the same number to the other side of a moving opponent.
        var desired=anchor+(prior??new Vector2(side*offset,0));
        float score=float.PositiveInfinity;
        void Slide(Vector2 q,int depth)
        {
            q.X=Math.Clamp(q.X,half.X+6,1434-half.X);
            q.Y=Math.Clamp(q.Y,half.Y+5,802-half.Y);
            float cost=q.DistanceSquaredTo(desired);
            if(cost>=score)return;
            var candidate=new Rect2(q-half,half*2);
            var barrier=Obstacle(candidate);
            if(barrier.Size==Vector2.Zero)
            {
                placed=true;
                score=cost;
                rect=candidate;
                return;
            }
            if(depth<=0)return;
            Slide(new(q.X,barrier.Position.Y-half.Y-2),depth-1);
            Slide(new(q.X,barrier.End.Y+half.Y+2),depth-1);
            Slide(new(barrier.End.X+half.X+2,q.Y),depth-1);
            Slide(new(barrier.Position.X-half.X-2,q.Y),depth-1);
        }
        if(prior!=null)Slide(desired,3);
        if(!placed || score>9216)
            for(int attempt=0;attempt<(personal?32:10);attempt++)
            {
                int row=attempt/2%4, column=attempt/8;
                float dx=column switch {0=>0,1=>width+12,2=>0,_=>width+12};
                float dy=(column<2?-row:row+1)*(height+3);
                var point=anchor+new Vector2(side*(offset+dx)*(attempt%2==0?1:-1),dy);
                Slide(point,attempt==0?2:0);
                if(placed && (prior==null || score<1024))break;
            }
        if(!placed)
        {
            if(personal && anchor.X>92 && anchor.X<1348 && anchor.Y>99 && anchor.Y<681)rejectedWords++;
            return;
        }
        movingWords.Add(new(f,rect.GetCenter()-anchor,location,Now));
        if(inspectMarks && prior!=null && score>1)
        {
            if(score>225)GD.Print($"WORD_SHIFT at={Now} event={f.Tick} {f.Spark} target={f.Target} size={width}x{height} old={desired} new={rect.GetCenter()} px={Sqrt(score):0.0}");
            wordShifts++;
            maxWordShift=Max(maxWordShift,Sqrt(score));
        }
        markRects.Add(rect);
        var p=rect.GetCenter()+Vector2.Up*(detail!=""?8:0);
        if(critical)CritBurst(p,width,age,end,enemy);
        if(heavy && personal && age<12)Light(p,44,Fade(tint,.34f*(1-age/12f)));
        if(shield && !together)
        {
            var a=p+Vector2.Left*(width*.5f-9);
            var vertices=new[]{a+new Vector2(-7,-6),a+new Vector2(0,-9),a+new Vector2(7,-6),a+new Vector2(6,4),
                a+new Vector2(0,9),a+new Vector2(-6,4),a+new Vector2(-7,-6)};
            DrawColoredPolygon(vertices[..^1],Fade(ink,fade));
            DrawPolyline(vertices,Fade(iceWard,fade),2,true);
            Line(a+Vector2.Up*6,a+Vector2.Down*5,Fade(iceWard,fade),2);
            p.X+=9;
        }
        TextAt(text,p,size,Fade(tint,fade),false,1,160,true);
        if(detail!="")TextAt(detail,p+Vector2.Down*(size*.57f+10),14,Fade(together || hit.Ward>=0?iceWard:windGreen,fade),false,1,120,true);
    }
}

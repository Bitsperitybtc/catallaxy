using System;
using System.Collections.Generic;
using Godot;
using Catallaxy.World;
using static System.MathF;
namespace Catallaxy.Play;

internal partial class Overlay
{
    // Wrap at a word before thinking about a smaller type size. Cache only
    // short, static bits of prose, never chat or a running timer.
    readonly Dictionary<(string,int,int),string[]> paragraphs=[];
    string[] Rows(string text,int width,int size=17)
    {
        if(paragraphs.TryGetValue((text,width,size),out var lines))return lines;
        if(paragraphs.Count>=512)paragraphs.Clear();
        var copy=text.Trim();
        var result=new List<string>();
        while(Length(copy,size)>width)
        {
            int shortSide=0,longSide=copy.Length;
            while(longSide-shortSide>1)
            {
                int i=(longSide+shortSide)/2;
                if(Length(copy[..i],size)<=width)shortSide=i;else longSide=i;
            }
            int split=copy.LastIndexOf(' ',shortSide);
            if(split<1)split=Math.Max(1,shortSide);
            result.Add(copy[..split]);
            copy=copy[split..].TrimStart();
        }
        if(copy.Length>0)result.Add(copy);
        // Keep a key, a unit or the last word of the instruction with its verb.
        if(result.Count>1 && Length(result[^1],size)<.45f*width)
        {
            string first=result[^2],last=result[^1];
            for(int i=first.LastIndexOf(' ');i>0;i=first.LastIndexOf(' '))
            {
                string move=first[(i+1)..]+" "+last;
                if(Length(move,size)>width || Length(move,size)>Length(first,size))break;
                last=move;first=first[..i];
            }
            result[^2]=first;result[^1]=last;
        }
        return paragraphs[(text,width,size)]=result.ToArray();
    }
    void Prose(string[] lines,float x,float y,int size,Color tone,float interval,int align=0)
    {
        foreach(string s in lines)
        {
            LabelAt(s,x,y,size,tone,false,align);y+=interval;
        }
    }

    string Bound(string s)=>FieldNotes.Bind(s,Keys);

    string SkillTimes(Kind kind,Loadout sheet,Slot slot,Skill s,ActionStep step=ActionStep.First)
    {
        string action=s.Impact==0?"Sofort":"Anlauf "+FieldNotes.Seconds(s.Impact);
        string rest=step==ActionStep.Follow || s.Rest==0?"Folgeaktion":"Abklingen "+FieldNotes.Seconds(s.Rest);
        if(slot==Slot.Q && kind==Kind.Liora)
        {
            if(sheet.C==4)return FieldNotes.Range(s)+"    ·    Alle 0,23 s    ·    1,9 s nach dem dritten Pfeil";
            action="Halten und lösen";
        }
        if(slot==Slot.W && kind==Kind.Iven)rest="Je Ladung "+FieldNotes.Seconds(s.Rest);
        if(slot==Slot.Q && kind==Kind.Kael && step!=ActionStep.Follow)
            rest=step!=ActionStep.Third || sheet.A==4?"Nächster Hieb in 0,35 s":rest;
        return FieldNotes.Range(s)+"    ·    "+action+"    ·    "+rest;
    }

    string SkillIdea(Slot slot,ActionStep step,int index)
    {
        if(step==ActionStep.Follow)
        {
            if(Me.Kind==Kind.Iven && slot==Slot.Q)return "Ziele vom leuchtenden Stein auf die Stelle, an der der Gegner den Faden kreuzt.";
            if(Me.Kind==Kind.Sera && slot==Slot.E)return "Schneide mit der Rückbahn den Laufweg des Gegners. Rufe bei Gold.";
            if(Me.Kind==Kind.Liora && slot==Slot.W)return "Sperre die ganze Breite des Wegs. Schieße auf den ersten gefangenen Gegner.";
            if(Me.Kind==Kind.Kael && slot==Slot.Q)return "Warte einen Seitenschritt des Gegners ab. Ziele dann gerade auf ihn.";
            if(Me.Kind==Kind.Kael && slot==Slot.E)return Bound("Bereite im Flug Q vor und ziele erst kurz vor der Landung.");
        }
        if(Me.Kind==Kind.Kael && index==8 && (Me.Build.First==5 || Me.Build.Second==5))
        {
            string key=Keys.Label(Me.Build.First==5?Button.D:Button.F);
            return $"Lege mit {key} den Kreis zwischen euch. Ziehe das Ziel über den Rand und triff mit {Keys.Label(Button.Q)}.";
        }
        return Bound(FieldNotes.Drill(Me.Kind,Me.Build,slot==Slot.Dodge?-1:index));
    }

    void Tooltip(Skill raw)
    {
        const int x=404,w=632;
        float bottom=Floor(779-Config.Scale*104);
        string status=SkillCondition(combatHover,raw);
        var step=Sim.Next(Me,combatHover);
        if(combatHover==Slot.R && Me.Kind==Kind.Sera && Battle.NextPulse(Me,Now+1)>0)step=ActionStep.Follow;
        var s=FieldNotes.Reading(Me,combatHover,step,raw);
        int index=ArtId(combatHover,Me.Build);
        var description=Rows(Bound(s.Action),w-50,18);
        var idea=Rows(SkillIdea(combatHover,step,index),w-169);
        var answer=Rows(Bound(s.Counter),w-169);
        float h=112+description.Length*22+(idea.Length+answer.Length)*21+(status.Length==0?0:30);
        CheckCard(combatHover,w,(int)h,s,step,description,idea,answer);
        using var zoom=Dock(new(720,bottom));
        float y=bottom-h;
        Framed(new(x,y,w,h));
        ArtTile(new(x+48,y+45),52,index,gold);
        LabelAt(s.Name,x+90,y+32,23,pale,true,0,w-218);
        Binding(new(x+w-72,y+32),Keys.Label((Button)combatHover),white,98);
        LabelAt(SkillTimes(Me.Kind,Me.Build,combatHover,s,step),x+90,y+58,16,muted,false,0,w-112);
        float line=y+94;
        Prose(description,x+25,line,18,white,22);
        line+=description.Length*22+5;
        LabelAt("Ausprobieren",x+25,line,16,gold);
        Prose(idea,x+155,line,17,pale,21);
        line+=idea.Length*21+4;
        LabelAt("Gegenwehr",x+25,line,16,mint);
        Prose(answer,x+155,line,17,muted,21);
        if(status.Length>0)LabelAt(status,x+25,bottom-26,17,rose,false,0,w-52);
    }
}

#nullable enable
using System;
using Catallaxy.World;
using static System.MathF;
using Godot;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Overlay
{
    // One score above the action. The pointer, the safe part of the floor
    // and this strip are all derived from the same server tick.
    bool SameLakeHint()
    {
        if(!Lake.Below(Me.At) || Game.View?.People.Lake is not {} state || Pad.Panel!=Layer.Game ||
           Game.Message!=Game.View.You.Hint)return false;
        return state.Iria.Active && V.DistanceSquared(Me.At,Lake.Pool)<22*22 ||
            state.West.Moving && V.DistanceSquared(Me.At,Lake.West)<17*17 ||
            state.East.Moving && V.DistanceSquared(Me.At,Lake.East)<17*17;
    }
    void StrikeHUD(LakeView view,Note note,int wing)
    {
        bool boss=wing==2;
        var song=view.Iria;
        var phase=song.Phase;
        var fish=boss?Sim.At(song.Actor):null;
        bool caller=boss && phase==Tide.Gills;
        bool ready=note.Shape==Wake.None || note.Safe(Me.At);
        string label=boss?"Iria   ·   "+Lake.Phase(phase):
            (wing==0?"Lilie":"Porzellan")+"   ·   "+(view.Wing(wing).Beat==0?"Erster Schlag":"Zweiter Schlag");
        float remaining=(boss?song.Until:note.Hit)-Now;
        float portion=Math.Clamp(remaining/Max(1,boss?song.Until-song.Since:note.Hit-note.Begin),0,1);
        string hint=caller?"Jetzt angreifen":phase==Tide.Dive && boss?"Unter der Welle":Lake.RequestStep(note);
        Color c=caller?gold:ready?mint:new("ff9274");
        if(caller && fish!=null)
        {
            var a=fish.At;
            float size=fish.Radius;
            bool pointed=Game.Focus==fish.Id;
            Disc(a,size+.141f,Fade(ink,.94f),0,4.1f);
            Disc(a,size+.136f,pointed?pale:gold,.048f,pointed?3.11f:1.83f);
            for(int i=0;i<4;i++)
            {
                var u=Battle.Rotate(V.UnitY,PI*i*.5f+.334f);
                var edge=Point(a+u*(size+.161f));
                var side=Point(a+u*(size+.54f));
                var cross=Offset(Battle.Side(u)*.21f);
                DrawColoredPolygon([edge,side+cross,side-cross],pointed?pale:gold);
            }
        }
        using var dock=Dock(new(720,22));
        Box(new(522,22,396,80),Fade(ink,.94f),Fade(c,.87f),9,1.3f);
        LabelAt(label,540,41,17,pale,true,0,254);
        if(boss && fish!=null)
        {
            LabelAt(fish.Hp+" / "+fish.MaxHp,901,41,15,white,false,-1,96);
            Meter(new(541,54,359,5),fish.Hp/(float)fish.MaxHp,rose);
        }
        else
        {
            for(int i=0;i<2;i++)
            {
                int n=view.Wing(wing).Beat;
                var p=new Vector2(868+i*23,42);
                Diamond(p,7,i<n?gold:i==n?c:muted);
                if(i>=n)Diamond(p,4,ink);
            }
        }
        var sign=new Vector2(550,75);
        DrawCircle(sign,9,c);
        if(ready)
        {
            Line(sign+new Vector2(-4,0),sign+new Vector2(-1,4),ink,2.4f);
            Line(sign+new Vector2(-1,4),sign+new Vector2(5,-4),ink,2.4f);
        }
        else TextAt("!",sign+new Vector2(0,-1),16,ink,true,1);
        LabelAt(hint,571,75,18,c,true,0,215);
        LabelAt((Max(0,remaining)/60f).ToString("0.0",System.Globalization.CultureInfo.GetCultureInfo("de-DE"))+" s",900,75,16,white,false,-1);
        Meter(new(541,91,359,4),portion,c);
    }

    bool LakeHands(Snapshot scene)
    {
        if(!Me.Alive)return false;
        var v=scene.People.Lake;
        var d=scene.You.Data;
        bool hit=Game.HoverLake(out var focused) && !OverUi(Game.Pointer);
        bool show=false;
        foreach(var k in Lake.Handles)
        {
            if(!Game.Shown(k))continue;
            var at=Lake.Point(k);
            if(!OnScreen(at))continue;
            bool hover=hit && k==focused;
            bool nearby=Lake.Near(Me.At,k);
            bool walking=Game.Approaching==k;
            bool done=v?.Completed(k,d)==true;
            bool busy=Me.InCombat(Now);
            if(done && !hover && !nearby || busy && !hover)continue;
            float y=Playfield.HandleHeight(k);
            var baseP=Point(at,y);
            bool surface=k is LakeKey.Descend or LakeKey.Wheel;
            float lift=k switch
            {
                LakeKey.Descend or LakeKey.Leave=>4.64f,LakeKey.Rope=>5.96f,LakeKey.Spill=>3.16f,
                LakeKey.Wheel=>1.249f,LakeKey.Paper=>2.831f,_=>2.892f
            };
            var tip=Point(at,lift)+Vector2.Up*(Config.Reduced?13:13+2.67f*Sin(Now*.057f));
            var color=done?mint:surface?gold:aqua;
            if(Abs(baseP.X-720)<139 && tip.Y is >195 and <412)tip.Y=Min(tip.Y,202);
            if(k==LakeKey.Wheel && !busy)
            {
                var p=Point(at,y);
                Light(p,42,Fade(gold,.44f));
                Token(p,43,8);
            }
            if(hover || walking || nearby)
            {
                show=true;
                Disc(at,k==LakeKey.Rope?.631f:1.02f,Fade(color,.91f),.058f,2);
                string button=Keys.Label(Button.Move);
                string use=nearby?Keys.Label(Button.Use):button=="RMB"?"Rechtsklick":button;
                string action=busy?"Nach dem Kampf":Lake.Hint(k,v,d);
                if(!walking && (hover || nearby) && (hit?k==focused:true))
                {
                    string line=use+"   ·   "+action;
                    float w=Min(461,Length(line,17,true)+41);
                    using var dock=Dock(new(720,InfoHeight));
                    Box(new(720-w/2,InfoHeight-18,w,35),Fade(ink,.928f),color,7);
                    LabelAt(line,720,InfoHeight,17,pale,true,1,w-20);
                }
            }
            if(tip.X is <57 or >1383 || tip.Y<113 || tip.Y>616)continue;
            if(tip.Y<161 && Game.Until>Now && tip.X is >366 and <1075)continue;
            float width=hover?9:6;
            if(!done || hover || nearby)
            {
                Diamond(tip,width+2,ink);Diamond(tip,width,color);
                if(!done)Diamond(tip,width*.45f,ink);
            }
            bool first=surface || k==LakeKey.Leave || k==LakeKey.Spill || k==LakeKey.Rope;
            if(hover || walking || nearby || first)
                TextAt(Lake.HandleName(k),tip+Vector2.Up*23,16,pale,true,1,234,true);
        }
        return show;
    }

    bool InReservoir(Snapshot frame)
    {
        if(!Lake.Below(Me.At))return LakeHands(frame);
        var v=frame.People.Lake;
        if(!Me.Alive || v==null)return true;
        if(v.Iria.Active && V.DistanceSquared(Me.At,Lake.Pool)<22*22)
        {
            StrikeHUD(v,Lake.Warning(v.Iria),2);return true;
        }
        for(int i=0;i<2;i++)
            if(v.Wing(i).Moving && V.DistanceSquared(Me.At,Lake.Cup(i))<17*17)
            {
                StrikeHUD(v,Lake.Answer(i,v.Wing(i)),i);return true;
            }
        LakeHands(frame);
        WaterNote(v,frame.You.Data);
        return true;
    }

    void WaterNote(LakeView view,Character d)
    {
        Basin place=Lake.RoomAt(Me.At);
        bool west=view.Water.West>0,east=view.Water.East>0;
        bool both=west && east;
        var water=view.Water;
        string map=Keys.Label(Button.Map);
        string advice=place switch
        {
            Basin.Shaft=>"Die Tropfen führen zum Garten.",
            Basin.Hidden=>d.Memories.Contains(Lake.Fold)?"Auf der Flosse steht ein Name.":"Hinter dem Vorhang raschelt Papier.",
            Basin.Garden=>water.Chime==0?"Rechts um das Wasser oder zur Glocke.":"Die Stufen in der Mitte tragen dich.",
            Basin.Vault when water.Returned>0=>"Hinter dem Buntglas geht es zur Mühle.",
            Basin.Vault=>"Das Seil weckt den Glockenkarpfen.",
            Basin.Overflow=>"Das kleine Rad dreht sich rückwärts.",
            Basin.Lotus when !west=>"Erst nach außen, dann nach innen.",
            Basin.Porcelain when !east=>"Bleib in der offenen Scherbe.",
            _=>both?"Das Tor im Norden ist offen.":west?"Rechts wartet die Porzellanschale.":
                east?"Links wartet die Lilienschale.":"Die zwei Schalen öffnen das Tor."
        };
        bool pair=place is Basin.Landing or Basin.Gallery or Basin.Lotus or Basin.Porcelain;
        using var dock=Dock(new(24,641));
        Box(new(24,566,361,75),Fade(ink,.852f),border);
        if(pair)
        {
            Diamond(new(44,588),6,west?mint:muted);
            if(!west)Diamond(new(44,588),4,ink);
            LabelAt("Lilie",58,588,17,west?mint:pale,true);
            Diamond(new(135,588),6,east?mint:muted);
            if(!east)Diamond(new(135,588),4,ink);
            LabelAt("Porzellan",149,588,17,east?mint:pale,true);
        }
        else LabelAt("Der hängende See",42,588,17,pale,true);
        LabelAt(map+"   Karte",369,588,15,muted,false,-1,98);
        LabelAt(advice,42,617,16,white,false,0,326);
    }
}

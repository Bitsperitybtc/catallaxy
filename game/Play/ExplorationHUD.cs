using Godot;
using System;
using System.Linq;
using static System.MathF;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Overlay
{
    readonly Footpath directions=new();
    void ServiceEffects(Snapshot frame)
    {
        var p=frame.You;
        labels.Clear();
        if(p.EscortEnd>Now && p.Escort is int lead && Sim.Live(lead,out var guide))
            FollowGuide(guide);
        foreach(var offer in frame.People.Offers)
        {
            if(offer.Kind==Service.Guide && p.EscortEnd>Now && p.Escort==offer.Owner)continue;
            if(offer.Kind>=Service.Hunt){TrailSigns(offer);continue;}
            if(offer.Kind is >=Service.Camp and <=Service.Distract)
            {FieldSigns(frame,offer);continue;}
            if(offer.Kind is Service.Chorus or Service.Track or Service.Scout or Service.Wind)
            {CommunityArt(frame,offer);continue;}
            if(!OnScreen(offer.At) && (offer.Kind!=Service.Span || !OnScreen(offer.Goal)))continue;
            var point=Point(offer.At,3.8f);
            var col=offer.Kind==Service.Portal?aqua:gold;
            string name=Catalog.Get((Kind)((int)offer.Kind/3)).Travel[(int)offer.Kind%3].Name;
            if(offer.Kind==Service.Portal)
            {
                float remaining=(offer.End-Now)/60f;
                var mid=Point(offer.At,1.95f)+Vector2.Up*Game.Zoom*1.21f;
                float r=Game.Zoom*1.25f;
                Light(mid,2*r,Fade(col,.72f));
                DrawCircle(mid,r,Fade(ink,.35f));
                for(int j=0;j<21;j++)
                {
                    var spark=mid+Vector2.FromAngle(Tau*j*.3819f+Now*.008f)*(r*(.13f+.829f*j/21));
                    Diamond(spark,j%4==0?4:1.75f,Fade(pale,.51f+.45f*Sin(.05f*Now+j)));
                }
                Line(mid-new Vector2(r,.0f),Point(offer.At-new V(1,0),.26f),Fade(col,.74f),2.1f);
                Line(mid+new Vector2(r,.0f),Point(offer.At+new V(1,0),.26f),Fade(col,.74f),2.1f);
                CircleScript(offer.At,1.1f,col,Now*.022f,false);
                for(int j=0;j<3;j++)
                {
                    float rot=Now*.026f+j*Tau/3;
                    DrawArc(mid,r,rot,rot+1.79f,20,aqua,3,true);
                    DrawArc(mid,r*.86f,-rot,-rot+1.59f,20,pale,1.66f,true);
                }
                Diamond(mid,8,aqua);
                point.Y=mid.Y-r-24;
                name+="    "+Ceiling(remaining)+" s";
            }
            else if(offer.Kind==Service.Span)
            {
                // The chain and boards are physical meshes. Keep the centre
                // of the deck clear for people walking in either direction.
                if(!offer.Near(Me.At) || Me.Rooted>Now)continue;
                point=Point((offer.At+offer.Goal)/2,2.38f);
                name+="   ·   "+Ceiling((offer.End-Now)/60f)+" s";
            }
            else
            {
                CircleScript(offer.At,1.71f,col,Now*.022f,true);
                point.Y-=19;
            }
            if(point.X>74 && point.X<1366 && point.Y>20 && point.Y<776)
                TextAt(name,point,16,col,true,1,270,true);
        }
        if(p.RouteEnd>Now)
        {
            V next=directions.Toward(Me.At,p.Route);
            for(int j=1;j<=5 && V.DistanceSquared(next,Me.At)>.15f;j++)
            {
                var place=V.Lerp(Me.At,Battle.Limit(Me.At,next,8),j/6f);
                var dir=Battle.Normal(next-Me.At,Me.Face);var tip=Point(place,.12f);
                if(p.Quarry>=0)
                {
                    if(V.Distance(Me.At,next)>1.95f)
                        Paw(tip+Offset(Battle.Side(dir))*(j%2==0?.21f:-.21f),.61f,laurel,Offset(dir).Angle()+PI/2);
                    continue;
                }
                for(int s=-1;s<=1;s+=2)Line(tip,tip+Offset((-dir+Battle.Side(dir)*s)*.29f),gold,2.4f);
            }
        }
    }

    void FollowGuide(Unit guide)
    {
        if(Now<=0 || Me.InCombat(Now))return;
        V toward=Battle.Normal(guide.At-Me.At,Me.Face),side=Battle.Side(toward);
        bool running=Me.TravelBoost>1.1f;
        Color shine=running?pale:gold;
        int n=Config.Reduced?2:4;
        for(int i=0;i<n;i++)
        {
            float t=(Now/89f+i/(float)n)%1;
            var at=V.Lerp(Me.At,guide.At,t);
            if(!OnScreen(at) || V.DistanceSquared(Me.At,at)<1 || V.DistanceSquared(guide.At,at)<1)continue;
            var leg=Point(at,.127f);
            var col=Fade(shine,Sin(t*PI)*.91f);
            for(int s=-1;s<=1;s+=2)
            {
                var back=leg+Offset((-toward+side*s)*.21f);
                Line(leg,back,Fade(ink,col.A*.84f),4.6f);
                Line(leg,back,col,2.1f);
            }
            if(running)Light(leg,12,Fade(gold,col.A*.35f));
        }
    }

    void WorldHUD(Snapshot frame)
    {
        statusCount=0;
        Companions(frame);
        if(Game.InMatch){WarHUD(frame);if(Pad.Panel==Layer.Map)DrawMap(frame);Conversation(frame);return;}
        var p=frame.You;
        var d=p.Data;
        using(Dock(new(24,22)))
        {
            Box(new(24,22,316,84),Fade(ink,.91f),border);
            int writing=frame.People.SavingSince;
            bool pending=writing>0;
            Diamond(new(42,43),pending?7:4,pending?mint:gold);
            if(pending)Diamond(new(42,43),3,ink);
            LabelAt(Province.Name(Me.At),55,43,21,pale,true,0,266);
            if(pending && Now-writing>27)
                LabelAt("Spielstand wird gesichert …",41,73,15,mint,false,0,202);
            else LabelAt(d.Sheeted?$"{d.Name}   ·   Base {Sheet.Base(d.Experience)}   ·   Job {Sheet.Job(d.Experience)}":$"{d.Name}   ·   Stufe {d.Level}",41,73,16,muted,false,0,213);
            LabelAt($"{d.Experience} EP",318,73,15,gold,false,-1);
            int start=Progress.Steps[d.Level-1];
            if(d.Sheeted)
            {
                Meter(new(41,87,277,3),Sheet.BaseProgress(d.Experience),mint);
                Meter(new(41,94,277,3),Sheet.JobProgress(d.Experience),gold);
            }
            else Meter(new(41,90,277,5),d.Level<8?(d.Experience-start)/(float)(Progress.Steps[d.Level]-start):1,mint);
            if(Pad.Panel==Layer.Game)BagShortcut(d.Bag);
        }
        if(Pad.Panel==Layer.Game)
        {
            using(Dock(new(1411,22)))
            {
                Shield(new(1019,22,391,79));
                Btn(1019,22,126,36,Keys.Label(Button.Map)+"   Karte",()=>Game.WorldButton(Button.Map));
                Btn(1152,22,134,36,Keys.Label(Button.Social)+"   Gruppe",()=>Game.WorldButton(Button.Social));
                Btn(1293,22,117,36,Keys.Label(Button.Use)+"   Nähe",Game.Interact);
                Btn(1019,65,126,36,Keys.Label(Button.Match)+"   Gefechte",()=>Game.WorldButton(Button.Match),false,15);
                Btn(1152,65,134,36,Keys.Label(Button.Guide)+"   Bestiarium",()=>Game.WorldButton(Button.Guide),false,15);
                Btn(1293,65,117,36,"Esc   Menü",()=>Game.Open(Layer.Menu),false,15);
            }
            if(frame.People.Banner is {Length:>0} banner && V.DistanceSquared(Me.At,Landscape.Council)<182)
            {
                var flag=Landscape.Council+V.UnitX*2.38f;
                var point=Point(flag,5.51f)-Vector2.Down*23;
                if(point.X>129 && point.X<1311 && Point(flag,.1f).Y>92 && point.Y<545)
                {
                    if(point.Y<143)
                    {
                        point.Y=54;
                        point.X=Math.Clamp(point.X,475,936);
                    }
                    Box(new(point.X-114,point.Y-21,228,42),Fade(ink,.867f),border);
                    GuildMark(banner,point+Vector2.Left*93);
                    TextAt(banner,point+Vector2.Right*16,17,pale,true,1,178);
                }
            }
            if(Me.Split)StatusLine("Breitschliff   ·   "+(d.Sharpened-Now)/60+" s",mint);
            if(d.VeilUntil>Now)StatusLine("Schleier   ·   "+(d.VeilUntil-Now)/60+" s",lilac);
            if(p.Shelter>0)StatusLine("Schildrast   ·   Stillhalten",mint);
            if(p.Casting!=null)
            {
                var stage=p.Casting;
                Box(new(556,583,328,65),ink,gold);
                LabelAt(Me.Kit!.Travel[(int)stage.Kind%3].Name,720,603,18,pale,true,1);
                Meter(new(583,625,274,6),(Now-stage.Started)/(float)Math.Max(1,p.ChannelEnd-stage.Started),aqua);
            }
            if(!Me.Alive)
            {
                using var death=PanelZoom();
                Framed(new(497,319,446,140));
                LabelAt("Gefallen   ·   "+(Sim.At(Me.Slayer)?.Name??"Wilde Kreatur"),720,354,23,pale,true,1,388);
                Btn(543,388,354,44,Keys.Label(Button.Use)+"   ·   Wiedereinstieg wählen",Game.Use,true);
            }
            else if(frame.People.Offers.Any(o=>!o.Triggered && o.Near(Me.At)) || p.Inviter>=0 && p.Until>Now)
                TextAt(Keys.Label(Button.Use)+"   ·   Angebot prüfen",new(720,InfoHeight),18,pale,false,1,440,true);
        }
        if(Pad.Panel==Layer.Game && !InReservoir(frame))
        {
            if(Province.Zone(Me.At)==Region.Foundry)Below(frame);
            else if(Me.At.Y>462)Courts(frame);
            else if(!Sounding(frame))Directions(frame);
            Compass(frame);
        }
        if(Pad.Panel==Layer.Game)FindRibbon(frame);
        TrailWatch(frame);
        if(Pad.Panel==Layer.War)MatchLobby(frame);
        if(Pad.Panel==Layer.Results && frame.People.Report is MatchReport result)Results(result);
        if(Pad.Panel==Layer.Dialog)Interaction(frame);
        if(Pad.Panel==Layer.Social)Party(frame);
        if(Pad.Panel==Layer.Guild)GuildPanel(frame);
        Conversation(frame);
        if(Pad.Panel==Layer.Map)DrawMap(frame);
        if(Pad.Panel==Layer.Guide)Guide(frame);
    }
    void Interaction(Snapshot view)
    {
        if(Game.Conversation is {} h && Game.Land?.Occupied==h){HouseDialog(view,h);return;}
        using var panel=PanelZoom();
        var p=view.You;
        Framed(new(414,151,612,493));
        LabelAt(Game.OpenServices?Me.Kind==Kind.Fenna?"Eine Spur aufnehmen":"Wegstein wählen":"In deiner Nähe",452,194,25,pale,true);
        Btn(878,173,110,40,"Schließen",()=>{if(Game.Inspecting!=0)Game.Send(new(Verb.Decline));
            Game.OpenServices=false;Game.Inspecting=0;Game.Open(Layer.Game);});
        if(Game.OpenServices)
        {
            if(Me.Kind==Kind.Fenna){AnimalPicker(p);return;}
            int y=239;
            foreach(var place in Province.Places)
            {
                if(!p.Data.Visited.Contains(place.Id) || !Province.StoneEnabled(place.Id))continue;
                Btn(453,y,536,47,place.Name+"    ·    "+Province.Name(place.Region),
                    ()=>Game.Send(new(Verb.Service,(int)place.Id,Game.serviceIndex)),false,18);
                y+=57;
            }
            return;
        }
        if(Game.Inspecting!=0 && p.Preview==Game.Inspecting)
        {
            var id=Game.Inspecting;
            if(Province.Arrival(id,out var stop)){TravelPrompt(stop);return;}
            var offer=view.People.Offers.FirstOrDefault(x=>x.Id==id);
            if(offer==null && id!=-1)
            {
                LabelAt("Das Angebot ist abgelaufen.",720,360,18,muted,false,1);return;
            }
            string title=offer==null?"Rückkehranker":Catalog.Get((Kind)((int)offer.Kind/3)).Travel[(int)offer.Kind%3].Name;
            LabelAt(title,720,270,24,gold,true,1);
            LabelAt(offer==null?"Zurück zum gesetzten Anker":Realm.Describe(offer),720,319,18,white,false,1,539);
            var destination=offer?.Destination(Me.At)??p.ReturnTo;
            if(offer==null || offer.Travel)
            {
                LabelAt(Province.Name(destination)+$"    ·    {destination.X:0} / {destination.Y:0}",720,359,16,mint,false,1);
                var a=new Vector2(585,410);var b=new Vector2(855,410);
                Line(a,b,border);Diamond(a,8,gold);Diamond(b,12,aqua);
                LabelAt("Hier",a.X,441,16,muted,false,1);
                LabelAt($"{V.Distance(Me.At,destination):0} m",b.X,441,16,muted,false,1);
            }
            else if(offer.Kind==Service.Sharpen)
                LabelAt("Ohne zweiten Gegner bleibt es bei 70 %. Über V aufhebbar.",720,399,16,muted,false,1,528);
            LabelAt((offer?.Name??"Eigener Anker")+"   ·   noch "+Math.Max(0,((offer?.End??p.AnchorEnd)-Now)/60)+" s",720,485,17,muted,false,1);
            if(offer!=null && offer.Kind>=Service.Hunt && TrailPrompt(p,offer))return;
            if(offer?.Kind==Service.Chorus)
            {
                for(int i=-1;i<3;i++)
                {
                    int part=i;
                    string option=i<0?"Nur sitzen":new[]{"Melodie","Gegenstimme","Bass"}[i];
                    Btn(451+(i+1)*137,381,128,55,option,()=>{
                        Game.Send(new(Verb.Accept,id,part));Game.Inspecting=0;
                    },true,16);
                }
                Btn(451,540,245,53,"Ablehnen",()=>{Game.Send(new(Verb.Decline));Game.Inspecting=0;});
                Btn(722,540,267,53,Config.SilentChoir?"Chor wieder hören":"Lokal stummschalten",()=>{
                    Config.SilentChoir=!Config.SilentChoir;Config.Save();
                },Config.SilentChoir,17);
                return;
            }
            if(offer?.Kind==Service.Veil)
                LabelAt(p.Data.Sharpened>Now?"Ersetzt den Breitschliff. Drücke V zum Aufheben.":"Langsamer gehen. Im Kampf ruht die Wirkung.",720,397,16,muted,false,1,527);
            if(offer?.Kind==Service.Sharpen && p.Data.VeilUntil>Now)
                LabelAt("Ersetzt den Schleier",720,440,16,gold,false,1);
            if(offer?.Kind==Service.Anchor && p.AnchorEnd>Now)
                LabelAt("Ersetzt den bisherigen Anker",720,411,17,gold,false,1);
            if(offer?.Kind==Service.Camp)
                LabelAt(p.Tent!=0?"Ersetzt dein bisheriges Feldlager":"Der normale Wegstein bleibt verfügbar.",720,397,16,muted,false,1,527);
            if(offer?.Kind is Service.Guide or Service.Wind && (p.EscortEnd>Now || p.Wind!=0 || p.Data.BrewUntil>Now))
                LabelAt("Ersetzt die bisherige Tempohilfe",720,413,17,gold,false,1);
            if(offer?.Kind is Service.Route or Service.Exit && p.RouteEnd>Now)
                LabelAt("Ersetzt den bisherigen Wegweiser",720,454,16,gold,false,1);
            if(offer?.Kind is Service.Track or Service.Scout && p.RouteHelp!=0)
                LabelAt("Ersetzt die bisherige Spur",720,413,17,gold,false,1);
            Btn(451,540,248,53,"Ablehnen",()=>{Game.Send(new(Verb.Decline));Game.Inspecting=0;});
            Btn(728,540,260,53,offer==null || offer.Travel?"Mitreisen":"Annehmen",()=>{
                Game.Send(new(Verb.Accept,id));Game.Inspecting=0;
            },true,18);return;
        }

        var choices=new System.Collections.Generic.List<(string caption,Action run,bool primary)>();
        void Add(string caption,Action run,bool primary=false)=>choices.Add((caption,run,primary));
        var self=view.People.Players.First(x=>x.Id==Me.Id);
        FurnaceMenu(view,Add);
        if(!Me.Alive && Province.Zone(Me.At)==Region.Foundry && view.People.Furnace?.Phase!=BellPhase.Wipe)
            Add("In der Gießerei wieder aufstehen",()=>Game.Send(new(Verb.Respawn)));
        if(!Me.Alive && Lake.Below(Me.At))
            Add(Me.At.Y<Lake.Sill.Y?"Vor dem Gewölbe aufstehen":"Am Schrägschacht aufstehen",()=>Game.Send(new(Verb.Respawn)),true);
        else if(!Me.Alive && Province.Zone(Me.At)!=Region.Foundry)
            Add("Zurück nach "+Province.Place(p.Data.Home).Name,()=>Game.Send(new(Verb.Respawn)));
        if(Me.Alive && p.Inviter>=0 && p.Until>Now && Sim.At(p.Inviter) is Unit invite)
        {
            Add(invite.Name+"   ·   Gruppe beitreten",()=>Game.Send(new(Verb.Accept,-2,p.Inviter)),true);
            Add("Einladung ablehnen",()=>Game.Send(new(Verb.Decline)));
        }
        if(self.Choir!=0)
            Add("Den Abendchor verlassen",()=>Game.Send(new(Verb.Voices,Index:-2)));
        if(Me.Alive && p.AnchorEnd>Now && Province.Zone(Me.At)==Region.Town)
            Add("Rückkehranker prüfen",()=>Game.Inspect(-1));
        foreach(var offer in view.People.Offers.Where(x=>x.Near(Me.At)).OrderBy(o=>V.DistanceSquared(Me.At,o.At)))
        {
            if(offer.Triggered || offer.Kind==Service.Camp && p.Tent==offer.Id)continue;
            if(offer.Kind==Service.Revive?offer.Target!=Me.Id || Me.Alive:!Me.Alive)continue;
            var skill=Catalog.Get((Kind)((int)offer.Kind/3)).Travel[(int)offer.Kind%3];
            Add($"{offer.Name}   ·   {skill.Name}   ·   {(offer.End-Now)/60} s",()=>Game.Inspect(offer.Id),true);
        }
        if(!Me.Alive && !Lake.Below(Me.At))
        {
            if(p.Tent!=0 && view.People.Offers.FirstOrDefault(x=>x.Id==p.Tent) is Offer tent &&
                Province.Zone(Me.At) is not (Region.Foundry or Region.Keep))
                Add($"Feldlager von {tent.Name}   ·   einmal   ·   {(tent.End-Now)/60} s",()=>Game.Send(new(Verb.Respawn,tent.Id,2)),true);
            foreach(var place in Province.Places)
                if(Realm.CanBless(p.Data,place.Id,Now) && place.Id!=p.Data.Home)
                    Add("Reisesegen   ·   "+place.Name,()=>Game.Send(new(Verb.Respawn,(int)place.Id,1)));
        }
        else if(Me.Alive)
        {
            Places(view,Add);
            if(p.Data.Blessing>Now)Add("Reisesegen lösen",()=>Game.Send(new(Verb.DropEffect,Index:5)));
            if(p.AnchorEnd>Now)Add("Rückkehranker lösen",()=>Game.Send(new(Verb.DropEffect,Index:6)));
            if(p.Tent!=0)Add("Am Feldlager abmelden",()=>Game.Send(new(Verb.DropEffect,Index:1)));
            if(Me.Split || p.Data.VeilUntil>Now)Add(p.Data.VeilUntil>Now?"Schleier lösen":"Breitschliff aufheben",()=>Game.Send(new(Verb.DropEffect,Index:2)));
            if(p.RouteHelp!=0 || p.Wind!=0 || p.RouteEnd>Now || p.EscortEnd>Now || p.Data.BrewUntil>Now)
                Add("Reiseeffekte aufheben",()=>Game.Send(new(Verb.DropEffect,Index:3)));
            if(p.Shelter!=0)Add("Schildrast verlassen",()=>Game.Send(new(Verb.DropEffect,Index:4)));
            if(Province.Refuge(Me.At) && !Me.InCombat(Now))
            {
                for(int i=1;i<=2;i++)
                {
                    int slot=i;
                    if(!Mastery.CanStudy(p.Data,i))continue;
                    string prefix=Mastery.Missing(p.Data,i)?"Lernen":"Auffrischen";
                    Add(prefix+"   ·   "+Me.Kit!.Travel[i].Name,
                        ()=>Game.Send(new(Verb.Learn,Index:slot)),Mastery.Missing(p.Data,i));
                }
            }
        }
        Pages(choices.Count,7,454,987,586);
        int row=0;
        foreach(var c in choices.Skip(leaf*7).Take(7))
            Btn(454,236+row++*49,533,42,c.caption,c.run,c.primary,17);
        if(row==0)LabelAt("Kein Angebot in Reichweite",720,385,20,muted,false,1);
    }
    void Party(Snapshot view)
    {
        using var panel=PanelZoom();
        Framed(new(375,115,690,569));
        LabelAt("Gemeinsam unterwegs",414,164,25,pale,true);
        Btn(741,143,146,40,"Gilde",()=>{ResetPage();Game.Open(Layer.Guild);});
        Btn(900,143,128,40,"Schließen",()=>Game.Open(Layer.Game));
        int group=view.People.Players.First(x=>x.Id==Me.Id).Group;
        int row=0;
        var people=view.People.Players.Where(x=>x.Id!=Me.Id && !x.Bot && Sim.Actors[x.Id].Side==Me.Side)
            .OrderBy(x=>V.DistanceSquared(Me.At,Sim.Actors[x.Id].At)).ToArray();
        Pages(people.Length,4,410,1011,414);
        foreach(var p in people.Skip(leaf*4).Take(4))
        {
            var u=Sim.Actors[p.Id];
            int y=212+row++*47;
            var dist=V.Distance(u.At,Me.At);
            LabelAt($"{u.Name}   ·   {u.Kind}   ·   {dist:0} m",414,y+19,17,white,false,0,384);
            if(group>=0 && group==p.Group)LabelAt("Gruppe",974,y+19,16,mint,false,-1);
            else Btn(824,y,187,38,"Einladen",()=>Game.Send(new(Verb.Invite,p.Id)),false,16,dist>17);
        }
        if(row==0)LabelAt("Hier ist gerade niemand in der Nähe.",720,345,20,muted,false,1);
        bool company=Sim.At(view.You.Helper) is {Hidden:false};
        Btn(410,467,220,43,company?"Allein weitergehen":"Begleitung rufen",()=>Game.Send(new(Verb.Helper,Index:-1)),company,16,!Province.Refuge(Me.At));
        if(company && Sim.At(view.You.Helper) is Unit follower)
        {
            LabelAt(follower.Name+"   ·   "+follower.Hp+" LP",652,487,17,mint);
            for(int i=0;i<3;i++)
            {
                int slot=i;
                Btn(410+i*201,523,195,40,follower.Kit!.Travel[i].Name,()=>Game.Send(new(Verb.Helper,Index:slot)),false,16);
            }
        }
        else LabelAt("Ein Begleiter hilft dir auf der Reise.",652,487,16,muted);
        LabelAt("Enter    Chat      ·      Tab    Kanal wechseln      ·      "+Keys.Label(Button.Ping)+"    Signal geben",412,656,15,muted);
        Btn(410,589,323,45,"Platztausch erlauben",()=>Game.Send(new(Verb.Partner)),Me.Partner);
        if(group>=0)Btn(748,589,271,45,"Gruppe verlassen",()=>Game.Send(new(Verb.Leave)));
    }

    void DrawMap(Snapshot view)
    {
        using var panel=PanelZoom();
        if(Lake.Below(Me.At) && mapTab==0 && view.People.Lake is {} water)
        {DrawLakeMap(view,water);return;}
        if(InVale){DrawBellvale(view);return;}
        if(mapTab==3)mapTab=0;
        Framed(new(160,128,1120,525));
        var area=Province.Zone(Me.At);
        LabelAt(area is Region.Foundry or Region.Keep?Province.Name(area):"Provinz",199,172,26,pale,true);
        Btn(1102,152,138,39,"Schließen",()=>Game.Open(Layer.Game));
        if(ChronicleTab(view))return;
        if(area==Region.Foundry){FurnaceMap(view);Cartouche(view);return;}
        if(area==Region.Keep){if(Me.At.Y>462 || view.People.Arena?.Mode==WarMode.Siege)CourtMap(view);else PracticeMap(view);Cartouche(view);return;}
        Vector2 At(V x)=>Plot(x);
        ProvincialMap();
        int j=0;
        foreach(var pt in Province.Places)
        {
            if(!Province.StoneEnabled(pt.Id))continue;
            bool found=view.You.Data.Visited.Contains(pt.Id);
            var a=At(pt.At);
            float x=pt.Id switch {Stone.Town=>269,Stone.Shrine=>460,_=>a.X};
            var b=new Vector2(x,j++%2==0?232:539);
            Line(a,b,Fade(muted,.5f));
            Diamond(a,found?10:6,found?mint:muted);
            float length=Length(pt.Name,16,true);
            Box(new(b.X-length/2-9,b.Y-14,length+18,28),Fade(ink,.89f),Fade(border,.46f));
            TextAt(pt.Name,b,16,found?pale:muted,true,1,162,true);
        }
        foreach(var spot in Province.Sites.Where(x=>view.You.Data.Memories.Contains(Province.Memory(x.Id)) ||
            (x.Id is Site.MoonGate or Site.GladeGate) && view.You.Data.Memories.Contains("Hirschpfad")))
        {
            if(!Chart.SamePage(Me.At,spot.At))continue;
            var pt=At(spot.At);Diamond(pt,8,pale);Diamond(pt,4,aqua);
            if(pt.DistanceTo(Cursor)<19)TextAt(spot.Name,pt+Vector2.Up*31,17,pale,true,1,259,true);
        }
        ProvincialSymbols(view);
        ForestRoad();
        Cartouche(view);
    }
}

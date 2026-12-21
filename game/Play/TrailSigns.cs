using System;
using System.Linq;
using static System.MathF;
using Catallaxy.World;
using Godot;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Overlay
{
    void AnimalPicker(Personal p)
    {
        int count=0;
        foreach(var animal in Species.All.Keys)
        {
            if(!Realm.Trackable(animal) || !p.Data.Bestiary.TryGetValue(animal,out var page) || page.Seen<=0)continue;
            int x=451+count%2*276,y=235+count/2*61;
            Btn(x,y,262,52,Catalog.Name(animal),()=>Game.Send(new(Verb.Service,(int)animal,0)),false,17);
            count++;
        }
        if(count==0)
        {
            LabelAt("Du hast noch keine Tiere entdeckt",720,327,20,gold,true,1);
            LabelAt("Auf der anderen Seite der Brücke spielen Bachotter.",720,384,18,pale,false,1,527);
        }
        LabelAt("Wähle die Art. Die frischeste freie Spur in der Nähe zählt.",720,573,17,muted,false,1,533);
    }

    bool TrailPrompt(Personal p,Offer o)
    {
        void Yes(int choice=0,Loadout sheet=default)
        {Game.Send(new(Verb.Accept,o.Id,choice,Build:sheet));Game.Inspecting=0;}
        void No(){Game.Send(new(Verb.Decline));Game.Inspecting=0;}
        void Explain(string text,int y=389)=>LabelAt(text,720,y,17,muted,false,1,524);
        switch(o.Kind)
        {
            case Service.Hunt:
                Explain($"{Province.Name(Province.Zone(o.Goal))}   ·   etwa {V.Distance(Me.At,o.Goal):0} m");
                Explain(p.RouteEnd>Now?"Ersetzt den bisherigen Wegweiser.":"Die Fährte endet, wenn die Jagd beginnt.",425);
                break;
            case Service.Lure:
                Explain("Ein einzelnes Tier greift die Jägerin an.",373);
                Explain("Ein Schritt in die Rufbahn kann den Ruf abbrechen.",420);
                break;
            case Service.Study:
                Explain("Die Bewegung läuft gefahrlos hier im Lager ab.",372);
                Explain("Mit ein paar Schritten weg vom Lager ausblenden.",419);
                break;
            case Service.Explore:
                Explain((o.Goal.X<Me.At.X?"Westen":"Osten")+$"   ·   {V.Distance(Me.At,o.Goal):0} m bis zum Abzweig");
                Explain("Versteckte Tiere bleiben verborgen. Keine Einträge im Feldbuch.",423);
                break;
            case Service.Brew:
                Explain("Nur auf Wegen oder ohne Abzug in Furt und Geröll.",370);
                Explain(p.Data.VeilUntil>Now?"Ruhend, solange du schleichst.":p.Data.BrewUntil>Now || p.Wind!=0 || p.EscortEnd>Now?
                    "Ersetzt deine bisherige Tempohilfe.":"Über das Reisemenü jederzeit außerhalb des Kampfes aufhebbar.",416);
                Btn(451,540,146,53,"Ablehnen",No,false,16);
                Btn(606,540,179,53,"Weg   +15 %",()=>Yes(),true,17);
                Btn(794,540,195,53,"Sicherer Tritt",()=>Yes(1),true,17);
                return true;
            case Service.Rebuild:
                var pages=p.Data.Pages;
                if(pages.Count==0)
                {
                    Explain("Du hast noch kein früheres Talentblatt.",376);
                    Explain("Wechsle am Wegstein mit "+Keys.Label(Button.Book)+" die Ausbildung, um sie zu merken.",422);
                }
                else for(int i=0;i<pages.Count;i++)
                {
                    var sheet=pages[i];
                    Btn(451,346+i*43,538,37,FieldNotes.Summary(Me.Kind,sheet),()=>Yes(sheet:sheet),true,16);
                }
                Btn(451,540,538,53,"Ablehnen",No);
                return true;
        }
        return false;
    }

    void TrailSigns(Offer o)
    {
        if(!OnScreen(o.At,200))return;
        float age=Now-o.Started;
        var col=o.Kind<Service.Brew?laurel:copper;
        string label=Catalog.Get((Kind)((int)o.Kind/3)).Travel[(int)o.Kind%3].Name;
        if(o.Kind==Service.Hunt)
        {
            var dir=Battle.Normal(o.Goal-o.At,V.UnitX);
            for(int i=1;i<=5;i++)
            {
                V q=o.At+dir*(i*.5f)+Battle.Side(dir)*(i%2==0?.21f:-.21f);
                Paw(Point(q,.12f),.65f,Fade(col,.62f+.34f*Sin(.065f*age-i*.76f)),Offset(dir).Angle()+PI/2);
            }
            label+="   ·   "+Catalog.Name(o.Animal);
        }
        if(o.Kind==Service.Lure)
        {
            if(Sim.Live(o.Target,out var prey) && Sim.Sight(Me,prey))
            {
                var a=Point(prey.At,.09f);
                var b=Point(o.Goal,.05f);
                Vector2 diff=(b-a).Normalized();
                float t=age%48/48;
                if(o.Triggered)DrawArc(Point(o.At,.76f),Game.Zoom*(1+t*4),-.49f+diff.Angle()+PI,.49f+diff.Angle()+PI,21,Fade(col,.74f*(1-t)),2,true);
                for(int i=0;i<4;i++)Paw(a.Lerp(b,(i+t)/4),.49f,Fade(col,.82f),diff.Angle()+PI*.5f);
            }
            if(o.Triggered)return;
        }
        if(o.Kind==Service.Study)
        {
            Disc(o.At,1.43f,col,.042f);
            if(!o.Triggered)
            {
                var point=Point(o.At+new V(-1,.11f),1.46f+.11f*Sin(.046f*age));
                DrawArc(point,13,0,Tau,22,col,2,true);
                Paw(point,.73f,laurel);
                Line(point+new Vector2(9,9),point+new Vector2(19,19),gold,4);
            }
            else return;
        }
        if(o.Kind==Service.Brew)
        {
            var pos=Point(ToolSpot(o),.38f);
            Light(pos,Game.Zoom*(1.243f+.21f*Sin(age*.19f)),Fade(copper,.87f));
            for(int j=0;j<4;j++)
            {
                float t=(age+j*24)%96/96;
                var smoke=Point(ToolSpot(o)+new V(Sin(age*.052f+j)*(.118f+t*.36f),0),1.018f+t*.99f);
                DrawCircle(smoke,Game.Zoom*(.053f+t*.116f),Fade(pale,.68f*(1-t)));
            }
        }
        if(o.Kind==Service.Rebuild)
        {
            var pt=Point(ToolSpot(o),1.5f+.09f*Sin(.077f*age));
            Wheel(pt,10,.041f*age,gold);
            for(int i=0;i<4;i++)
            {
                float t=(.027f*age+i*.25f)%1;
                Diamond(pt+new Vector2(Sin(781*i+2)*t*28,t*15-t*(1-t)*69),2.64f*(1-t),pale);
            }
        }
        if(o.Kind==Service.Explore)
        {
            var pt=Point(ToolSpot(o),1.08f);
            Light(pt,Game.Zoom*.72f,Fade(aqua,.68f));
            if(o.Triggered)
            {
                float t=(Now-o.Activated)/(float)Realm.ScoutFlight;
                if(t<1 && t>=0)Line(pt,Point(DroneAt(o,t),DroneHeight(t)),Fade(aqua,.39f),1.27f);
                return;
            }
        }
        FieldTag(o.Kind>=Service.Brew?ToolSpot(o):o.At,label,col);
    }
    internal static V ToolSpot(Offer o)=>o.At+(o.Kind switch {
        Service.Brew=>new V(-1.1f,.88f),Service.Rebuild=>new V(.97f,-1.03f),_=>new V(1.11f,1.08f)});
    internal static V DroneAt(Offer o,float t)=>V.Lerp(ToolSpot(o),o.Goal,Mathf.SmoothStep(0,1,t))+
        V.UnitY*Sin(t*Tau)*.81f;
    internal static float DroneHeight(float t)=>1.4f+Sin(PI*t)*2.1f;
}

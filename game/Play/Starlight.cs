using Godot;
using System;
using System.Linq;
using static System.MathF;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class Landscape
{
    // These are shy, non-combat animals. Their path and observation range
    // are functions of the authoritative sky clock on both ends.
    Node3D? constellation;
    readonly Critter[] wildSheep=new Critter[3];
    readonly Unit[] flock=new Unit[3];
    void ObserveStars(V here,int time)
    {
        bool close=here.X is >839 and <933 && Distinctions.Mist(time);
        if(constellation==null)
        {
            if(!close)return;
            constellation=new();world.AddChild(constellation);
            for(int i=0;i<3;i++)
            {
                wildSheep[i]=new(constellation,Kind.Ram);
                flock[i]=new(i,Kind.Ram,1,Distinctions.Star(i,time),default);
            }
        }
        bool reset=!constellation.Visible;
        constellation.Visible=close;
        if(!close)return;
        for(int i=0;i<3;i++)
        {
            var ram=flock[i];
            ram.At=Distinctions.Star(i,time);
            ram.Face=Battle.Normal(Distinctions.Star(i,time+9)-ram.At,V.UnitX);
            wildSheep[i].Pose(ram,time,0,reset);
        }
    }
}

internal partial class Overlay
{
    bool badges;
    internal void Goals(){BrowsingBag=false;badges=true;}
    void Records(Character d,Snapshot scene)
    {
        var title=Distinctions.Title(d.Title);
        bool paired=scene.People.Players.Any(x=>x.Id==scene.You.Helper || x.Id==Me.Id && x.Group>=0);
        LabelAt(paired?"Unter H kannst du die Gruppe oder deine Begleitung verlassen.":
            "Allein unterwegs   ·   Du kannst alle drei Prüfungen beliebig oft wiederholen.",197,182,17,muted);
        for(int i=1;i<=3;i++)
        {
            var feat=(Feat)i;
            float y=211+(i-1)*142;
            bool won=d.Best(feat)>0;
            Box(new(194,y,1050,128),Fade(slate,.52f),won?gold:border);
            var col=won?gold:muted;
            DrawArc(new(252,y+61),32,0,Tau,36,Fade(col,.53f),1.2f,true);
            var p=new Vector2(252,y+61);
            if(feat==Feat.Mason)
            {
                for(int j=-1;j<=1;j+=2)Line(p+new Vector2(13*j,16),p+new Vector2(13*j,-8),col,6);
                DrawArc(p+Vector2.Up*7,13,PI,Tau,20,col,6,true);
                Diamond(p,5,col);
            }
            else if(feat==Feat.Trail)
            {
                for(int j=-1;j<=1;j++)
                {
                    var q=p+new Vector2(14*j,j==0?-12:8);
                    if(j!=0)Line(q,p+Vector2.Up*12,col,1);
                    Diamond(q,7,col);
                }
            }
            else
            {
                DrawArc(p,13,PI,Tau,20,col,3,true);
                for(int j=-1;j<=1;j+=2)Line(p+new Vector2(13*j,0),p+new Vector2(17*j,10),col,3);
                Line(p+new Vector2(-17,10),p+new Vector2(17,10),col,3);
                Diamond(p+Vector2.Down*15,4,col);
            }
            LabelAt(Distinctions.Goal(feat),314,y+28,21,pale,true);
            string hint=feat switch {
                Feat.Mason=>"Fünf Steinhüter nacheinander besiegen, ohne von ihnen getroffen zu werden.",
                Feat.Trail=>"Bei Nebel am versteinerten Ei lauschen. Drei Sterne am Nordhang finden.",
                _=>"Den Glockengießer besiegen, ohne auf glühendem Boden zu verbrennen."
            };
            string status=feat switch {
                Feat.Mason=>$"{d.Streak} / 5",
                Feat.Trail=>d.StarBegin>0?d.Stars()+" / 3":Distinctions.Mist(Now)?"Nebel":$"Nebel in {Province.UntilFog(Now)} s",
                _=>"Gießerei"
            };
            LabelAt(hint,314,y+61,17,white,false,0,677);
            LabelAt(status+"    ·    "+d.Success(feat),314,y+97,17,won?mint:muted);
            LabelAt(won?"Titel tragen":"Titel",1115,y+29,15,muted,false,1);
            Btn(1018,y+50,194,44,Distinctions.Title(feat),
                ()=>Game.Send(new(Verb.Title,Index:(int)feat)),d.Title==feat,17,!won);
        }
        LabelAt(title!=""?"Aktiver Titel    ·    "+title:"Du trägst gerade keinen Titel.",198,670,18,mint);
        Btn(1020,649,223,40,"Titel ablegen",()=>Game.Send(new(Verb.Title)),false,16,title=="");
    }

    void StarSigns(Snapshot scene)
    {
        var d=scene.You.Data;
        if(!Distinctions.Mist(Now) || Me.At.X is <839 or >933)return;
        if(d.StarBegin>0)
            StatusLine($"Sternenherde   ·   {d.Stars()} / 3    {Distinctions.Duration(Now-d.StarBegin)}",mint);
        V prior=Province.Stop(Site.Quarry).At;
        for(int i=0;i<3;i++)
        {
            var goal=Distinctions.Star(i,Now);
            bool found=(d.Constellation&(1<<i))!=0;
            bool first=(d.Constellation&((1<<i)-1))==((1<<i)-1);
            if(d.StarBegin>0 && !found && first)
                for(int j=0;j<17;j++)
                {
                    float t=(j+.004f*(Now%250))/17f;
                    var drop=Point(V.Lerp(prior,goal,t)+V.UnitY*Sin(t*Tau)*.44f,.13f+.19f*Sin(t*PI));
                    Diamond(drop,1.67f+.81f*Sin(Now*.091f+j),aqua);
                }
            prior=goal;
            if(!OnScreen(goal,150))continue;
            var center=Point(goal,3.54f+.17f*Sin(Now*.067f+i));
            Light(center,52,Fade(gold,.93f));Diamond(center,7,found?mint:gold);
            Line(center-Vector2.Down*14,center+Vector2.Down*14,pale,1.26f);
            Line(center-Vector2.Right*12,center+Vector2.Right*12,pale,1.26f);
            if(Config.Reduced)continue;
            for(int j=0;j<14;j++)
            {
                float t=((Now+17*j)%121)/121f;
                float angle=j*2.7f+t;
                V q=goal+new V(Cos(angle),Sin(angle))*1.13f;
                Diamond(Point(q,.2f+2.48f*t),3*Sin(PI*t),aqua);
            }
        }
    }
}

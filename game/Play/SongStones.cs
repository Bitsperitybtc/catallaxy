using System;
using Catallaxy.World;
using Godot;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Playfield
{
    bool MountainKey(CloudView? recital)
    {
        if(Riding){Send(new(Verb.Resonate,recital!.Id,4));return true;}
        if(!Hero.Alive || Hero.InCombat(Time) || !CloudSong.Ridge(Hero.At))return false;
        int n=recital?.Notes??0;
        if(!CloudSong.Nearby(Hero.At,Math.Min(2,n)) || recital?.Playing(Hero.Id)==true ||
            n==3 && Time>=recital!.Launch)return false;
        Send(new(Verb.Resonate,recital?.Id??0,n));return true;
    }
}

internal partial class Overlay
{
    void Ride(CloudView song)
    {
        bool depart=song.Flying(Now);
        string label=depart?"Über dem Tal":"Das Wolkenlied";
        string info=depart?"Grauwacht    ·    Rückkehr in ":"Abflug in ";
        info+=Ceiling(((depart?song.End:song.Launch)-Now)/60f)+" s";
        Box(new(34,665,320,101),Fade(ink,.882f),border);
        TextAt(label,new(64,694),23,pale,true);
        TextAt(info,new(64,731),17,mint);
        Btn(1192,712,203,47,Keys.Label(Button.Use)+"    Absteigen",Game.Use);
        if(Config.Reduced || !depart)return;
        float t=Sin(PI*(Now-song.Launch)/CloudSong.Ride);
        for(int i=0;i<43;i++)
        {
            float step=(Now+i*37)%86/86f;
            float dx=Sin(i*57.4f);
            var point=new Vector2(740+dx*781+Sin(i*11.11f+step*4)*35,801-834*step);
            float alpha=t*Sin(step*PI)*.81f;
            if(Abs(point.X-720)<275 && Abs(point.Y-405)<170)alpha*=.2f;
            Light(point,11,Fade(aqua,alpha));
            Diamond(point,i%4==0?4:2,Fade(pale,alpha));
        }
    }

    bool Sounding(Snapshot frame)
    {
        if(!Me.Alive || Me.InCombat(Now) || !CloudSong.Ridge(Me.At))return false;
        var song=frame.People.Whale;
        int n=song?.Notes??0;
        bool active=n is 1 or 2;
        var at=CloudSong.Stones[Math.Min(n,2)];
        float distance=V.Distance(at,Me.At);
        if(distance>34)return false;
        bool near=CloudSong.Nearby(Me.At,Math.Min(n,2));
        if(n==3 && song!.Flying(Now))return false;
        bool channel=song?.Playing(Me.Id)==true;
        float progress=channel?(float)(Now-song!.Started)/(song.Due-song.Started):0;
        for(int k=0;k<3;k++)
        {
            var point=CloudSong.Stones[k];
            if(!OnScreen(point))continue;
            var col=k<n?mint:k==n?gold:muted;
            if(k>n)continue;
            CircleScript(point,k==n?2.16f:1.75f,col,(k+1)*1.27f+Now*.008f,false);
            var mark=Point(point-new V(0,1.52f),2.79f);
            Light(mark,Game.Zoom*.89f,Fade(col,.74f));Diamond(mark,k==n?9:5,col);
            if(k==n || n==3 && k==2)
            {
                if(n!=3)TextAt(CloudSong.Note(k),mark+Vector2.Up*23,17,pale,true,1,132,true);
                for(int i=0;i<(Config.Reduced?6:22);i++)
                {
                    float age=(Now+i*23)%82/82f,a=i*2.39f+.482f*age;
                    var spark=Point(point+new V(Cos(a),Sin(a))*1.89f,(.85f+.79f*progress)*age);
                    Diamond(spark,i%4==0?3.8f:1.85f,Fade(col,Sin(age*PI)));
                }
            }
        }
        int phase=CloudSong.Phase(Now);
        bool lee=CloudSong.Shelter(Me.At);
        if(active)
        {
            foreach(var basin in CloudSong.Hollows)
                if(OnScreen(basin))
                {
                    Disc(basin,2.44f,mint,.121f,1.74f);
                    TextAt("Windschutz",Point(basin+new V(0,2.92f),.1f),16,pale,false,1,154,true);
                }
            WindTrail(phase);
        }
        bool launch=n==3;
        float t=phase>274?1:1-Math.Clamp((phase-1)/138f,0,1);
        bool storm=CloudSong.Force(Now)>0;
        var action=launch?"Aufsteigen":channel?"Stille halten":near?"Klang spielen":"Zum Klangstein";
        if(active && !near)action=storm?lee?"Geschützt":"Böe   ·   Windschutz suchen":phase<80?"Windstille   ·   Weiter":"Böe zieht auf";
        string right=launch?"Abflug in "+Ceiling((song!.Launch-Now)/60f)+" s":n+" / 3";
        string left=launch?"Der Wolkenwal":"Das Wolkenlied";
        Box(new(36,543,349,112),Fade(ink,.912f),border);
        LabelAt(left,57,571,20,pale,true);
        LabelAt(right,364,571,17,gold,false,-1);
        if(near && !channel)Btn(55,597,304,42,Keys.Label(Button.Use)+"    "+action,Game.Use,true);
        else
        {
            LabelAt(action,57,607,17,storm && !lee?gold:mint,false,0,231);
            if(!channel)LabelAt(Ceiling(distance)+" m",361,607,16,pale,false,-1);
            float v=channel?progress:launch?(song!.Launch-Now)/(float)CloudSong.Boarding:
                active?storm?(274-phase)/135f:t:Math.Clamp(1-distance/27,0,1);
            Meter(new(57,631,304,6),v,channel || !storm?mint:gold);
        }
        if(!near)
        {
            var direction=Point(at)-Point(Me.At);
            float gap=Min(direction.Length()*.76f,147);
            if(gap>50)
            {
                var end=Point(Me.At)+direction.Normalized()*gap;
                var dir=direction.Normalized();
                Line(end,end-dir.Rotated(.6f)*12,gold,2.63f);Line(end,end-dir.Rotated(-.6f)*12,gold,2.63f);
                for(int j=0;j<3;j++)Diamond(end-dir*(15+11*j),2.66f,gold);
            }
        }
        return true;
    }
    void WindTrail(int phase)
    {
        float amount=CloudSong.Force(Now);
        if(amount<=0 && phase<81)return;
        int gusts=Config.Reduced?23:104;
        for(int i=0;i<gusts;i++)
        {
            float step=(Now+73*i)%66/66f;
            float x=1022+9.3f*Sin(i*35.1f)-step*47;
            var at=new V(x,-4.927f+8.23f*Sin(i*27.912f)+.52f*Cos(x*.748f));
            if(!CloudSong.Valley(at) || CloudSong.Shelter(at) || !OnScreen(at))continue;
            float alpha=Sin(PI*step)*(.34f+.64f*amount);
            var a=Point(at,.4f+.36f*Cos(i));
            var b=a+new Vector2(19+68*amount,-2.14f);
            Line(a,b,Fade(white,alpha*.67f),1.25f);
            if(i%4==0)Diamond(a,3.8f,Fade(pale,alpha));
        }
    }
}

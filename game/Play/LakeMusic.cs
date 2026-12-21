#nullable enable
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Catallaxy.World;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal sealed partial class Song
{
    // D, A, G. The two workshop knocks heard by the press and the glass
    // tubes at the headwater acquire their low partials below the rock.
    enum WaterSound { Bed, Bow, Counterpoint, Down, Steps, Leaf, Shell, Answer, Miss, Pour, Gate, Call, Furrow, Rush, Out, Return, Gills, Resolve, Mill }
    static readonly Lazy<Task<Dictionary<WaterSound,float[]>>> musicBox=new(()=>Task.Run(WriteWater));
    static Dictionary<WaterSound,float[]> WriteWater()
    {
        Dictionary<WaterSound,float[]> takes=[];
        var dice=new Random(601272);
        float[] Take(WaterSound name,float seconds)=>takes[name]=new float[(int)Round(Rate*seconds)];

        void Ring(float[] a,float start,float baseNote,float gain,float duration,float copper=.5f)
        {
            // A cast rim and a thin crack. The strike, sustained fifth and
            // after-beat have different attacks and different decay rates.
            float hz=Pitch((int)baseNote);
            float[] ratios=[.5f,.995f,1,1.4955f,1.993f,2.426f,2.998f,4.093f,5.167f,6.794f];
            float[] weights=[.344f,.271f,.72f,.195f,.483f,.136f,.218f,.191f,.167f,.063f];
            for(int j=0;j<ratios.Length;j++)
            {
                float k=j<5?weights[j]:weights[j]*copper;
                float omega=Tau*hz*ratios[j]/Rate;
                float damping=(4.745f+.267f*j*j)/duration;
                int length=(int)(Min(duration,7.912f/damping)*Rate);
                int offset=(int)(start*Rate);
                for(int i=0;i<length;i++)
                {
                    float t=i/(float)Rate;
                    float end=Min(1,(length-i)*.0009f);
                    float envelope=Min(1,t*(j<2?25:474))*Exp(-t*damping)*end;
                    a[(i+offset)%a.Length]+=gain*envelope*k*Sin(omega*i);
                }
            }
        }
        void Hull(float[] a,float when,float hz,float span,float gain)
        {
            int length=(int)(span*Rate);
            float phase=0;
            for(int i=0;i<length;i++)
            {
                float t=i/(float)Rate;
                phase+=Tau*hz*(1+.553f*Exp(-t*24))/Rate;
                a[((int)(when*Rate)+i)%a.Length]+=gain*Min(1,t*280)*Exp(-5*t/span)*(Sin(phase)+.239f*Sin(phase*1.516f));
            }
        }
        void Foam(float[] a,float start,float seconds,float gain,float power,bool rise=false)
        {
            float ripple=0,wind=0,mud=0,air=0,v=0;
            int n=(int)(seconds*Rate),offset=(int)(start*Rate);
            for(int i=0;i<n;i++)
            {
                float x=(float)i/n;
                float s=rise?1-x:x;
                float t=x*seconds,r=2*dice.NextSingle()-1;
                float swell=.757f+.19f*Sin(29*t)+.104f*Cos(71*t);
                wind+=.097f*(r-wind);ripple+=.026f*(r-ripple);
                air+=(.27f+.32f*(1-s))*(r-air);mud+=.006f*(r-mud);
                v+=Tau*(1173+473*sinus(t)+1226*s)/Rate;
                float splash=power*(.81f*(air-wind)+.16f*Sin(v)*wind)+1.08f*(wind-ripple)+1.29f*(ripple-mud);
                float e=Min(1,s*24)*Min(1,(1-s)*6)*Exp(-3.14f*s)*swell;
                a[(i+offset)%a.Length]+=gain*splash*e;
            }
            static float sinus(float t)=>Sin(32.148f*t+3.61f*Cos(47.134f*t));
        }

        // Two twelve-bar parts line up sample-for-sample, also after
        // reconnecting. The upper one enters when the great bell swings.
        float[] bow=Take(WaterSound.Bow,36),counter=Take(WaterSound.Counterpoint,36);
        int[] root=[38,46,41,36,38,34,41,36,43,38,36,38];
        int[] descant=[74,81,79,76,77,69,72,76,74,81,84,86,83,79,77,74];
        for(int bar=0;bar<12;bar++)
        {
            float at=bar*3;
            int n=root[bar];
            Pluck(bow,at,Pitch(n),3.49f,.107f,3);
            Pluck(bow,at+.076f,Pitch(n+7),2.921f,.049f,3);
            if(bar%4!=3)
            {
                int m=descant[(bar*3)%descant.Length];
                Pluck(bow,at+.507f,Pitch(m-12),.947f,.049f,1);
                Pluck(bow,at+1.522f,Pitch(m-5),1.389f,.035f,1);
                Pluck(bow,at+2.142f,Pitch(n+31),1.886f,.036f,2);
            }
            if(bar%4==0)Ring(bow,at+.131f,74+bar%3,.117f,3.98f);
            for(int hit=0;hit<6;hit++)
            {
                int j=hit%3;
                float beat=at+hit*.5f;
                int note=n+(j==0?0:j==1?7:12);
                Pluck(counter,beat,Pitch(note),.671f,.093f,0);
                Pluck(counter,beat+.247f,Pitch(descant[(bar*3+hit)%descant.Length]),1.047f,.056f,1);
                Hull(counter,beat,j==0?64:127,j==0?.684f:.311f,j==0?.198f:.064f);
            }
        }
        var bed=Take(WaterSound.Bed,11.63f);
        float breath=0,bloom=0,drone=0;
        for(int i=0;i<bed.Length;i++)
        {
            float grain=2*dice.NextSingle()-1;
            float theta=Tau*i/bed.Length;
            breath+=.054f*(grain-breath);bloom+=.006f*(grain-bloom);drone+=.0012f*(grain-drone);
            bed[i]=(.286f*breath+1.261f*bloom+.887f*drone)*(.733f+.147f*Sin(theta*7));
        }
        for(int i=0;i<51;i++)
        {
            float start=dice.NextSingle()*11.57f;
            float pitch=Pitch(76+dice.Next(14));
            Pluck(bed,start,pitch,.163f,.046f,0);
            Pluck(bed,start+.17f,pitch*.991f,.319f,.017f,0);
        }

        var down=Take(WaterSound.Down,2.33f);
        Foam(down,.126f,1.541f,.717f,.24f);
        Ring(down,.025f,50,.244f,2.21f);Ring(down,.483f,62,.129f,1.82f);
        var steps=Take(WaterSound.Steps,2.31f);
        for(int i=0;i<9;i++)
        {
            int note=new[]{62,69,67,74,69,72,76,81,79}[i];
            Pluck(steps,.048f+i*.133f,Pitch(note),1.18f,.161f,2);
            Foam(steps,.093f+i*.129f,.267f,.331f,.66f);
        }
        var leaf=Take(WaterSound.Leaf,1.864f);Ring(leaf,.018f,62,.413f,1.843f,.19f);Hull(leaf,0,124,.39f,.342f);
        var china=Take(WaterSound.Shell,1.754f);Ring(china,.011f,69,.31f,1.666f,1.011f);Ring(china,.039f,81,.131f,.51f);
        var good=Take(WaterSound.Answer,1.634f);Ring(good,.014f,79,.32f,1.49f);Pluck(good,.16f,Pitch(86),1.19f,.15f,0);
        var dry=Take(WaterSound.Miss,1.219f);Hull(dry,.03f,212,.643f,.279f);Hull(dry,.145f,136,.733f,.316f);
        Foam(dry,.014f,.931f,.41f,.59f);
        var flow=Take(WaterSound.Pour,2.501f);
        Foam(flow,.019f,1.728f,.51f,.56f,true);
        Ring(flow,0,74,.273f,2.19f);Ring(flow,.161f,81,.219f,2.1f);Ring(flow,.422f,79,.246f,2.015f);
        var door=Take(WaterSound.Gate,1.989f);Hull(door,.027f,63,1.384f,.461f);Foam(door,0,1.475f,.72f,.117f);
        for(int i=0;i<6;i++)Hull(door,.214f*i,107,.291f,.172f);
        Ring(door,.894f,55,.247f,1.017f);

        var bell=Take(WaterSound.Call,4.67f);
        Ring(bell,.051f,50,.434f,4.6f,1.143f);Ring(bell,.21f,57,.173f,3.77f);
        Hull(bell,0,55,.763f,.29f);Foam(bell,.384f,1.967f,.416f,.218f,true);
        var cut=Take(WaterSound.Furrow,1.63f);
        Foam(cut,.02f,1.584f,.39f,.27f,true);Ring(cut,.01f,69,.233f,1.576f);
        var rush=Take(WaterSound.Rush,1.199f);
        Hull(rush,0,81,.932f,.481f);Foam(rush,0,1.167f,1.102f,.823f);
        var flood=Take(WaterSound.Out,2.382f);
        Ring(flood,.063f,62,.287f,2.179f);Foam(flood,.307f,1.769f,.584f,.5f,true);
        var ebb=Take(WaterSound.Return,2.945f);
        Foam(ebb,0,1.418f,.767f,.51f);Ring(ebb,.054f,69,.261f,2.262f,1);Hull(ebb,.019f,79,1.24f,.411f);
        Foam(ebb,.89f,1.76f,.582f,.267f,true);
        var gills=Take(WaterSound.Gills,2.591f);
        Ring(gills,.043f,67,.378f,2.4f);Ring(gills,.112f,79,.25f,1.631f);
        Foam(gills,.036f,1.26f,.737f,.53f);
        var last=Take(WaterSound.Resolve,5.13f);
        var mill=Take(WaterSound.Mill,3.657f);
        for(int i=0;i<3;i++)
        {
            int note=i==0?50:i==1?57:55;
            float at=i*.467f;
            Ring(last,at+.018f,note,.298f,4.053f);
            Ring(last,at+.216f,note+12,.187f,3.152f,.349f);
            Ring(mill,at+.118f,note+12,.227f,2.391f,.352f);
            Pluck(mill,at+.097f,Pitch(note+24),1.481f,.119f,2);
        }
        Pluck(last,1.529f,Pitch(86),3.169f,.164f,1);
        // First reflection from the near pillar, then from the far wall.
        foreach(var (id,track) in takes)
        {
            if(id==WaterSound.Bed)continue;
            for(int i=0;i<track.Length;i++)
            {
                if(i>2181)track[i]+=.193f*track[i-2181];
                if(i>4717)track[i]+=.109f*track[i-4717];
                if(i>8637)track[i]+=.057f*track[i-8637];
                track[i]=Tanh(track[i]);
            }
        }
        return takes;
    }

    readonly Dictionary<WaterSound,AudioStreamWav> pipes=[];
    readonly List<AudioStreamPlayer2D> knocks=[];
    AudioStreamPlayer? deep,secret,upper;
    float depthMix,fightMix;
    int waterBeat;
    bool below,remembered;
    long journey;
    void CloseWater(bool dispose)
    {
        foreach(var voice in knocks)
        {
            voice.Stop();
            if(dispose)voice.Stream=null;
        }
        deep?.Stop();secret?.Stop();upper?.Stop();
        depthMix=fightMix=0;below=false;
        if(!dispose)return;
        if(deep!=null)deep.Stream=null;
        if(secret!=null)secret.Stream=null;
        if(upper!=null)upper.Stream=null;
        foreach(var wave in pipes.Values)wave.Dispose();
        pipes.Clear();
    }
    void HearWater(Unit hero,int now)
    {
        bool under=Lake.Below(hero.At);
        if(!under && !below && depthMix<=0)
        {
            if(hero.At.Y is > -180 and < -49 && Abs(hero.At.X)<40)_=musicBox.Value;
            return;
        }
        var config=world.Config;
        var state=world.View?.People.Lake;
        var battle=state?.Iria??default;
        bool fighting=under && battle.Active && V.DistanceSquared(hero.At,Lake.Pool)<22*22;
        bool arrived=under && (!below || journey!=state?.Water.Id);
        bool wheel=below && !under && V.DistanceSquared(hero.At,Lake.MillBank)<9;
        var themes=musicBox.Value;
        if(!themes.IsCompleted)return;
        if(arrived)journey=state?.Water.Id??0;
        below=under;
        var data=themes.GetAwaiter().GetResult();
        AudioStreamWav Read(WaterSound voice)
        {
            if(!pipes.TryGetValue(voice,out var clip))
                pipes[voice]=clip=Clip(data[voice],voice<=WaterSound.Counterpoint);
            return clip;
        }
        deep??=Voice(Read(WaterSound.Bed));
        secret??=Voice(Read(WaterSound.Bow));
        upper??=Voice(Read(WaterSound.Counterpoint));
        depthMix=Mathf.MoveToward(depthMix,under?1:0,.009f);
        fightMix=Mathf.MoveToward(fightMix,fighting?1:0,.023f);
        Gain(deep,depthMix*config.Ambience*.62f,now);
        Gain(secret,depthMix*config.Music*.669f,now);
        Gain(upper,depthMix*fightMix*config.Music*.73f,now);

        void Listen(WaterSound name,V point,float size,float range=32)
        {
            var gap=point-hero.At;
            float loud=size*(1-Mathf.SmoothStep(9,range,gap.Length()))*config.Sound;
            if(loud<.001f)return;
            var slot=knocks.Find(s=>!s.Playing);
            if(slot==null)
            {
                if(knocks.Count>=9)return;
                slot=new AudioStreamPlayer2D{MaxDistance=5000,Attenuation=1,PanningStrength=1.27f};
                world.AddChild(slot);knocks.Add(slot);
            }
            slot.Stream=Read(name);
            slot.Position=new(720+Math.Clamp(gap.X*38,-552,552),405+Math.Clamp(gap.Y*19,-271,271));
            slot.VolumeDb=Mathf.LinearToDb(loud);
            slot.Play();
            if(Options.Has("--cues"))GD.Print($"WATER_SOUND {now} {name} {loud:F3}");
        }
        if(wheel)Listen(WaterSound.Mill,Lake.MillBank,.668f);
        if(!under || state==null)return;
        if(arrived || now<waterBeat)
        {
            waterBeat=now-1;
            remembered=world.View?.You.Data.Memories.Contains(Lake.Fold)==true;
            Listen(WaterSound.Down,hero.At,.644f);
        }
        bool Crossed(int tick)=>tick>0 && tick>waterBeat && tick<=now && now-tick<13;
        if(now==waterBeat)return;
        var w=state.Water;
        if(Crossed(w.Chime))Listen(WaterSound.Steps,Lake.Chime,.767f);
        if(!remembered && world.View?.You.Data.Memories.Contains(Lake.Fold)==true)
        {
            Listen(WaterSound.Answer,Lake.Nest,.457f);
            remembered=true;
        }
        for(int i=0;i<2;i++)
        {
            var b=state.Wing(i);var at=Lake.Cup(i);
            if(Crossed(b.Begin))Listen(b.Beat==1?WaterSound.Answer:i==0?WaterSound.Leaf:WaterSound.Shell,at,.756f);
            if(Crossed(b.Missed))Listen(WaterSound.Miss,at,.691f);
            if(Crossed(state.Filled(i)))Listen(WaterSound.Pour,at,.741f);
        }
        int gate=w.Opened(LakeWay.Gallery);
        if(gate>0 && Crossed(gate-51))Listen(WaterSound.Gate,Lake.Sill,.668f,59);
        if(Crossed(battle.Since))
        {
            WaterSound? note=battle.Phase switch
            {
                Tide.Fin=>battle.Turn==0?WaterSound.Call:WaterSound.Furrow,
                Tide.Dive=>WaterSound.Rush,Tide.Flood=>WaterSound.Out,Tide.Ebb=>WaterSound.Return,
                Tide.Gills=>WaterSound.Gills,Tide.Clear=>WaterSound.Resolve,Tide.Lost=>WaterSound.Miss,
                _=>null
            };
            if(note.HasValue)Listen(note.Value,Lake.Pool,.706f);
        }
        waterBeat=now;
    }
}

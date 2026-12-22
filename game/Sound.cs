using Godot;
using System;
using static System.MathF;

namespace Catallaxy;

// Short, locally synthesized effects. Voices overlap, even on multi-target hits.
public sealed class Sound
{
    const int Rate=24000;
    readonly AudioStreamWav[] clips = new AudioStreamWav[Enum.GetValues<Cue>().Length];
    readonly AudioStreamPlayer[] voices=new AudioStreamPlayer[20];
    readonly float[] levels=new float[8];
    readonly int[] windups=new int[20];
    float distance=1;
    int next,front,signals;
    public void Background(bool urgent)
    {
        float gain=Mathf.MoveToward(distance,urgent?.30f:1,urgent?.19f:.04f);
        if(gain==distance)return;
        distance=gain;
        for(int i=0;i<8;i++)
            if(voices[i].Playing)voices[i].VolumeDb=-13+Mathf.LinearToDb(Max(levels[i]*distance,.00001f));
    }

    public Sound(Node parent)
    {
        foreach(var cue in Enum.GetValues<Cue>()) clips[(int)cue]=Make(cue);
        for(int i=0;i<voices.Length;i++)
        {
            voices[i]=new AudioStreamPlayer {VolumeDb=-13};
            parent.AddChild(voices[i]);
        }
    }

    public void Stop()
    {
        foreach(var voice in voices){voice.Stop();voice.Stream=null;}
    }
    public void CancelWindup(int person)
    {
        for(int i=0;i<voices.Length;i++)
            if(windups[i]==person+1){voices[i].Stop();windups[i]=0;}
    }
    public void Play(Cue cue,float gain=1f,bool priority=false,int caster=-1)
    {
        // Keep personal contacts and objective signals audible when a large
        // area cast produces many responses on the same simulation step.
        int index=cue is >=Cue.Timber and <=Cue.Hold?16+(signals++&3):priority?8+(front++&7):next++&7;
        windups[index]=caster+1;
        var voice=voices[index];
        if(index<8){levels[index]=gain;gain*=distance;}
        voice.VolumeDb=-13+Mathf.LinearToDb(Mathf.Max(gain,.00001f));
        voice.Stream=clips[(int)cue];
        voice.Play();
    }

    // Offline reference for measuring whether a real mixed recording
    // contains each contact at the frame where it happened.
    internal static void ExportCues(string folder)
    {
        System.IO.Directory.CreateDirectory(folder);
        foreach(var cue in Enum.GetValues<Cue>())
        {
            using var wave=Make(cue);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,$"{cue}.{Rate}.s16le"),wave.Data);
        }
        GD.Print($"CUES_OK rate={Rate} count={Enum.GetValues<Cue>().Length}");
    }

    static AudioStreamWav Make(Cue cue)
    {
        float duration=cue switch{
            Cue.Nectar=>.966f,Cue.Sneeze=>.68f,Cue.Trot=>1.054f,Cue.Basket=>.64f,Cue.Rattle=>.87f,Cue.Snapper=>.48f,
            Cue.Stitch=>.19f,Cue.Hurl=>.3f,Cue.Ricochet=>.5f,Cue.Lodge=>.24f,Cue.Homing=>.34f,Cue.Barb=>.32f,Cue.Nightfall=>1.5f,Cue.Riposte=>.62f,Cue.Pilfer=>.5f,Cue.Venom=>.56f,Cue.Inferno=>1.1f,Cue.Thunder=>1.25f,Cue.Suction=>1.2f,Cue.Icebound=>.9f,Cue.Shards=>.7f,Cue.Kickoff=>.3f,Cue.Execute=>1.5f,Cue.Phase=>.42f,Cue.Knot=>.52f,Cue.Rip=>.4f,Cue.Critical=>.46f,Cue.Moonset=>1.2f,
            Cue.Ignite=>.36f,Cue.Blast=>.9f,Cue.Geyser=>.85f,Cue.Quake=>.8f,Cue.Whirl=>.62f,
            Cue.Overture=>1.35f,Cue.Comet=>2f,Cue.Shield=>.62f,Cue.Mote=>.19f,
            Cue.Satchel=>.718f,Cue.Pearl=>1.307f,Cue.Clink=>.486f,
            Cue.Bobber=>.668f,Cue.Harpoon=>.5f,
            Cue.Lintel=>.878f,Cue.PathChime=>1.217f,
            Cue.Wingbeats=>.764f,
            Cue.Baton=>.136f,Cue.Breath=>.239f,Cue.Choir=>.496f,Cue.Magnolia=>.614f,Cue.Chandelier=>.718f,
            Cue.Bronze=>.772f,Cue.Peal=>.56f,Cue.Overtone=>.38f,Cue.Measure=>.31f,Cue.Answer=>.271f,
            Cue.ChoirBass=>.97f,Cue.StrikeBell=>.36f,Cue.Vow=>.41f,Cue.Cantor=>.388f,Cue.Antiphon=>.46f,
            Cue.Pilgrim=>.339f,Cue.Benediction=>.55f,Cue.Rest=>.53f,Cue.Release=>.56f,Cue.Discord=>.45f,
            Cue.Quartz=>.27f,Cue.Stylus=>.44f,Cue.Prism=>.49f,Cue.Rain=>.29f,Cue.Reserve=>.39f,Cue.Echo=>.32f,
            Cue.String=>.54f,Cue.Spool=>.47f,Cue.Gemlock=>.53f,Cue.Gather=>.45f,Cue.Glass=>.61f,Cue.Descent=>.44f,
            Cue.Tide=>.81f,Cue.Helix=>.43f,Cue.Dome=>1.03f,Cue.Breaking=>.369f,Cue.Rift=>.43f,
            Cue.Pin=>.32f,Cue.Cross=>.6f,Cue.Vault=>.44f,Cue.Vane=>.76f,Cue.Flock=>.49f,
            Cue.Sweep=>.21f,Cue.Reap=>.239f,Cue.Upstroke=>.33f,Cue.Pierce=>.28f,
            Cue.Rebound=>.415f,Cue.Windlass=>.31f,Cue.Inlay=>.41f,Cue.Uphold=>.48f,Cue.Backlash=>.364f,
            Cue.Riven=>.88f,Cue.Splinter=>.76f,Cue.Banner=>.64f,Cue.Fetters=>.71f,Cue.Brace=>.32f,Cue.Strafe=>.23f,
            Cue.Loose=>.38f,Cue.Loop=>.34f,Cue.Bearing=>.28f,Cue.Bird=>.63f,
            Cue.Cables=>.786f,Cue.Fracture=>.34f,Cue.Clasp=>.26f,Cue.RuneRise=>.81f,Cue.RuneFall=>1.15f,Cue.Draw=>.754f,
            Cue.FirstBell=>.614f,Cue.Plate=>.41f,Cue.Veil=>.52f,Cue.Signal=>.53f,
            Cue.Timber=>.52f,Cue.Breach=>1.51f,Cue.Pulley=>.46f,Cue.Beacon=>.837f,
            Cue.Summons=>1.46f,Cue.Coda or Cue.Hold=>3.16f,
            Cue.Twin=>.74f,Cue.Whistle=>.52f,Cue.Rotor=>.88f,Cue.Blowoff=>.713f,Cue.Barrage=>.85f,Cue.Ebony=>.74f,Cue.Fold or Cue.Buckler=>.41f,Cue.Toll=>1.62f,Cue.Smith=>.934f,Cue.Hiss or Cue.Turn=>.53f,Cue.Lullaby=>1.15f,Cue.Horn or Cue.Stone=>.68f,Cue.Avalanche=>.94f,Cue.Cadence=>1.01f,Cue.Gale or Cue.Chime=>.71f,Cue.Win=>1.35f,Cue.Cast or Cue.Awaken or Cue.Parry=>.55f,Cue.Slam=>.36f,_=>.23f};
        int total=(int)(Rate*duration);
        var samples=new byte[total*2];
        var random=new Random(24);
        float noise=0,breeze=0,rumble=0;
        for(int i=0;i<total;i++)
        {
            float t=(float)i/Rate, u=t/duration;
            noise=.68f*noise+.32f*(2*random.NextSingle()-1);
            rumble+=.05f*(noise-rumble);
            float Tone(float hz,float rate=0)=>Sin(Tau*t*(hz+t*rate/2));
            float Bell(float start,float hz)
            {
                float s=t-start;
                return s<0?0:Sin(Tau*s*hz)*Exp(-6*s)*Min(1,s*100);
            }
            float Lock(float first,float pitch)
            {
                float s=t-first;
                return s<0?0:Min(1,s*610)*Exp(-29*s)*(.48f*Sin(Tau*pitch*s)+.29f*Sin(Tau*pitch*2.39f*s)+1.3f*noise);
            }
            // The hum, prime and minor third decay at different rates.
            float Bronze(float start,float pitch)
            {
                float s=t-start;
                if(s<=0)return 0;
                float phi=Tau*s*pitch;
                return Min(1,s*840)*(.35f*Sin(phi*.5f)*Exp(-3*s)+.47f*Sin(phi)*Exp(-4*s)+
                    .19f*Sin(phi*1.188f)*Exp(-7*s)+.26f*Sin(phi*1.499f)*Exp(-8*s)+
                    .21f*Sin(phi*2.013f)*Exp(-8*s)+.13f*Sin(phi*3.017f)*Exp(-18*s));
            }
            float Pipe(float start,float pitch,float slide=0)
            {
                float s=t-start;if(s<=0)return 0;
                float phase=Tau*s*(pitch+slide*s*.5f)+.14f*Sin(35*s);
                return Min(1,s*23)*(.55f*Sin(phase)+.201f*Sin(2*phase)+.12f*Sin(3*phase)+
                    .11f*Sin(5*phase)+.033f*Sin(9*phase)+noise*.142f)*Exp(-1.3f*s);
            }
            float Flutter()
            {
                float whoosh=Max(0,Sin(t*Tau*5.34f));
                float echo=Max(0,Sin((t-.089f)*Tau*6.28f))*Min(1,t*9);
                float ripple=whoosh*whoosh+.694f*echo*echo;
                breeze+=.115f*(noise-breeze);
                float rush=breeze*1.263f+.421f*(noise-breeze);
                float harmonic=Sin(Tau*(t*826-102*t*t)+.517f*Sin(t*Tau*5.34f));
                return ripple*(rush+.043f*harmonic);
            }
            float sample=cue switch {
                Cue.Satchel=>.32f*Lock(.018f,341)+.26f*Bell(.029f,986)+.33f*Bell(.078f,1479)+.314f*Bell(.125f,1966)+
                    .261f*noise*Exp(-7*t),
                Cue.Pearl=>.33f*Lock(0,346)+.28f*Bell(.012f,1175)+.28f*Bell(.077f,1760)+.33f*Bell(.167f,1568)+
                    .245f*Bell(.181f,3133)+.443f*Bronze(.302f,784)+.153f*Pipe(.271f,1174,14),
                Cue.Clink=>.58f*Lock(.026f,179)+.41f*Lock(.076f,308)+.267f*Bell(.087f,1232),
                Cue.Lintel=>.621f*Lock(.015f,177)+.171f*Lock(.106f,271)+.246f*Bell(.091f,1174.66f)+
                    .133f*Bell(.106f,1179.19f)+.106f*Bell(.198f,1758.21f),
                // Nyra: thread through cloth, a snapping knot, torn silk
                Cue.Hurl=>(1.5f*noise*Sin(PI*u)+.16f*Tone(620,900)*Sin(PI*u))*(.6f+.4f*Sin(Tau*t*31)),
                Cue.Ricochet=>.75f*Lock(0,392)+.34f*Bell(.001f,2217)+.25f*Bell(.004f,3520)+.2f*Tone(2900,-1900)*Exp(-9*t),
                Cue.Lodge=>.95f*Lock(0,171)+.42f*Lock(.012f,520)+.18f*Sin(Tau*t*(410+30*Sin(t*190)))*Exp(-17*t),
                Cue.Homing=>1.3f*noise*u*u*(1-u)*4+.22f*Tone(320,2300)*Sin(PI*u)+.4f*Lock(.23f,640),
                // The thread whirs out, the dome falls like a lid, steel answers steel
                Cue.Barb=>1.2f*noise*u*(1-u)*4*(.5f+.5f*Sin(Tau*t*(46+90*u)))+.3f*Tone(520,2600)*Exp(-7*t)+.5f*Lock(.004f,430),
                Cue.Nightfall=>.8f*Tone(52,-14)*Exp(-2.4f*t)+3f*rumble*Sin(PI*Sqrt(u))+.22f*Bronze(.05f,146.8f)+.16f*Bronze(.09f,174.6f)+.7f*noise*Exp(-4*t)*u,
                Cue.Riposte=>.8f*Bell(.001f,1244)+.5f*Bell(.004f,2489)+.7f*Lock(.0f,320)+1.5f*noise*Exp(-16*t)+(t>.11f?1.3f*noise*Exp(-24*(t-.11f)):0),
                Cue.Pilfer=>.9f*noise*Exp(-18*t)+.42f*Tone(980,-1500)*Exp(-8*t)+.3f*Bell(.09f,1568)+.3f*Bell(.14f,2093)+.26f*Bell(.19f,2637),
                Cue.Venom=>.5f*Tone(240,260)*(.5f+.5f*Sin(Tau*t*31))*Exp(-6*t)+.8f*noise*Exp(-9*t)*(.4f+.6f*Sin(Tau*t*17))+.2f*Bell(.03f,622),
                Cue.Shards=>1.5f*noise*Exp(-11*t)+.4f*Bell(.0f,2637)+.32f*Bell(.03f,3322)+.3f*Bell(.07f,2093)+.24f*Bell(.12f,3951)+.2f*Bell(.17f,2960)+.5f*Tone(96,-90)*Exp(-12*t),
                Cue.Kickoff=>.9f*Tone(118,-300)*Exp(-15*t)+.6f*Lock(.0f,150)+1.1f*noise*Exp(-20*t),
                Cue.Execute=>.95f*Tone(49,-13)*Exp(-2.6f*t)+.7f*Lock(0,196)+.6f*Lock(.075f,147)+1.7f*noise*Exp(-9*t)+.35f*Bronze(.08f,110)+.2f*Bronze(.09f,155.6f),
                Cue.Phase=>.4f*Bell(0,880)+.3f*Bell(.03f,1318.5f)+.12f*Tone(220),
                Cue.Stitch=>.21f*Tone(1850,3900)*Exp(-19*t)+.33f*Bell(.012f,2349)+.52f*noise*Exp(-27*t),
                Cue.Knot=>.62f*Tone(148,-260)*Exp(-9*t)+.71f*Lock(.001f,466)+.37f*Bell(.014f,1174.66f)+.29f*Bell(.047f,1760)+.95f*noise*Exp(-15*t),
                Cue.Rip=>1.7f*noise*Pow(.5f+.5f*Cos(t*151),2)*Exp(-5*t)+.31f*Tone(1420,-4600)*Exp(-9*t)+.24f*Bell(.021f,1568),
                Cue.Critical=>.83f*Lock(.001f,214)+.55f*Bell(.003f,1318.5f)+.42f*Bell(.027f,1975.5f)+.4f*Tone(102,-170)*Exp(-11*t)+1.1f*noise*Exp(-22*t),
                Cue.Moonset=>.74f*Tone(74,-41)*Exp(-3.4f*t)+.48f*Bronze(.002f,220)+.41f*Bronze(.03f,659.26f)+.38f*Bell(.09f,1318.5f)+
                    .3f*Bell(.17f,1975.5f)+1.4f*noise*Exp(-6*t),
                Cue.Inferno=>2.4f*noise*Sqrt(u)*Exp(-3.4f*t)+2.8f*rumble*Exp(-3*t)+.6f*Tone(66,70)*Sin(PI*u)*Exp(-2*t),
                Cue.Thunder=>2.1f*noise*Exp(-26*t)+.7f*Tone(2400,-7000)*Exp(-22*t)+(t>.03f?3.4f*rumble*Exp(-3.2f*(t-.03f))+.8f*Tone(61,-18)*Exp(-4*(t-.03f)):0)+(t>.16f?.8f*noise*Exp(-14*(t-.16f)):0),
                Cue.Suction=>1.6f*noise*u*Sqrt(1-u)+.5f*Tone(90,190)*Sin(PI*u)+1.8f*rumble*Sin(PI*u),
                Cue.Icebound=>.5f*Bell(.0f,2093)+.4f*Bell(.03f,2793)+.36f*Bell(.06f,3136)+.3f*Bell(.1f,4186)+1.2f*noise*Exp(-13*t)+.5f*Tone(130,-80)*Exp(-9*t),
                // Thessa: a breath of flame, boiling water, rolling stone, torn air
                Cue.Ignite=>(1.5f*noise*(.55f+.45f*Sin(t*63))+.3f*Tone(180,520))*Min(1,t*30)*Exp(-7*t)+.18f*Bell(.01f,880),
                Cue.Blast=>.95f*Tone(92,-120)*Exp(-6*t)+4.6f*rumble*Exp(-3.2f*t)+1.5f*noise*Exp(-11*t)+.3f*noise*Pow(.5f+.5f*Sin(t*97),6)*Exp(-2.5f*t),
                Cue.Geyser=>(1.35f*noise*(.6f+.4f*Sin(t*31))+2.4f*rumble)*Min(1,t*16)*Exp(-3.6f*t)+.34f*Tone(210,460)*Exp(-6*t)+.16f*Bell(.05f,1244)+.13f*Bell(.13f,1661),
                Cue.Quake=>.9f*Tone(64,-38)*Exp(-5*t)+4.2f*rumble*Exp(-4*t)+.7f*Lock(.0f,97)+.55f*Lock(.07f,141)+.42f*Lock(.16f,118)+.3f*Lock(.27f,163),
                Cue.Whirl=>(1.5f*noise*(.5f+.5f*Sin(t*47))+.18f*Tone(520,900))*Sin(PI*Sqrt(u)),
                Cue.Overture=>(.2f*Tone(146.83f)+.18f*Tone(220,6)+.16f*Tone(293.66f,12)+.13f*Tone(440,60))*Min(1,t*5)*(.5f+u)+
                    (.7f*noise+3*rumble)*u*u*1.4f+.3f*Bell(.3f,587.33f)+.3f*Bell(.5f,739.99f)+.32f*Bell(.83f,880),
                Cue.Comet=>1.2f*Tone(58,-14)*Exp(-2.1f*t)+.8f*Tone(121,-170)*Exp(-7*t)+6.4f*rumble*Exp(-1.7f*t)+1.8f*noise*Exp(-7*t)+
                    .42f*Bronze(.02f,146.83f)+.34f*Bronze(.05f,440)+.2f*Bell(.16f,1174.66f)+.35f*noise*Pow(.5f+.5f*Sin(t*83),8)*Exp(-1.6f*t),
                Cue.Shield=>.4f*Bell(.0f,698.46f)+.38f*Bell(.06f,1046.5f)+.3f*Bell(.14f,1396.9f)+.6f*noise*Sin(PI*Sqrt(u))*Exp(-4*t)+.2f*Tone(330,220)*Sin(PI*u),
                Cue.Mote=>.42f*Tone(780,-1500)*Exp(-15*t)+.3f*Bell(.003f,1318.5f)+.5f*noise*Exp(-26*t),
                // D – A – G, first on the glass weights in the blue watch.
                Cue.Nectar=>(.351f*Tone(167,125)+.177f*Tone(332,251)+.21f*Tone(501,373))*(.81f+.166f*Sin(t*93))+
                    .17f*Bell(.091f,1468)+.18f*Bell(.303f,1759)+.283f*noise*Sin(t*37),
                Cue.Sneeze=>.439f*Tone(812,-1439)*Exp(-7*t)+noise*(.722f-.56f*Cos(25*t))+.15f*Bell(.096f,2349),
                Cue.Trot=>.612f*Lock(.03f,104)+.644f*Lock(.307f,131)+.809f*Lock(.624f,107)+
                    (.856f*noise+.28f*Tone(183,-112))*(.77f+.21f*Cos(71*t))*Pow(.5f+.5f*Cos(t*21),2)+.32f*Tone(78,39),
                Cue.Basket=>.78f*Lock(0,83)+.39f*Lock(.097f,171)+.52f*Lock(.167f,311)+.447f*Tone(111,-92)*Exp(-7*t)+.21f*Bell(.135f,497),
                Cue.Rattle=>.61f*Lock(.004f,1059)+.34f*Bell(.011f,1752)+.36f*Lock(.097f,722)+.49f*Bell(.143f,1175)+
                    .731f*Lock(.392f,1045)+.39f*Bell(.394f,2093)+.53f*Lock(.469f,1568),
                Cue.Snapper=>.76f*Lock(.011f,392)+.54f*Lock(.037f,972)+.422f*Bell(.038f,1324)+.43f*Bell(.077f,1720)+.77f*noise*Exp(-21*t),
                Cue.Bobber=>.32f*Bell(.0f,882)+.24f*Bell(.043f,1759)+.234f*Tone(1229,-631)+.194f*Tone(2467,-1273)+.26f*noise,
                Cue.Harpoon=>.34f*Lock(.033f,643)+.26f*Tone(1302,-4123)*Exp(-8*t)+.74f*noise*Pow(.5f+.5f*Sin(35*t),2)+.32f*Bell(.072f,1441),
                Cue.PathChime=>.411f*Lock(.013f,187)+.246f*Bell(.086f,587.33f)+.251f*Bell(.251f,880)+
                    .272f*Bell(.469f,783.99f)+.157f*Bronze(.091f,1174.66f)+.121f*Bronze(.473f,1567.98f),
                Cue.Wingbeats=>Flutter(),
                Cue.Baton=>.62f*Lock(.002f,1278)+.39f*Bell(.004f,1568)+.23f*Bell(.019f,2352),
                Cue.Breath=>.38f*Bell(.002f,1318)+.28f*Bell(.023f,1976)+.25f*Tone(764,2205)*Exp(-9*t),
                Cue.Choir=>.81f*Pipe(0,392,162)+.42f*Pipe(.041f,587.33f,203)+.33f*Bronze(.003f,784)+
                    (.71f*noise+.21f*Tone(186,-351))*Exp(-4*t),
                Cue.Magnolia=>.31f*Bell(.002f,659.26f)+.37f*Bell(.06f,784)+.51f*Bell(.116f,987.76f)+
                    .63f*Pipe(.022f,329.63f)+.31f*Pipe(.048f,392),
                Cue.Chandelier=>.37f*Tone(152,-304)*Exp(-11*t)+.64f*Bronze(.001f,523.26f)+.59f*Pipe(.035f,392)+
                    .49f*Pipe(.073f,659.26f)+.4f*Bell(.113f,1568)+.4f*Bell(.185f,2093)+noise*Exp(-14*t),
                Cue.Bronze=>.84f*Bronze(.002f,587.33f)+.32f*Bronze(.041f,1174.66f)+.48f*Lock(.001f,215),
                Cue.Peal=>.71f*Bronze(.009f,392)+.65f*Pipe(.002f,784,-413)+.23f*Tone(135,-328)*Exp(-15*t)+
                    .41f*Bell(.062f,587.33f),
                Cue.Overtone=>.57f*Bell(.002f,1568)+.41f*Bell(.031f,1975.53f)+.46f*Bell(.071f,2349.32f),
                Cue.Measure=>.73f*Lock(.001f,659)+.58f*Bell(.018f,783.99f)+.33f*Tone(418,982)*Exp(-14*t),
                Cue.Answer=>.5f*Bell(.002f,1174.66f)+.59f*Bell(.056f,1568)+.49f*Lock(.001f,1553),
                Cue.ChoirBass=>.57f*Bronze(0,261.63f)+.62f*Pipe(.001f,130.81f)+.48f*Pipe(.058f,196)+
                    .41f*Pipe(.117f,329.63f)+.34f*Pipe(.18f,523.26f)+.31f*Tone(81,-152)*Exp(-11*t),
                Cue.StrikeBell=>.53f*Lock(0,188)+.63f*Bronze(.012f,123.47f)+.44f*Bell(.001f,698.46f)+
                    noise*1.13f*Exp(-17*t),
                Cue.Vow=>.71f*Pipe(.013f,369.99f,79)+.31f*Bell(.003f,739.98f)+.33f*Bell(.061f,1108.73f),
                Cue.Cantor=>.69f*Bronze(.003f,493.88f)+.46f*Bell(.071f,739.98f)+.37f*Bell(.137f,987.76f),
                Cue.Antiphon=>.71f*Pipe(0,293.66f,68)+.44f*Pipe(.041f,440,108)+.51f*Bell(.015f,1174.66f),
                Cue.Pilgrim=>(noise*.84f+.46f*Tone(332,1450))*Sin(PI*Sqrt(u))+.42f*Lock(.002f,251)+.34f*Bell(.051f,739.98f),
                Cue.Benediction=>.65f*Pipe(.002f,493.88f)+.44f*Pipe(.043f,739.98f)+.51f*Bell(.001f,1479.96f),
                Cue.Rest=>.51f*Bronze(.002f,440)+.32f*Bell(.06f,659.26f)+.54f*Pipe(.07f,329.63f),
                Cue.Release=>.66f*Bronze(.015f,220)+.43f*Tone(181,-380)*Exp(-9*t)+
                    .54f*Pipe(.021f,523.25f,183)+noise*Exp(-6*t),
                Cue.Discord=>.48f*Bell(.002f,932.33f)+.72f*Bronze(.033f,523.25f)+.4f*Tone(226,-441)*Exp(-11*t),
                Cue.Cables=>Lock(.001f,426)+Lock(.033f,1041)+Lock(.1f,318)+Lock(.124f,817)+Lock(.197f,276)
                    +Lock(.256f,162)+.47f*Bell(.019f,1491)+.406f*Bell(.258f,705),
                Cue.Fracture=>.82f*Tone(929,-3810)*Exp(-14*t)+.64f*Bell(.029f,441)+noise*1.41f*Exp(-18*t),
                Cue.Clasp=>Bell(.001f,924)*.89f+Bell(.052f,1847)*.81f+noise*1.23f*Exp(-23*t),
                Cue.Quartz=>.56f*Tone(721,-2190)*Exp(-14*t)+.47f*Bell(.004f,1554)+.23f*Bell(.022f,2331)+
                    (.96f*noise+.21f*Tone(127,1231))*Sin(PI*Sqrt(u)),
                Cue.Stylus=>.83f*Lock(.003f,181)+.63f*Tone(111,-274)*Exp(-17*t)+
                    .43f*Bell(.017f,622.25f)+.28f*Bell(.043f,934)+.22f*Bell(.091f,1866.5f),
                Cue.Prism=>.32f*Bell(.003f,466)+.35f*Bell(.051f,699)+.4f*Bell(.103f,932)+
                    .31f*Tone(221,517)*Exp(-8*t),
                Cue.Rain=>.44f*Bell(0,1864)+.41f*Bell(.023f,1555)+.28f*Bell(.064f,1244)+.93f*noise*Exp(-14*t),
                Cue.Reserve=>.58f*Bell(0,932.32f)+.64f*Bell(.034f,1396.91f)+.49f*Bell(.076f,1864.65f)+.18f*noise,
                Cue.Echo=>.74f*Lock(.003f,554)+.47f*Tone(1432,-4981)*Exp(-12*t)+
                    .46f*Bell(.017f,932)+.33f*Bell(.069f,1244)+.79f*noise*Sin(u*PI),
                Cue.String=>.33f*Tone(233,-63)+.28f*Tone(351,-88)+.48f*Bell(.001f,466)+
                    .29f*Bell(.043f,1864)+.42f*Lock(.008f,572)+.32f*noise,
                Cue.Spool=>.31f*Tone(351,520)*Sin(PI*u)+.31f*Tone(233,778)+.81f*Lock(.001f,1028)+
                    .42f*Bell(.034f,933)+.35f*Bell(.081f,1241),
                Cue.Gemlock=>.83f*Lock(.002f,254)+.67f*Lock(.041f,451)+.48f*Tone(78,-56)*Exp(-9*t)+
                    .43f*Bell(.018f,698.46f)+.29f*Bell(.055f,932)+.24f*Bell(.094f,1396),
                Cue.Gather=>.49f*Bell(.006f,349.23f)+.41f*Bell(.071f,466)+.32f*Tone(83,103)+
                    (.73f*noise+.26f*Tone(443,354))*Sin(PI*u*.81f),
                Cue.Glass=>.66f*Lock(.012f,142)+.56f*Tone(121,-289)*Exp(-7*t)+.56f*Tone(57,-29)*Exp(-6*t)+
                    .84f*noise*Exp(-9*t)+.446f*Bell(.026f,933)+.25f*Bell(.089f,1554),
                Cue.Descent=>.34f*Tone(814,-1495)+.43f*Tone(611,-1083)+.21f*Tone(315,-490)+
                    (noise+.16f*Tone(1311,-2130))*(.32f+u*1.41f),
                Cue.Tide=>.63f*Tone(163,-218)*Exp(-7*t)+.41f*Bell(.037f,311.13f)+
                    (1.38f*noise+.24f*Tone(94,-13))*(.71f+.39f*Sin(t*21)),
                Cue.Helix=>.34f*Bell(0,523)+.27f*Bell(.02f,784)+.43f*Tone(107,201)*Exp(-6*t)+
                    1.15f*noise*(.51f+.49f*Sin(t*61)),
                Cue.Dome=>.59f*Bell(.007f,466.16f)+.42f*Bell(.077f,698.46f)+.37f*Bell(.18f,932.32f)+
                    .36f*Tone(233.08f)*Sin(PI*Sqrt(u))+.25f*Tone(349.23f)*Sin(PI*Sqrt(u)),
                Cue.Breaking=>.53f*Lock(.004f,951)+.37f*Tone(344,1704)+.87f*noise*(1+.58f*Sin(t*47)),
                Cue.Rift=>.32f*Bell(.007f,1554)+.37f*Bell(.084f,466)+
                    (.41f*Tone(941,-6651)+1.4f*noise)*Exp(-9*t)+.37f*Lock(.075f,124),
                Cue.RuneRise=>.61f*Bell(.004f,311)+.51f*Bell(.086f,466)+.29f*Tone(110,225)+
                    (.18f*noise+.38f*Tone(435,-542))*(1+u*1.25f),
                Cue.RuneFall=>.85f*Tone(118,-244)*Exp(-5.3f*t)+.64f*Tone(63,-20)*Exp(-2.2f*t)+
                    noise*1.62f*Exp(-3.13f*t)+.55f*Bell(.074f,941)+.29f*Bell(.145f,1554),
                Cue.Draw=>.18f*Tone(455,847)+.27f*Tone(673,1290)+noise*(.56f+u*.88f)+.41f*Bell(.078f,1370),
                Cue.FirstBell=>.55f*Bell(.000f,392)+.47f*Bell(.118f,493.88f)+.81f*Bell(.239f,587.33f),
                Cue.Plate=>.51f*Tone(274,-387)+.82f*Bell(0,512)+.58f*Bell(.099f,341)+noise*.86f,
                Cue.Veil=>.32f*Tone(830,-1440)+.21f*Tone(865,-1470)+noise*1.19f*Sin(PI*Sqrt(u)),
                Cue.Signal=>.68f*Tone(753,815)*(.72f+.28f*Cos(t*Tau*5))+.29f*Bell(.161f,1661)+noise*.18f,
                Cue.Timber=>.54f*Tone(109,-122)*Exp(-14*t)+.36f*Bell(.019f,194)+noise*.73f*Exp(-7*t)+.168f*Bell(.108f,773),
                Cue.Breach=>.819f*Tone(84,-116)*Exp(-6*t)+.52f*Tone(61,-32)*Exp(-2.51f*t)+noise*(1.17f*Exp(-9*t)+
                    .613f*Pow(.5f+.5f*Cos(71*t),3))+.65f*Bell(.046f,132)+.394f*Bell(.238f,327)+.31f*Bell(.35f,1578),
                Cue.Pulley=>.428f*Tone(185,295)*Exp(-15*t)+.531f*Bell(.015f,623)+.355f*Bell(.102f,1324)+noise*.43f*Pow(Cos(37*t),2),
                Cue.Beacon=>.517f*Bell(0,440)+.4f*Bell(.045f,880)+.58f*Bell(.154f,659.3f)+.29f*Bell(.177f,1318.6f),
                Cue.Summons=>.52f*Bell(.018f,174.61f)+.48f*Bell(.086f,349.23f)+.62f*Bell(.273f,261.63f)+.42f*Bell(.321f,523.25f),
                Cue.Coda or Cue.Hold=>.24f*(Tone(110)+Tone(220)+Tone(260.4f)+.67f*Tone(443.6f))*Exp(-2.39f*t)+
                    .58f*Bell(.026f,440)+.76f*Bell(.437f,cue==Cue.Coda?659.25f:349.23f)+
                    .57f*Bell(.715f,cue==Cue.Coda?880:293.66f)+.84f*Bell(1.1f,cue==Cue.Coda?987.77f:220)+
                    .38f*Bell(1.59f,440)+.49f*Bell(1.631f,880),
                Cue.Whistle=>.312f*Tone(973,310)*Exp(-14*t)+.398f*Bell(.085f,1452)+.32f*Bell(.119f,1468)+.065f*noise,
                Cue.Twin=>.33f*Tone(91,-74)*Exp(-4*t)+.75f*noise*Exp(-7*t)+.53f*Bell(.031f,587)+.32f*Bell(.109f,881)+.244f*Bell(.192f,1175),
                Cue.Claw=>.81f*noise*Exp(-16*t)+.36f*Tone(223,-834)+.28f*Tone(407,-1718)*Exp(-10*t),
                Cue.Latch=>.55f*noise*Pow(.5f+.5f*Cos(t*89),3)+.49f*Bell(.007f,325)+.272f*Bell(.121f,972),
                Cue.Muzzle=>.56f*Tone(374,-2048)*Exp(-16*t)+1.2f*noise*Exp(-14*t)+.32f*Bell(.016f,469),
                Cue.Rotor=>noise*.61f*Pow(.5f+.5f*Cos(Tau*t*(5+t*13)),2)+.44f*Tone(86,230)+.16f*Tone(250,629),
                Cue.Blowoff=>.49f*Tone(163,-76)*Exp(-11*t)+.26f*Bell(.172f,334)+noise*(.34f+.95f*Exp(-5*t)),
                Cue.Barrage=>.48f*Tone(96,-41)*Exp(-3*t)+noise*.73f*Pow(.5f+.5f*Cos(t*75),4)+
                    .55f*Bell(.004f,196)+.5f*Bell(.081f,294)+.47f*Bell(.165f,392)+.33f*Bell(.168f,587),
                Cue.Buckler=>.43f*Bell(0,231)+.26f*Bell(.009f,645)+.32f*Tone(400,-939)*Exp(-13*t)+noise*Exp(-21*t),
                Cue.Crescent=>.86f*noise*Pow(.5f+.5f*Cos(71*t),1.4f)+.29f*Tone(1570,-4600)+.38f*Bell(.016f,470),
                Cue.Fold=>.48f*noise+.28f*Tone(238,1787)+.33f*Tone(1500,-2413)+.24f*Bell(.035f,1175),
                Cue.Ebony=>.25f*Tone(971,-1281)+.46f*Tone(125,-107)*Exp(-3*t)+.64f*noise*Exp(-9*t)+
                    .37f*Bell(.037f,1479)+.52f*Bell(.091f,740)+.59f*Bell(.124f,311),
                Cue.Smith=>.47f*Bell(.004f,195)+.52f*Bell(.016f,393)+.28f*Bell(.011f,880)+.377f*Tone(79,-54)+noise*Exp(-18*t),
                Cue.Toll=>.47f*Tone(147)+.27f*Tone(148)+.19f*Tone(355)+.24f*Bell(.02f,586)+.17f*Tone(884)+noise*.31f*Exp(-13*t),
                Cue.Turn=>noise*Pow(.5f+.5f*Cos(t*66),2)+.55f*Bell(.122f,864)+.23f*Tone(181,377),
                Cue.Hiss=>noise*.82f+.39f*Tone(1108,-1364)*Exp(-8*t),
                Cue.Lullaby=>.52f*Bell(.004f,1760)+.42f*Bell(.12f,1175)+.57f*Bell(.25f,880)+
                    (.35f*Tone(587,-33)+.14f*Tone(590,-35))*(.8f-.18f*Cos(13*PI*u)),
                Cue.Stone=>(.74f*noise+.38f*Tone(133,-96))*Pow(.5f+.5f*Cos(6*PI*u),2)+.32f*Bell(.12f,622),
                Cue.Horn=>.48f*Tone(222,-77)+.31f*Tone(444,-154)+.23f*Tone(667,-231)+noise*.31f,
                Cue.Avalanche=>noise*.85f+.49f*Tone(73,-27)+Tone(157,-66)*.37f*Sin(22*t),
                Cue.Pin=>.42f*Lock(.001f,746)+.31f*Bell(.029f,1319)+.23f*Bell(.066f,1976),
                Cue.Cross=>1.15f*noise*Exp(-23*t)+.64f*Tone(161,-854)*Exp(-18*t)+Lock(.011f,329)*.76f+
                    .37f*Bell(.017f,659)+.36f*Bell(.047f,988)+.43f*Bell(.078f,1319)+.19f*Bell(.134f,1976),
                Cue.Vault=>noise*(.78f-.29f*Cos(15*t))+.22f*Tone(190,1551)*Exp(-7*t)+Lock(.204f,144)*.94f,
                Cue.Vane=>.31f*noise*(1+.44f*Sin(74*t))+.41f*Bell(.008f,392)+.38f*Bell(.077f,588)+.18f*Bell(.173f,784),
                Cue.Flock=>1.06f*noise*(.57f+.38f*Cos(t*172))+.57f*Lock(.002f,437)+
                    .57f*Lock(.024f,659)+.62f*Lock(.041f,825)+.42f*Lock(.059f,1108),
                Cue.Loose=>.81f*Tone(384,-2260)*Exp(-17*t)+1.4f*noise*Exp(-11*t)+
                    .29f*Bell(.009f,988)+.18f*Bell(.023f,1480)+.21f*Tone(124,918)*Exp(-16*t),
                Cue.Loop=>Lock(.001f,770)+.83f*Lock(.047f,1159)+.84f*noise*Exp(-8*t)+.42f*Tone(141,2011)*Exp(-9*t),
                Cue.Bearing=>.47f*Bell(.001f,1175)+.46f*Bell(.021f,880)+Lock(.016f,294)*.54f,
                Cue.Bird=>.24f*noise*(1+.5f*Sin(t*46))+.33f*Tone(1613,1617)*Exp(-8*t)+.24f*Bell(.113f,2217),
                // Low displaced air and the ringing tang share a shorter attack on the
                // way back. The third cut rises, the narrow fourth keeps a high whistle.
                Cue.Sweep=>noise*(1.71f-.66f*Cos(u*12))+.33f*Tone(261,-2105)*Exp(-18*t)
                    +.22f*Bell(.019f,1149)+.09f*Tone(1520,-6114),
                Cue.Reap=>noise*(1.02f+.8f*Sin(u*13))+.31f*Tone(171,912)*Exp(-26*t)
                    +.34f*Tone(1272,-6863)*Exp(-9*t)+.18f*Bell(.032f,764),
                Cue.Upstroke=>noise*1.52f+.47f*Tone(101,1231)*Exp(-12*t)+.2f*Bell(.014f,480)
                    +.16f*Tone(731,2172)+Lock(.033f,132)*.31f,
                Cue.Pierce=>noise*2.35f*Exp(-21*t)+.42f*Tone(621,5433)*Exp(-16*t)+
                    .49f*Bell(.008f,1512)+.18f*Bell(.018f,2161),
                Cue.Rebound=>.51f*Lock(.001f,514)+.44f*Bell(.024f,752)+.33f*Bell(.049f,1126)
                    +.29f*Tone(305,3112)*Exp(-12*t)+.78f*noise*Sin(t*46),
                Cue.Windlass=>.74f*Lock(.001f,473)+.8f*Lock(.044f,703)+.77f*Lock(.078f,867)
                    +.61f*Lock(.129f,1331)+.31f*Tone(92,1857)+noise*(.67f+.23f*Sin(t*117)),
                Cue.Inlay=>.64f*Bell(.001f,1175)+.46f*Bell(.016f,1760)+.33f*Bell(.058f,2349)+
                    .24f*Tone(1565,-277)*Exp(-12*t),
                Cue.Uphold=>.45f*Bell(.003f,293)+.43f*Bell(.086f,440)+.32f*Bell(.159f,587)+
                    (.29f*Tone(66,327)+.17f*Tone(146,837)+1.62f*noise)*Sin(PI*u*.81f),
                Cue.Backlash=>.53f*Lock(.004f,641)+.38f*Bell(.001f,1610)+.33f*Tone(824,-2183)*Exp(-11*t)+
                    1.21f*noise*(.67f+.49f*Cos(t*165)),
                Cue.Riven=>.68f*Tone(139,-716)*Exp(-18*t)+.71f*Tone(60,-55)*Exp(-6*t)+
                    .17f*Tone(98,-73)*Exp(-3*t)+noise*1.32f*Exp(-9*t)+.38f*Bell(.021f,293)+
                    .54f*Lock(.045f,110)+.39f*Lock(.151f,201)+.31f*Lock(.258f,302)+.27f*Lock(.303f,590),
                Cue.Splinter=>.52f*Tone(85,-173)*Exp(-7*t)+.42f*Tone(179,-1490)*Exp(-19*t)+
                    noise*1.58f*Exp(-14*t)+.42f*Lock(.05f,197)+.43f*Lock(.122f,329)+.32f*Lock(.174f,493)
                    +.34f*Bell(.011f,880)+.24f*Bell(.045f,1322)+.19f*Bell(.121f,1976),
                Cue.Banner=>.72f*Lock(.003f,214)+.36f*Tone(119,176)*Exp(-11*t)+.46f*Bell(.04f,623)+.41f*Bell(.12f,933),
                Cue.Fetters=>.74f*Lock(.001f,1152)+.69f*Lock(.055f,659)+.46f*Lock(.135f,572)
                    +.74f*Lock(.233f,1072)+.41f*Tone(324,-1260)*Exp(-17*t),
                Cue.Brace=>.78f*Lock(.003f,212)+.63f*Lock(.032f,319)+.43f*Tone(71,-193)*Exp(-10*t),
                Cue.Strafe=>1.15f*noise*(.74f+.54f*Cos(t*81))+.33f*Tone(141,2011)*Exp(-15*t),
                Cue.Bow=>.46f*Tone(505,-1850)*Exp(-18*t)+.64f*noise+.23f*Bell(.019f,1047),
                Cue.Gale=>noise*.86f*(1-u)+.36f*Tone(693,-1004)+.42f*Tone(154,682)*Exp(-9*t),
                Cue.Chime=>.41f*Bell(0,659)+.64f*Bell(.031f,988)+.28f*Bell(.066f,1318),
                Cue.Cadence=>.63f*Bell(0,523)+.44f*Bell(.009f,1047)+.39f*Bell(.01f,1568)+
                    (.18f*Tone(392)+.18f*Tone(659)+.16f*Tone(784))*Sin(PI*Sqrt(u)),
                Cue.Footsteps=>noise*Exp(-21*t)+.36f*Tone(132,-225)*Exp(-33*t),
                Cue.Hush=>noise*.78f*Exp(-9*t)+Tone(849,-1707)*.23f,
                Cue.Parry=>Bell(0,1110)+.7f*Bell(.029f,1662)+.55f*Bell(.09f,2220)+noise*.3f,
                Cue.Awaken=>.75f*Bell(0,392)+.65f*Bell(.07f,588)+.48f*Bell(.16f,784)+Tone(85,90)*.29f,
                Cue.Slip=>noise*2.15f*Sin(PI*u)*Exp(-6*t)+.21f*Tone(640,-2490)*Exp(-17*t),
                Cue.Sand=>noise*1.4f*Exp(-34*t)+Lock(.031f,227)*.42f+.18f*Tone(97,-194)*Exp(-41*t),
                Cue.Shell=>.46f*Bell(.004f,782)+.57f*Bell(.026f,1282)+.32f*Bell(.017f,261)+.72f*noise*Exp(-42*t),
                Cue.Heart=>.33f*Bell(.001f,523)+.24f*Bell(.063f,784)+.34f*Tone(329,253)*Exp(-11*t),
                Cue.Crack=>.64f*Tone(132,-620)*Exp(-21*t)+.61f*Tone(72,-168)*Exp(-17*t)+
                    noise*2.26f*Exp(-26*t)+Lock(.018f,317)*.37f+Lock(.047f,417)*.23f,
                Cue.Anchor=>.36f*(Tone(1244,240)+.42f*Tone(1865,-390))*Exp(-21*t)+.18f*noise*Exp(-78*t)
                    +.34f*Tone(831,-140)*Exp(-29*t),
                Cue.Feint=>noise*.64f*Exp(-46*t)+.32f*Tone(365,-1320)*Exp(-29*t)+.25f*Tone(117,-456)*Exp(-31*t),
                Cue.Unready=>(.48f*Tone(286,-1040)+.38f*Tone(442,-1690))*Exp(-14*t)+.18f*noise*Exp(-60*t),
                Cue.StepOrder=>noise*.82f*Exp(-61*t)+.39f*Tone(567,-1150)*Exp(-72*t)+.37f*Tone(219,-415)*Exp(-38*t),
                Cue.Challenge=>.57f*Bell(.004f,1109)*Exp(-9*t)+.52f*Tone(285,-1810)*Exp(-22*t)+noise*.47f*Exp(-25*t),
                Cue.Warn=>.48f*Tone(214,-357)+noise*.26f,
                Cue.Tether=>Bell(0,1360)+Bell(.045f,1180)+noise*.66f,
                Cue.Slash=>noise*Sin(PI*Sqrt(u))*1.6f+.13f*Tone(1100,-3600),
                Cue.Hit=>.52f*Tone(370,-1560)*Exp(-21*t)+noise*.56f+.26f*Tone(1240),
                Cue.Dash=>noise+.24f*Tone(170,1270),
                Cue.Cast=>.5f*Bell(0,784)+.46f*Bell(.06f,1175)+.35f*Tone(392,1880),
                Cue.Hurt=>.5f*Tone(164,-480)+noise,
                Cue.Slam=>noise+.66f*Tone(101,-212),
                Cue.Down=>.5f*Tone(590,-1890)+.26f*Tone(785,-2300),
                _=>.58f*(Bell(0,523)+Bell(.12f,659)+Bell(.25f,784)+Bell(.42f,1047))
            };
            float envelope=Min(1,t*260)*Pow(1-u,cue is Cue.Win or Cue.Hold or Cue.Coda?.55f:1.75f);
            short value=(short)(Math.Clamp(sample*envelope,-1,1)*30000);
            samples[i*2]=(byte)value;
            samples[i*2+1]=(byte)(value>>8);
        }
        return new AudioStreamWav {Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=Rate,Data=samples};
    }
}

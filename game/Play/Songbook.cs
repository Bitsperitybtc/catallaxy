using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

namespace Catallaxy.Play;

internal sealed partial class Song
{
    // One score per process. Workers only synthesize PCM. Each scene owns
    // the native player, playback clock and mix for its listener.
    readonly record struct Recording(byte[] Pcm,bool Loop)
    {
        public AudioStreamWav Stream()=>new(){Data=Pcm,MixRate=Rate,Format=AudioStreamWav.FormatEnum.Format16Bits,
            LoopMode=Loop?AudioStreamWav.LoopModeEnum.Forward:AudioStreamWav.LoopModeEnum.Disabled,LoopBegin=0,LoopEnd=Pcm.Length/2};
    }
    sealed class Songbook
    {
        public readonly Recording[] Bells=new Recording[5],Airs=new Recording[3],Winds=new Recording[6],Themes=new Recording[6];
        public readonly Dictionary<Func<Recording>,Recording> Sounds=[];
        public Songbook()
        {
            Func<Recording>[] sounds=[River,Wheel,Rainfall,Gusts,Kindling,Answer,CloudCall,StoneMusic,
                Roar,Inlaid,Woodpecker,ShrineWire,JettyCalls,LoosePaddles,Racemes,Beneath,PressSong,Bees];
            var takes=new Recording[sounds.Length];
            Parallel.For(0,20+sounds.Length,new ParallelOptions{MaxDegreeOfParallelism=4},index=>
            {
                if(index<6)Themes[index]=Hymn(index);
                else if(index<12)Winds[index-6]=Breeze(index-6);
                else if(index<15)Airs[index-12]=Air(index-12);
                else if(index<20)Bells[index-15]=RingBelfry(index-15);
                else takes[index-20]=sounds[index-20]();
            });
            for(int i=0;i<sounds.Length;i++)Sounds.Add(sounds[i],takes[i]);
        }
    }
    static readonly Lazy<Task<Songbook>> written=new(()=>Task.Run(()=>new Songbook()));
    internal static void Prime()=>_ = written.Value;
    static Songbook Library=>written.Value.GetAwaiter().GetResult();
    static AudioStreamWav ReadVoice(Func<Recording> make)=>Library.Sounds[make].Stream();
}

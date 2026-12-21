#nullable enable
using System;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public sealed partial class Battle
{
    public V SongCenter(Unit u)
    {
        if(u.Build.C!=4 && Owned(u,FieldKind.Resonance) is Field note &&
            note.Active(Now) && V.DistanceSquared(u.At,note.A)<100 && Ground.Visible(u.At,note.A))return note.A;
        return u.At;
    }

    public V SongCenter(Unit u,V aim)=>V.DistanceSquared(u.At,aim)<=1.58f*1.58f?u.At:SongCenter(u);

    void StartSera(Unit u,Order cmd)
    {
        ref var a=ref u.Action;
        int tech=u.Build.Technique(a.Slot);
        bool accented=OnBeat(u,Now);
        a.Charge=accented?2:Singing(u,Now)?1:0;
        u.QuietUntil=Now+BeatPeriod;u.BeatEnd=Now+177;u.SongBeat=a.Charge+1;
        switch(a.Slot)
        {
            case Slot.W:
                a.Goal=Ground.Path(u,u.At,a.Goal);break;
            case Slot.E when a.Step==ActionStep.Follow:
                a.Goal=Owned(u,FieldKind.Resonance)!.A;u.AltEnd=0;
                a.Direction=Normal(a.Goal-u.At,u.Face);u.Face=a.Direction;
                break;
            case Slot.E:
                a.Goal=Ground.Path(u,u.At,a.Goal);break;
            case Slot.R:
                u.DirectedBeat=u.StrongBeat=0;
                a.Goal=SongCenter(u,cmd.Aim);
                u.QuietUntil=a.End+BeatPeriod;u.BeatEnd=a.End+177;
                break;
            default:
                if(tech==4)a.Goal=a.To=ChoirStep(u,cmd.Aim);
                if(tech==3)a.Goal=Ground.Path(u,u.At,a.Goal);
                break;
        }
    }

    void SongWard(Unit u,Unit v,int amount,int duration)
    {
        if(u==v && Contest(u))amount=Scale(amount,CantorSelfWard);
        Protect(u,v,amount,duration);
    }
    void Motif(Unit u,Unit v,int amount)
    {
        if(!v.Alive || v.Side!=u.Side || !Ground.Visible(u.At,v.At))return;
        if(Contest(u))amount=Scale(amount,u==v?CantorSelfHeal:CantorAllyHeal);
        int surplus=amount-Heal(u,v,amount);
        if(u.Build.A>=2 && surplus>=8)SongWard(u,v,Math.Min(77,surplus/2),116);
    }

    public Field? Dissonance(Unit u,Unit v)
    {
        foreach(var f in Fields)
            if(f.End>Now && f.Owner==u.Id && f.Kind==FieldKind.Mistune && f.Target==v.Id)return f;
        return null;
    }
    void MarkNote(Unit u,Unit v)
    {
        if(!v.Alive)return;
        var old=Dissonance(u,v);
        if(old!=null)old.End=Now;
        Make(u,FieldKind.Mistune,v.At,v.At,.62f,223).Target=v.Id;
        v.Revealed=Math.Max(v.Revealed,Now+132);
        Emit(Spark.RestNote,u,v.At,default,0,v.Id,Slot.Q);
    }
    bool Chime(Unit u,Unit v)
    {
        if(u.Build.B<2 || Dissonance(u,v) is not Field f)return false;
        f.End=Now;
        if(Hit(u,v,62,false))Emit(Spark.Harmony,u,v.At,default,62,v.Id);
        return true;
    }
    void Discord(Unit u,Unit v)
    {
        if(u.Build.B==0)return;
        if(!Chime(u,v))MarkNote(u,v);
    }

    void SeraHit(Unit u)
    {
        var a=u.Action;
        int bonus=a.Charge>0?26:0;
        if(a.Charge==2)
        {
            u.Quick=Math.Max(u.Quick,Now+43);
            Emit(Spark.Tempo,u,u.At,u.Face,43,u.Id);
        }
        switch(a.Slot)
        {
            case Slot.Q:
                SingBow(u,a,bonus);
                break;
            case Slot.W:
                foreach(var v in Actors)
                {
                    if(!v.Alive || u.Side!=v.Side || V.DistanceSquared(a.Goal,v.At)>2.38f*2.38f)continue;
                    Motif(u,v,93+bonus);
                    if(u.Build.C>=2)
                    {
                        var follow=Make(u,FieldKind.Lullaby,v.At,v.At,1.3f,98,46);
                        follow.Target=v.Id;
                    }
                }
                SeedFlower(u,a);
                Emit(Spark.Burst,u,a.Goal,default,93+bonus);
                if(u.Build.A>=1)Make(u,FieldKind.Heal,a.Goal,a.Goal,2.38f,1,39,68);
                break;
            case Slot.E when a.Step==ActionStep.Follow:
                RetrieveBell(u,a);
                break;
            case Slot.E:
                var old=Owned(u,FieldKind.Resonance);
                var site=old?.A??u.At;
                if(old!=null)old.End=Now;
                Make(u,FieldKind.Resonance,a.Goal,a.Goal,1.86f,540);
                u.AltEnd=Now+ReturnWindow;
                if(u.Build.A>=3 && Owned(u,FieldKind.Heal) is Field echo)
                {
                    echo.A=echo.B=a.Goal;
                    if(Owned(u,FieldKind.Blossom) is Field bloom)bloom.A=bloom.B=a.Goal;
                }
                if(u.Build.C>=1 || u.Build.First==4 || u.Build.Second==4)
                {
                    if(Owned(u,FieldKind.Trail) is Field previous)previous.End=Now;
                    Make(u,FieldKind.Trail,site,a.Goal,1.16f,184);
                }
                if(u.Build.B>=3)
                {
                    // Carry an existing note from the old anchor, without
                    // immediately consuming one freshly applied by the transfer.
                    Unit? bearer=null;
                    foreach(var v in Actors)
                        if(Enemies(u,v) && V.DistanceSquared(v.At,site)<10 && Dissonance(u,v)!=null)
                        {bearer=v;break;}
                    if(bearer!=null && Nearest(u,a.Goal,1.86f,false,bearer.Id) is Unit next)
                    {
                        Dissonance(u,bearer)!.End=Now;MarkNote(u,next);
                        Emit(Spark.Chain,u,bearer.At,next.At-bearer.At,0,next.Id);
                    }
                }
                foreach(var v in Actors)
                {
                    if(!Enemies(u,v) || V.Distance(v.At,a.Goal)>1.86f)continue;
                    if(Hit(u,v,71+bonus) && v.Alive && Dissonance(u,v)?.Born<Now)Chime(u,v);
                }
                Emit(Spark.Burst,u,a.Goal);
                break;
            case Slot.R:
                var circle=Make(u,FieldKind.Song,u.Build.C==4?u.At:a.Goal,u.Build.C==4?u.At:a.Goal,
                    u.Build.C==4?3.12f:4.78f,a.End-Now,(u.Build.A==4?171:82)+bonus/2);
                circle.Target=a.Start;
                break;
            default:
                SongArt(u,a);
                break;
        }
    }

    bool StepSong(Unit u,Field f)
    {
        switch(f.Kind)
        {
            case FieldKind.Mistune:
                if(!Live(f.Target,out var marked)){f.End=Now;return true;}
                f.A=f.B=marked.At;
                return true;
            case FieldKind.Lullaby:
                if(!Live(f.Target,out var partner)){f.End=Now;return true;}
                if(V.DistanceSquared(f.A,partner.At)>1)
                {
                    Motif(u,partner,f.Power);f.End=Now;
                }
                return true;
            case FieldKind.Trail:
                foreach(var v in Actors)
                    if(u.Build.C>=1 && v.Alive && v.Side==u.Side && f.Contains(v.At))
                    {
                        v.Quick=Math.Max(v.Quick,Now+25);
                        if(u.Build.C>=3 && v.Slow>Now && f.Seen.Add(v.Id))
                        {v.Slow=0;Emit(Spark.Break,u,v.At);}
                    }
                return true;
            case FieldKind.Refrain:
                if(f.Contains(u.At) && f.End-Now>1)return true;
                f.End=Now;
                LeaveRefrain(u,f);
                return true;
            case FieldKind.Heal:
                Emit(Spark.Burst,u,f.A,default,f.Power,-1,Slot.W);
                foreach(var v in Actors)if(f.Contains(v.At))Motif(u,v,f.Power);
                return true;
            case FieldKind.Song:
                if(u.Action.Slot!=Slot.R || u.Action.Start!=f.Target || u.Stunned>Now)
                {f.End=Now;return true;}
                if(u.Build.C==4)f.A=f.B=u.At;
                if((Now-f.Start)%ChorusInterval(u)!=0)return true;
                bool strong=u.StrongBeat==Now;
                bool silence=u.Build.B==4;
                if(strong)Emit(Spark.Anthem,u,f.A,default,silence?-1:1,slot:Slot.R);
                Emit(Spark.Burst,u,f.A,default,silence?-1:f.Power,-1,Slot.R);
                foreach(var v in Actors)
                {
                    if(!v.Alive || !f.Contains(v.At))continue;
                    if(!silence && u.Side==v.Side)
                    {
                        Motif(u,v,f.Power);
                        if(strong && Ground.Visible(u.At,v.At))SongWard(u,v,47,85);
                    }
                    if(!Enemies(u,v))continue;
                    if(silence && V.Distance(v.At,f.A)<2.13f)Interrupt(u,v,27);
                    if(Hit(u,v,(silence?82:u.Build.A==4?62:45)+(strong?43:0)))Chime(u,v);
                }
                return true;
            case FieldKind.Echo:
                if((Now-f.Start)%28==0)Emit(Spark.Step,u,f.A);
                return true;
            case FieldKind.Blossom:
            case FieldKind.Resonance:return true;
        }
        return false;
    }
}

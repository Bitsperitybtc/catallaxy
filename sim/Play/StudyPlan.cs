#nullable enable
using System;

namespace Catallaxy.World;

// Pure proposal for the next save. No draft can change the character, teach
// an art, start a cooldown or send an order. Realm still validates the save.
public readonly record struct StudyPlan(Character? Student,bool Competition=false)
{
    public int Budget=>Student?.Budget??7;
    public int Known=>Student?.Learned??63;
    public int Free=>Student is {} d?Mastery.Open(d):0;
    public bool FirstPair=>Known==0 && Budget>0;
    public bool Knows(int n)=>n is >=0 and <6 && (Known&(1<<n))!=0;

    public bool Fits(Loadout sheet)=>Student is {} d?Mastery.CanLearn(d,sheet,out _):sheet.Valid();
    public int Level=>Student?.BaseLevel??Sheet.MaxBase;
    public int Job=>Student?.JobLevel??Sheet.MaxJob;
    public bool CanSave(Loadout sheet)=>sheet.Sheet?Fits(sheet):Budget>0 && Fits(sheet) && (!Competition || sheet.Points==Budget);
    public int NewArts(Loadout sheet)=>Student is {} d && Mastery.CanLearn(d,sheet,out int after)?after&~Known:0;

    // When the preferred pair is out of reach, the path can still be
    // played with the current techniques. Never silently teach a partial pair.
    public Loadout Choose(Loadout current,int branch)
    {
        if(Budget==0)return current;
        var recommended=Mastery.Suggest(branch,Budget);
        return Fits(recommended)?recommended:recommended with {First=current.First,Second=current.Second};
    }

    public Loadout? Equip(Loadout current,int place,int art)
    {
        if(Budget<=0 || place is <0 or >1 || art is <0 or >5)return null;
        if(current.First==art || current.Second==art)return null;
        byte id=(byte)art;
        var proposed=place==0?current with {First=id}:current with {Second=id};
        if(FirstPair)
        {
            byte match=(byte)(id^1);
            proposed=place==0?proposed with {Second=match}:proposed with {First=match};
        }
        return Fits(proposed)?proposed:null;
    }

    public Loadout? Swap(Loadout current)
    {
        if(Budget<=0)return null;
        var proposed=current with {First=current.Second,Second=current.First};
        return Fits(proposed)?proposed:null;
    }

    public Loadout? Rank(Loadout current,int branch,int depth)
    {
        if(branch is <0 or >2 || depth is <0 or >4 || depth==current[branch])return null;
        var proposal=current.Spend(branch,depth-current[branch]);
        return Fits(proposal)?proposal:null;
    }
}

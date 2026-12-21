#nullable enable
namespace Catallaxy.World;
public sealed partial record Bellhouse
{
    // Saved independently of the visitor's language, the address and order of houses.
    public string Introduction=>"brueckenhain/"+Id;
    public bool Knows(Character d)=>d.Memories.Contains(Introduction);
}
public sealed partial class Realm
{
    void VisitHost(Player p,Request r)
    {
        if(!Peace(p) || Bellhouse.HouseAt(p.Body.At) is not {} h || r.Id!=(int)h.Id ||
           r.Index is <0 or >1 || r.Index==1 && h.Id!=HomeId.Inn)return;
        if(p.Data.Memories.Add(h.Introduction))Change("guest",p.Data.Id);
        if(r.Index==0)return;
        var u=p.Body;
        if(u.Hp==u.MaxHp){p.Say(Time,"Schon bei Kräften");return;}
        int life=Sim.Heal(u,u,2*u.MaxHp);
        if(life>0)
        {
            p.Say(Time,$"Yunas Kesselsuppe   ·   +{life} Leben");
            Dirty=true;
        }
    }
}

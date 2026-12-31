namespace Sovereign.Core;

internal static class SeatPirateRules
{
    internal static void Validate(SeatState s)
    {
        int V(string key)=>s.Read(key);
        bool ok=s.Accounts.Values.All(v=>v is >=0 and <=1000000)&&V("split")<=1&&V("slipway")<=6&&
            V("discontent")<=12&&V("origin")<=WorldSettings.MaximumNations&&V("compact")<=WorldSettings.MaximumNations&&
            V("charterPolicy")<=2&&V("promised")<=2&&V("ayes")<=V("assembly")&&V("votes")<=V("voters")&&
            V("charterPledge")<=2&&V("votes")<=1000&&V("watch")<=8&&V("peaceDays")<=10&&
            (V("captain")==0||V("command")!=0)&&(V("charter")==0||V("ship")>0)&&V("claimed")<=V("prizes")&&
            V("shareDay")<=1000000&&V("repaid")<=V("prizes")&&V("heard")<=V("prizes");
        for(int i=0;i<Nation.ResourceCount;i++)
        {
            long dry=V("prizeHold"+i)+V("flagHold"+i)+V("ashore"+i);
            if(dry>V("taken"+i)||dry>0&&((Resource)i is Resource.Food or Resource.Gold||V("prizeShip")==0))ok=false;
        }
        if(!ok)throw new InvalidDataException("Invalid articles or cargo receipts.");
    }
}

public sealed partial class Simulation
{
    // These are provenance counters in hundredths. They are never spendable
    // cargo and do not credit a store. Only TransferShipCargo moves stock.
    private static int DryUnits(float amount)=>(int)Math.Clamp(Math.Floor((double)amount*100+.0001),0,1000000);
    private void PrizeTransfer(Nation n,Vessel ship,Building pier,Resource kind,float moved,bool load)
    {
        if(kind is Resource.Food or Resource.Gold)return;
        var s=n.Seat;
        string? prefix=ship.Id==s.Read("prizeShip")?"prizeHold":ship.Id==s.Read("prizeFlag")?"flagHold":null;
        if(prefix==null)return;
        int i=(int)kind;string key=prefix+i;
        int balance=s.Read(key);
        if(balance==0)return;
        // Mixing in new material closes provenance for that material. A
        // second unloading can never turn a reload into a second receipt.
        if(load){s.Set(key,0);return;}
        int outflow=Math.Min(balance,DryUnits(moved));
        s.Set(key,Math.Min(balance-outflow,DryUnits(ship.Hold[i])));
        if(outflow==0)return;
        if(s.Read("landing")==0)s.Set("landing",pier.Id);
        if(s.Read("landing")!=pier.Id)return;
        s.Add("ashore"+i,outflow);s.Add("landed",outflow);
        if(s.Read("shareDay")==0)s.Set("shareDay",Day);
    }

    private void OpenManifest(Nation n,Vessel raider,Vessel prize,int former)
    {
        var s=n.Seat;
        if(s.Read("deadline")>0&&s.Read("claimed")<s.Read("prizes"))
            s.Set("discontent",Math.Min(12,s.Read("discontent")+1));
        s.Set("promised",s.Read("charterPledge"));
        s.Set("origin",former+1);s.Set("landing",0);s.Set("shareDay",0);
        for(int i=0;i<prize.Hold.Length;i++)
        {
            if((Resource)i is Resource.Gold or Resource.Food)continue;
            int units=DryUnits(prize.Hold[i]);
            s.Set("taken"+i,units);s.Set("prizeHold"+i,units);s.Set("flagHold"+i,0);s.Set("ashore"+i,0);
        }
        s.Set("deadline",Day+8+ScienceGrade(n));
    }

    private static void PrizeMovement(SeatState s,int i,float moved,bool reverse)
    {
        string a=(reverse?"flagHold":"prizeHold")+i,b=(reverse?"prizeHold":"flagHold")+i;
        int share=Math.Min(DryUnits(moved),s.Read(a));
        s.Add(a,-share);s.Add(b,share);
    }
}

using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void HouseDesk(VBoxContainer panel,Nation n)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        string Name(int id)=>id==0?"Vacant":Sim.State.Citizens.TryGetValue(id,out var c)&&c.Nation==n.Id&&c.Health>0?
            c.PersonalName:"Absent";
        string Deadline(int day)=>day>0?new CampaignDate(day).ToString():"None";
        if(s.Number==14)
        {
            string Trust(int right)=>right switch{1=>"Residential trust · housebuilding +10%",2=>"Caravan franchise · trade +9%",_=>"No inherited right"};
            string next=V("claims")>0?"Hear the collateral petitions to restore recognition of the line.":
                V("inheritDue")>0?$"Obtain the witness’s seal by {Deadline(V("inheritDue"))} or release the commitment.":
                V("inheritSeal")>0?"Keep the registered heir in the succession. A different sovereign invalidates this filing.":
                V("line")==0?"Register a descendant or recognise a collateral household.":"Seek a consenting alliance and a witness from a third household.";
            var details=RoyalRoll(panel,"MaternalRoll","the maternal register",
                $"Line {V("matron")}   ·   Alliances {V("alliances")}/6   ·   Inheritances {V("inheritances")}",next,
                "Compare recognised descent with legal succession and review living marriages, witnesses and exemptions.");
            SeatLine(details,$"Registered   {Name(V("line"))}   ·   Designated   {Name(n.Ministry.CrownHeir)}",Ui.Paper,14);
            SeatLine(details,"Current reign   ·   "+Trust(V("inheritRight"))+(V("claims")>0&&V("inheritRight")!=0?" · suspended":""),Ui.Gold,14);
            if(V("inheritDue")>0)
                SeatLine(details,"Witness   "+Name(V("inheritWitness"))+"   ·   "+(V("inheritForm")==1?
                    $"{V("inheritWood")} wood at the capital":"4 gold shared by the couple"),Ui.Paper,14);
            if(V("inheritSeal")>0)SeatLine(details,"Sealed for accession   ·   "+Trust(V("inheritSeal")),Ui.Green,14);
            int recorded=0;
            for(int i=0;i<12;i++)
            {
                int a=V("spouseA"+i),b=V("spouseB"+i);
                if(a==0)continue;
                recorded++;
                SeatLine(details,Name(a)+"   +   "+Name(b)+(a==V("line")||b==V("line")?"   ·   Registered branch":""),Ui.Paper,14);
            }
            if(recorded==0&&V("matched")>0)SeatLine(details,"Last alliance   ·   "+Name(V("matched"))+"   +   "+Name(V("spouse")),Ui.Paper,14);
            SeatLine(details,"The charter follows the recorded parent. Admitting a collateral branch preserves its family history. Growth rises by 3% for each recognised alliance.",Ui.Muted,14);
            return;
        }
        string Provision(int id)=>id switch{1=>"District circuit · roadworks +13%",2=>"Travelling archive · research +11%",_=>"Plain rotation"};
        bool disputed=V("extensions")>1||V("reneged")>0;
        string advice=disputed?"Resolve the breach to restore support for the current term.":V("nextHouse")==0?
            "Negotiate the next house’s turn. Your representative becomes deputy.":V("rotationDay")<=Sim.Day?
            "The hearing window has closed. Review the accession or settle the dispute.":
            $"Convene by {Deadline(V("rotationDay")-1)}. The charter selects the sovereign. Any eligible member of the promised house can fulfil the pact.";
        var roll=RoyalRoll(panel,"RotationRoll","the rotation register",
            $"Promised line {V("nextHouse")}   ·   Kept {V("accords")}   ·   Lost terms {V("lostTerms")}",advice,
            "Check the promised house, representative, deadline and conditions carried into the incoming reign.");
        SeatLine(roll,$"Representative   {Name(V("partner"))}   ·   Deputy   {Name(n.Ministry.Deputy)}",Ui.Paper,14);
        SeatLine(roll,"Next succession   "+Deadline(n.Leader?.NextDay??0)+"   ·   Pact deadline   "+Deadline(V("rotationDay")),Ui.Paper,14);
        SeatLine(roll,"Current term   ·   "+Provision(V("houseOffice"))+(disputed&&V("houseOffice")>0?" · suspended":""),Ui.Gold,14);
        int condition=V("circuitPromise");
        if(condition==1)SeatLine(roll,"Keep the district free   ·   "+(Sim.State.Settlements.GetValueOrDefault(V("circuitDistrict"))?.Name??"Unavailable"),Ui.Paper,14);
        if(condition==2)SeatLine(roll,"Retain the archivist   ·   "+Name(V("circuitClerk")),Ui.Paper,14);
        SeatLine(roll,$"Previous line {V("formerClan")}   ·   Latest accession {V("lastClan")}   ·   Three-house circuits {V("circuits")}",Ui.Paper,14);
        SeatLine(roll,"A second extension breaks confidence. Withdraw a failing condition before the transfer to keep the basic agreement. Materials and fees stay spent.",Ui.Muted,14);
    }

    private void VerifyHouseDesk()
    {
        VerifyRoyalRoll(Government.MatrilinealKingdom,"MaternalRoll","the maternal register","lineage");
        VerifyRoyalRoll(Government.RotatingCrown,"RotationRoll","the rotation register","pact");
    }
}

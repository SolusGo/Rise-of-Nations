using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void CheckCivicCases(Balance rules)
    {
        RuralTrial Copy(RuralTrial g)=>new(Load(rules,g.Sim.Save()));
        Settlement District(RuralTrial g)
        {
            var house=g.Build(B.House,10,6);
            var t=g.Sim.AddSettlement(0,house.Position,house.Id,"Elm ward");
            house.Settlement=t.Id;t.Loyalty=65;t.Residents=5;
            return t;
        }
        void Hearing()
        {
            var g=ProvinceTrial(rules,26);
            ProvincePlay(g,"yards","yards","yards","homes","hear-1");
            ProvinceReject(g,"reapportion");g=Copy(g);g.Next(2);g.Act("reapportion");
            g.Need(g.R("homes")==2&&g.R("yards")==2&&g.R("allocation")==1,"Redistribution did not preserve the seat count.");
            g.Next();ProvinceReject(g,"reapportion");ProvinceInvalid(g,"allocation",2);
        }
        void Charter()
        {
            var g=ProvinceTrial(rules,27);
            ProvincePlay(g,"public","private","cosign");g=Copy(g);
            var a=g.Sim.State.Citizens[g.R("sponsorA")];var b=g.Sim.State.Citizens[g.R("sponsorB")];
            ProvinceInvalid(g,"sponsorB",a.Id);
            var lost=Copy(g);lost.Sim.State.Citizens[b.Id].Health=0;lost.Next();
            lost.Act("accord");lost.Need(lost.R("domestic")==0&&lost.R("sponsorA")==0,"Absent signer credited.");
            int trust=g.S.Trust;g.Act("accord");
            g.Need(g.S.Trust==trust+10&&g.R("domestic")==1&&a.Happiness==79&&b.Happiness==79,"Co-signers received no benefit.");
        }
        void Square()
        {
            var g=ProvinceTrial(rules,28);var town=District(g);
            var visitors=g.Sim.Trials(g.N).ToArray();
            foreach(var p in visitors)p.Position=town.Center;
            g.Sim.RefreshPeople();g.Act("square-"+town.Id);
            g=Copy(g);g.Next();ProvinceInvalid(g,"convene",0);
            var lost=Copy(g);lost.Sim.State.Settlements[town.Id].AbandonedDay=lost.Sim.Day;
            ProvinceReject(lost,"session1");lost.Next();lost.Need(lost.R("missed")==1&&lost.R("square")==0,"Lost site retained a sitting.");
            g.Act("session1");g.Need(g.R("lastSquare")==town.Id&&g.R("attendedYes")==visitors.Length&&g.Sim.State.Settlements[town.Id].Loyalty==69,"Incorrect local vote.");
        }
        void Kitchen()
        {
            var g=ProvinceTrial(rules,29);var p=g.Sim.Trials(g.N).First();p.Hunger=27;g.N.Stock[(int)R.Food]=0;
            ProvincePlay(g,"volunteers");ProvinceReject(g,"kitchen");g.N.Stock[(int)R.Food]=60;int days=g.R("service");
            g.Act("kitchen");g.Need(g.R("diner")==p.Id&&g.R("kitchens")==1&&g.R("service")==days-2&&p.Hunger==15&&
                Math.Abs(g.N.Amount(R.Food)-60+rules.Meal)<.001,"Unpaid meal or wrong household.");
            ProvinceInvalid(g,"kitchens",2);Copy(g).Validate();
        }
        void Repeal()
        {
            var g=ProvinceTrial(rules,30);g.Act("issue2");g.Next(3);g.Need(g.R("binding")==2,"Defence lost the original vote.");
            g.N.Ministry.Approval=0;g.Act("repeal");g=Copy(g);ProvinceInvalid(g,"repeal",1);
            var fails=Copy(g);fails.S.Trust=5;fails.Next(3);
            fails.Need(fails.R("binding")==2&&fails.R("rejected")==1,"Low turnout overturned a mandate.");
            g.Next(3);g.Need(g.R("binding")==0&&g.R("rescinded")==1&&g.R("lastMotion")==2,"Repeal did not unwind the original mandate.");
        }
        void Sharing()
        {
            var g=ProvinceTrial(rules,31);g.First("share");g.Next();g.N.Money.LastTax=3.7f;g.Act("index");g=Copy(g);
            double before=g.N.Treasury;var who=g.Sim.FederalRecipient(g.N,g.Sim.CollectiveTown(g.N,g.R("member"))!)!;
            float wealth=who.Wealth;g.Next();
            g.Need(g.R("lastTransfer")==1&&g.R("lastRecipient")==who.Id&&who.Wealth==wealth+1&&g.N.Treasury==before-1,"Incorrect wage tax share.");
            g.N.Money.LastTax=0;g.N.SetTreasury(0);g.Next(3);g.Need(g.R("arrears")==0&&g.R("paid")==1,"Debt charged without receipts.");
            g.N.Money.LastTax=60;g.Next(3);g.Need(g.R("arrears")==2,"Grant exceeded its cap.");ProvinceInvalid(g,"variable",2);
        }
        void Remedy()
        {
            var g=ProvinceTrial(rules,32);ProvincePlay(g,"limit","bench");g.N.Tax=.15f;g.Next(2);
            g=Copy(g);var p=g.Sim.Trials(g.N).First(x=>x.Id!=g.R("justice"));p.Wealth=0;
            double before=g.N.Treasury;g.Act("redress");
            g.Need(p.Wealth==3&&g.N.Treasury==before-3&&p.Id==g.R("claimant"),"Redress went to the wrong resident.");
            g.Next();ProvinceReject(g,"redress");ProvinceInvalid(g,"remedy",2);
        }
        void Works()
        {
            var g=ProvinceTrial(rules,33);var partner=District(g);var town=g.Sim.VotingTowns(g.N).First(x=>x.Capital);
            var old=g.Sim.AddBuilding(0,B.Road,g.N.Capital+new Point(3,0),.2f);
            ProvincePlay(g,"host"+town.Id,"joint-"+partner.Id);
            ProvinceReject(g,"crew-"+old.Id);
            var road=g.Sim.AddBuilding(0,B.Road,g.N.Capital+new Point(5,0),.2f);
            g.Act("crew-"+road.Id);g=Copy(g);ProvinceInvalid(g,"partnerTown",0);
            road=g.Sim.State.Buildings[road.Id];var builder=g.Sim.Trials(g.N).First();builder.Position=g.Sim.BuildingEntrance(road);
            g.Need(g.Sim.LeagueCrew(road)&&!g.Sim.LeagueCrew(old),"Crew did not follow its assigned road.");
            var plain=Copy(g);plain.Sim.State.Settlements[partner.Id].Loyalty=40;var other=plain.Sim.State.Buildings[road.Id];
            var p=plain.Sim.State.Citizens[builder.Id];plain.Sim.BuildAt(p,other,.1f);g.Sim.BuildAt(builder,road,.1f);
            g.Need(other.Progress>.2f&&Math.Abs((road.Progress-.2f)/(other.Progress-.2f)-1.35f)<.001,"Joint builders ignored loyalty.");
            road.Progress=1;g.Next(4);g.Need(g.R("crew")==0&&g.R("joint")==1,"Crew persisted or league was not credited.");
        }
        void Supply()
        {
            var g=ProvinceTrial(rules,34);var p=g.Sim.RepublicVolunteers(g.N).First();
            g.N.Ministry.Cabinet[Portfolio.Culture]=new(p.Id,1,60,60,0,0);
            g.S.Census.Begin();g.S.Census.Add(p,PoliticalInterest.Labour);
            ProvincePlay(g,"ally0","confidence");
            g.Act("surety-"+p.Id);g=Copy(g);ProvinceInvalid(g,"underwriter",0);
            g.N.Ministry.Approval=55-35*g.S.Census.Members[0]/Math.Max(1,g.S.Census.Adults);
            var lost=Copy(g);lost.N.Ministry.Cabinet.Clear();lost.N.Ministry.Approval=55-35*lost.S.Census.Members[0]/Math.Max(1,lost.S.Census.Adults);
            int start=lost.S.Legitimacy;lost.Next();g.Next();
            g.Need(g.R("survived")==1&&g.R("lastConfidence")==57&&g.R("surety")==0,"Guarantee did not secure the vote.");
            lost.Need(lost.R("minority")==1&&lost.R("lastConfidence")==45&&lost.S.Legitimacy<=start-6,"Dismissed minister kept voting.");
        }
        void Lot()
        {
            var g=ProvinceTrial(rules,35);ProvincePlay(g,"draw","listen");var outgoing=g.Sim.State.Citizens[g.R("senator")];
            ProvinceReject(g,"rotate");var next=g.Sim.RepublicVolunteers(g.N).First(c=>c!=outgoing);next.Wealth=5;
            int end=g.R("term");g.Act("rotate");g=Copy(g);
            g.Need(g.R("senator")==next.Id&&g.R("term")==end&&g.R("mandate")==0&&g.Sim.State.Citizens[outgoing.Id].Wealth==42,"Incorrect rotation.");
            g.Next();ProvincePlay(g,"listen");ProvinceReject(g,"rotate");g.Next(end-g.Sim.Day);
            g.Need(g.R("heard")==2&&g.R("senator")==0&&g.R("lastLot")==next.Id,"Term failed to expire.");ProvinceInvalid(g,"handoffs",2);
        }
        RunProvinceCases([("026 Districts",Hearing),("027 Co-signers",Charter),("028 Square",Square),("029 Kitchen",Kitchen),
            ("030 Repeal",Repeal),("031 Tax sharing",Sharing),("032 Redress",Remedy),("033 Works",Works),("034 Cabinet",Supply),("035 Rotation",Lot)]);
    }
}

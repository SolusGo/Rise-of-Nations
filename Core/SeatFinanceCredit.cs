using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;
public sealed partial class Simulation
{
    private sealed partial class Finance
    {
        void Cooperative()
        {
            var town=Town();
            if(b==null)
            {
                if(!Due())return;
                bool hit=town!=null && (R("policy")==1?Output(Resource.Food):town.Residents>R("people")||s.Census.Unhoused<R("homeless"));
                int repaid=0;
                if(Local("delegate") is {} borrower)
                {
                    repaid=(int)Math.Clamp(borrower.Wealth-1,0,hit?2:4);
                    borrower.Wealth-=repaid;Credit(repaid);
                }
                if(hit)MandateLoyalty(town!,5);
                ProcessDay(hit?1:0,"Cooperative ballot",$"Regional objective delivered. Loyalty +5. Repaid {repaid}.",$"Region missed its objective. Repaid {repaid}.","ratified");
                return;
            }
            var voters=Members().Take(4+era).ToArray();
            int food=voters.Count(c=>c.Home>0 && (c.Hunger>0||c.Happiness>=45));
            Show("One member, one vote",$"{town?.Name??"Choose a region"} · food votes {food} · housing {voters.Length-food} · approved {(R("policy")==1?"food":R("policy")==2?"housing":"none")} · due {R("due")}\nMembers select harvest or housing. Regional credit supports the winning sector by 10% for six days.",
                "Regional consent",R("ratified")>=3,"The region rejected its results. Reopen the ballot.");
            foreach(var t in sim.VotingTowns(n))Choice("district"+t.Id,"Nominate "+t.Name,"Select a regional credit district and reset the vote.",0,town==null?12:0,
                ()=>{Set("town",t.Id);Set("policy",0);},town==t||R("due")>0?"Current district or active loan.":null);
            Choice("ballot","Convene members","Adopt the majority priority with food winning ties. Clear six risk.",3,Crisis||R("policy")==0?14:0,
                ()=>{Set("policy",food*2>=voters.Length?1:2);Risk(-6);},town==null||voters.Length<2||R("due")>0?"Needs a district and two members outside a loan term.":null);
            var delegatee=voters.Where(c=>town!=null&&c.Position.DistanceTo(town.Center)<50).MinBy(c=>c.Wealth);
            Choice("regional","Issue local credit","Advance four to "+delegatee?.PersonalName+". Repay two on success or four on failure, protecting the last household gold.",4,12,
                ()=>{delegatee!.Wealth+=4;Set("delegate",delegatee.Id);Set("people",town!.Residents);Set("homeless",s.Census.Unhoused);Set("due",Day+6);},
                delegatee==null||R("policy")==0||R("due")>0?"Needs a local member and approved priority.":null);
        }

        void Mutual()
        {
            var owner=Local("insured");
            var home=sim.State.Buildings.GetValueOrDefault(R("home"));
            var town=Town();
            if(b==null)
            {
                if(owner==null){Set("insured",0);Set("claim",0);return;}
                if(R("claim")!=0){if(Pool<R("claim"))Risk(2);return;}
                bool damage=home==null||home.Health<R("health")||owner.Home!=R("home");
                bool loss=R("town")>0&&(town==null||town.Residents<R("people"));
                if(damage||loss){Set("claim",damage?5:3);Set("checked",0);Report("Loss reported",damage?"Insured dwelling lost or damaged.":"The district lost residents.");}
                return;
            }
            var client=Members().Where(c=>c.Wealth>=2 && c.Home>0 && sim.State.Buildings.ContainsKey(c.Home)).MaxBy(c=>c.Wealth);
            Show("Household indemnity",$"Insured {owner?.PersonalName??"vacant"} · claim {R("claim")} gold · paid {R("claims")}\nNon-refundable premiums buy cover for actual home damage or district losses. Unfunded claims raise risk each day.",
                "Mutual relief",R("claims")>=2,"Unfunded claim. Add reserves and settle.");
            Open();
            Choice("insure","Register "+client?.PersonalName,"Collect one non-refundable household premium and record current home condition.",0,11,()=>{
                var house=sim.State.Buildings[client!.Home];var district=sim.SettlementOf(house)??sim.VotingTowns(n).FirstOrDefault();
                client.Wealth--;Deposit(1);Set("insured",client.Id);Set("home",house.Id);Set("health",(int)house.Health);Set("shored",0);
                Set("town",district?.Id??0);Set("people",district?.Residents??0);
            },owner!=null||client==null?"Requires an uncovered household with two gold.":null);
            Choice("survey","Survey the loss","Approve verified loss for payment and ease risk by two.",3,14,()=>{Set("checked",1);Risk(-2);},
                R("claim")==0||R("checked")>0?"No unchecked loss.":null);
            Choice("indemnify","Pay the household","Pay the assessed claim in full, close the policy and clear eight risk.",0,16,
                ()=>{ResolveClaim("insured",R("claim"));Set("insured",0);Set("claim",0);Risk(-8);Add("claims");},
                owner==null||R("claim")==0||R("checked")==0||Pool<R("claim")?"Assess the loss and fund the whole claim.":null);
        }

        void Merchant()
        {
            int partner=R("partner")-1;
            bool Known(Nation other)=>other.Id!=n.Id && other.AbsorbedBy==null && sim.KnowsNation(n.Id,other.Id) && (!sim.HasDiplomacy||!sim.MayFight(n.Id,other.Id));
            if(b==null)
            {
                if(R("due")==0)return;
                bool trade=false;
                if((uint)partner<sim.State.Nations.Count && Known(sim.State.Nations[partner]))
                {
                    var capital=sim.State.Nations[partner].Capital;
                    bool Loaded(Vessel v)=>v.Nation==n.Id&&v.Health>0&&v.Crew.Length>0&&v.Hold.Any(h=>h>0);
                    var ship=sim.State.Vessels.GetValueOrDefault(R("vessel"));
                    if(ship==null || !Loaded(ship))
                    {
                        ship=sim.State.Vessels.Values.FirstOrDefault(v=>Loaded(v)&&v.Position.DistanceTo(capital)>=40);
                        Set("vessel",ship?.Id??0);
                    }
                    trade=sim.State.Treaties.Values.Any(t=>t.Proposer==partner&&t.Receiver==n.Id&&t.LastDeliveryDay>=R("start")&&t.NetPrice>0) ||
                        ship!=null && ship.Position.DistanceTo(capital)<40;
                }
                if(!trade&&!Due())return;
                if(trade){Credit(6);Income(2+era);}else if(R("cover")>0)Credit(4);
                ProcessDay(trade?1:0,"Merchant acceptance","Overseas trade returned six gold plus market receipts.","Expedition overdue. Covered journeys salvage four gold.","voyages");return;
            }
            Show("Overseas bills of exchange",$"Partner #{partner} · maturity {R("due")} · cover {R("cover")} · voyages {R("voyages")}\nFinance an export shipment or bring a laden crewed ship within 40 of the target capital. Six gold is at risk. Active bills improve sailing 12%.",
                "International clearing",R("voyages")>=3,"Expedition loss. Underwrite the next consignment.");
            foreach(var host in sim.State.Nations.Where(Known))Choice("bill"+host.Id,"Finance · "+host.Name,$"Return six plus up to {2+era} market gold on actual delivery before day {Day+10+era}.",6,
                R("caseDays")==0 && sim.State.Treaties.Values.Any(t=>t.Proposer==host.Id&&t.Receiver==n.Id&&t.Ended==null&&t.NetPrice>0&&IsSupplyTreaty(t.Kind))?9:0,
                ()=>{
                    bool settled=sim.State.Treaties.Values.Any(t=>t.Proposer==host.Id&&t.Receiver==n.Id&&t.LastDeliveryDay==Day&&t.NetPrice>0);
                    Set("partner",host.Id+1);Set("start",Day+(settled?1:0));Set("due",Day+10+era);Set("cover",R("insured"));Set("insured",0);Set("vessel",0);
                },R("due")!=0?"Outstanding voyage.":null);
            Choice("underwrite","Underwrite a voyage","Prepay cover for the next voyage, salvage four on default and clear six risk.",4,Crisis?16:0,
                ()=>{Set("insured",1);Risk(-6);},R("insured")>0&&!Crisis?"Already underwritten.":null);
            Choice("recall","Recall outstanding credit","Salvage two gold and close the bill for a three-trust loss.",0,0,()=>{Credit(2);Set("due",0);Report("Recall","Bill cancelled.",-3);},R("due")==0?"No outstanding credit.":null);
            Choice("directory","Prepare the trade directory","Improve Commerce standing by two and prepare a freight survey. No foreign shipment is required.",2,
                R("caseWins")==0 && R("caseDays")==0 && R("insured")==0 && R("due")==0?8:0,
                ()=>{MandateRelation(s,(int)PoliticalInterest.Commerce,2);Set("directory",1);},R("directory")!=0?"Directory prepared.":null);
        }

        void Development()
        {
            int Count(int type)=>Buildings().Count(x=>x.Kind==(type==1?B.Road:B.House));
            if(b==null)
            {
                if(R("due")==0)return;
                var client=Local("builder");
                bool completed=Count(R("project"))>R("base") && client!=null && client.Wealth>=5;
                if(!completed&&!Due())return;
                if(completed){client!.Wealth-=4;Credit(4);}
                ProcessDay(completed?1:0,"Works loan","Contractor repaid four gold on completion.","Milestone failed. The contractor retains the advance.","works");return;
            }
            var contractor=Members().MaxBy(c=>c.Worked);
            Show("Milestone lending",$"Builder {Local("builder")?.PersonalName??"vacant"} · term {R("due")} · completions {R("works")}\nContractors receive five gold. Complete a new structure to recover four and leave one wage. Construction in the financed sector accelerates 15%.",
                "Public works financier",R("works")>=4,"Loan default. Inspect the next scheme.");
            foreach(int p in new[]{1,2})Choice("scheme"+p,p==1?"Road scheme":"Housing loan",$"Advance five to {contractor?.PersonalName}. Complete one new structure in {7+era} days.",5,
                sim.ReviewSites(n.Id).Any(x=>x.Nation==n.Id&&!x.Complete&&x.Kind==(p==1?B.Road:B.House))?10:0,()=>{
                    contractor!.Wealth+=5;Set("builder",contractor.Id);Set("project",p);Set("base",Count(p));Set("due",Day+7+era);Set("extended",0);
                },R("due")>0||contractor==null?"Needs an available contractor and no outstanding loan.":null);
            Choice("inspect","Inspect the scheme","Extend one active deadline by four days or review a default. Clear six risk.",3,Crisis||R("due")==Day+1?14:0,
                ()=>{if(R("due")>0){Add("due",4);Set("extended",1);}Risk(-6);},!Crisis&&(R("due")==0||R("extended")>0)?"No outstanding inspection.":null);
        }

        void Stock()
        {
            int quote=s.Read("quote",5),held=R("shares");
            if(b==null)
            {
                int flow=(Output(Resource.Food)?1:0)+(Output(Resource.Wood)?1:0);
                int move=flow-1+Math.Sign(s.Trust-55);
                int close=Math.Clamp(quote+move,1,10);
                Set("prior",quote);Set("quote",close);
                if(close<=2)Risk(3);else if(close>=5)Risk(-1);
                return;
            }
            var buyer=Members().Where(c=>c.Wealth>quote).MaxBy(c=>c.Wealth);
            Show("Producers’ share index",$"Prior {R("prior")} · quote {quote} · held {held}/{2+era} · trades {R("trades")}\nFood and timber output plus public trust move daily valuations. Each point above or below five changes industry by 1%. Sales require an actual buyer.",
                "An orderly market",R("trades")>=6&&quote>=6,"Price collapse. Disclose audited accounts.");
            // Open one position on a rising close only with actual demand.
            // A simultaneous producer shortage or payroll gap rules it out.
            bool rising=held==0 && quote is 5 or 6 && R("prior")>0 && quote>R("prior") &&
                buyer is {Wealth:>7} && (Output(Resource.Wood)||Output(Resource.Food)) &&
                n.MissedPay is not {Count:>0} && n.Treasury>=s.Reserve+25;
            Choice("bid","Subscribe at the current quote","Fund one producer share at market value.",quote,quote<=4?10:rising?7:0,()=>Add("shares"),held>=2+era?"Holding limit.":null);
            Choice("ask","Sell to "+buyer?.PersonalName,$"Receive {quote} gold from a household and transfer the share.",0,quote>=7?12:0,
                ()=>{buyer!.Wealth-=quote;Credit(quote);Add("shares",-1);Add("trades");},buyer==null||held<=(R("caseDays")>0?1:0)?"Needs a solvent buyer and one unreserved share.":null);
            Choice("disclose","Publish audited accounts","Restore three quote points, up to ten. Clear seven risk.",3,Crisis?16:0,
                ()=>{Set("quote",Math.Min(10,quote+3));Risk(-7);},quote>=5&&!Crisis?"Market already orderly.":null);
        }
    }
}

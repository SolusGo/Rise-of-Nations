using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class Finance
    {
        // Memoise only the original parties and terms, never a balance. All
        // title, solvency, stock and reserve tests run again at settlement.
        void Covenant(string id,string title,string detail,int price,int priority,string? problem,
            int days,int party=0,int basis=0,int mark=0,Action? start=null)
        {
            int pending=R("caseDays");
            string report=pending==0?"closed":$"{pending} reviews left";
            b!.Describe(b.Title,b.Briefing+$"\n{title} · {report} · settled {R("caseWins")}");
            Choice(id,title,pending==0?detail:s.Log.LastOrDefault(x=>x.Subject==title)?.Text??detail,price,priority,()=>
            {
                start?.Invoke();
                Set("caseDays",days);Set("caseParty",party);Set("caseBase",basis);Set("caseMark",mark);
            },pending>0?"An agreement is in force.":problem);
        }
        Citizen? Signer(int id)=>sim.Competitor(n,id) is {} c && MandateCivilian(c) && c.Migration==null && c.Hunger<20?c:null;
        void ContractBoard()
        {
            switch(s.Number)
            {
                case 226:
                    var borrower=Signer(R("borrower"));
                    Covenant("amortise","Agree staged repayment",$"{borrower?.PersonalName} offers one gold on each of two days. Retain a household floor of two. These payments reduce the final debt and never touch the deposit.",0,13,
                        borrower==null || borrower.Wealth<4 || R("due")<Day+3 || R("early")!=0?"Needs a solvent borrower with three days left and no instalments.":null,2,borrower?.Id??0);
                    break;
                case 227:
                    var bidders=Members().Where(c=>c.Id!=R("last") && c.Wealth>=3).OrderByDescending(c=>c.Wealth).Take(2).ToArray();
                    int floor=s.Read("floor",2);
                    Covenant("sealed","Invite sealed bids",$"Reserve {floor}. Two bidders compete for two timber in two days. Production and promotion lift household bids. The winner pays the runner-up price or reserve, whichever is greater.",1,
                        Has(Resource.Wood,10)?9:0,bidders.Length<2 || !Has(Resource.Wood,2)?"Needs two solvent bidders and two local wood.":null,2,
                        bidders.FirstOrDefault()?.Id??0,bidders.LastOrDefault()?.Id??0,floor);
                    break;
                case 228:
                    Covenant("corridor","Enforce a price corridor",$"For {2+era} days retire up to two notes daily when circulation exceeds household absorption. Otherwise ease pressure by two. No gold is created.",2,
                        R("pressure")>=3?14:0,R("notes")==0?"Issue operating notes first.":null,2+era);
                    break;
                case 229:
                    Covenant("pair","Link farms and sawmills","Keep both holdings and produce food and timber on two consecutive days. Clear five risk and gain five Industry support. Failure adds two risk.",1,
                        Output(Resource.Food)&&Output(Resource.Wood)&&R("risk")>0?12:0,R("units1")==0 || R("units2")==0?"Hold timber and crops together.":null,2);
                    break;
                case 230:
                    var district=Town();
                    Covenant("hearing","Hear the district",$"Keep the delegate near {district?.Name} for two days. Local progress on the elected priority adds {2+era} loyalty. Inaction costs two loyalty.",1,
                        district?.Loyalty<90?11:0,district==null || Signer(R("delegate"))==null || R("due")<Day+2 || R("caseLast")==R("due")?
                        "Requires an active local delegate and two days left. One hearing per loan.":null,2,R("delegate"),R("town"),start:()=>Set("caseLast",R("due")));
                    break;
                case 231:
                    var house=sim.InstitutionSite(n,R("home"));
                    Covenant("shore","Commission emergency repairs",$"Use two local wood. Restore up to {10+era*3}% of the insured home after two days. The assessed claim remains payable independently.",2,17,
                        house==null || house.Health>=R("health") || R("claim")!=5 || R("checked")==0 || R("shored")!=0 || !Has(Resource.Wood,2)?
                        "Requires an assessed, damaged home and two local wood. One commission per claim.":null,2,R("home"),R("health"),
                        start:()=>{Use(Resource.Wood,2);Set("shored",1);});
                    break;
                case 232:
                    var agent=Members().MaxBy(c=>c.Worked);
                    Covenant("survey-route","Prepare a freight survey",$"{agent?.PersonalName} checks loading plans for two days at a cost of two timber. Gain cover on the next bill. Only real foreign deliveries count as voyages.",2,
                        R("caseWins")==0?12:7,agent==null || R("directory")==0 || R("insured")!=0 || R("due")>0 || !Has(Resource.Wood,2)?
                        "Prepare a directory, retain an agent and two local wood, and leave the next bill uninsured.":null,2,agent?.Id??0,start:()=>{Use(Resource.Wood,2);Set("directory",0);});
                    break;
                case 233:
                    B kind=R("project")==1?B.Road:B.House;
                    var site=R("due")>0?sim.ReviewSites(n.Id).FirstOrDefault(x=>x.Nation==n.Id && x.Kind==kind && !x.Complete && x.Health>0):null;
                    Covenant("surety","Name a works milestone",$"Name {kind} #{site?.Id} for a three-day guarantee. A healthy completion must also repay the active loan. Gain six Industry support or add three risk.",1,11,
                        site==null || R("due")<Day+1 || Local("builder")==null?"Requires a financed work under construction and a local borrower.":null,
                        Math.Clamp(R("due")-Day,1,3),site?.Id??0,R("works"));
                    break;
                case 234:
                    int ask=Math.Min(10,s.Read("quote",5)+1);
                    var buyer=Members().Where(c=>c.Wealth>ask).MaxBy(c=>c.Wealth);
                    Covenant("limit","Place a limit sale",$"Reserve one share for {buyer?.PersonalName} at a minimum price of {ask}. Execute at the actual quote within three closes if still affordable.",0,
                        ask<=7?12:0,R("shares")==0 || buyer==null?"Requires a held share and a willing solvent buyer.":null,3,buyer?.Id??0,ask);
                    break;
                case 235:
                    Covenant("call","Call a funded bond","Pay the existing creditor tomorrow from the full sinking fund. Give up the construction benefit early for four Commerce support.",1,Crisis?14:8,
                        R("debt")==0 || Pool!=R("debt") || R("due")<Day+2?"Fully fund a bond with two days left.":null,
                        1,R("bondholder"),R("redeemed"),start:()=>Set("due",Day+1));
                    break;
                case 236:
                    var candidate=Enumerable.Range(0,R("members")).Select(i=>Local("member"+i)).OfType<Citizen>().Where(c=>c.Id!=R("last")).MinBy(c=>c.Wealth);
                    Covenant("priority","Vote on a hardship grant",$"Give {candidate?.PersonalName} two days to establish need. If still the poorest eligible member, transfer the circle once and gain four Labour support. Withdrawal keeps claims refundable.",0,
                        candidate?.Home==0?15:11,candidate==null || Crisis?"Convene a solvent circle with a new recipient.":null,2,candidate?.Id??0,R("joined"));
                    break;
                case 237:
                    var assistant=Members().FirstOrDefault(c=>c.Id!=R("inventor"));
                    Covenant("partner","Commission an independent test",$"Spend one timber. Keep {assistant?.PersonalName} and the founder available through two reviews. A working assistant or current wood output adds two proof before the next patent assessment.",2,
                        Output(Resource.Wood)||assistant?.Worked>0?12:0,assistant==null || R("due")<Day+3 || R("caseLast")==R("due") || !Has(Resource.Wood,1)?
                        "Needs an independent assistant, timber and three days left in the trial. Once per venture.":null,2,assistant?.Id??0,R("inventor"),
                        start:()=>{Use(Resource.Wood,1);Set("caseLast",R("due"));});
                    break;
                case 238:
                    int sector=R("estate1")>=R("estate2")?1:2;
                    var town=sim.VotingTowns(n).MinBy(t=>t.Loyalty);
                    Covenant("deed","Endow a district",$"Surrender one vested {(sector==1?"farm":"timber")} estate for permanent public use in {town?.Name}. Maintain meal coverage of 95% for two days to gain {6+era} loyalty and six Regional support.",1,
                        town?.Loyalty<75 && n.MealCoverage>=.95f?11:0,town==null || R("estate"+sector)==0?"Vest a productive estate and retain a district.":null,
                        2,town?.Id??0,sector,start:()=>Add("estate"+sector,-1));
                    break;
                case 239:
                    Covenant("match","Match worker contributions","For each actual contribution over the next two days, transfer one more treasury gold above the reserve to the pension pool. A missed contribution receives no match.",0,
                        Pool<8?14:0,Local("worker")==null || Pool>=30 || n.Treasury<s.Reserve+1?"Needs a contributor, fund capacity and cash above the reserve.":null,
                        2,R("worker"),R("contributions"));
                    break;
                case 240:
                    var item=ContractGood(R("item"));
                    Covenant("wagon","Book a delivery cart",$"Check local stock tomorrow. Dispatch {R("size")} {item} only if still available. Return the posted margin once and settle at the agreed price. A failed collection leaves the contract outstanding.",1,
                        R("from")==Day+1?12:0,R("due")<=Day+1 || R("from")>Day+1 || !Has(item,R("size"))?"Requires nearby goods and an open window tomorrow.":null,
                        1,R("item"),R("due"));
                    break;
            }
        }
        static Resource ContractGood(int item)=>item==1?Resource.Wood:item==2?Resource.Stone:Resource.Iron;
        void SettleGoods()
        {
            Use(ContractGood(R("item")),R("size"));Deposit(-3);Credit(3);Income(R("strike"));Add("delivered");Set("due",0);Risk(-4);
        }
        void AwardCircle(Citizen member)
        {
            member.Wealth+=Pool;member.Happiness=Math.Min(100,member.Happiness+5);Set("last",member.Id);Add("grants");
            for(int j=0;j<R("members");j++)Set("share"+j,0);
            Set("pool",0);Set("members",0);Risk(-6);
        }
    }
}

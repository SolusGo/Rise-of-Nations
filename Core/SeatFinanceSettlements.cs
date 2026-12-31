namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class Finance
    {
        void ContractDay()
        {
            int party=R("caseParty"),basis=R("caseBase"),mark=R("caseMark");
            Add("caseDays",-1);
            bool last=R("caseDays")==0;
            void CloseCase(bool success,string detail,int risk=0)
            {
                Set("caseDays",0);Set("caseParty",0);Set("caseBase",0);Set("caseMark",0);
                if(success)Add("caseWins");
                Risk(risk);Report("Financial review",detail,success?1:0);
            }
            void Support(PoliticalInterest group,int points)=>MandateRelation(s,(int)group,points);
            switch(s.Number)
            {
                case 226:
                    if(R("due")==0 || R("borrower")!=party || Signer(party) is not {} debtor || debtor.Wealth<3)
                        CloseCase(false,"The borrower retained the household floor. Earlier instalments remain credited.");
                    else
                    {
                        debtor.Wealth--;Deposit(1);Add("early");
                        if(last)CloseCase(true,"Two instalments paid against the same principal.",-2);
                    }
                    break;
                case 227:
                    var one=Signer(party);var two=Signer(basis);
                    if(one==null || two==null || R("last")==party || R("last")==basis)
                        CloseCase(false,"One of the two bidders withdrew or already took another lot.");
                    else if(last)
                    {
                        int Bid(Citizen c)=>(int)Math.Clamp(c.Wealth-1,0,2+(c.Id+Day)%3+era/2+(Output(Resource.Wood)?1:0)+(R("fair")>0?2:0));
                        int left=Bid(one),right=Bid(two);
                        int price=Math.Max(mark,Math.Min(left,right));
                        if(!Has(Resource.Wood,2) || Math.Max(left,right)<price)
                        {CloseCase(false,"Stock or a qualifying bid was absent. No goods or gold transferred.",2);break;}
                        var buyer=left>=right?one:two;
                        Use(Resource.Wood,2);buyer.Wealth-=price;Credit(price);Set("price",price);Set("last",buyer.Id);Add("auctions");
                        CloseCase(true,$"{buyer.PersonalName} paid {price} gold for two timber.",-3);
                    }
                    break;
                case 228:
                    if(R("notes")==0){CloseCase(false,"The note issue was withdrawn.");break;}
                    int excess=R("notes")-2*s.Census.Adults-2*era;
                    if(excess>0)Add("notes",-Math.Min(excess,2));
                    else Set("pressure",Math.Max(0,R("pressure")-2));
                    if(last || R("notes")==0)CloseCase(true,"The price corridor closed. Only abstract notes and domestic pressure changed.",-2);
                    break;
                case 229:
                    if(!Output(Resource.Food) || !Output(Resource.Wood) || R("units1")==0 || R("units2")==0)
                        CloseCase(false,"The combined supply contract failed.",2);
                    else if(last){Support(PoliticalInterest.Industry,5);CloseCase(true,"Both domestic sectors delivered for two consecutive days.",-5);}
                    break;
                case 230:
                    if(sim.MandateTown(n,basis) is not {} town || Signer(party) is not {} representative ||
                        representative.Position.DistanceTo(town.Center)>=50)
                        CloseCase(false,"District or representative unavailable. No local ruling.");
                    else if(last)
                    {
                        bool hit=R("policy")==1?Output(Resource.Food):town.Residents>R("people") || s.Census.Unhoused<R("homeless");
                        MandateLoyalty(town,hit?2+era:-2);
                        CloseCase(hit,hit?"Members confirmed progress in their chosen sector.":"Members found no progress on their priority.");
                    }
                    break;
                case 231:
                    if(sim.InstitutionSite(n,party) is not {} house)CloseCase(false,"The original building cannot receive repairs.");
                    else if(last)
                    {
                        float before=house.Health;
                        float cap=sim.MaxStructureHealth(house);
                        house.Health=Math.Max(before,Math.Min(Math.Min(cap,basis),before+cap*(10+era*3)/100));
                        CloseCase(true,"Emergency work finished. Paid claims and premiums were unchanged.",-2);
                    }
                    break;
                case 232:
                    if(Signer(party)==null || R("due")!=0 || R("insured")!=0)
                        CloseCase(false,"The agent left or the next voyage was already financed or insured.");
                    else if(last)
                    {
                        Set("insured",1);Support(PoliticalInterest.Commerce,3);
                        CloseCase(true,"Loading plans secured cover. No partner, delivery or export receipt has been assumed.",-4);
                    }
                    break;
                case 233:
                    if(!sim.State.Buildings.TryGetValue(party,out var work) || work.Nation!=n.Id || work.Health<=0)
                        CloseCase(false,"The named works ceased to exist.",3);
                    else if(work.Complete && R("works")>basis)
                    {Support(PoliticalInterest.Industry,6);CloseCase(true,"The named milestone was completed and the borrower repaid the loan.",-3);}
                    else if(last || R("due")==0)CloseCase(false,"The named works did not meet their guarantee.",3);
                    break;
                case 234:
                    if(Signer(party) is not {} investor || R("shares")==0)CloseCase(false,"The sale lapsed. No transfer.");
                    else if(R("quote")>=basis && investor.Wealth>R("quote"))
                    {
                        int quote=R("quote");
                        investor.Wealth-=quote;Credit(quote);Add("shares",-1);Add("trades");
                        CloseCase(true,$"{investor.PersonalName} paid {quote} gold at the closing quote.");
                    }
                    else if(last)CloseCase(false,"Price or household funds fell short. The share remains held.");
                    break;
                case 235:
                    if(R("redeemed")>basis && R("bondholder")==party)
                    {Support(PoliticalInterest.Commerce,4);CloseCase(true,"The existing sinking fund cleared the early call.");}
                    else CloseCase(false,"Redemption failed. The creditor retains the original claim.");
                    break;
                case 236:
                    if(R("joined")!=basis || R("members")==0)CloseCase(false,"The savings circle already settled.");
                    else if(last)
                    {
                        var members=Enumerable.Range(0,R("members")).Select(i=>Local("member"+i)).OfType<Citizen>().ToArray();
                        var needy=members.Where(c=>c.Id!=R("last")).MinBy(c=>c.Wealth);
                        if(members.Length!=R("members") || needy==null || needy.Id!=party)
                        {CloseCase(false,"Eligibility changed. The shares remain fully refundable.");break;}
                        AwardCircle(needy);Support(PoliticalInterest.Labour,4);
                        CloseCase(true,$"The circle transferred its savings once to {needy.PersonalName}.");
                    }
                    break;
                case 237:
                    if(R("due")==0 || Local("inventor")?.Id!=basis || Signer(party) is not {} helper)
                        CloseCase(false,"The original partnership ended before testing.");
                    else if(last)
                    {
                        bool pass=helper.Worked>0 || Output(Resource.Wood);
                        if(pass)Add("proof",2);
                        CloseCase(pass,pass?"Independent testing supplied two proof.":"Neither prototype work nor timber output was recorded.");
                    }
                    break;
                case 238:
                    if(sim.MandateTown(n,party) is not {} district || n.MealCoverage<.95f)
                        CloseCase(false,"A shortage or district loss interrupted the endowment. The deed remains public.",2);
                    else if(last)
                    {MandateLoyalty(district,6+era);Support(PoliticalInterest.Regional,6);CloseCase(true,$"{district.Name} accepted the public estate.");}
                    break;
                case 239:
                    if(R("worker")==party && R("contributions")>basis && n.Treasury>=s.Reserve+1 && Pool<35)
                    {
                        n.Spend(Resource.Gold,1);Deposit(1);Add("caseMark");
                    }
                    Set("caseBase",R("contributions"));
                    if(last || R("worker")!=party)
                        CloseCase(R("caseMark")>0,$"Employer match paid {R("caseMark")} gold into pension reserves.");
                    break;
                case 240:
                    if(R("due")==basis && R("item")==party && Day>=R("from") && !Due() && Has(ContractGood(party),R("size")))
                    {SettleGoods();CloseCase(true,"The cart delivered the contracted lot and released its margin.");}
                    else CloseCase(false,"No cart delivery. The original contract terms still govern any open position.");
                    break;
            }
        }
    }
}

internal static class SeatFinanceContracts
{
    internal static void Validate(SeatState s)
    {
        int d=s.Read("caseDays"),a=s.Read("caseParty"),b=s.Read("caseBase"),m=s.Read("caseMark");
        bool ok=d==0?a==0 && b==0 && m==0:s.Number switch
        {
            226=>d<=2 && a>0 && b==0 && m==0 && a==s.Read("borrower") && s.Read("early")+d==2,
            227=>d<=2 && a>0 && b>0 && a!=b && m is >=1 and <=6,
            228=>d<=6 && a+b+m==0,
            229=>d<=2 && a+b+m==0,
            230 or 231 or 236=>d<=2 && a>0 && b>0 && m==0,
            232=>d<=2 && a>0 && b+m==0,
            233=>d<=3 && a>0 && m==0,
            234=>d<=3 && a>0 && b is >=1 and <=10 && m==0,
            235=>d==1 && a>0 && m==0,
            237=>d<=2 && a>0 && b>0 && a!=b && m==0,
            238=>d<=2 && a>0 && b is 1 or 2 && m==0,
            239=>d<=2 && a>0 && m+d<=2,
            240=>d==1 && a is >=1 and <=3 && b>0 && m==0,
            _=>false
        };
        if(!ok || s.Read("early")>2 || s.Read("shored")>1 || s.Read("directory")>1)
            throw new InvalidDataException($"Invalid agreement in financial charter {s.Number}.");
    }
}

namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void CollectiveReviewTerms(Nation n)
    {
        var s=n.Seat;
        int R(string k)=>s.Read(k);
        Citizen? Who(string role)=>CollectiveWorker(n,R(role));
        void Pressure(int d)=>s.Set("pressure",Math.Clamp(R("pressure")+d,0,20));
        switch(s.Number)
        {
            case 81:
                for(int i=0;i<8;i++)
                    if(R("arrears"+i)>0&&Who("rep"+i)==null)
                    {
                        s.Set("arrears"+i,0);s.Add("unclaimed",1);
                        CollectiveRecord(n,null,"Unclaimed wages",$"The {(PoliticalInterest)i} steward left with an unsettled claim.",-2);
                    }
                break;
            case 84 when R("tenant")!=0:
            {
                var tenant=Who("tenant");
                if(tenant==null||!CollectiveVolunteer(tenant)||s.Read("stake",2) is 0 or 5)
                {
                    s.Set("tenant",0);Pressure(3);
                    CollectiveRecord(n,tenant,"Broken lease","The ownership mix or willing partner was lost.",-2);
                    break;
                }
                if(CollectiveNet(n,Resource.Gold)>0&&n.Treasury>=s.Reserve+1)
                {
                    n.Spend(Resource.Gold,1);tenant.Wealth++;tenant.Happiness=Math.Min(100,tenant.Happiness+2);s.Add("leasePaid",1);
                }
                if(Day>=R("leaseEnd"))
                {
                    s.Set("tenant",0);
                    CollectiveRecord(n,tenant,"Closed lease",$"{tenant.PersonalName} received {R("leasePaid")} gold in distributions.",R("leasePaid")>0?3:-1);
                }
                break;
            }
            case 86 when R("lastCouncil")>0&&R("focus")>0&&CollectiveTown(n,R("lastCouncil"))==null:
                s.Set("focus",0);Pressure(1);
                CollectiveRecord(n,Who("delegate"),"Local agreement ended","The district can no longer host the agreement.",-2);
                break;
            case 88 when R("challenge")>0:
            {
                bool success=R(R("challenge")==1?"industry":"trade")>R("behind");
                if(!success&&R("days")>0)break;
                s.Set("challenge",0);
                if(success)s.Add("comebacks",1);else Pressure(3);
                CollectiveRecord(n,null,"Enterprise recovery",success?"The supported enterprise won a round.":"The tender expired without a recovery.",success?4:0);
                break;
            }
            case 90 when R("alternate")!=0:
                if(Who("alternate") is not {} other||Who("family") is not {} first||HouseholdAccount(other)==HouseholdAccount(first))
                    s.Set("alternate",0);
                break;
            case 96 when R("witness")>0:
            {
                var c=Who("witness");
                var site=CollectiveSite(n,R("destination"));
                bool active=c!=null&&CollectiveVolunteer(c)&&site!=null&&CollectiveSite(n,R("origin"))!=null;
                bool visited=active&&c!.Position.DistanceTo(site!.Position)<=6+CollectiveEra(n)&&SameShore(c.Position,site.Position);
                if(active&&!visited&&R("days")>0)break;
                s.Set("witness",0);
                if(visited){s.Set("inspected",1);s.Add("checks",1);}
                CollectiveRecord(n,c,"Freight inspection",visited?"The witness reached the receiving enterprise.":"The timetable closed without inspection.",visited?4:-2);
                break;
            }
            case 98 when R("visits")>0:
            {
                var helper=Who("helper");var patient=Who("patient");
                if(patient==null||helper==null||patient.Hunger>=20||!CollectiveVolunteer(helper)||
                    helper.Position.DistanceTo(patient.Position)>10+4*CollectiveEra(n)||!SameShore(patient.Position,helper.Position))
                {
                    s.Set("visits",0);Pressure(1);CollectiveRecord(n,patient,"Care interrupted","The visit could not take place.",-1);
                    break;
                }
                patient.Health=Math.Min(100,patient.Health+5);s.Add("visits",-1);
                if(R("visits")==0){s.Add("aftercare",1);CollectiveRecord(n,patient,"Aftercare",helper.PersonalName+" completed both visits.",2);}
                break;
            }
            case 100 when R("instalments")>0:
            {
                var donor=Who("donor");var needy=Who("needy");
                if(R("pressure")>=5||!CollectiveAid(donor,needy))
                {
                    s.Set("instalments",0);
                    CollectiveRecord(n,donor,"Voluntary release","The circle stopped collecting when consent or capacity ended.");
                    break;
                }
                donor!.Wealth--;needy!.Wealth++;needy.Happiness=Math.Min(100,needy.Happiness+3);
                s.Add("gifts",1);s.Add("instalments",-1);Pressure(1);
                if(R("instalments")==0)CollectiveRecord(n,donor,"Circle agreement",needy.PersonalName+" received the final gift.",2);
                break;
            }
        }
    }
}

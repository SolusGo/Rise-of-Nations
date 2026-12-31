namespace Sovereign.Core;

public sealed record TerritorialService(int District,string Name,string Lord,int Muster,int OathDeadline,
    string Retainer,int Fulfilled,int Arrears,float Loyalty,string Status);

public sealed partial class Simulation
{
    public IEnumerable<TerritorialService> VassalRoll(int nation)
    {
        var n=State.Nations[nation];var s=n.Seat;
        if(s.Number!=121)yield break;
        for(int i=0;i<2;i++)
        {
            int land=s.Read("land"+i);
            if(land==0)continue;
            var t=MandateTown(n,land);
            var lord=ServingDirector(n,s.Read("lord"+i));
            int muster=Day+3-(Day-s.Read("start"+i))%3;
            var man=State.Citizens.GetValueOrDefault(s.Read("retainer"+i));
            string status=t==null?"Disputed territory":lord==null?"Title under review":s.Read("homage"+i)>0?
                "Oath required":s.Read("excused")>=muster-Day?"Missing service excused":"Service owed";
            yield return new(land,t?.Name??$"District #{land}",lord?.PersonalName??"Vacant",muster,
                s.Read("homage"+i),man?.PersonalName??"Local muster",s.Read("met"+i),s.Read("arrearsF"+i),t?.Loyalty??0,status);
        }
    }

    private sealed partial class FeudalCourt
    {
        private void ClearFief(int i)
        {
            foreach(var key in new[]{"land","lord","start","liege","homage","met","arrearsF","retainer"})
                Set(key+i,0);
        }

        private bool CanMuster(Citizen person,Settlement land)=>
            person.Id!=n.Leader?.Citizen && person.Id!=R("lord0") && person.Id!=R("lord1") &&
            Soldier(person) && person.Position.DistanceTo(land.Center)<=16+era*3;

        private Citizen? LocalLevy(Settlement land,int pledged,int used=0,int excluded=0)
        {
            foreach(var c in sim._people.Around(land.Center,16+era*3))
                if(c.Id!=pledged && c.Id!=used && c.Id!=excluded && CanMuster(c,land))return c;
            return null;
        }

        private void FeudalMuster()
        {
            // Resolve the two offices before assigning any soldiers. A new
            // titleholder cannot also answer the neighbour's levy today.
            int due=0;
            for(int i=0;i<2;i++)
            {
                int last=R("lord"+i);
                if(last==0)continue;
                var land=Town("land"+i);
                if(land==null)
                {
                    Record("Territory lost",$"The claim on district #{R("land"+i)} and its levy ended.",-3);
                    ClearFief(i);continue;
                }
                var lord=Lord("lord"+i);
                bool succession=false;
                if(lord==null)
                {
                    // A prisoner cannot be disinherited by an absent-day check.
                    if(World.Citizens.TryGetValue(last,out var absent) && absent.Nation==n.Id && absent.Health>0 &&
                        absent.Field is {Captor:>=0})
                    {
                        if((Day-R("start"+i))%3==0)
                        {
                            Set("retainer"+i,0);
                            if(R("excused")>0)continue;
                            Move("default",1);MandateLoyalty(land,-2);
                            Record("Service suspended",$"The lord of {land.Name} remains captive.");
                        }
                        continue;
                    }
                    lord=sim.ReviewRoster(n.Id).Where(c=>c.Parent==last && c.Id!=n.Leader?.Citizen && c.Id!=R("lord"+(1-i)) && c.Id!=R("retainer"+(1-i)) &&
                        c.AgentMission==0 && CanServe(c,n.Id)).OrderByDescending(c=>c.Age).ThenBy(c=>c.Id).FirstOrDefault();
                    if(lord==null)
                    {
                        Record("Estate reverted",$"No eligible child inherited {land.Name}. The grant is available again.",-3);
                        ClearFief(i);continue;
                    }
                    Set("lord"+i,lord.Id);Set("retainer"+i,0);Add("inheritances");succession=true;
                    Record("Hereditary levy",$"{lord.PersonalName} inherits {land.Name}, including outstanding service and the original muster date.");
                }
                int reign=n.Leader?.Sequence??0;
                // Earlier registers have no liege number. Adopt the incumbent without inventing a dispute.
                if(succession || reign>0 && R("liege"+i)>0 && R("liege"+i)!=reign)
                {
                    if(R("homage"+i)==0)Set("homage"+i,Day+3+era);
                    Record("Homage due",$"Renew {lord.PersonalName}’s oath for {land.Name} before {new CampaignDate(R("homage"+i))}.");
                }
                if(reign>0)Set("liege"+i,reign);
                if(R("homage"+i)>0 && Day>=R("homage"+i))
                {
                    Move("default",3);MandateLoyalty(land,-8);Leg(-3);
                    Record("Unsworn fief",$"{land.Name} returned to direct rule. Three defaults remain.",-4);
                    ClearFief(i);continue;
                }
                if((Day-R("start"+i))%3==0)due|=1<<i;
            }
            // A named soldier who attends must be paid by the promising
            // vassal. An unfunded pledge must use a different local soldier.
            int Attending(int slot)=> (due&(1<<slot))!=0 && Lord("retainer"+slot) is {} c &&
                Town("land"+slot) is {} t && CanMuster(c,t)?c.Id:0;
            int first=Attending(0),second=Attending(1),used=0;
            for(int i=0;i<2;i++)
            {
                if((due&(1<<i))==0)continue;
                var land=Town("land"+i)!;
                var lord=Lord("lord"+i)!;
                var soldier=Lord("retainer"+i);
                bool retained=soldier!=null && soldier.Id!=used && soldier.Id==(i==0?first:second) && lord.Wealth>=2;
                Set("retainer"+i,0);
                if(!retained)soldier=LocalLevy(land,first,used,second);
                if(soldier!=null)
                {
                    if(retained)
                    {
                        lord.Wealth-=1;soldier.Wealth+=1;Add("retained");
                        soldier.Happiness=Math.Min(100,soldier.Happiness+3);
                    }
                    used=soldier.Id;sim.AddExperience(soldier,1);Add("levies");Add("met"+i);Move("default",-1);
                    Move("arrearsF"+i,-1);MandateLoyalty(land,retained?4:2);
                    Record("Feudal muster",$"{lord.PersonalName} presented {soldier.PersonalName} for {land.Name}."+
                        (retained?" One personal gold paid.":""));
                }
                else if(R("excused")==0)
                {
                    Move("default",3);Move("arrearsF"+i,1);MandateLoyalty(land,-4);
                    Record("Missed levy",$"{land.Name} failed to present a distinct paid soldier. Four loyalty lost.");
                }
            }
            Move("excused",-1,10);
        }

        private void VassalHearings()
        {
            for(int i=0;i<2;i++)
            {
                int slot=i;
                var t=Town("land"+i);var lord=Lord("lord"+i);
                if(t==null||lord==null)continue;
                int due=R("homage"+i);
                if(due!=0)
                {
                    Offer("homage-"+t.Id,"Receive homage · "+t.Name,
                        $"Confirm {lord.PersonalName} before {new CampaignDate(due)}. Restores five loyalty without changing the muster date. Failure costs the grant, eight loyalty and three authority.",
                        2,34,()=>{Set("homage"+slot,0);Add("ratifications");MandateLoyalty(t,5);Leg(1);},
                        Day>=due?"The claim has expired.":null);
                }
                int service=R("retainer"+i);
                var guard=LocalLevy(t,R("retainer"+(1-i)));
                Offer("retinue-"+t.Id,"Retain a soldier · "+t.Name,
                    $"{lord.PersonalName} promises {guard?.PersonalName??"a local soldier"} one personal gold for attendance at the next muster. Four loyalty on delivery. An absent retainer gets nothing.",
                    0,t.Loyalty<70 && lord.Wealth>=4?11:0,()=>Set("retainer"+slot,guard!.Id),
                    service!=0?"A soldier is already pledged.":guard==null?"Needs a separate serving soldier in range.":lord.Wealth<2?"The vassal must keep one gold after payment.":null);
                int debt=R("arrearsF"+i);
                if(debt>0)Offer("amends-"+t.Id,"Hear the district · "+t.Name,
                    $"{lord.PersonalName} compensates the district with two personal gold. Settle one missed levy, restore four loyalty and clear three defaults.",
                    0,R("default")>=3?19:0,()=>{
                        lord.Wealth-=2;Move("arrearsF"+slot,-1);Move("default",-3);MandateLoyalty(t,4);Add("redress");
                    },lord.Wealth<3?"The vassal needs three personal gold.":null);
            }
        }
    }
}

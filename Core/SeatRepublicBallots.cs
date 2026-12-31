namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void BallotOptions(Nation n,SeatBoard b,int age)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Show(string text)=>RepublicTerms(n,b,text);
        void Offer(string id,string title,string detail,int price,int score,string? block,Action apply)=>
            b.Offer(id,title,detail,price,block,score,()=>{apply();return detail;});
        switch(s.Number)
        {
            case 36:
            {
                var chair=RepublicVolunteers(n).MaxBy(x=>x.Happiness);
                Show($"Rallies won {V("rallies")} · Next result day {V("rally")} · Orders last {5+age} days. A cheaper local campaign risks loyalty.");
                foreach(var town in VotingTowns(n).OrderByDescending(t=>t.Loyalty).Take(4))
                {
                    int forecast=(int)(town.Loyalty+(chair?.Happiness??0)+n.Ministry.Approval)/3+age;
                    Offer("rally-"+town.Id,"Rally in "+town.Name,$"{chair?.PersonalName} · Estimated {forecast}/60. Win two mandates in two days or lose five local loyalty.",3,
                        forecast>=60 && V("bill")==0?11:0,chair==null || V("rally")>0 || V("mandate")>=2?"Need a local chair, two free mandates and a free campaign.":null,()=>
                    {Set("chair",chair!.Id);Set("rallyTown",town.Id);Set("rally",Day+2);Set("term",n.Leader!.Sequence);});
                }
                break;
            }
            case 37:
                Show($"Joint missions {V("visits")} · Visit due {V("delegation")} · An accord lasts {4+age} days. A foreign visit requires presidential control and a ratified research pact.");
                foreach(var partner in State.Nations.Where(x=>RepublicPartner(n,x.Id)).Take(5))
                {
                    var pact=LiveTreaties(n.Id,partner.Id,TreatyKind.ResearchPact).FirstOrDefault();
                    if(pact==null)continue;
                    Offer("visit-"+partner.Id,"Visit "+partner.Name,$"Maintain both executives and the research pact for two days with tension under five. Gain {3+age} diplomatic trust and reconcile the cabinet.",2,
                        V("rift")<=2?16:0,V("premier")==0 || V("division")!=2 || V("delegation")>0 || pact.Id<=V("lastPact")?
                        "Need a new research agreement and presidential control.":null,()=>
                    {Set("foreign",partner.Id+1);Set("pact",pact.Id);Set("delegation",Day+2);});
                }
                break;
            case 38:
            {
                Show($"Last tally {V("wonSeats")}/{V("contested")} · Field organiser {RepublicCitizen(n,V("organiser"))?.PersonalName??"vacant"} · Organising radius {28+6*age} m.");
                var pool=RepublicVolunteers(n).ToArray();
                foreach(var town in VotingTowns(n).OrderBy(x=>x.Loyalty).Take(5))
                {
                    var resident=pool.Where(x=>x.Id!=V("observer")&&x.Position.DistanceTo(town.Center)<=28+age*6).MaxBy(x=>x.Happiness);
                    Offer("organise-"+town.Id,"Organise in "+town.Name,$"{resident?.PersonalName} must remain nearby until voting to add eight points in this district.",1,
                        town.Loyalty<60?8:0,V("election")==0 || V("organised")>0 || resident==null?"Need an open campaign and a local organiser.":null,()=>
                    {Set("organiser",resident!.Id);Set("organised",town.Id);});
                }
                break;
            }
            case 39:
                Show($"Each named sponsor gathers {2+age} campaign points once per ballot. The winning sponsor gains happiness and their constituency receives {3+age} support.");
                Offer("defer","Return the unfunded proposal","Dismiss the winning budget without spending it. Lose four trust and reopen proposals.",0,n.Treasury<10?5:0,
                    V("winner")==0?"A winning budget is required.":null,()=>
                {Set("winner",0);s.Trust=Math.Max(0,s.Trust-4);s.Add("deferred",1);});
                break;
            case 40:
                Show($"Civic expiry day {V("untilcivil")} · Defence expiry day {V("untilsecurity")} · Terms last {6+age} days. A proxy withdrawing consent returns the issue to citizens.");
                foreach(var office in new[]{"civil","security"})
                {
                    int id=V(office);var proxy=CareVolunteer(n,id);
                    int share=proxy==null?0:s.Census.Members[(int)Interest(proxy)];
                    Offer("renew-"+office,"Renew "+office+" delegation",$"{proxy?.PersonalName} · {share} residents in the same caucus. Renew near expiry with at least one constituent.",1,
                        V("control")<2?13:0,proxy==null || share==0 || V("until"+office)>Day+1?"Need a trusted, represented proxy near expiry.":null,()=>
                    {Set("until"+office,Day+6+age);CollectiveSide(s,Interest(proxy!),2);});
                }
                break;
            case 41:
                Show($"Allow {10+age} days. A direct caucus concession costs less than mediation and takes support away from another bloc.");
                for(int i=0;i<8;i++)
                {
                    if((V("objections")&(1<<i))==0)continue;
                    int group=i;
                    int rival=Enumerable.Range(0,8).Where(j=>j!=group && s.Census.Members[j]>0).OrderByDescending(j=>s.Relations[j]).FirstOrDefault(-1);
                    string sacrifice=rival>=0?$"{(PoliticalInterest)rival} loses three support.":"Lose two trust.";
                    Offer("concede-"+i,"Accommodate "+(PoliticalInterest)i,"Grant four support. "+sacrifice,1,n.Treasury<s.Reserve+10?10:0,null,()=>
                    {
                        Set("objections",V("objections")&~(1<<group));CollectiveSide(s,(PoliticalInterest)group,4);
                        if(rival>=0)CollectiveSide(s,(PoliticalInterest)rival,-3);else s.Trust=Math.Max(0,s.Trust-2);
                    });
                }
                break;
            case 42:
            {
                Show($"Witness {RepublicCitizen(n,V("witness"))?.PersonalName??"none"} · Field reach {24+8*age} m · Incomplete panels {V("incomplete")}. Food and housing testimony can change a recommendation.");
                foreach(var witness in Trials(n).Where(x=>RepublicCitizen(n,x.Id)!=null && (x.Hunger>=15 || x.Home==0) &&
                    x.Position.DistanceTo(n.Capital)<=24+8*age && Enumerable.Range(0,3).All(i=>V("juror"+i)!=x.Id)).Take(4))
                    Offer("testify-"+witness.Id,"Hear "+witness.PersonalName,$"Report {(witness.Hunger>=15?"food access":"housing")} needs if still unmet when the panel closes.",1,11,
                        V("hearings")==0 || V("witness")>0?"Only one witness per sitting.":null,()=>Set("witness",witness.Id));
                if(V("incomplete")>0 && V("hearings")==0 && V("report")==0)b.Warn("A panel lost its quorum. Conclude a fresh investigation with at least two members.");
                break;
            }
            case 43:
                Show($"Constituency radius {26+6*age} m · Preferred host {CollectiveTown(n,V("preferred"))?.Name??"automatic"}. Nominate a local volunteer or a serving governor within reach.");
                foreach(var host in VotingTowns(n).OrderBy(x=>x.Loyalty).Take(6))
                {
                    var candidate=RepublicVolunteers(n).FirstOrDefault(c=>c.Position.DistanceTo(host.Center)<=26+age*6);
                    Offer("district-"+host.Id,"Seek nomination in "+host.Name,$"{candidate?.PersonalName??"Vacancy"} can stand if still available. Local elections must follow.",0,1,
                        V("tier")>0 || V("preferred")==host.Id || candidate==null?"Choose a different host with a volunteer before local polling.":null,()=>Set("preferred",host.Id));
                }
                break;
            case 44:
            {
                Show($"Reading window {6+age} days · Expired bills {V("expired")} · Freight benefit {V("freight")}%. A deputy may carry the municipal petition to both houses.");
                var host=VotingTowns(n).MinBy(t=>t.Loyalty);var envoy=RepublicVolunteers(n).MaxBy(c=>c.Happiness);
                Offer("petition","Hear a territorial petition",$"{envoy?.PersonalName} gains {4+age} loyalty for {host?.Name} but lowers national trust by two. Once per open bill.",2,
                    host?.Loyalty<50?9:0,V("deadline")==0 || V("petitionDay")==V("deadline") || host==null || envoy==null?"Need a sitting chamber and a free deputy.":null,()=>
                {Set("petitionDay",V("deadline"));host!.Loyalty=Math.Min(100,host.Loyalty+4+age);s.Trust=Math.Max(0,s.Trust-2);});
                break;
            }
            case 45:
            {
                Show($"Convention lasts {8+age} days · Adjournment day {V("conventionEnd")} · Independent endorsers {V("endorsements")}/5. Keep the existing article while replacement is pending.");
                if(V("article")==1)Offer("comply","Comply with the ceiling","Lower the national tax rate to 20% and end the breach.",0,14,
                    n.Tax<=.2f?"Already compliant.":null,()=>{SetTax(n.Id,.2f);Set("breach",0);});
                Offer("withdraw","Withdraw the amendment","Close the convention, retaining the existing article and losing two trust.",0,0,
                    V("draft")==0?"No open amendment.":null,()=>{Set("draft",0);Set("endorsements",0);Set("conventionEnd",0);s.Trust=Math.Max(0,s.Trust-2);});
                break;
            }
        }
    }
}

namespace Sovereign.Core;

public sealed partial class Simulation
{
    private bool SynodPartner(Nation n,Settlement town)
    {
        int partner=town.Nation;
        return HasDiplomacy && ValidParties(n.Id,partner) && State.Nations[partner].Computer &&
            town.AbandonedDay==null && KnowsNation(n.Id,partner) && KnowsNation(partner,n.Id) &&
            (!HasReconnaissance || VisibilityAt(n.Id,town.Center)==Sight.Visible) &&
            !MayFight(n.Id,partner) && LiveTreaties(n.Id,partner,TreatyKind.ResearchPact).Any() &&
            Occupant(town)==null && town.Loyalty>=55 && Attitude(partner,n.Id).Trust>=0;
    }

    private bool SynodGuest(Nation n,Settlement town,Citizen c) => c.Nation==town.Nation && SynodWilling(c) &&
        c.Position.DistanceTo(town.Center)<=30 && (!HasReconnaissance || CanSeeCitizen(n.Id,c));

    private void SynodMissions(Nation n,SeatBoard b,Citizen[] willing,int grade)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Add(string key,int value=1)=>s.Add(key,value);
        int days=V("days"),division=V("division");
        void Detail(string title,string report,string goal,bool earned,string? crisis=null)
        {
            b.Describe(title,$"{n.Leader?.Name??"Vacancy"} · {SynodEra(grade)}\n{report}\nGoal · {goal}");
            b.Badge(goal,earned);
            if(crisis!=null)b.Warn(crisis);
        }
        void Act(string id,string title,string text,int gold,string? problem,int priority,Func<string> apply)=>
            b.Offer(id,title,text,gold,problem,priority,apply);
        switch(s.Number)
        {
            case 147:
            {
                var envoy=SynodVolunteer(n,V("envoy"));
                var candidate=willing.FirstOrDefault(c=>c.Id!=n.Leader?.Citizen && c.Id!=envoy?.Id)??willing.FirstOrDefault();
                Settlement? partner=null;Citizen? host=null;
                if(HasDiplomacy && days==0 && envoy!=null)
                    foreach(var place in State.Settlements.Values)
                    {
                        if(!SynodPartner(n,place))continue;
                        host=Trials(State.Nations[place.Nation]).FirstOrDefault(c=>SynodGuest(n,place,c));
                        if(host!=null){partner=place;break;}
                    }
                string destination=days>0 && State.Settlements.TryGetValue(V("host"),out var active) && SynodPartner(n,active)
                    ?active.Name:partner?.Name??"no invitation";
                Detail("Cultural missions by invitation",$"Volunteer {envoy?.Name??"vacant"} · Host {destination} · Exchange {days} days · Completed {V("visits")}\n"+
                    "A visible, unoccupied settlement of a research partner may invite a teacher if local loyalty is at least 55 and trust is nonnegative. Both volunteers can withdraw. Beliefs are unchanged.",
                    "Complete three invited exchanges",V("visits")>=3,division>0?"An invitation was withdrawn. Publish a consent review before returning.":null);
                Act("train","Prepare a cultural teacher",$"{candidate?.Name} volunteers for cultural correspondence. A local seminar remains possible without diplomacy.",2,
                    candidate==null?"Await a willing resident.":days>0?"Recall the mission first.":null,envoy==null?96:0,()=>
                    {Set("envoy",candidate!.Id);return $"{candidate.Name} offered to teach.";});
                Act("mission","Accept a mission invitation",$"Exchange lessons with {host?.Name} in {destination} for three days. Each nation gains trust on completion.",4,
                    !HasDiplomacy?"Diplomacy is disabled.":division>0?"Review consent first.":days>0?"A mission is open.":envoy==null?"Train a teacher.":partner==null?"No consenting partner.":null,91,()=>
                    {
                        Set("guest",host!.Id);Set("host",partner!.Id);Set("partner",partner.Nation+1);Set("days",3);Set("gain",3+grade);
                        RecordDiplomacy(n.Id,partner.Nation,State.NextDiplomaticId++,$"Invited exchange at {partner.Name}");
                        return $"{host.Name} and {envoy!.Name} opened a voluntary exchange.";
                    });
                Act("seminar","Hold a local seminar","Give willing local listeners two happiness. One programme per four days.",2,
                    envoy==null || days>0?"A teacher must be available.":V("again")>Day?"The teacher is preparing lessons.":null,51,()=>
                    {foreach(var c in willing)c.Happiness=Math.Min(100,c.Happiness+2);Set("again",Day+4);return "Local seminar completed.";});
                Act("review","Close and review consent","Allow either participant to withdraw. End the exchange and clear unresolved objections.",0,
                    days==0 && division==0?"No open exchange or concern.":null,division>0?99:0,()=>
                    {Set("days",0);Set("division",0);return "Consent was reviewed. No further contact is authorised.";});
                break;
            }
            case 148:
            {
                var novice=SynodVolunteer(n,V("novice"));
                var candidate=willing.OrderByDescending(c=>c.Wealth).FirstOrDefault();
                Detail("Voluntary rule of restraint",$"Participant {novice?.Name??"none"} · Restriction {(V("vow")==1?"Low tax":V("vow")==2?"No expansion":"none")} · Days left {days} · Completed {V("kept")}\n"+
                    "Each participant may withdraw without penalty. Breaking the government’s own promise reduces trust. Completion earns lasting communal recovery.",
                    "Honour both forms of restraint",V("completed")==3,division>0?"The government broke its pledge. Hold a restitution gathering.":null);
                Act("retreat","Host a voluntary retreat",$"Invite {candidate?.Name} to the next observance. The volunteer can leave at any time.",3,
                    novice!=null?"A volunteer is present.":candidate==null?"No willing participant.":null,84,()=>
                    {Set("novice",candidate!.Id);Add("retreats");return $"{candidate.Name} chose to participate.";});
                foreach(bool tax in new[]{true,false})
                    Act(tax?"tax":"settled",tax?"Pledge low wage taxes":"Pledge no town expansion",
                        $"For {6-grade/2} days "+(tax?"keep wage tax at or below 15%.":"found no new settlement. Gain 6% harvest but forgo 6% growth."),0,
                        novice==null || days>0?"A free volunteer is required.":division>0?"Hold restitution.":tax && n.Tax>.15f?"Reduce wage tax first.":null,
                        (V("completed")&(tax?1:2))==0?81:18,()=>
                        {Set("vow",tax?1:2);Set("days",6-grade/2);Set("since",Day);return "The observance began.";});
                Act("release","Release the volunteer","End participation immediately. No success credit or withdrawal penalty.",0,
                    V("novice")==0?"No volunteer.":null,0,()=>{Set("novice",0);Set("days",0);Set("vow",0);return "The volunteer returned home.";});
                Act("repair","Hold restitution gathering","Acknowledge broken promises and restore participation.",2,division==0?"No broken promises.":null,99,()=>
                {Set("division",0);return "The community accepted restitution.";});
                break;
            }
            case 149:
            {
                int count=V("orders"),chair=V("chair");
                string[] names=["Gardeners","Readers","Healers"];
                var candidate=willing.FirstOrDefault(c=>Enumerable.Range(0,count).All(i=>V("prior"+i)!=c.Id));
                string roster=string.Join("\n",Enumerable.Range(0,count).Select(i=>
                    $"{names[i]} · {SynodVolunteer(n,V("prior"+i))?.Name??"vacancy"} · {V("duties"+i)} service days"));
                Detail("Federation of service orders",$"Chapters {count}/3 · Chair {(chair>0?names[chair-1]:"vacant")} · Division {division}/12\n{roster}\n"+
                    "Gardeners favour harvest, readers research, healers recovery. The presiding order leads national service. Neglecting the others increases division.",
                    "Give every order three days of service",count==3 && Enumerable.Range(0,3).All(i=>V("duties"+i)>=3),
                    division>=6?"Orders threaten to secede. Convene joint service or rotate the chair.":null);
                int vacancy=Enumerable.Range(0,count).FirstOrDefault(i=>SynodVolunteer(n,V("prior"+i))==null,count);
                Act("chapter","Recognise a chapter",vacancy<3?$"Invite {candidate?.Name} to lead the {names[vacancy]}.":"All chapters represented.",4,
                    vacancy>=3?"All chapters represented.":candidate==null?"Another willing resident must be available.":null,96,()=>
                    {
                        Set("prior"+vacancy,candidate!.Id);if(vacancy==count)Add("orders");
                        if(chair==0)Set("chair",vacancy+1);Set("strength",8+grade*2);
                        return $"{candidate.Name} took responsibility for the {names[vacancy]}.";
                    });
                for(int i=0;i<count;i++)
                {
                    int index=i;
                    var prior=SynodVolunteer(n,V("prior"+i));
                    Act("chair-"+i,"Elect the "+names[i],"Pass the chair to a different order. Remove two division.",0,
                        prior==null?"Replace a departed prior first.":chair==i+1?"Presiding already.":null,
                        V("run")>=3 && V("riteDays")==0?80-Math.Min(30,V("duties"+i)):0,()=>
                        {Set("chair",index+1);Set("run",0);SynodDivision(s,-2);return $"{prior!.Name} accepted the chair.";});
                }
                Act("joint","Arrange joint service","Offer all three benefits at 5% for three days and settle disputes.",4,
                    count<2 || days>0?"Requires two orders outside a joint service.":null,division>=5 && V("riteDays")==0?99:0,()=>
                    {Set("division",0);Set("days",3);Set("run",0);return "A joint service period was agreed.";});
                Act("recess","Recess the federation","Suspend all services to settle division. A new chair must be elected.",0,
                    chair==0?"Already in recess.":null,division>=7?89:0,()=>
                    {Set("chair",0);Set("division",0);Set("days",0);return "The federation entered recess.";});
                break;
            }
            case 150:
            {
                var observer=SynodVolunteer(n,V("observer"));
                int standing=V("standing");
                var candidate=willing.FirstOrDefault(c=>c.Id!=n.Leader?.Citizen)??willing.FirstOrDefault();
                War? conflict=null;int sender=-1,receiver=-1;
                if(HasDiplomacy && observer!=null && standing>=2 && V("offer")==0)
                {
                    foreach(var other in State.Nations)
                    {
                        if(other.Id==n.Id || !other.Computer || other.AbsorbedBy!=null || !KnowsNation(n.Id,other.Id))continue;
                        foreach(var war in MediationConflicts(n.Id,other.Id))
                        {
                            int target=OtherPrincipal(war,other.Id);
                            if(target==n.Id || !KnowsNation(target,n.Id) || !SupportsPeace(war,other.Id) ||
                                Attitude(other.Id,n.Id).Trust<0 || Attitude(target,n.Id).Trust<0 ||
                                RecentOffers.Any(o=>o.Status==OfferState.Pending && o.Kind==TreatyKind.WhitePeace &&
                                    SameParties(other.Id,target,o.Proposer,o.Receiver)))continue;
                            conflict=war;sender=other.Id;receiver=target;break;
                        }
                        if(conflict!=null)break;
                    }
                }
                string talks=conflict==null?"No willing parties":$"{State.Nations[sender].Name} and {State.Nations[receiver].Name}";
                Detail("Recognised good offices",$"Observer {observer?.Name??"none"} · Standing {standing}/8 · Peace accords {V("accords")} · Offer #{V("offer")}\n"+
                    "Two standing required. A trusted neutral may invite talks between known belligerents. Only a willing computer government may sponsor the resulting offer. The recipient decides independently.",
                    "Broker a signed peace",V("accords")>0,division>=2?"Repeated mediation failures have undermined confidence. Publish a neutrality review.":null);
                Act("observe","Train a neutral observer",$"{candidate?.Name} will document the neutrality of the court. Gain one standing on first appointment.",2,
                    observer!=null?"An observer is already serving.":candidate==null?"No volunteer available.":null,91,()=>
                    {Set("observer",candidate!.Id);if(standing==0)Set("standing",1);return $"{candidate.Name} began observing.";});
                Act("neutral","Publish a neutrality review",$"Gain {1+grade/2} standing and address failed talks. The observer may report every three days.",2,
                    observer==null?"Train an observer.":V("review")>Day?"Report in preparation.":standing>=8 && division==0?"Standing at maximum.":null,
                    standing<2 || division>=2?97:24,()=>
                    {Set("standing",Math.Min(8,standing+1+grade/2));Set("division",0);Set("review",Day+3);return "The court’s neutrality was reviewed.";});
                Act("mediation","Sponsor peace talks",$"{talks}. Spend two standing to invite a separate twenty-day peace offer. Diplomatic restrictions still apply.",4,
                    !HasDiplomacy?"Diplomacy is disabled.":V("offer")>0?"An offer is pending.":division>=2?"Publish a neutrality review.":conflict==null?"No eligible third-party conflict.":null,92,()=>
                    {
                        var reply=ProposeTreaty(sender,receiver,TreatyKind.WhitePeace,20);
                        if(reply.Offer==null)return reply.Problem??"Parties declined the invitation.";
                        Set("offer",reply.Offer.Id);Set("war",conflict!.Id);Add("standing",-2);
                        return $"{talks} entered talks. Peace awaits acceptance.";
                    });
                break;
            }
        }
    }
}

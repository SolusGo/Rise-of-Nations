using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    public static string PilotProgramme(int type)=>type switch{1=>"Rest breaks",2=>"Housing grants",_=>"No programme"};
    public static string PilotProtocol(int tier)=>tier switch
    {
        1=>"Resident and scholar stay within 20 m of the district centre for three dawns.",
        2=>"Keep 50 district loyalty for two dawns.",
        3=>"Supply two wood for the field records and complete two dawns.",
        4=>"Keep approval at 50% through the vote after two dawns.",
        5=>"A second scholar must independently verify a single dawn.",
        _=>"No pending review."
    };
    private static int PilotLength(int tier)=>tier==1?3:tier==5?1:2;
    private static void EndPilot(SeatState s)
    {
        foreach(string k in new[]{"reviewDue","pilotTown","pilotPerson","pilotFellow","pilotPeer","pilotKind","pilotTier","pilotWork"})
            s.Accounts.Remove(k);
    }
    private bool PilotLocal(Nation n,Citizen c,Settlement t,int tier)=>c.Id!=n.Leader?.Citizen&&
        DynasticVolunteer(n,c)&&c.Position.DistanceTo(t.Center)<=(tier==1?20:42)&&SameShore(c.Position,t.Center);

    private string? PilotBarrier(Nation n)
    {
        var s=n.Seat;int V(string k)=>s.Read(k);
        int tier=V("pilotTier");
        if(n.SeatLostDay>0||MandateTown(n,V("pilotTown")) is not {} town)return "Restore the pilot district and the seat of government.";
        if(V("reaction")>4)return "Consult the estates to bring resistance down to four or less.";
        if(tier==2&&town.Loyalty<50)return "Restore district loyalty to 50.";
        if(tier==4&&n.Ministry.Approval<50)return "Recover 50% approval to continue the public trial.";
        if(Competitor(n,V("pilotPerson")) is not {} resident||!PilotLocal(n,resident,town,tier))
            return "The resident must be willing, civilian and within reach of the district centre.";
        if(Competitor(n,V("pilotFellow")) is not {} fellow||!PilotLocal(n,fellow,town,tier)||
            V("pilotWork")>0&&fellow.Fatigue>75)return "Restore the local scholar’s availability and rest to 75 fatigue or below.";
        if(tier==5&&(Competitor(n,V("pilotPeer")) is not {} peer||!PilotLocal(n,peer,town,tier)))
            return "The second researcher must attend independently.";
        return null;
    }

    private void AcademyPilotDay(Nation n)
    {
        var s=n.Seat;int V(string k)=>s.Read(k);
        int remaining=V("pilotDays");
        if(remaining>0)s.Add("pilotDays",-1);
        if(remaining==1)
        {
            s.Set("pilotLaw",0);
            Minute(n,"Reform commission retired","The temporary national directive ended. The court recovered its influence.");
        }
        int due=V("reviewDue");
        if(due==0)return;
        if(Day>=due)
        {
            EndPilot(s);s.Add("failedPilots",1);s.Add("reaction",3);s.Set("pilotDelay",Day+4);
            Minute(n,"Pilot lapsed","The decision window closed. Existing grants and treatment stand, but the estates demand concessions.",-3);
            return;
        }
        if(V("pilotWork")==0||PilotBarrier(n)!=null)return;
        var resident=State.Citizens[V("pilotPerson")];
        var scholar=State.Citizens[V("pilotFellow")];
        scholar.Fatigue=Math.Min(100,scholar.Fatigue+5);
        if(V("pilotKind")==1)
        {
            resident.Fatigue=Math.Max(0,resident.Fatigue-10);
            resident.Health=Math.Min(100,resident.Health+3);
        }
        else RoyalMood(resident,2);
        s.Add("pilotWork",-1);
        if(V("pilotWork")==0)
            Minute(n,"Findings ready",$"{scholar.PersonalName} completed the {PilotProgramme(V("pilotKind"))} trial with {resident.PersonalName}. Decide by day {due-1}.");
    }

    private void AcademyPilot(Nation n,SeatBoard b)
    {
        var s=n.Seat;int V(string k)=>s.Read(k);
        int due=V("reviewDue"),tier=due>0?V("pilotTier"):MandateEra(n)+1;
        int wood=tier==3?2:0;
        var residents=Trials(n);
        if(due==0)
        {
            b.Describe(b.Title,b.Briefing+$"\nLocal studies {V("localPilots")} · National commissions {V("enactedPilots")} · {PilotProgramme(V("pilotLaw"))} {V("pilotDays")} days");
            if(V("pilotDays")>0||V("pilotDelay")>Day)
            {
                b.Describe(b.Title,b.Briefing+$" · Next trial from day {V("pilotDelay")}");
                return;
            }
            foreach(int kind in new[]{1,2})
            {
                var offers=from c in residents
                           where c.Id!=n.Leader?.Citizen&&DynasticVolunteer(n,c)&&
                           (kind==1?c.Health<95||c.Fatigue>=15:c.Home==0)
                           orderby kind==1?c.Health-c.Fatigue:c.Wealth,c.Id
                           select c;
                // Rank by need, but only commit the first resident who has
                // a complete team in reach. A traveller cannot claim a spot
                // in a district where the observation cannot be performed.
                Citizen? resident=null;
                Settlement? town=null;
                Citizen[] team=[];
                int required=tier==5?2:1,timber=wood+(kind==2?4:0);
                HashSet<int>? unavailable=null;
                string? obstacle=null;
                foreach(var volunteer in offers)
                {
                    resident??=volunteer; // Keep the reason when nobody is in range.
                    foreach(var district in VotingTowns(n).Where(t=>PilotLocal(n,volunteer,t,tier))
                        .OrderBy(t=>t.Center.DistanceTo(volunteer.Position)).ThenBy(t=>t.Id))
                    {
                        if(unavailable?.Contains(district.Id)==true)continue;
                        var staff=residents.Where(c=>c!=volunteer&&c.Fatigue<=75&&PilotLocal(n,c,district,tier))
                            .OrderByDescending(c=>c.Id==V("author")).ThenByDescending(c=>c.CareerStudy!=null)
                            .ThenBy(c=>c.Id).Take(required).ToArray();
                        if(staff.Length<required)continue;
                        string? issueHere=tier==2&&district.Loyalty<50?PilotProtocol(tier):
                            timber>0&&!CanPayNearby(n.Id,new(){[R.Wood]=timber},district.Center)?$"Bring {timber} wood to {district.Name}.":null;
                        if(issueHere!=null)
                        {
                            (unavailable??=[]).Add(district.Id);
                            obstacle??=issueHere;
                            continue;
                        }
                        resident=volunteer;town=district;team=staff;
                        break;
                    }
                    if(town!=null)break;
                }
                string effect=kind==1?"Recover up to 10 fatigue and 3 health per dawn.":"Grant three personal wealth now and two happiness per dawn. This does not assign a home.";
                string? problem=V("academies")==0?"Charter an academy first.":n.SeatLostDay>0||V("reaction")>3?"Recover the capital and reduce resistance to three.":
                    resident==null?kind==1?"Needs a willing civilian below 95 health or at 15 fatigue.":"Needs a willing unhoused civilian.":
                    town==null?obstacle??"A resident and academy team must volunteer near the same district.":
                    tier==4&&n.Ministry.Approval<50?PilotProtocol(tier):null;
                b.Offer(kind==1?"pilotRest":"pilotHousing","Test "+PilotProgramme(kind),
                    $"{resident?.PersonalName??"Resident"} · {town?.Name??"Local district"} · {timber} wood total, resistance +1. {effect} {PilotProtocol(tier)}",
                    kind==1?4:7,problem,n.MissedPay is {Count:>0}||n.MealCoverage<.95f?0:kind==1?14:11,()=>{
                        if(timber>0)SpendNear(n.Id,R.Wood,timber,town!.Center);
                        if(kind==2)resident!.Wealth+=3;
                        s.Set("pilotTier",tier);s.Set("pilotPerson",resident!.Id);s.Set("pilotTown",town!.Id);s.Set("pilotKind",kind);
                        s.Set("pilotFellow",team[0].Id);s.Set("pilotPeer",tier==5?team[1].Id:0);
                        s.Set("pilotWork",PilotLength(tier));s.Set("reviewDue",Day+7);s.Add("reaction",1);
                        return $"{team[0].PersonalName} began a pilot with {resident.PersonalName} in {town.Name}. Decide by day {Day+6}.";
                    });
            }
            return;
        }
        PalacePriority(b,"academy",0);
        PalacePriority(b,"dispatch",0);
        int issue=V("pilotKind"),work=V("pilotWork");
        var fellow=Competitor(n,V("pilotFellow"));
        var participant=Competitor(n,V("pilotPerson"));
        string? barrier=PilotBarrier(n);
        if(barrier!=null&&b.Crisis==null)b.Warn(barrier);
        b.Describe(b.Title,b.Briefing+$"\n{PilotProgramme(issue)} · {fellow?.PersonalName} and {participant?.PersonalName} · {work} dawns left · Decide by day {due-1}");
        string? gate=barrier??(work>0?"Wait for all field observations.":null);
        string Publish(bool national)
        {
            var t=MandateTown(n,V("pilotTown"))!;
            if(national)
            {
                s.Add("reaction",3);s.Set("pilotLaw",issue);s.Set("pilotDays",6+tier);s.Add("enactedPilots",1);
                MandateRelation(s,(int)Interest(fellow!),-3);
            }
            else
            {
                MandateLoyalty(t,6);s.Set("reaction",Math.Max(0,V("reaction")-3));s.Add("localPilots",1);
                MandateRelation(s,(int)Interest(participant!),4);RoyalMood(participant,3);
            }
            s.Set("pilotDelay",Day+8+tier);
            s.Set("lastPilot",issue);s.Set("lastPilotDay",Day);s.Set("lastPilotTown",t.Id);s.Set("lastFellow",fellow!.Id);
            EndPilot(s);
            string text=$"{fellow.PersonalName} published {PilotProgramme(issue)} in {t.Name} for "+(national?"national use.":"local use.");
            RoyalHonour(n,fellow,text);return text;
        }
        bool local=V("reaction")>1||n.Ministry.Approval<50||MandateTown(n,V("pilotTown")) is {Loyalty:<55};
        b.Offer("pilotEnact","Issue a national directive",
            $"+12% {(issue==1?"recovery":"housebuilding")}, −5% influence for {6+tier} days. Resistance +3. The fellow’s faction loses three standing.",5,
            gate,local?5:18,()=>Publish(true));
        b.Offer("pilotLocal","Keep the findings local",
            "District loyalty +6, resistance −3, resident happiness +3 and faction standing +4. No national benefit.",0,
            gate,local?18:14,()=>Publish(false));
        b.Offer("pilotShelve","Shelve the research","No refund. Lose two trust and wait four days before restarting.",0,null,
            barrier!=null&&V("reaction")<=4&&due==Day+1?16:0,()=>{
                EndPilot(s);s.Trust=Math.Max(0,s.Trust-2);s.Set("pilotDelay",Day+4);
                return "The academy preserved services already delivered and closed the file.";
            });
    }
}

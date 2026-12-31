using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void CareSupport(Nation n,SeatBoard b,Citizen[] pool,int grade)
    {
        var s=n.Seat;
        int V(string k)=>s.Read(k);
        int days=V("days"),risk=V("risk");
        Citizen? Volunteer(string k)=>CareVolunteer(n,V(k));
        Citizen? Member(string k)=>CareResident(n,V(k));
        void Note(string message)=>b.Describe(b.Title,b.Briefing+"\n"+message);
        switch(s.Number)
        {
            case 281:
            {
                var tutor=Volunteer("tutor");var student=Volunteer("student");
                if(days==0||tutor==null||student==null)return;
                int reach=25+grade*6;
                var patient=CareNeighbours(n,n.Capital,reach).Where(c=>c!=tutor&&c!=student&&c.Health<85).MinBy(c=>c.Health);
                b.Offer("rounds","Arrange a teaching round",
                    $"Support {patient?.PersonalName??"an injured resident"} at the capital. Give one course credit and {6+grade} health. Both educators gain five fatigue.",1,
                    V("round")>0||V("credits") is <2 or >=8?"Requires two to seven credits and an unused teaching round.":patient==null||
                    tutor.Fatigue>=70||student.Fatigue>=70||tutor.Position.DistanceTo(n.Capital)>reach||student.Position.DistanceTo(n.Capital)>reach||
                    !SameShore(tutor.Position,n.Capital)||!SameShore(student.Position,n.Capital)?"Tutor, learner and patient must be present and available.":null,
                    patient?.Health<65?96:78,()=>{
                        s.Set("round",patient!.Id);s.Add("credits",1);s.Add("rounds",1);CareBenefit(patient,6+grade,3);
                        tutor.Fatigue+=5;student.Fatigue+=5;return "The supervised round concluded.";
                    });
                break;
            }
            case 282:
            {
                var prior=Member("discharged");var source=HealthCentre(n,V("source"));
                if(prior==null||source==null||days!=0)return;
                b.Offer("followup","Review a discharged patient",
                    $"One review for {prior.PersonalName} at the original intake desk. Restore {5+grade} health if care is still needed. No new referral is recorded.",1,
                    Day>V("reviewBy")?"The follow-up window has closed.":prior.Health>=95||prior.Position.DistanceTo(source.Position)>20+6*grade||
                    !SameShore(prior.Position,source.Position)?"The patient must still need care and be within reach of intake.":null,
                    prior.Health<80?93:0,()=>{
                        CareBenefit(prior,5+grade,6);s.Set("discharged",0);s.Add("followups",1);return prior.PersonalName+" completed an intake review.";
                    });
                break;
            }
            case 283:
            {
                if(Volunteer("officer") is not {} officer)return;
                var town=HealthTowns(n).Where(t=>t.Center.DistanceTo(officer.Position)<=25+grade*4).MaxBy(CareNeed);
                if(town==null)return;
                var recipient=CareNeighbours(n,town.Center,25+grade*4).Where(c=>AtHomeIn(c,town)&&c!=officer&&c.Hunger>=10).MaxBy(c=>c.Hunger);
                var meal=CollectiveMeal(n,recipient,2);
                b.Offer("household","Offer a household serving",
                    $"Use one preventive visit for {recipient?.PersonalName??"a hungry resident"} at {town.Name}. Retain two days of food. Reduce unmet need by one.",0,
                    V("visits")==0?"Fund another circuit.":meal.Reason,recipient?.Hunger>=20?102:72,()=>{
                        s.Add("visits",-1);s.Set("risk",Math.Max(0,risk-1));return CollectiveServe(n,recipient!,meal.Store,meal.Kind,"meals");
                    });
                break;
            }
            case 284:
            {
                var chief=Volunteer("chief");
                if(chief==null||risk==0)return;
                var relief=pool.Where(c=>c!=chief&&c.Fatigue<35&&c.Position.DistanceTo(chief.Position)<=22+grade*4&&
                    SameShore(c.Position,chief.Position)).MinBy(c=>c.Fatigue);
                b.Offer("handover","Hand over emergency duty",
                    $"Pay {relief?.PersonalName??"a rested colleague"} two gold to take over from {chief.PersonalName}. Ease three strain and let the previous chief rest. Unused calls carry over.",2,
                    relief==null?"A willing replacement must be nearby.":n.Treasury<s.Reserve+2?"Protect the treasury reserve.":null,
                    chief.Fatigue>=60?103:0,()=>{
                        relief!.Wealth+=2;s.Set("chief",relief.Id);s.Set("risk",Math.Max(0,risk-3));s.Add("rotations",1);CareBenefit(chief,0,15);
                        return relief.PersonalName+" took responsibility without using a call.";
                    });
                break;
            }
            case 285:
            {
                var person=Member("client");
                if(days==0||person==null)return;
                var adviser=pool.Where(c=>c!=person&&c.Workplace>0&&CollectiveSite(n,c.Workplace)!=null&&c.Fatigue<55&&
                    c.Position.DistanceTo(person.Position)<=16+4*grade&&SameShore(person.Position,c.Position)).OrderByDescending(c=>c.LastTrade==person.LastTrade).FirstOrDefault();
                b.Offer("mentor","Invite a workplace mentor",
                    $"Pay {adviser?.PersonalName??"a working volunteer"} two gold to support {person.PersonalName}. Gain eight health and twelve rest at six mentor fatigue. No return counts before a real shift.",2,
                    V("mentor")>0?"Already supported on this placement.":person.Health>=85||adviser==null?"Needs a participant below 85 health and an employed colleague nearby.":null,
                    days<=5?94:72,()=>{
                        adviser!.Wealth+=2;adviser.Fatigue+=6;CareBenefit(person,8,12);s.Set("mentor",adviser.Id);s.Add("mentored",1);
                        return "Workplace support was provided without changing assignments.";
                    });
                break;
            }
            case 286:
            {
                if(days<=0||Volunteer("worker") is not {} traveller||MissionStop(n,V("stop")) is not {} destination)return;
                b.Offer("waystation","Fund travel assistance",
                    $"Pay {traveller.PersonalName} two gold to extend the deadline for {destination.Name} by two days. Use one spare visit. Existing travel orders continue.",2,
                    V("extended")>0||V("visitsLeft")==0?"Requires one spare visit and an unextended route.":days>2?"Available during the final two days.":null,
                    traveller.Moving&&traveller.Position.DistanceTo(destination.Center)>12?98:0,()=>{
                        traveller.Wealth+=2;s.Add("days",2);s.Add("visitsLeft",-1);s.Set("extended",1);s.Add("extensions",1);
                        return traveller.PersonalName+" received an extension.";
                    });
                break;
            }
            case 287:
            {
                if(days>0||V("team")==0)return;
                var lead=Volunteer("lead");var partner=Volunteer("partner");
                string slot=lead==null||partner!=null&&lead.Fatigue>=partner.Fatigue?"lead":"partner";
                var outgoing=Volunteer(slot);
                var incoming=pool.Where(c=>c.Id!=V("lead")&&c.Id!=V("partner")&&c.Health>=90&&c.Fatigue<40&&HealthAvailable(n,c)).MinBy(c=>c.Fatigue);
                b.Offer("rotate","Rotate an ambulance volunteer",
                    $"Offer {incoming?.PersonalName??"a rested volunteer"} one gold for the more fatigued or vacant position. Keep existing transport kits and all travel orders.",1,
                    incoming==null||outgoing?.Fatigue<25?"Requires a vacancy or a tired member and a rested replacement.":null,
                    outgoing==null||outgoing.Fatigue>55?102:0,()=>{
                        s.Set(slot,incoming!.Id);incoming.Wealth++;s.Add("rotations",1);
                        if(Volunteer("lead")!=null&&Volunteer("partner")!=null&&V("patient")==0)s.Set("risk",0);
                        return incoming.PersonalName+" joined the transport roster.";
                    });
                break;
            }
            case 288:
            {
                if(!HasFood||Volunteer("vet") is not {} vet)return;
                var site=Food.Herds.Where(pair=>pair.Value.Nation==n.Id&&pair.Value.Count>0&&pair.Value.Pasture<.8f&&
                    CollectiveSite(n,pair.Key) is {Kind:B.Pasture} pen&&Workers(pen.Id)>0&&vet.Position.DistanceTo(pen.Position)<=38+grade*10&&
                    SameShore(vet.Position,pen.Position)).OrderBy(pair=>pair.Value.Pasture).Select(pair=>State.Buildings[pair.Key]).FirstOrDefault();
                b.Offer("pasture","Restore a stressed pasture",
                    $"Use two local wood and one grant for enclosure #{site?.Id}. Restore {10+2*grade} pasture points. Add two workload. The herd size and production policy stay unchanged.",0,
                    site==null||V("grants")==0||risk>=4?"Needs a staffed pasture below 80% condition, an available grant and a rested steward.":
                    !CanPayNearby(n.Id,new(){[R.Wood]=2},site.Position)?"Two local timber required.":null,
                    site!=null&&Food.Herds[site.Id].Pasture<.45f?96:0,()=>{
                        SpendNear(n.Id,R.Wood,2,site!.Position);var herd=Food.Herds[site.Id];herd.Pasture=Math.Min(1,herd.Pasture+.10f+.02f*grade);
                        s.Add("grants",-1);s.Add("risk",2);s.Add("pastures",1);return "The pasture regained grazing capacity.";
                    });
                break;
            }
            case 289:
            {
                if(Volunteer("host") is not {} host)return;
                var people=CareNeighbours(n,host.Position,24+grade*4).Where(c=>c!=host).ToArray();
                var participant=people.Where(c=>c.Happiness<60||c.Fatigue>=40).MinBy(c=>c.Happiness);
                var buddy=people.Where(c=>c!=participant&&CareVolunteer(n,c.Id)!=null&&c.Fatigue<45).MaxBy(c=>c.Happiness);
                if(V("meetings")>0)Note($"Peer visits due {V("meetings")} · {Member("buddy")?.PersonalName} and {Member("participant")?.PersonalName}.");
                b.Offer("pair","Schedule peer support",
                    $"Two dawn meetings for {buddy?.PersonalName} and {participant?.PersonalName}. Stay within {20+grade*4} tiles. Each visit raises participant happiness by four and costs the companion five fatigue.",1,
                    risk>=4||V("meetings")>0?"Complete meetings and rest the facilitator.":participant==null||buddy==null?"A willing companion and a neighbour seeking support are needed.":null,
                    participant?.Happiness<45?94:0,()=>{
                        s.Set("participant",participant!.Id);s.Set("buddy",buddy!.Id);s.Set("meetings",2);s.Add("risk",1);
                        return "The neighbours agreed to meet.";
                    });
                break;
            }
            case 290:
            {
                if(days==0)return;
                var district=HealthTowns(n).MaxBy(CareNeed);
                var focus=MissionStop(n,V("focus"));
                Note($"First service claim · {focus?.Name??"highest need nationally"} · district places delivered {V("localCare")}.");
                b.Offer("district","Prioritise a local care backlog",
                    $"Give willing patients living in {district?.Name??"a district"} first claim for the remaining funded reviews. Other places still go to residents in greatest need. Lose two authority.",0,
                    district==null||focus!=null?"A district is already selected or unavailable.":null,
                    district!=null&&CareNeed(district)>=25?87:0,()=>{
                        s.Set("focus",district!.Id);s.Legitimacy=Math.Max(0,s.Legitimacy-2);return district.Name+" received first claim.";
                    });
                if(focus!=null)b.Offer("national","Restore the national list","Rank all patients by need, then by personal wealth.",0,null,
                    CareNeed(focus)<10?76:0,()=>{s.Set("focus",0);return "The national list resumed.";});
                break;
            }
        }
    }

    private void PeerMeeting(Nation n)
    {
        var s=n.Seat;
        if(s.Read("meetings")==0)return;
        var buddy=CareVolunteer(n,s.Read("buddy"));var participant=CareResident(n,s.Read("participant"));
        if(buddy==null||participant==null||s.Read("host")==0||buddy.Position.DistanceTo(participant.Position)>20+4*HealthGrade(n)||
            !SameShore(buddy.Position,participant.Position))
        {s.Set("meetings",0);Minute(n,"Peer meeting interrupted","The neighbours could no longer attend.");return;}
        buddy.Fatigue+=5;CareBenefit(participant,0,8);participant.Happiness=Math.Min(100,participant.Happiness+4);
        s.Add("meetings",-1);s.Add("met",1);
        if(s.Read("meetings")==0)Minute(n,"Peer support",participant.PersonalName+" completed both visits.",2);
    }
}

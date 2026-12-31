using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void HealthDay(Nation n)
    {
        var s=n.Seat;
        int grade=HealthGrade(n);
        int V(string key)=>s.Read(key);
        void Set(string k,int v)=>s.Set(k,v);
        void Add(string k,int d=1)=>s.Add(k,d);
        int days=V("days"),risk=V("risk");
        if(days>0)Add("days",-1);
        switch(s.Number)
        {
            case 281 when days>0:
            {
                var tutor=CareVolunteer(n,V("tutor"));var student=CareVolunteer(n,V("student"));
                bool Attends(Citizen? c)=>c!=null && c.Position.DistanceTo(n.Capital)<=25+6*grade && SameShore(c.Position,n.Capital);
                if(Attends(tutor) && Attends(student))
                {
                    Set("risk",0);
                    if(V("credits")<8)
                    {
                        bool advanced=CommerceHosts(n).Any(t=>t.Kind is BuildingKind.Clinic or BuildingKind.Hospital or BuildingKind.School or BuildingKind.University);
                        Set("credits",Math.Min(8,V("credits")+(advanced?2:1)));
                        tutor!.Fatigue=Math.Min(100,tutor.Fatigue+2);student!.Fatigue=Math.Min(100,student.Fatigue+2);
                    }
                }
                else Set("risk",Math.Min(3,risk+1));
                if(days==1)
                {
                    Set("student",0);Set("credits",0);Set("risk",2);
                    Minute(n,"Placement ended","The college missed the supervised graduation window.",-2);
                }
                break;
            }
            case 282 when days>0:
            {
                var patient=CareResident(n,V("patient"));var source=HealthCentre(n,V("source"));var specialist=HealthCentre(n,V("specialist"));
                bool Linked(Building? site)=>site!=null && patient!=null && patient.Position.DistanceTo(site.Position)<=30+6*grade &&
                    SameShore(patient.Position,site.Position);
                if(!Linked(source) || !Linked(specialist))
                {
                    Set("days",0);Set("patient",0);Set("risk",1);
                    Minute(n,"Referral interrupted","A centre closed or the resident left the service area.",-2);
                }
                else if(days==1)
                {
                    bool clinical=specialist!.Kind is BuildingKind.Clinic or BuildingKind.Hospital;
                    CareBenefit(patient!,grade+(clinical?14:7),clinical?5:15);
                    Set("discharged",V("patient"));Set("reviewBy",Day+3+grade);Set("patient",0);Add("referrals");
                    Minute(n,"Referral completed",$"{patient!.PersonalName} received support at {specialist.Kind} #{specialist.Id}.",2);
                }
                break;
            }
            case 283:
                if(V("officer")>0 && CareVolunteer(n,V("officer"))==null)Set("officer",0);
                if(V("visits")==0 && (s.Census.Hungry>0 || s.Census.Unhoused>0))Set("risk",Math.Min(5,risk+1));
                break;
            case 284:
                if(V("chief")>0 && CareVolunteer(n,V("chief"))==null)Set("chief",0);
                if(V("teams")>0 && Day%12==0)Add("teams",-1);
                break;
            case 285 when days>0:
            {
                var person=CareResident(n,V("client"));
                if(person==null || person.Age>=Rules.RetirementAge)
                {
                    Set("client",0);Set("days",0);Set("risk",0);
                    Minute(n,"Placement closed","The participant withdrew or retired.");break;
                }
                CareBenefit(person,6+grade,6);
                if(person.Health>=85 && person.Activity==Activity.Working && CollectiveSite(n,person.Workplace) is {} job &&
                    person.Position.DistanceTo(job.Position)<=Rules.Buildings[job.Kind].Radius+2)
                {
                    Add("returns");Set("days",0);Set("client",0);Set("risk",0);
                    Minute(n,"Successful return",$"{person.PersonalName} resumed work at {job.Kind} #{job.Id}.",3);
                }
                else if(days==1){Set("risk",1);Minute(n,"Support expired","The participant has not yet resumed work.",-1);}
                break;
            }
            case 286 when days>0:
            {
                var volunteer=CareVolunteer(n,V("worker"));
                var town=DefenceTown(n,V("stop"));
                bool valid=volunteer!=null && town!=null && Occupant(town)==null;
                if(valid && volunteer!.Position.DistanceTo(town!.Center)<=12 && SameShore(volunteer.Position,town.Center))
                {
                    var clients=CareNeighbours(n,town.Center,24+grade*4).Where(c=>c!=volunteer && AtHomeIn(c,town))
                        .OrderBy(c=>c.Health).Take(2+grade).ToArray();
                    if(clients.Length>0)
                    {
                        foreach(var c in clients)CareBenefit(c,6+grade,8);
                        Add("visits");Set("days",0);Set("stop",0);
                        if(V("last")==0)Set("districts",1);else if(V("last")!=town.Id)Set("districts",2);
                        Set("last",town.Id);town.Loyalty=Math.Min(100,town.Loyalty+3);
                        Minute(n,"Rural outreach",$"{volunteer.PersonalName} reached {clients.Length} residents of {town.Name}.",2);
                        break;
                    }
                }
                if(!valid || days==1){Set("risk",1);Set("days",0);Minute(n,"Circuit interrupted","No visit could be completed.",-2);}
                break;
            }
            case 287:
            {
                var first=CareVolunteer(n,V("lead"));var second=CareVolunteer(n,V("partner"));
                if(V("team")==0)break;
                if(first==null || second==null){Set("risk",1);Set("days",0);break;}
                if(days==0)break;
                var centre=HealthCentre(n,V("centre"));var patient=CareResident(n,V("patient"));
                bool Arrived(Citizen c)=>centre!=null && c.Position.DistanceTo(centre.Position)<=Rules.Buildings[centre.Kind].Radius+8 &&
                    SameShore(c.Position,centre.Position);
                if(patient!=null && Arrived(first) && Arrived(second) && Arrived(patient))
                {
                    CareBenefit(patient,(centre!.Kind is BuildingKind.Clinic or BuildingKind.Hospital?16:10)+grade,14);
                    first.Fatigue=Math.Min(100,first.Fatigue+10);second.Fatigue=Math.Min(100,second.Fatigue+10);
                    Add("transfers");Set("days",0);Set("patient",0);Set("centre",0);
                    Minute(n,"Transfer completed",$"{patient.PersonalName} and both volunteers reached {centre.Kind} #{centre.Id}.",2);
                }
                else if(patient==null || centre==null || days==1)
                {Set("risk",1);Set("days",0);Minute(n,"Transfer interrupted","The escort did not reach the care point together.",-2);}
                break;
            }
            case 288:
                if(V("vet")>0 && CareVolunteer(n,V("vet"))==null)Set("vet",0);
                if(V("grants")>0 && Day%16==0)Add("grants",-1);
                break;
            case 289:
                if(V("host")>0 && CareVolunteer(n,V("host"))==null)
                {Set("host",0);Minute(n,"Facilitator stepped down","The support circle awaits a new volunteer.");}
                PeerMeeting(n);
                break;
            case 290 when days>0:
            {
                int places=V("coverage");
                if(CareVolunteer(n,V("delegate"))==null || n.Treasury<s.Reserve+places || CareStaff(n)+1<places)
                {
                    Set("days",days);Set("risk",Math.Min(3,risk+1));
                    if(risk==0)Minute(n,"Service shortfall","No funds were taken. Restore the delegate, staff and funding.",-1);
                    break;
                }
                n.Spend(Resource.Gold,places);
                var district=MissionStop(n,V("focus"));
                if(district==null&&V("focus")!=0)Set("focus",0);
                var recipients=ReviewRoster(n.Id).Where(c=>CareReceiver(n,c) && c.Health<95)
                    .OrderByDescending(c=>district!=null&&AtHomeIn(c,district)).ThenBy(c=>c.Health).ThenBy(c=>c.Wealth).Take(places);
                foreach(var c in recipients)
                {
                    CareBenefit(c,5+grade,6);
                    if(district!=null&&AtHomeIn(c,district))Add("localCare");
                }
                Add("honoured");Set("risk",0);
                if(days==1)
                {
                    Add("terms");Set("coverage",0);
                    Minute(n,"Coverage fulfilled",$"Six reviews of {places} funded places were honoured.",3);
                }
                break;
            }
        }
    }
}

public sealed partial class NationPolicy
{
    internal static void HealthEffects(SeatState s,Action<E,float> change)
    {
        int V(string k)=>s.Read(k);
        bool active=V("days")>0;
        switch(s.Number)
        {
            case 281:change(E.Recovery,.04f*Math.Min(4,V("graduates")));if(active)change(E.Research,-.04f);break;
            case 282 when active:change(E.Recovery,.09f);change(E.Hauling,-.04f);break;
            case 283:if(V("visits")>0 && V("officer")>0)change(E.Happiness,2);if(V("risk")>=3)change(E.Influence,-.08f);break;
            case 284 when V("chief")>0 && V("teams")>0 && V("risk")<4:change(E.Repairs,.09f);break;
            case 285 when active:change(E.Recovery,.12f);change(E.Industry,-.04f);break;
            case 286 when active:change(E.Hauling,-.06f);change(E.Recovery,.08f);break;
            case 287 when V("team")>0 && V("risk")==0:change(E.Recovery,.08f);if(active)change(E.Trade,-.06f);break;
            case 288 when V("vet")>0 && V("grants")>0 && V("risk")<4:change(E.Harvest,.06f);break;
            case 289 when V("host")>0 && V("risk")<4:change(E.Happiness,2);break;
            case 290 when active && V("risk")==0:change(E.Recovery,V("coverage")*.03f);break;
        }
    }
}

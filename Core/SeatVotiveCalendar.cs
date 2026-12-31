using R=Sovereign.Core.Resource;

namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static int NextObservance(SeatState s,int day)=>day+5-(day-s.Founded)%5;
    private static void Devotion(SeatState s,int amount)=>s.Set("devotion",Math.Clamp(s.Read("devotion",55)+amount,0,100));
    private static void ClearVow(SeatState s)
    {
        s.Set("vowKind",0);s.Set("vowHost",0);s.Set("vowGuest",0);s.Set("vowTerm",0);s.Set("shrine",0);
        s.Set("vowDay",0);s.Set("vowEnd",0);s.Set("renewed",0);
    }
    private void BrokenVow(Nation n,string reason)
    {
        var s=n.Seat;
        RoyalMood(Competitor(n,s.Read("vowHost")),-4);
        if(s.Read("vowGuest")>0)RoyalMood(Competitor(n,s.Read("vowGuest")),-4);
        ClearVow(s);Devotion(s,-15);s.Add("brokenVows",1);
        MandateRelation(s,(int)PoliticalInterest.Clergy,-4);
        Minute(n,"Broken observance",reason+" Devotion fell by 15.",-4);
    }
    private void SacredDay(Nation n)
    {
        var s=n.Seat;
        if(s.Read("anointedTerm")>0&&(s.Read("anointedTerm")!=n.Leader?.Sequence||s.Read("anointed")!=n.Leader?.Citizen))
        {
            s.Set("anointedTerm",0);s.Set("anointed",0);
            Minute(n,"The empty shrine","The incoming sovereign needs a personal consecration. The calendar continues.");
        }
        if(s.Read("vowEnd")>0&&Day>s.Read("vowEnd"))BrokenVow(n,"The named hosts could not complete the promised rite.");
        if((Day-s.Founded)%5!=0||s.Read("lastCall")==Day)return;
        if(s.Read("obligations")>0)
        {
            Devotion(s,-12);RoyalAuthority(s,-3);
            Minute(n,"Observance in arrears","A new rite fell due before the last was observed. Authority fell by 3 and devotion by 12.");
        }
        s.Add("obligations",1);s.Set("lastCall",Day);
    }
    private Citizen? SacredVolunteer(Nation n,int id)=>Competitor(n,id) is {} c&&c.Id!=n.Leader?.Citizen&&
        MandateCivilian(c)&&c.Happiness>=35&&c.Hunger<25&&c.Migration==null&&c.Court==null?c:null;
    private Building? CourtShrine(Nation n)
    {
        foreach(var district in VotingTowns(n).Take(8))
            if(InstitutionSite(n,district.AnchorBuilding) is {} anchor)return anchor;
        return State.Buildings.Values.Take(32).FirstOrDefault(x=>x.Nation==n.Id&&(x.Kind is BuildingKind.TownHall or
            BuildingKind.MeetingHouse or BuildingKind.CivicOffice)&&InstitutionSite(n,x.Id)!=null);
    }
    private bool AtRite(Citizen? person,Building? shrine,int radius)=>person!=null&&shrine!=null&&
        person.Position.DistanceTo(shrine.Position)<=radius&&SameShore(person.Position,shrine.Position);

    private void SacredBoard(Nation n,SeatBoard b)
    {
        var s=n.Seat;
        int V(string k)=>s.Read(k);
        void Set(string k,int value)=>s.Set(k,value);
        void Offer(string id,string name,string detail,int cost,int ai,Action act,string? issue=null)=>
            b.Offer(id,name,detail,cost,issue,ai,()=>{act();return detail;});

        int stage=RoyalStage(n),food=6-stage,radius=22+4*stage,owed=V("obligations"),faith=s.Read("devotion",55);
        int kind=V("vowKind"),next=NextObservance(s,Day),opening=owed>0?Day:next;
        bool sworn=kind>0,successor=sworn&&V("vowTerm")!=n.Leader?.Sequence;
        var temple=sworn?InstitutionSite(n,V("shrine")):CourtShrine(n);
        var ruler=Competitor(n,n.Leader?.Citizen??0);
        var people=Trials(n);
        var nearby=people.Where(c=>SacredVolunteer(n,c.Id)!=null&&AtRite(c,temple,radius))
            .OrderBy(c=>c.Id==V("lastHost")).ThenByDescending(c=>c.Happiness).ToArray();
        var host=sworn?SacredVolunteer(n,V("vowHost")):
            nearby.FirstOrDefault()??people.FirstOrDefault(c=>c.Id!=n.Leader?.Citizen);
        var guest=sworn?SacredVolunteer(n,V("vowGuest")):nearby.FirstOrDefault(c=>host!=null&&c.Belief!=host.Belief);
        bool absent=sworn&&(!AtRite(host,temple,radius)||kind==1&&!AtRite(ruler,temple,radius)||
            kind==2&&(!AtRite(guest,temple,radius)||guest!.Belief==host!.Belief));
        bool anointed=V("anointedTerm")==n.Leader?.Sequence&&V("anointed")==ruler?.Id;
        Point pantry=sworn&&temple!=null?BuildingEntrance(temple):n.Capital;
        bool stocked=CanPayNearby(n.Id,new(){[R.Food]=food},pantry)&&n.Amount(R.Food)-food>=LockedReserve(n.Id);
        bool surplus=stocked&&n.Amount(R.Food)-food>=Rules.Meal*s.Census.Adults*2&&n.MealCoverage>=.95f;
        string pledge=sworn?$"{(kind==1?"Royal feast":"Shared table")} · day {V("vowDay")} through {V("vowEnd")}":"No public vow";
        b.Describe("Ritual calendar",$"Observances owed {owed} · Blessings {V("blessings")} · Next observance day {next}\n"+
            $"Host {host?.PersonalName??"None"} · Shared meals {V("feasts")} · Local offering {food} food\n"+
            $"Devotion {faith}/100 · {pledge} · {n.Leader?.Name??"Vacant"} · Authority {s.Legitimacy}");
        b.Badge("A full calendar",V("blessings")>=4&&owed==0);
        if(owed>=2)b.Warn("Missed rites. Hold an observance or a public vigil.");
        else if(successor)b.Warn("The new sovereign must renew or release the inherited vow.");
        else if(absent)b.Warn("The promised gathering lacks its venue or participants. Restore attendance or release the promise.");
        else if(faith<35)b.Warn("Spiritual authority is weakened. Complete observances or undertake a pilgrimage.");

        void Complete(bool shared)
        {
            s.Add("obligations",-1);s.Add("blessings",1);Set("lastRite",Day);Set("lastHost",host?.Id??0);
            Devotion(s,sworn?16:shared?7:5);
            RoyalMood(host,shared?5:3);
            if(shared)
            {
                s.Add("feasts",1);
                if(kind==2)RoyalMood(guest,5);
                foreach(var c in people.Where(c=>(kind!=2||c.Id!=guest?.Id)&&c.Belief!=host!.Belief).Take(kind==2?2:3))RoyalMood(c,5);
                RoyalHonour(n,host,"Hosted a shared meal on the ritual calendar.");
            }
            if(!sworn)return;
            RoyalHonour(n,shared?guest:ruler,shared?"Honoured a public pledge across beliefs.":"Attended the promised royal feast.");
            MandateRelation(s,(int)PoliticalInterest.Clergy,4);RoyalTrust(s,3);RoyalAuthority(s,4);
            s.Add("keptVows",1);if(shared)s.Add("sharedVows",1);
            ClearVow(s);
        }
        string? due=owed==0?"No observance is due.":!sworn?null:Day<V("vowDay")||Day>V("vowEnd")?"Outside the pledged dates.":
            successor?"Renew the promise in this reign.":absent?"Bring the required participants back to the venue.":null;
        Offer("rite","Observe a sacred feast","Meet one obligation. Gain a blessing worth one happiness. The host gains 3 happiness.",8,
            kind==1?21:9,()=>Complete(false),due??(kind==2?"The pledged table requires a shared meal.":null));
        Offer("table","Share a votive meal",$"Spend {food} food to fulfil a rite. The host and up to three residents of other beliefs gain 5 happiness. Gain one blessing.",2,
            kind==2?21:surplus?13:2,()=>{
                SpendNear(n.Id,R.Food,food,pantry);Complete(true);
            },due??(kind==1?"This vow requires a royal feast.":host==null||!stocked?"Needs a host and enough local food above protected reserves.":null));
        Offer("vigil","Hold a public vigil","Forgive all arrears for six authority. An open vow is broken. No blessing is awarded.",0,
            owed>=2?8:0,()=>{
                if(sworn)BrokenVow(n,"The vigil closed the promised rite without celebration.");
                Set("obligations",0);RoyalAuthority(s,-6);
            },owed==0?"No arrears.":null);
        Offer("pilgrim","Sponsor a pilgrimage","The ruler gains two happiness and two authority. Gain three trust and eight devotion.",6,
            (faith<45||s.Trust<60)&&V("lastJourney")+6<=Day||V("lastJourney")==0?3:0,()=>{
                RoyalTrust(s,3);RoyalAuthority(s,2);RoyalMood(ruler,2);Devotion(s,8);Set("lastJourney",Day);
            },ruler==null?"The sovereign must be present.":null);

        if(!sworn)
        {
            string? ready=temple==null||host==null||!nearby.Contains(host)?"Needs a willing adult near a free district hall.":null;
            void Promise(int type)
            {
                Set("vowKind",type);Set("vowTerm",n.Leader!.Sequence);Set("shrine",temple!.Id);
                Set("vowHost",host!.Id);Set("vowGuest",type==2?guest!.Id:0);Set("vowDay",opening);Set("vowEnd",opening+1+stage);
            }
            bool timing=owed==0&&next-Day==1&&faith<85;
            Offer("pledgeFeast","Promise a royal feast",$"{host?.PersonalName??"A host"} and the sovereign must be within {radius} m of the hall on days {opening}–{opening+1+stage}. Complete the paid feast for 16 devotion.",1,
                timing&&n.Treasury>=s.Reserve+9?5:0,()=>Promise(1),ready??(!AtRite(ruler,temple,radius)?"The sovereign must be at the hall.":null));
            Offer("pledgeTable","Promise a shared table",$"{host?.PersonalName??"A host"} and {guest?.PersonalName??"a guest of another belief"} must remain within {radius} m of the hall on days {opening}–{opening+1+stage}. Complete the meal for 16 devotion.",1,
                timing&&surplus&&n.Treasury>=s.Reserve+3?7:0,()=>Promise(2),ready??(guest==null?"Needs a willing guest of another belief.":null));
        }
        else
        {
            Offer("renew","Renew the predecessor’s vow","The new ruler accepts the same hosts and deadline. Lose two authority.",0,24,()=>{
                Set("vowTerm",n.Leader!.Sequence);Set("renewed",1);RoyalAuthority(s,-2);
            },!successor||V("renewed")>0||Day>=V("vowEnd")?"One succession renewal is possible before the final day.":null);
            Offer("releaseVow","Release the hosts","Relinquish the promise for four authority and five devotion. Ordinary obligations remain.",0,
                Day>=V("vowEnd")?12:0,()=>{
                    ClearVow(s);RoyalAuthority(s,-4);Devotion(s,-5);s.Add("released",1);
                },Day>V("vowEnd")?"The vow has expired.":null);
        }
        Offer("anoint","Consecrate the sovereign","Spend one blessing for nine authority. At 70 devotion a consecrated ruler brings 8% influence until succession.",3,
            V("blessings")>4||faith>=70&&V("blessings")!=4?10:1,()=>{
                Set("anointedTerm",n.Leader!.Sequence);Set("anointed",ruler!.Id);s.Add("blessings",-1);s.Add("coronations",1);
                RoyalAuthority(s,9);RoyalHonour(n,ruler,"Consecrated before the assembly.");
            },anointed?"Already consecrated in this reign.":owed>0||sworn||V("blessings")==0||faith<55||ruler==null?
                "Requires a present sovereign, a blessing, 55 devotion and a clear calendar.":null);
    }
}

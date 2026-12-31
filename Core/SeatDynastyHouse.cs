namespace Sovereign.Core;

public sealed partial class Simulation
{
    // A union survives abdication. Keep only the living couples in the charter.
    // The campaign chronicle retains the date and both parties after either dies.
    private const int RoyalPairs=12;
    private static int CrownPartner(SeatState s,int person)
    {
        if(person==0)return 0;
        for(int i=0;i<RoyalPairs;i++)
        {
            int a=s.Read("spouseA"+i),b=s.Read("spouseB"+i);
            if(a==person)return b;
            if(b==person)return a;
        }
        return 0;
    }
    private static int FreeRoyalSlot(SeatState s)
    {
        for(int i=0;i<RoyalPairs;i++)if(s.Read("spouseA"+i)==0)return i;
        return -1;
    }
    private static void RegisterRoyalPair(SeatState s,int a,int b)
    {
        if(a<=0||b<=0||a==b||CrownPartner(s,a)>0||CrownPartner(s,b)>0)return;
        int i=FreeRoyalSlot(s);
        if(i>=0){s.Set("spouseA"+i,a);s.Set("spouseB"+i,b);}
    }
    private void RoyalRecord(Nation n,string description,int related=0)
    {
        if(n.Leader is not {} office)return;
        n.Ministry.Note(Day,description);
        Record(HistoricalEventKind.Honour,n.Id,office.Citizen,office.Name,n.Capital,"Royal house · "+description,related);
    }
    private void RoyalUnion(Nation n,Citizen ruler,Citizen partner)
    {
        RegisterRoyalPair(n.Seat,ruler.Id,partner.Id);
        n.Seat.Set("familyReview",0);
        RoyalRecord(n,$"{ruler.PersonalName} and {partner.PersonalName} consented to a marriage.",partner.Id);
    }

    private static void EndRoyalDeed(SeatState s)
    {
        s.Accounts.Remove("deedHeir");s.Accounts.Remove("deedForm");
        s.Accounts.Remove("deedWitness");s.Accounts.Remove("deedCount");
    }

    public static string RoyalDeedName(int form)=>form switch
    {
        1=>"Oath before a steward",2=>"District charter",3=>"Civil register",4=>"Public investiture",
        5=>"Strategy simulation",6=>"Ethics simulation",_=>"No settlement"
    };
    private static LeadershipSkill DeedSkill(int form)=>form switch
    {
        1=>LeadershipSkill.Command,2=>LeadershipSkill.Administration,3=>LeadershipSkill.Economics,
        4=>LeadershipSkill.Diplomacy,5=>LeadershipSkill.Foresight,_=>LeadershipSkill.Integrity
    };
    private static int DeedTuition(int form)=>form switch{1=>6,2=>8,3=>10,4=>8,_=>12};
    public string? RoyalDeedRisk(Nation n)
    {
        var s=n.Seat;
        int witness=s.Read("deedWitness");
        return s.Read("deedForm") switch
        {
            1 when CrownCitizen(n,witness) is not {} w||!WillSign(w)=>"The sworn steward cannot testify.",
            2 when MandateTown(n,witness) is not {Loyalty:>=45,Residents:>0}=>"The charter district needs residents, independence and 45 loyalty.",
            4 when n.Ministry.Approval<50=>"Public approval has fallen below 50.",
            _=>null
        };
    }

    private void RoyalReignChanged(Nation n)
    {
        var s=n.Seat;var m=n.Ministry;var office=n.Leader!;
        // Old campaigns can enter here before their first daily family review.
        int outgoing=s.Read("houseBearer",m.History.LastOrDefault(h=>h.Term==s.Read("reign"))?.Citizen??0);
        if(outgoing==office.Citizen&&m.RegentFor==0)return;
        if(s.Read("consort")!=0)RegisterRoyalPair(s,outgoing,s.Read("consort"));
        s.Set("departedCrown",m.History.LastOrDefault()?.Citizen??outgoing);
        if(s.Read("inRegency")==0)s.Set("mourning",1);
        s.Set("consort",0);
        s.Set("familyReview",0);s.Set("royalChild",0);s.Set("juniorChild",0);
        if(m.RegentFor!=0)
        {
            // Custody gives the deputy no right to rewrite the outgoing deed.
            s.Set("houseBearer",outgoing);s.Set("inRegency",1);
            RoyalRecord(n,$"{office.Name} holds the royal estates in trust for the minor heir.",m.RegentFor);
            return;
        }
        if(s.Read("inRegency")==1)s.Set("departedCrown",outgoing);
        s.Set("inRegency",0);
        int dower=s.Read("jointure");
        bool descendant=outgoing>0&&Lineage(office.Citizen).Skip(1).Contains(outgoing);
        bool marriageRight=dower>0&&Lineage(office.Citizen).Skip(1).Contains(dower);
        int generation=descendant?s.Read("houseGeneration",1)+1:1;
        s.Set("houseBearer",office.Citizen);s.Set("houseGeneration",generation);
        s.Set("houseFounder",descendant?s.Read("houseFounder",outgoing):office.Citizen);
        s.Set("consort",CrownPartner(s,office.Citizen));s.Set("jointure",0);
        int form=s.Read("deedForm"),count=s.Read("deedCount");
        bool honoured=form>0&&s.Read("deedHeir")==office.Citizen&&RoyalDeedRisk(n)==null;
        string result=descendant?"The family line continued":marriageRight?"A jointure protected the consort’s branch":"A new house took the throne";
        if(honoured)
        {
            var skill=DeedSkill(form);
            if(m.Current is {} term)
                term.Skills[(int)skill]=Math.Min(100,term.Skills[(int)skill]+DeedTuition(form));
            if(form==1)s.Set("nobles",Math.Min(100,s.Read("nobles",50)+4));
            if(form==2&&MandateTown(n,s.Read("deedWitness")) is {} district)MandateLoyalty(district,8);
            if(form==4)s.Trust=Math.Min(100,s.Trust+5);
            s.Add("inheritances",1);
            result+=$". {RoyalDeedName(form)} honoured for {count} estates. Training in {skill} passed to {office.Name}";
        }
        else if(count>0)
        {
            int frozen=marriageRight?0:count;
            s.Add("sequestered",frozen);
            result+=frozen==0?". The jointure secured the disputed estates":$". {frozen} estates suspended until their deeds are confirmed or released";
        }
        EndRoyalDeed(s);
        if(descendant&&generation>=3&&s.Honours.Add("Three generations of the Crown"))
        {
            Minute(n,"Achievement","Three generations of the Crown",6);
            Tell(n.Id,"Three generations of the Crown");
        }
        string text=$"{office.Name} · {result}.";
        Minute(n,"Royal inheritance",text);RoyalRecord(n,text,outgoing);
    }

    private void RoyalHouseDay(Nation n)
    {
        if(n.Leader is not {} office)return;
        var s=n.Seat;var m=n.Ministry;
        // Office numbering can restart after an interregnum. Check identity too.
        if(m.RegentFor==0&&(s.Read("inRegency")!=0||s.Read("houseBearer")>0&&s.Read("houseBearer")!=office.Citizen))
            RoyalReignChanged(n);
        if(s.Read("houseBearer")==0&&m.RegentFor==0)
        {
            s.Set("houseBearer",office.Citizen);s.Set("houseFounder",office.Citizen);s.Set("houseGeneration",1);
            RegisterRoyalPair(s,office.Citizen,s.Read("consort"));
        }
        int spouse=s.Read("consort");
        for(int i=0;i<RoyalPairs;i++)
        {
            int a=s.Read("spouseA"+i),b=s.Read("spouseB"+i);
            if(a==0||!State.CitizenArchive.ContainsKey(a)&&!State.CitizenArchive.ContainsKey(b))continue;
            s.Accounts.Remove("spouseA"+i);s.Accounts.Remove("spouseB"+i);
        }
        if(spouse>0&&State.CitizenArchive.ContainsKey(spouse))
        {
            s.Set("consort",0);s.Set("familyReview",0);
            s.Set("nobles",Math.Max(0,s.Read("nobles",50)-4));
            Minute(n,"Death of the consort","Noble loyalty fell by four. Any signed jointure remains binding.");
            RoyalRecord(n,"The court mourned its consort.",spouse);
        }
        if(m.RegentFor!=0)return;
        if(s.Read("deedHeir")!=0&&s.Read("deedHeir")!=m.CrownHeir)
        {
            EndRoyalDeed(s);
            Minute(n,"Deed withdrawn","The nomination changed before succession. The original settlement has lapsed.");
        }
        if(s.Read("familyReview")>Day)return;
        // The normal leadership screen always offers the full roll of citizens.
        // Refresh two household nominees only once every six days.
        int partner=s.Read("jointure")!=0?s.Read("jointure"):s.Read("consort");
        Citizen? own=null,other=null,match=null,branch=null;
        var head=CrownCitizen(n,office.Citizen);
        bool seek=spouse==0&&head!=null&&WillSign(head)&&MandateCivilian(head);
        // Search the same six-day census for a consenting civilian and an
        // established fallback family. Never create a parent or invent a birth.
        HashSet<int>? ancestors=seek?Lineage(office.Citizen).ToHashSet():null;
        bool grandchild=false;
        int link=0;
        foreach(var c in ReviewRoster(n.Id))
        {
            if(c.Nation!=n.Id||c.Id==office.Citizen||c.Health<=0||c.Field is {Captor:>=0})continue;
            if(seek&&match==null&&WillSign(c)&&MandateCivilian(c)&&HouseholdAccount(head!)!=HouseholdAccount(c)&&
                !Lineage(c.Id).Any(ancestors!.Contains)&&RoyalMarriageProblem(n,head!,c)==null)match=c;
            if(c.Parent==0)continue;
            if(c.Parent==office.Citizen&&(own==null||c.Age>own.Age))own=c;
            if(c.Parent==partner&&(other==null||c.Age>other.Age))other=c;
            if(own!=null||m.CrownHeir!=0||c.Parent==office.Citizen)continue;
            var family=CrownCitizen(n,c.Parent);
            if(family==null)continue;
            var senior=CrownCitizen(n,family.Parent);
            if(senior!=null&&senior.Id!=office.Citizen&&WillSign(senior)&&MandateCivilian(senior))
            {
                if(!grandchild||senior.Age<branch!.Age){branch=senior;link=family.Id;}
                grandchild=true;
            }
            else if(!grandchild&&WillSign(family)&&MandateCivilian(family)&&(branch==null||family.Age<branch.Age))
                {branch=family;link=c.Id;}
        }
        s.Set("courtMatch",match?.Id??0);
        s.Set("cadet",own==null?branch?.Id??0:0);
        s.Set("cadetLink",own==null?link:0);
        s.Set("royalChild",own?.Id??0);s.Set("juniorChild",other?.Id??0);s.Set("familyReview",Day+6);
    }
}

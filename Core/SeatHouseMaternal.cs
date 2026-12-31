namespace Sovereign.Core;

public sealed partial class Simulation
{
    // The simulation records one parent. The charter gives that known
    // ancestry maternal rights. Adoption never rewrites a citizen's parent.
    private static int MaternalPartner(SeatState s,int id)
    {
        if(id==0)return 0;
        int partner=CrownPartner(s,id);
        if(partner>0)return partner;
        // Previous campaigns only retained the most recent pairing.
        return s.Read("matched")==id?s.Read("spouse"):s.Read("spouse")==id?s.Read("matched"):0;
    }

    private static void ClearMaternalFiling(SeatState s)
    {
        s.Set("inheritDue",0);s.Set("inheritWitness",0);s.Set("inheritForm",0);s.Set("inheritWood",0);
    }

    private void MaternalDay(Nation n)
    {
        var s=n.Seat;
        int line=s.Read("line");
        if(s.Read("matched")>0&&s.Read("spouse")>0)RegisterRoyalPair(s,s.Read("matched"),s.Read("spouse"));
        for(int i=0;i<RoyalPairs;i++)
        {
            int a=s.Read("spouseA"+i),b=s.Read("spouseB"+i);
            if(a==0||!State.CitizenArchive.ContainsKey(a)&&!State.CitizenArchive.ContainsKey(b))continue;
            s.Accounts.Remove("spouseA"+i);s.Accounts.Remove("spouseB"+i);
            if(s.Read("matched")==a||s.Read("matched")==b){s.Set("matched",0);s.Set("spouse",0);}
            s.Set("alliances",Math.Max(0,s.Read("alliances")-1));
            if(s.Read("inheritSpouse")==a||s.Read("inheritSpouse")==b)
            {
                s.Set("inheritSpouse",0);s.Set("inheritRight",0);
                Minute(n,"Settlement in mourning","The household exemption ended with the royal union.",-2);
            }
            if(line==a||line==b)
            {
                s.Set("inheritSeal",0);ClearMaternalFiling(s);
                Minute(n,"Vacant alliance","A death ended the marriage settlement. The surviving partner may marry again.",-2);
            }
        }
        if(line>0&&CrownCitizen(n,line)==null)
        {
            s.Set("line",0);s.Add("claims",1);s.Set("inheritSeal",0);ClearMaternalFiling(s);
            Minute(n,"Vacant descent","The registered heir is unavailable.",-2);
        }
        if(s.Read("inheritDue")>0&&Day>s.Read("inheritDue"))
        {
            RoyalMood(CrownCitizen(n,s.Read("inheritWitness")),-3);
            ClearMaternalFiling(s);s.Add("claims",1);
            Minute(n,"Unsigned household settlement","The maternal witness withdrew. Resolve the new claim before refiling.",-4);
        }
    }

    private void MaternalAccession(Nation n,Office incoming)
    {
        var s=n.Seat;
        if(n.Ministry.RegentFor>0)return;
        int line=s.Read("line"),seal=s.Read("inheritSeal");
        s.Set("inheritRight",0);s.Set("inheritSpouse",0);
        if(line==incoming.Citizen)
        {
            s.Add("houseSuccessions",1);s.Set("matron",Lineage(line).Last());
            var partner=CrownCitizen(n,MaternalPartner(s,line));
            if(seal>0&&partner!=null&&s.Read("claims")==0)
            {
                s.Set("inheritRight",seal);s.Set("inheritSpouse",partner.Id);s.Add("inheritances",1);
                RoyalMood(partner,5);
                RoyalHonour(n,partner,"Witnessed the succession of "+incoming.Name+" under the maternal settlement.");
                Minute(n,"Households united",incoming.Name+" inherited "+(seal==1?"the residential trust.":"the caravan franchise."),5);
            }
            else Minute(n,"Maternal succession",incoming.Name+" followed the registered branch without an active settlement.",2);
        }
        else
        {
            s.Add("claims",2);Minute(n,"Unrecognised succession","The incoming branch lacks recognition. Hear collateral petitions.",-4);
        }
        s.Set("line",0);s.Set("inheritSeal",0);ClearMaternalFiling(s);
    }

    private void MaternalBoard(Nation n,SeatBoard b,int stage)
    {
        var s=n.Seat;var m=n.Ministry;int V(string k)=>s.Read(k);
        var ruler=n.Leader;int founder=V("matron")!=0?V("matron"):ruler==null?0:Lineage(ruler.Citizen).Last();
        bool named=Policy(n.Id).Government.Succession is SuccessionMode.Hereditary or SuccessionMode.Appointment;
        bool regency=m.RegentFor>0;
        int window=3+stage,value=3+stage;
        var pool=Trials(n);
        var heir=Competitor(n,V("line"));
        var branches=pool.Where(c=>c.Id!=ruler?.Citizen&&c.Id!=V("line")&&MandateCivilian(c)&&c.Migration==null)
            .OrderByDescending(c=>Lineage(c.Id).Contains(founder)).ThenBy(c=>c.Age).ToArray();
        var kin=branches.FirstOrDefault();
        int married=MaternalPartner(s,V("line"));
        var spouse=Competitor(n,married);
        var partner=heir==null||married!=0?null:pool.FirstOrDefault(c=>c.Id!=ruler?.Citizen&&c.Id!=heir.Id&&
            MaternalPartner(s,c.Id)==0&&!Lineage(c.Id).Intersect(Lineage(heir.Id)).Any()&&RoyalMarriageProblem(n,heir,c)==null);
        int due=V("inheritDue"),seal=V("inheritSeal");
        bool bound=due>0||seal>0;
        string filed=due>0?$"File by day {due}":seal>0?"Filing sealed":"No pending settlement";
        b.Describe("Household descent",$"Registered successor {heir?.PersonalName??"None"}   ·   Marriage alliances {V("alliances")}   ·   Claims {V("claims")}\nMaternal register {founder}   ·   Proposed {kin?.PersonalName??"None"}   ·   Alliance trust +{value}\n{filed}   ·   Recognised inheritances {V("inheritances")}");
        b.Badge("Continuity of the house",V("alliances")>=2&&V("claims")==0);
        if(V("claims")>0)b.Warn("A collateral claim challenges the line. Hear the petitions.");
        void Offer(string id,string name,string detail,int price,int priority,string? problem,Action action)=>
            b.Offer(id,name,detail,price,regency?"The protected heir must come of age before new settlements.":problem,priority,()=>{action();return detail;});
        void Register(string action,string title,Citizen? candidate,int priority)
        {
            bool natural=candidate!=null&&Lineage(candidate.Id).Contains(founder);
            Offer(action,title,$"Record {candidate?.PersonalName??"a candidate"}. {(named?"Designate the heir.":"Keep the charter's existing succession.")} "+
                (natural?"Direct maternal branch.":"Adoptive branch. One collateral claim."),4,priority,
                candidate==null||V("claims")>0?"Needs a new eligible household member and no standing claims.":bound?"Release the current settlement first.":null,()=>{
                    s.Set("matron",founder);s.Set("line",candidate!.Id);s.Set("reign",ruler!.Sequence);s.Set("houseHolder",ruler.Citizen);
                    if(!natural)s.Add("claims",1);
                    if(named)DesignateSuccessor(n.Id,candidate.Id);
                    RoyalHonour(n,candidate,natural?"Recognised in the maternal register.":"Admitted as a collateral branch.");
                });
        }
        Register("lineage","Register a house successor",kin,V("line")==0?8:0);
        Register("cadet","Choose a different branch",branches.Skip(1).FirstOrDefault(c=>kin==null||HouseholdAccount(c)!=HouseholdAccount(kin)),0);
        Offer("marry","Recognise a marriage alliance",$"Bind {heir?.Family} and {partner?.Family} by consent. Trust +{value}. Growth +3% per alliance up to six.",
            10,10,heir==null||partner==null||V("claims")>0||V("alliances")>=6?
                "Needs an undisputed, unmarried heir and two consenting civilians aged 18+ from unrelated households.":null,()=>{
                    RegisterRoyalPair(s,heir!.Id,partner!.Id);
                    s.Set("matched",heir.Id);s.Set("spouse",partner.Id);s.Add("alliances",1);
                    s.Trust=Math.Min(100,s.Trust+value);RoyalMood(heir,4);RoyalMood(partner,4);
                    RoyalHonour(n,heir,$"Recognised a household alliance with {partner.PersonalName}.");
                });
        Offer("hearing","Hear collateral petitions","Trade five authority for a settled line.",2,15,V("claims")==0?"No rival claims.":null,()=>{
            s.Set("claims",0);s.Legitimacy=Math.Max(0,s.Legitimacy-5);
        });
        Offer("charter","Ratify the maternal charter","Enter the founding lineage. Gain 2 trust.",2,2,V("matron")>0?"A lineage is already recognised.":null,()=>{
            s.Set("matron",founder);s.Trust=Math.Min(100,s.Trust+2);
        });
        bool FreeWitness(Citizen c)=>heir!=null&&spouse!=null&&c.Id!=ruler?.Citizen&&c.Id!=heir.Id&&c.Id!=spouse.Id&&
            MandateCivilian(c)&&WillSign(c)&&HouseholdAccount(c)!=HouseholdAccount(heir)&&HouseholdAccount(c)!=HouseholdAccount(spouse);
        var witness=due==0?pool.FirstOrDefault(FreeWitness):Competitor(n,V("inheritWitness"));
        string? consent=heir==null||spouse==null||spouse.Id==ruler?.Citizen||!WillSign(heir)||!WillSign(spouse)||
            !MandateCivilian(heir)||!MandateCivilian(spouse)?"Requires a willing, married heir and an available civilian spouse.":
            witness==null||!FreeWitness(witness)?"An independent household must consent to witness the agreement.":
            V("claims")>0?"Settle the collateral claim first.":named&&m.CrownHeir!=heir.Id?"Restore the registered heir in the ministry.":null;
        string? filing=bound?"Seal or release the current filing.":consent;
        int timber=V("inheritWood")>0?V("inheritWood"):6-stage;
        void File(int form)
        {
            s.Set("inheritForm",form);s.Set("inheritWitness",witness!.Id);s.Set("inheritDue",Day+window);
            s.Set("inheritWood",form==1?timber:0);
        }
        Offer("hearth","File a residential trust",$"{witness?.PersonalName??"A witness"} will wait {window} days for {timber} capital wood. Housebuilding +10% on succession.",
            1,CanPayNearby(n.Id,new(){[Resource.Wood]=timber},n.Capital)?12:0,filing,()=>File(1));
        Offer("caravan","File a caravan franchise",$"Seek {witness?.PersonalName??"a witness"} for {window} days. Grant 4 private gold at sealing. Trade +9% on succession.",
            1,11,filing,()=>File(2));
        bool housing=V("inheritForm")==1;
        Offer("witness","Seal the household settlement",housing?$"Consume {timber} capital wood. Regional support +4. The inherited right awaits accession.":
            "Pay 2 gold to each spouse. Commercial support +4. The inherited right awaits accession.",
            housing?0:4,18,due==0||Day>due?"File an agreement first.":consent??
            (housing&&!CanPayNearby(n.Id,new(){[Resource.Wood]=timber},n.Capital)?"Restore the capital timber supply.":null),()=>{
                if(housing)SpendNear(n.Id,Resource.Wood,timber,n.Capital);
                else{heir!.Wealth+=2;spouse!.Wealth+=2;}
                MandateRelation(s,(int)(housing?PoliticalInterest.Regional:PoliticalInterest.Commerce),4);
                s.Set("inheritSeal",V("inheritForm"));ClearMaternalFiling(s);
                RoyalHonour(n,witness,"Witnessed the household settlement of "+heir!.PersonalName+".");
            });
        Offer("release","Release the settlement","Close the filing without refunding spending. Authority −3.",0,due>0&&due<=Day?16:0,
            !bound?"No filing to release.":null,()=>{ClearMaternalFiling(s);s.Set("inheritSeal",0);s.Legitimacy=Math.Max(0,s.Legitimacy-3);});
        Offer("invest","Pass the maternal title",$"Retire in favour of {heir?.PersonalName??"the designated heir"}. A valid sealed settlement takes effect at the next court review.",
            0,n.Computer&&seal>0&&V("houseSuccessions")<2?13:0,
            !named||heir==null||m.CrownHeir!=heir.Id||heir.Id==ruler?.Citizen||V("claims")>0||due>0?"Requires an undisputed registered heir and no open filing.":
                ruler==null||ruler.SinceDay>=Day||m.Challenge!=null||m.LastElectionCall>0&&Day-m.LastElectionCall<4?"Resolve the challenge or let the current mandate settle.":null,
            ()=>RetireLeader(n.Id));
    }
}

namespace Sovereign.Core;

public sealed partial class Simulation
{
    // This register records recognition of a nomination. Only the ordinary
    // succession system appoints the new sovereign or a temporary regent.
    private enum RoyalClaim { None, Petition, Compact, Peers, Lapsed, Accession }
    private static RoyalClaim ClaimStage(SeatState s)=>(RoyalClaim)s.Read("claimPhase");
    private static bool DynastyContested(SeatState s)=>ClaimStage(s) is RoyalClaim.Petition or RoyalClaim.Lapsed or RoyalClaim.Accession;
    private static bool WillSign(Citizen c)=>c.Age>=18&&c.Health>=50&&c.Happiness>=45&&c.Hunger<20&&c.Migration==null&&
        c.Embarked==0&&c.Field is not {Captor:>=0}&&c.Court==null;
    private string? RoyalMarriageProblem(Nation n,Citizen ruler,Citizen partner)
    {
        if(ForeignConsort(n,ruler.Id)!=null || ForeignConsort(n,partner.Id)!=null)return "A living foreign marriage already binds one partner.";
        if(CrownPartner(n.Seat,ruler.Id)!=0||CrownPartner(n.Seat,partner.Id)!=0)return "An existing royal union still binds one partner.";
        if(FreeRoyalSlot(n.Seat)<0)return "All twelve living unions are still recorded.";
        if(!MandateCivilian(ruler)||!MandateCivilian(partner))return "Both partners must be civilians free of military, recruitment and intelligence duties.";
        if(!WillSign(ruler)||!WillSign(partner)||ruler.Nation!=n.Id||partner.Nation!=n.Id)
            return "Both must consent. Requires free residents aged 18+, health 50, happiness 45, hunger below 20 and no pending migration or court case.";
        if(HouseholdAccount(ruler)==HouseholdAccount(partner))return "Choose a consenting member of a separate household.";
        return null;
    }
    private Citizen? CrownCitizen(Nation n,int id)=>State.Citizens.TryGetValue(id,out var c)&&c.Nation==n.Id&&
        c.Health>0&&c.Field is not {Captor:>=0}?c:null;

    private static void ClearDynastyPetition(Nation n)
    {
        var s=n.Seat;
        foreach(string key in new[]{"claimPhase","claimHeir","claimRival","claimTerm","claimDay","witness","witnessDay","family0","family1","family2","district0","district1"})
            s.Accounts.Remove(key);
        n.Ministry.DisputeUntil=0;
    }
    private void DynastyNomination(Nation n,int heir,int previous)
    {
        var s=n.Seat;
        s.Accounts.Remove("courtChoice");
        if(s.Read("deedHeir")!=0&&s.Read("deedHeir")!=heir)
        {
            EndRoyalDeed(s);
            Minute(n,"Deed withdrawn","The nomination changed. The old settlement and its tuition have lapsed.");
        }
        bool restored=heir>0&&heir==s.Read("claimRival");
        bool pending=ClaimStage(s)!=RoyalClaim.None;
        if(pending)ClearDynastyPetition(n);
        if(heir==0||previous==0||previous==heir||restored)
        {
            if(pending)Minute(n,"Royal register","The nomination was withdrawn or the original line was restored.");
            return;
        }
        s.Set("claimHeir",heir);s.Set("claimRival",previous);s.Set("claimTerm",n.Leader!.Sequence);
        s.Set("claimPhase",(int)RoyalClaim.Petition);s.Set("claimDay",Day+8);n.Ministry.DisputeUntil=Day+8;
        Minute(n,"Contested succession",$"{State.Citizens[heir].PersonalName} displaced {State.Citizens[previous].PersonalName}. Seek a local compact or convene the peers by day {Day+8}.");
    }

    private bool RoyalWitness(Nation n,int peer)
    {
        if(!HasDiplomacy||(uint)peer>=State.Nations.Count||peer==n.Id||State.Nations[peer].AbsorbedBy!=null||
            !KnowsNation(n.Id,peer)||!KnowsNation(peer,n.Id)||MayFight(n.Id,peer))return false;
        var opinion=Attitude(peer,n.Id);
        return opinion.Trust>=0&&opinion.Grievance<=15&&ActiveAgreements(n.Id,peer).Any(t=>
            t.Kind is TreatyKind.NonAggression or TreatyKind.DefensiveAlliance or TreatyKind.Federation or TreatyKind.ResearchPact);
    }

    private sealed class CrownSupport
    {
        public HashSet<(bool Individual,int Id)> Households {get;}=[];
        public List<Settlement> Districts {get;}=[];
        public bool Witness;
        public bool Ready=>Households.Count>=1&&Districts.Count>=1&&Households.Count+Districts.Count+(Witness?1:0)>=3;
        public int FamilySlot=-1, DistrictSlot=-1;
    }
    private bool RoyalDelegate(Nation n,Citizen? person)
    {
        if(person==null||person.Id==n.Leader?.Citizen||person.Id==n.Seat.Read("claimHeir")||person.Id==n.Seat.Read("claimRival")||
            !WillSign(person)||!CanServe(person,n.Id))return false;
        return person.Home==0||State.Buildings.TryGetValue(person.Home,out var dwelling)&&dwelling.Nation==n.Id&&
            dwelling.Complete&&dwelling.Health>0&&SettlementOf(dwelling)?.OccupyingNation==null;
    }
    private CrownSupport RoyalSupport(Nation n)
    {
        var s=n.Seat;
        var local=new CrownSupport();
        for(int i=0;i<3;i++)
        {
            var signer=CrownCitizen(n,s.Read("family"+i));
            if(!RoyalDelegate(n,signer)||!local.Households.Add(HouseholdAccount(signer!)))
                if(local.FamilySlot<0)local.FamilySlot=i;
        }
        for(int i=0;i<2;i++)
        {
            var town=MandateTown(n,s.Read("district"+i));
            if(town!=null&&town.Residents>0&&town.Loyalty>=50&&!local.Districts.Contains(town))local.Districts.Add(town);
            else if(local.DistrictSlot<0)local.DistrictSlot=i;
        }
        local.Witness=s.Read("witnessDay")>0&&Day>=s.Read("witnessDay")&&RoyalWitness(n,s.Read("witness")-1);
        return local;
    }
    private void CrownRecognised(Nation n,CrownSupport? compact)
    {
        var s=n.Seat;
        if(s.Read("recognisedTerm")==n.Leader!.Sequence)return;
        int peer=s.Read("witness")-1;
        if(compact!=null)
        {
            foreach(var district in compact.Districts)MandateLoyalty(district,5);
            if(compact.Witness)ChangeRelation(peer,n.Id,4,-2,"Witnessed a peaceful royal succession");
        }
        s.Add("recognitions",1);s.Set("recognisedTerm",n.Leader.Sequence);s.Set("recognised",n.Leader.Citizen);
        s.Legitimacy=Math.Min(100,s.Legitimacy+(compact==null?2:6));
        string detail=n.Leader.Name+(compact==null?" was recognised under the peers’ settlement.":
            $" was recognised by {compact.Households.Count} households and {compact.Districts.Count} districts."+(compact.Witness?" Witnessed by "+State.Nations[peer].Name+".":""));
        Minute(n,"Accession recognised",detail,compact==null?1:4);n.Ministry.Note(Day,detail);
        ClearDynastyPetition(n);
    }
    private void DynastyPeers(Nation n)
    {
        var s=n.Seat;
        if(!DynastyContested(s))return;
        if(n.Leader?.Citizen==s.Read("claimHeir"))CrownRecognised(n,null);
        else{s.Set("claimPhase",(int)RoyalClaim.Peers);s.Set("claimDay",0);}
    }
    private void DynastyReview(Nation n)
    {
        var s=n.Seat;var m=n.Ministry;
        RoyalHouseDay(n);
        var stage=ClaimStage(s);
        if(m.CrownHeir>0&&CrownCitizen(n,m.CrownHeir)==null)
        {
            m.CrownHeir=0;m.RegentFor=0;
            EndRoyalDeed(s);
            Minute(n,"Vacant succession","The designated heir is no longer eligible. The ordinary succession rules apply.");
        }
        if(stage==RoyalClaim.None||n.Leader==null)return;
        int heir=s.Read("claimHeir");bool inherited=n.Leader.Citizen==heir&&n.Leader.Sequence!=s.Read("claimTerm");
        if(Policy(n.Id).Government.Succession!=SuccessionMode.Hereditary||CrownCitizen(n,heir)==null||
            !inherited&&(m.CrownHeir!=heir||n.Leader.Sequence!=s.Read("claimTerm")&&m.RegentFor!=heir))
        {
            ClearDynastyPetition(n);Minute(n,"Petition closed","The nomination no longer governs the succession.");return;
        }
        if(CrownCitizen(n,s.Read("claimRival"))==null&&stage!=RoyalClaim.Compact)
        {
            stage=RoyalClaim.Peers;s.Set("claimPhase",(int)stage);s.Set("claimDay",0);m.DisputeUntil=0;
        }
        if(inherited)
        {
            if(stage==RoyalClaim.Peers){CrownRecognised(n,null);return;}
            if(stage==RoyalClaim.Compact&&RoyalSupport(n) is {Ready:true} signatures)
            {CrownRecognised(n,signatures);return;}
            if(stage!=RoyalClaim.Accession)
            {
                stage=RoyalClaim.Accession;s.Set("claimPhase",(int)stage);s.Set("claimDay",0);m.DisputeUntil=Day+4+MandateEra(n);
                s.Legitimacy=Math.Max(0,s.Legitimacy-5);
                Minute(n,"Contested accession",n.Leader.Name+" took office without a recognised settlement. Seek local signatures or convene the peers.",-3);
            }
            return;
        }
        if(stage==RoyalClaim.Petition&&Day>=s.Read("claimDay"))
        {
            s.Set("claimPhase",(int)RoyalClaim.Lapsed);s.Set("claimDay",0);m.DisputeUntil=0;
            s.Set("nobles",Math.Max(0,s.Read("nobles",50)-12));s.Legitimacy=Math.Max(0,s.Legitimacy-6);
            Minute(n,"Unsettled claim","A missed settlement cost twelve noble loyalty and six authority. A late compact is still possible.",-3);
        }
    }
    private string DynastyBoard(Nation n,SeatBoard b)
    {
        var s=n.Seat;var m=n.Ministry;var stage=ClaimStage(s);
        string last=s.Read("recognitions")==0?"":" · recognised accessions "+s.Read("recognitions");
        if(stage==RoyalClaim.None)return "Household unions "+s.Read("unions")+last+". A rival nomination opens an eight-day settlement window.";
        var nominee=CrownCitizen(n,s.Read("claimHeir"));var rival=CrownCitizen(n,s.Read("claimRival"));
        string status=stage switch{
            RoyalClaim.Petition=>"Settle before day "+s.Read("claimDay"),
            RoyalClaim.Compact=>"Signed compact · support checked at accession",
            RoyalClaim.Peers=>"Settled by the peers · awaiting succession",
            RoyalClaim.Lapsed=>"Unsettled · influence −6%",
            _=>"New reign awaiting recognition · influence −6%"};
        string lead=$"{nominee?.PersonalName??"Vacant"} · prior claimant {rival?.PersonalName??"vacant"} · {status}{last}";
        if(stage==RoyalClaim.Peers)return lead;
        var support=RoyalSupport(n);
        bool signed=stage==RoyalClaim.Compact;
        if(!signed||!support.Ready)
        {
            foreach(var citizen in Trials(n).Where(c=>RoyalDelegate(n,c)).Take(8))
            {
                bool pledged=support.Households.Contains(HouseholdAccount(citizen));
                b.Offer("endorse"+citizen.Id,"Seek support · "+citizen.PersonalName,
                    "Invite a willing household. One vote per household. Illness, hunger, occupation or departure can invalidate support.",0,
                    pledged?"This household already signed.":support.FamilySlot<0?"Three households already signed.":null,
                    support.Ready?0:24,()=>{
                        s.Set("family"+support.FamilySlot,citizen.Id);
                        return citizen.PersonalName+" endorsed the succession on behalf of the household.";
                    });
            }
            foreach(var town in VotingTowns(n).Where(t=>t.Residents>0).Take(10))
            {
                bool backed=support.Districts.Contains(town);
                b.Offer("hearing"+town.Id,"Hold a hearing · "+town.Name,
                    $"District loyalty {town.Loyalty:0}/100. Public hearings add five loyalty. A district must retain fifty loyalty to endorse the claim.",2,
                    backed?"The district already signed.":support.DistrictSlot<0?"Two districts already signed.":null,
                    support.Districts.Count==0?26:support.Ready?0:22,()=>{
                        MandateLoyalty(town,5);
                        if(town.Loyalty<50)return town.Name+" heard the claim but withheld support.";
                        s.Set("district"+support.DistrictSlot,town.Id);return town.Name+" endorsed the succession.";
                    });
                if(!backed&&support.DistrictSlot>=0&&town.Loyalty>=50&&support.Households.Count>0)
                    b.Offer("petition"+town.Id,"Hear a petition · "+town.Name,
                        "An endorsing household brings the claim to an already loyal district. Spend four authority instead of gold. No loyalty increase.",
                        0,s.Legitimacy<4?"Recover four authority first.":null,
                        !support.Ready&&n.Treasury<s.Reserve+2?27:0,()=>{
                            s.Legitimacy-=4;s.Set("district"+support.DistrictSlot,town.Id);
                            return town.Name+" recognised the household petition.";
                        });
            }
            if(HasDiplomacy)
            {
                foreach(var other in State.Nations.Where(x=>x.Id!=n.Id&&x.AbsorbedBy==null&&KnowsNation(n.Id,x.Id)).Take(12))
                {
                    bool eligible=RoyalWitness(n,other.Id);
                    b.Offer("witness"+other.Id,"Seek a witness · "+other.Name,
                        "A peaceful treaty partner can witness the compact tomorrow. A live non-aggression, defence, federation or research agreement, mutual contact, non-negative trust and at most fifteen grievance are required through accession.",2,
                        !eligible?"Negotiate an eligible agreement in Diplomacy and restore relations.":support.Witness||s.Read("witnessDay")>Day?"A witness is already engaged.":null,
                        !support.Ready&&support.Households.Count>0?23:0,()=>{
                            s.Set("witness",other.Id+1);s.Set("witnessDay",Day+1);return other.Name+" will review the claim at dawn.";
                        });
                }
            }
        }
        if(!signed)
        {
            b.Offer("compact","Ratify a succession compact","Three endorsements, including a local household and a district, settle the dispute. A supported accession grants six authority, four trust and five loyalty per signatory district.",0,
                !support.Ready||nominee==null?"Requires three valid endorsements including at least one household and one district.":null,30,()=>{
                    if(n.Leader?.Citizen==nominee!.Id)CrownRecognised(n,support);
                    else
                    {
                        s.Set("claimPhase",(int)RoyalClaim.Compact);s.Set("claimDay",0);m.DisputeUntil=0;
                        s.Set("nobles",Math.Min(100,s.Read("nobles",50)+6));
                    }
                    return "The local compact recognised "+nominee.PersonalName+".";
                });
            if(n.Leader?.Citizen!=nominee?.Id&&m.RegentFor==0)
                b.Offer("yield","Withdraw the nomination","Return to hereditary priority without imposing a settlement.",0,null,0,
                    ()=>DesignateSuccessor(n.Id,0)??"The royal nomination was withdrawn.");
        }
        string proof=support.Witness?"confirmed":s.Read("witnessDay")>Day?"pending":"none";
        return lead+$"\nHouseholds {support.Households.Count} · districts {support.Districts.Count} · treaty witness {proof}. Need three endorsements including a household and district.";
    }
}

internal static class SeatDynastyRules
{
    public static void Validate(SeatState s)
    {
        int R(string key)=>s.Read(key);
        int phase=R("claimPhase");
        if(s.Number!=1)return;
        int type=R("deedForm"),count=R("deedCount");
        if(type>6||R("estates")>5||R("nobles")>100||R("mourning")>1||R("inRegency")>1||
            R("sequestered")+count>R("estates")||(type>0)!=(count>0)||(type>0)!=(R("deedHeir")>0)||
            (type is 1 or 2)!=(R("deedWitness")>0))
            throw new InvalidDataException("Invalid royal estate settlement.");
        var married=new HashSet<int>();
        for(int i=0;i<12;i++)
        {
            int a=R("spouseA"+i),b=R("spouseB"+i);
            if((a>0)!=(b>0)||a>0&&(!married.Add(a)||!married.Add(b)))
                throw new InvalidDataException("Invalid royal union.");
        }
        if(s.Accounts.Values.Any(x=>x<0)||phase>5||R("witness")>WorldSettings.MaximumNations||
            (R("witness")==0)!=(R("witnessDay")==0)||(phase==1)!=(R("claimDay")>0)||
            phase>0&&(R("claimTerm")==0||R("claimHeir")==0||R("claimRival")==0||R("claimHeir")==R("claimRival"))||
            phase==0&&(R("claimTerm")!=0||R("claimHeir")!=0||R("claimRival")!=0||R("witness")!=0))
            throw new InvalidDataException("Invalid dynastic petition.");
    }
}

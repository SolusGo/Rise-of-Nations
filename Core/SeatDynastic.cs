using E=Sovereign.Core.NationEffect;
using H=Sovereign.Core.HistoricalEventKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Preserve the cost, refusal and history of an existing royal action. Its
    // accounting side effects must happen before the normal post-action save.
    private static void RoyalAfter(SeatBoard board,int index,Action after)
    {
        var option=board.Choices[index];
        board.Choices[index]=option with {Execute=()=>{
            string note=option.Execute();
            after();
            return note;
        }};
    }

    private void DynasticBoard(Nation n,SeatBoard b)
    {
        if(n.Seat.Number==9)ImperialEdition(n,b);
        if(n.Seat.Number==10)MerchantBonds(n,b);
    }
    private void DynasticDay(Nation n)
    {
        if(n.Seat.Number==9)ImperialEditionDay(n);
        if(n.Seat.Number==10)MerchantBondDay(n);
    }
    private void CloseDynastic(Nation n)
    {
        if(n.Seat.Number==10&&n.Seat.Read("bondStake")>0)
            ReturnRoyalBond(n,"Change of charter",false);
        if(n.Seat.Number==9&&n.Seat.Read("volumeOwner")>0)
            Minute(n,"Imperial archive closed","The change of charter retired the private collection. Public history remains.");
    }

    private bool DynasticVolunteer(Nation n,Citizen c)=>CanServe(c,n.Id)&&MandateCivilian(c)&&
        c.Happiness>=45&&c.Health>=40&&c.Hunger<30&&c.StrikeUntilDay<=Day&&c.Court==null&&c.Migration==null;

    public static string ImperialCollection(int kind)=>kind switch
    {
        1=>"Public works",2=>"Discoveries",3=>"Monuments",4=>"Settlements",_=>"Verified annals"
    };
    public static string ImperialMedium(int form)=>form switch
    {
        1=>"Witness recital",2=>"District tablets",3=>"Printed edition",4=>"Public broadcast",5=>"Twin archives",_=>"No commission"
    };
    private static int ImperialCategory(H kind)=>kind switch
    {
        H.StructureCompleted=>1,H.Technology=>2,H.Monument=>3,H.SettlementFounded=>4,_=>0
    };
    private static LeadershipSkill ImperialSkill(int kind)=>kind switch
    {
        1=>LeadershipSkill.Administration,2=>LeadershipSkill.Intelligence,3=>LeadershipSkill.Integrity,
        4=>LeadershipSkill.Diplomacy,_=>LeadershipSkill.Foresight
    };

    private string? ImperialDelay(Nation n)
    {
        var s=n.Seat;
        if(s.Read("forged")>0)return "Commission a critical edition to restore the record.";
        if(n.SeatLostDay>0)return "Recover the national seat.";
        if(Competitor(n,s.Read("scribe")) is not {} keeper||!DynasticVolunteer(n,keeper))
            return "The archivist is unavailable. Appoint a replacement.";
        return s.Read("volumeForm") switch
        {
            1 when keeper.Fatigue>70=>"Let the witness rest to 70 fatigue or below.",
            2 when MandateTown(n,s.Read("volumeTown")) is not {Loyalty:>=45,Residents:>0}=>"Restore the district or move the tablets.",
            4 when n.Ministry.Approval<50=>"Restore 50% cabinet approval or use an independent press.",
            5 when Competitor(n,s.Read("coScribe")) is not {} peer||!DynasticVolunteer(n,peer)=>"The second archivist is unavailable. Replace the pair.",
            _=>null
        };
    }

    private static void RetireVolume(SeatState s)
    {
        foreach(string key in new[]{"volumeOwner","volumeTerm","volumeForm","volumeTown","volumeKind","volumeDue","scribe","coScribe","folio","sealedDay"})
            s.Accounts.Remove(key);
    }

    private void ImperialEditionDay(Nation n)
    {
        var s=n.Seat;
        int due=s.Read("volumeDue");
        if(s.Read("circulation")>0)s.Add("circulation",-1);
        if(due==0)return;
        string? delay=ImperialDelay(n);
        if(delay==null)
        {
            int form=s.Read("volumeForm");
            var clerk=State.Citizens[s.Read("scribe")];
            if(form==1)clerk.Fatigue=Math.Min(100,clerk.Fatigue+6);
            s.Add("folio",-1);
            if(s.Read("folio")==0)
            {
                if(form==2&&MandateTown(n,s.Read("volumeTown")) is {} town)MandateLoyalty(town,4);
                RoyalMood(clerk,3);
                if(form==5)RoyalMood(Competitor(n,s.Read("coScribe")),3);
                s.Set("volumeDue",0);s.Set("sealedDay",Day);s.Add("volumes",1);
                RoyalHonour(n,clerk,$"Sealed the {ImperialMedium(form)} from reign {s.Read("volumeTerm")}.");
                Minute(n,"Imperial edition sealed","A later sovereign can open the collection. No new work has been certified.",2);
                return;
            }
        }
        if(Day<due)return;
        Minute(n,"Imperial edition lost",delay??"The last pages were unfinished. The original annals remain available.",-4);
        s.Add("lostEditions",1);RetireVolume(s);
    }

    private void ImperialEdition(Nation n,SeatBoard b)
    {
        var s=n.Seat;
        int V(string k)=>s.Read(k);
        // Save the actual evidence category when a work is inscribed, before
        // later events scroll it away. Never infer a work from an honour.
        for(int i=0;i<b.Choices.Count;i++)
        {
            if(b.Choices[i].Id is not ("annals" or "annotate")||b.Choices[i].Problem!=null)continue;
            int kind=V("workRuler")==n.Leader?.Citizen&&V("workTerm")==n.Leader?.Sequence?
                ImperialCategory((H)V("workKind")):ImperialWork(n) is {} work?ImperialCategory(work.Kind):0;
            RoyalAfter(b,i,()=>{
                if(LegacyProof(n)){s.Set("sourceTerm",n.Leader!.Sequence);s.Set("sourceKind",kind);}
            });
        }
        int owner=V("volumeOwner"),due=V("volumeDue"),term=V("volumeTerm");
        int form=owner>0?V("volumeForm"):MandateEra(n)+1;
        int kindHeld=V("volumeKind");
        string? delay=due>0?ImperialDelay(n):null;
        string status=owner==0?"Awaiting a documented work.":due>0?
            $"{V("folio")} reviews remaining by day {due}. {delay}":$"Sealed on day {V("sealedDay")} for a later sovereign.";
        b.Describe(b.Title,b.Briefing+$"\n{ImperialMedium(form)} · {status} · transmissions {V("transmissions")} · public days {V("circulation")}");
        if(delay!=null&&b.Crisis==null)b.Warn(delay);
        if(owner==0||delay!=null)
        {
            var scribes=Trials(n).Where(c=>c.Id!=n.Leader?.Citizen&&DynasticVolunteer(n,c)&&c.Fatigue<=55)
                .OrderBy(c=>c.Fatigue).ThenBy(c=>c.Id).Take(2).ToArray();
            var district=form==2?VotingTowns(n).FirstOrDefault(t=>t.Loyalty>=45&&t.Residents>0&&MandateTown(n,t.Id)!=null):null;
            string? people=scribes.Length<(form==5?2:1)?"Requires rested, willing civilian archivists.":
                form==2&&district==null?"Requires an inhabited independent district with 45 loyalty.":null;
            void AssignTeam()
            {
                s.Set("scribe",scribes[0].Id);s.Set("coScribe",form==5?scribes[1].Id:0);
                s.Set("volumeTown",district?.Id??0);
            }
            if(owner==0)
            {
                int cost=form switch{1=>1,2=>2,3=>4,4=>3,_=>5};
                int pages=form switch{1=>3,2 or 4=>2,_=>1};
                R resource=form==2?R.Stone:R.Wood;
                int amount=form switch{2=>3,3=>4,_=>0};
                string rule=form switch{
                    1=>"Each recital adds six fatigue. Keep the witness at 70 or less.",
                    2=>$"Cut three stone. Keep {district?.Name??"the district"} at 45 loyalty for a four loyalty return.",
                    3=>"Use four timber to print in one review.",
                    4=>"Maintain 50% approval through both broadcasts.",
                    _=>"Two civilian archivists must still serve at the next review."};
                b.Offer("commissionVolume","Prepare the "+ImperialMedium(form),
                    $"{rule} {pages} reviews in six days. A later ruler can study this work or open it to the public.",
                    cost,!LegacyProof(n)||n.Ministry.RegentFor>0||V("forged")>0?"First document this sovereign’s actual work in undisputed annals.":
                    V("issuedTerm")==n.Leader?.Sequence?"An edition has already been passed on this term.":
                    people??(form==4&&n.Ministry.Approval<50?"Need 50% approval.":amount>0&&!CanPayNearby(n.Id,new(){[resource]=amount},n.Capital)?
                    $"Bring {amount} {resource} to the capital.":null),n.MealCoverage>=.95f&&n.MissedPay is not {Count:>0}?10:0,()=>{
                        if(amount>0)SpendNear(n.Id,resource,amount,n.Capital);
                        AssignTeam();s.Set("volumeForm",form);s.Set("volumeOwner",n.Leader!.Citizen);s.Set("volumeTerm",n.Leader.Sequence);
                        s.Set("volumeKind",V("sourceTerm")==n.Leader.Sequence?V("sourceKind"):0);
                        s.Set("volumeDue",Day+6);s.Set("folio",pages);
                        return $"{scribes[0].PersonalName} began {ImperialMedium(form)} for {n.Leader.Name}. {rule}";
                    });
            }
            else if(V("forged")==0)
            {
                if(form==4&&n.Ministry.Approval<50)
                    b.Offer("independentPress","Publish under independent scrutiny","Give up six authority to print the remaining broadcast record in one review.",3,
                        s.Legitimacy<6?"Requires six authority.":null,18,()=>{
                            s.Legitimacy-=6;s.Set("volumeForm",3);s.Set("folio",1);
                            return "The press assumed responsibility for the final proof.";
                        });
                b.Offer("changeScribe","Reconstitute the archive","Replace the unavailable staff or district without extending the original deadline.",2,
                    people??(n.SeatLostDay>0||form==4&&n.Ministry.Approval<50?"First address national conditions.":null),17,()=>{
                        AssignTeam();return $"{scribes[0].PersonalName} took custody. Day {due} remains the deadline.";
                    });
            }
        }
        if(due>0)
            b.Offer("releaseScribe","Abandon the edition","Lose two trust and the committed inputs. Keep the original proof.",0,null,0,()=>{
                RetireVolume(s);s.Trust=Math.Max(0,s.Trust-2);return "The editor returned the original record.";
            });
        if(owner==0||due>0)return;
        var office=n.Leader;
        string? gate=office==null||office.Citizen==owner||office.Sequence<=term||n.Ministry.RegentFor!=0||
            n.Ministry.Current?.Citizen!=office.Citizen?"A different serving sovereign must inherit the edition.":
            V("forged")>0?"Resolve the disputed annals.":null;
        bool kin=gate==null&&Lineage(office!.Citizen).Skip(1).Contains(owner);
        int tuition=kin?12:6;
        var skill=ImperialSkill(kindHeld);
        void Pass(bool publicEdition)
        {
            int slot=V("transmissions")%3;
            s.Set("from"+slot,owner);s.Set("to"+slot,office!.Citizen);s.Set("opened"+slot,Day);
            s.Set("reading"+slot,publicEdition?1:kin?2:3);s.Set("category"+slot,kindHeld);
            s.Add("transmissions",1);s.Set("issuedTerm",term);RetireVolume(s);
            RoyalRecord(n,$"Reign {term} · {ImperialCollection(kindHeld)} · "+(publicEdition?"public reading":$"instruction in {skill}"),owner);
        }
        b.Offer("studyVolume","Study the inherited edition",$"Gain up to {tuition} {skill}. Descendants learn twice as much. Exclusive access costs three trust.",0,
            gate??(n.Ministry.Current!.Skills[(int)skill]>=100?"This sovereign has mastered the subject.":null),kin&&s.Trust>=55?18:6,()=>{
                var skills=n.Ministry.Current!.Skills;skills[(int)skill]=Math.Min(100,skills[(int)skill]+tuition);
                s.Trust=Math.Max(0,s.Trust-3);Pass(false);return $"{office!.Name} studied the {ImperialCollection(kindHeld)} collection.";
            });
        b.Offer("readVolume","Open the inherited collection",$"Give up private instruction for four trust and +10% research for {5+form} days. Court influence falls 4% during access.",0,
            gate??(V("circulation")>0?"The last exhibition is still open.":null),16,()=>{
                s.Trust=Math.Min(100,s.Trust+4);s.Set("circulation",5+form);Pass(true);
                return $"{office!.Name} opened {ImperialCollection(kindHeld)} to the public.";
            });
    }
}

public sealed partial class NationPolicy
{
    internal static void DynasticEffects(SeatState s,Action<E,float> change)
    {
        if(s.Number==9&&s.Read("circulation")>0){change(E.Research,.10f);change(E.Influence,-.04f);}
        if(s.Number==10&&s.Read("bondStrike")>0){change(E.Trade,-.08f);change(E.Happiness,-2);}
        if(s.Number==10&&s.Read("fairDays")>0)change(E.Hauling,.10f);
    }
}

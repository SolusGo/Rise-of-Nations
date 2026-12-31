using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;
public sealed partial class Simulation
{
    private sealed partial class Stewardship
    {
        void Convention()
        {
            int draft=R("draft");
            var target=draft switch{1=>Government.Parliamentary,2=>Government.FederalRepublic,_=>Government.ConstitutionalMonarchy};
            if(b==null)
            {
                if(Booked&&Due)Outcome(false,"Convention dissolved","","No constitution achieved a majority.","drafts");return;
            }
            var candidates=Willing().OrderByDescending(c=>c.Happiness).Take(5).ToArray();
            var members=Enumerable.Range(0,R("members")).Select(i=>Worker("delegate"+i)).OfType<Citizen>().ToArray();
            int support=members.Count(c=>c.Happiness+R("debate")*5+sim.RandomInt(c.Id*79+draft*13,15)>=62);
            int need=(R("members")*2+2)/3;
            MovementBoard("Constitutional convention",$"Delegates {members.Length}/{R("members")} · target {(draft==0?"unwritten":sim.Rules.Nations.Governments[target].Name)} · predicted support {support}/{need}\nAssemble up to five residents. Select a governing system and a ballot rule. Two-thirds of the original delegates must endorse the draft. Ratification changes voting rules. Adoption of the resulting government is a separate constitutional decision.",
                "A new constitution",R("drafts")>0,"Reconvene the delegates.");
            Choice("convene","Convene a constituent assembly",$"Invite {candidates.Length} residents for {10+era} days.",4,11,()=>{
                Set("members",candidates.Length);for(int i=0;i<candidates.Length;i++)Set("delegate"+i,candidates[i].Id);
                Set("draft",0);Set("vote",0);Set("debate",0);Set("due",Day+10+era);
            },Booked||R("drafts")>0||candidates.Length<3?"Requires three delegates and an unwritten constitution.":null);
            foreach(int kind in new[]{1,2,3})
                Choice("draft"+kind,kind==1?"Parliamentary republic":kind==2?"Federal republic":"Constitutional monarchy",
                    "New drafts reset deliberations.",0,draft==0?12:0,()=>{Set("draft",kind);Set("debate",0);},!Booked||kind==draft?"Requires a different proposal.":null);
            foreach(int method in new[]{1,2,3})
                Choice("method"+method,"Ballot · "+(SeatVote)method,"Set the electoral clause.",0,draft!=0&&R("vote")==0?13:0,
                    ()=>Set("vote",method),!Booked||draft==0||R("vote")==method?"Write the draft first.":null);
            Choice("debate","Hold a reading","Up to four public readings each improve delegate support.",1,support<need?14:0,
                ()=>Add("debate"),!Booked||draft==0||R("debate")>=4?"No further readings.":null);
            Choice("ratify","Ratify the constitution","Set the new voting method and endorse the proposed charter.",1,16,()=>{
                n.Ministry.Voting=(SeatVote)R("vote");Outcome(true,"Constitution ratified","The delegates endorsed "+sim.Rules.Nations.Governments[target].Name+".","","drafts");
            },!Booked||draft==0||R("vote")==0||support<need?"Needs a complete draft and two-thirds support.":null);
            if(draft>0)TransferCharter(target,R("drafts")==0?"Ratify this constitution first.":null);
            ResetOffice("review","Reconvene the delegates","Dismiss an unfinished convention.");
        }

        void Recognition()
        {
            int partner=R("partner")-1;
            bool home=sim.CourtSeat(n)!=null&&n.SeatLostDay==0&&s.Census.Adults>=3&&n.Treasury>=s.Reserve&&Meals;
            bool peace=(uint)partner<sim.State.Nations.Count&&sim.State.Nations[partner].AbsorbedBy==null&&
                sim.KnowsNation(n.Id,partner)&&(!sim.HasDiplomacy||!sim.MayFight(n.Id,partner));
            bool recognised=peace&&(!sim.HasDiplomacy||sim.Attitude(partner,n.Id).Trust>=8||sim.Agreements(n.Id,partner).Any());
            if(b==null)
            {
                if(!Booked)return;
                if(home)Add("stable");
                if(Due)
                {
                    bool success=home&&R("stable")>=4&&recognised;
                    if(success)
                    {
                        string book="recognised"+partner/10;
                        Legitimacy(5);Set(book,R(book)|1<<(partner%10));
                        if(sim.HasDiplomacy)sim.ChangeRelation(partner,n.Id,4,-2,"Recognised civic institutions");
                    }
                    Outcome(success,"Recognition mission","The mission gained recognition for permanent domestic services.","The domestic or diplomatic mandate failed.","recognitions");
                }
                return;
            }
            MovementBoard("Recognition missions",$"Domestic institutions {(home?"ready":"at risk")} · stable days {R("stable")}/4 · partner #{partner} · endorsements {R("recognitions")}\nKeep a functioning seat, food, treasury reserve and three adult residents. Seek a peaceful partner with eight trust or an active agreement. Without diplomacy, a known nation may witness a civic declaration.",
                "Recognised institutions",R("recognitions")>=2,"Recall the mission.");
            Choice("mission","Open a recognition mission",$"Allow {7+era} days for external recognition and four days of national stability.",4,11,
                ()=>{Set("due",Day+7+era);Set("partner",0);Set("stable",0);},Booked?"Mission in progress.":null);
            foreach(var other in sim.State.Nations.Where(x=>x.Id!=n.Id&&x.AbsorbedBy==null&&sim.KnowsNation(n.Id,x.Id)).Take(20))
                Choice("delegate"+other.Id,"Seek support from "+other.Name,"Register this government as witness. Each witness may endorse once.",0,partner<0?13:0,
                    ()=>Set("partner",other.Id+1),!Booked||partner==other.Id||(R("recognised"+other.Id/10)&1<<(other.Id%10))!=0||
                        sim.HasDiplomacy&&sim.MayFight(n.Id,other.Id)?"Requires an uncommitted peaceful witness.":null);
            Choice("aid","Offer a public grant","Transfer four gold to the partner and improve their diplomatic trust by four.",4,!recognised?14:0,()=>{
                sim.State.Nations[partner].Store(Resource.Gold,4,float.PositiveInfinity);
                sim.ChangeRelation(partner,n.Id,4,-1,"Civic recognition grant");
            },!sim.HasDiplomacy||!Booked||!peace||recognised||n.Treasury-4<s.Reserve?"Requires an active mission, reserve and a partner still considering recognition.":null);
            ResetOffice("recall","Recall the mission","End this diplomatic round.");
        }

        void Interim()
        {
            var nominee=Worker("successor");
            if(b==null)
            {
                if(!Booked)return;
                if(Meals&&n.Treasury>=s.Reserve)Add("record");
                if(!Due)return;
                bool elected=R("approved")>0&&nominee!=null&&n.Leader?.Citizen==nominee.Id&&R("record")>=4;
                if(elected)Legitimacy(5);else Legitimacy(-5);
                Outcome(elected,"Interim mandate", "The approved successor took office on schedule.","A handover, appointment or domestic obligation was missed.","handoffs");
                return;
            }
            var person=Willing().Where(c=>c.Id!=n.Leader?.Citizen).MaxBy(c=>c.Happiness);
            MovementBoard("Scheduled transfer of power",$"Nominee {nominee?.PersonalName??"vacant"} · reliable days {R("record")}/4 · scheduled {R("approved")}\nSelect a successor under appointment rules. Confirm a scheduled handover on the deadline. Keep food and treasury reserves for four days. An approved transfer is binding and follows normal succession.",
                "Peaceful transfer",R("handoffs")>0,"Reopen the nominations.");
            Choice("mandate","Begin a limited mandate",$"Set a handover deadline of day {Day+7+era}.",3,11,
                ()=>{Set("due",Day+7+era);Set("approved",0);Set("record",0);Set("successor",0);},Booked?"Mandate in force.":null);
            Choice("name","Nominate "+person?.PersonalName,"Invite a willing candidate outside the current office.",0,nominee==null?13:0,
                ()=>Set("successor",person!.Id),!Booked||R("approved")>0||person==null||person==nominee?"Requires another eligible candidate.":null);
            b!.Offer("confirm","Schedule a binding transfer","Designate this successor and set the end of the incumbent’s term to the mandate deadline.",0,
                !Booked||R("approved")>0||nominee==null||nominee.Id==n.Leader?.Citizen||
                sim.Policy(n.Id).Government.Succession is not (SuccessionMode.Hereditary or SuccessionMode.Appointment)?
                    "Requires a nominee and succession rules that permit appointment.":null,n.Computer?16:0,()=>{
                    if(sim.DesignateSuccessor(n.Id,nominee!.Id) is string issue)return issue;
                    n.Leader=n.Leader! with{NextDay=R("due")};Set("approved",1);return "Handover scheduled for day "+R("due")+".";
                });
            if(!Booked||R("approved")==0)ResetOffice("review","Reopen nominations","Withdraw an unconfirmed deadline.");
        }

        void Restoration()
        {
            int number=R("former");
            if(b==null)
            {
                if(!Booked)return;
                if(Worker("witness")!=null&&Site("archive")!=null&&Meals)Add("testimony");
                if(Due)Outcome(false,"Restoration failed","","The institutional witnesses did not endorse the claim.","restorations");
                return;
            }
            var nominee=Willing().MaxBy(c=>c.Age);
            var target=number==0?Government.Monarchy:sim.Rules.Nations.Governments.First(p=>p.Value.CatalogueNumber==number).Key;
            MovementBoard("Surviving institutions",$"Claim {sim.Rules.Nations.Governments[target].Name} · elder {Worker("witness")?.PersonalName??"vacant"} · archive #{R("archive")} · testimony {R("testimony")}/3\nA change of charter preserves the preceding government. Founding restorations may select a historic model. Obtain three days of testimony from the oldest willing resident at a surviving public institution.",
                "Legitimate restoration",R("restorations")>0,"Hear a new institutional witness.");
            Choice("restore","Open the restoration committee",$"Invite {nominee?.PersonalName} to give testimony for {7+era} days.",4,11,
                ()=>{Set("witness",nominee!.Id);Set("testimony",0);Set("archive",0);Set("due",Day+7+era);},
                Booked||R("restorations")>0||nominee==null?"Requires an eligible witness and an unresolved claim.":null);
            foreach(int id in new[]{1,29,34})
                Choice("model"+id,"Claim "+(id==1?"Crowned Monarchy":id==29?"Civic Commonwealth":"Parliamentary Republic"),
                    "Choose the founding restoration target once.",0,number==0?12:0,()=>Set("former",id),number!=0||!Booked?"The historic model is already known.":null);
            foreach(var archive in Sites().Where(x=>x.Kind is B.TownHall or B.CivicOffice or B.HallOfRecords or B.School).Take(8))
                Choice("archive"+archive.Id,"Nominate "+archive.Kind+" #"+archive.Id,"Start taking evidence at this building.",0,Site("archive")==null?12:0,
                    ()=>{Set("archive",archive.Id);Set("testimony",0);},!Booked||R("archive")==archive.Id?"Open a committee and select an available institution.":null);
            Choice("endorse","Endorse the historical charter","Add five legitimacy. The constitutional transfer remains optional.",1,16,()=>{
                Legitimacy(5);Outcome(true,"Restoration endorsed","The previous form of government was endorsed.","","restorations");
            },!Booked||number==0||R("testimony")<3||Worker("witness")==null||Site("archive")==null?"Needs a known charter and three days of testimony.":null);
            if(number>0)TransferCharter(target,R("restorations")==0?"Endorse the claim first.":null);
            ResetOffice("review","Hear another witness","Close the unfinished committee.");
        }
    }
}

using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class Stewardship
    {
        private void CharterCases()
        {
            int duration=4+era;
            void Earn(string key)
            {
                Add(key);Set("charterDays",duration);Risk(-2);
            }
            bool Finish(string days,bool valid,string title)
            {
                if(!valid)
                {
                    Set(days,0);Risk(3);Report(title,"The participants or terms were lost. The council recorded three pressure.",-2);
                    return false;
                }
                Add(days,-1);
                return R(days)==0;
            }
            if(b==null)
            {
                if(R("charterDays")>0)Add("charterDays",-1);
                switch(s.Number)
                {
                    case 466 when R("mutual")>0:
                    {
                        var district=sim.MandateTown(n,R("districtOffice"));
                        var speaker=Worker("delegate");var steward=Worker("steward");
                        bool valid=Meals && district!=null && speaker!=null && steward!=null && speaker!=steward &&
                            speaker.Id==R("speaker") && sim.Occupant(district)==null && steward.Position.DistanceTo(district.Center)<=25+era*3;
                        if(Finish("mutual",valid,"Provision council"))
                        {
                            Thank(steward,5);Move("loyalty",8,100);MandateLoyalty(district!,3);Earn("councils");
                            Report("Provision council","The camp and district kept their food agreement. Storage +8%.",2);
                        }
                        break;
                    }
                    case 467 when R("appeal")>0:
                    {
                        var subject=Worker("participant");var reviewer=Worker("reader");var venue=Site("records");
                        if(Finish("appeal",subject!=null && reviewer!=null && venue!=null && reviewer.Position.DistanceTo(venue.Position)<22+era*2,
                            "Record review"))
                        {
                            Thank(subject,4);Earn("reviews");MandateRelation(s,(int)PoliticalInterest.Scholarship,4);
                            Report("Record reviewed",reviewer!.PersonalName+" confirmed the hearing with consent. Influence +8%.",3);
                        }
                        break;
                    }
                    case 470 when R("arbitration")>0:
                    {
                        int partner=R("external")-1;
                        bool known=partner<0 || (uint)partner<sim.State.Nations.Count && sim.HasDiplomacy &&
                            sim.State.Nations[partner].AbsorbedBy==null && sim.KnowsNation(n.Id,partner) && !sim.MayFight(n.Id,partner);
                        if(Finish("arbitration",known && Meals && Worker("advocate")!=null && R("dispute")==0,"Public settlement review"))
                        {
                            if(partner>=0)sim.ChangeRelation(partner,n.Id,1,-3,"Joint restitution review");
                            Earn("reviewedClaims");MandateRelation(s,(int)PoliticalInterest.Commerce,4);
                            Report("Public restitution","The settlement held through independent review. Influence +8%.",2);
                        }
                        break;
                    }
                    case 472 when R("peaceDays")>0:
                    {
                        var chair=Worker("observer");var speaker=Worker("signer");
                        if(Finish("peaceDays",Meals && chair!=null && speaker!=null && chair!=speaker && R("due")==0,"Truce observation"))
                        {
                            Earn("lasting");Thank(chair,4);Thank(speaker,4);
                            MandateRelation(s,(int)PoliticalInterest.Regional,4);MandateRelation(s,(int)PoliticalInterest.Labour,4);
                            Report("Truce upheld","Both delegations remained at peace. Recovery +8%.",3);
                        }
                        break;
                    }
                    case 475 when R("tuition")>0:
                    {
                        var coach=Worker("coach");var pupil=Worker("pupil");
                        if(Finish("tuition",coach is {Health:>=80} && pupil is {Health:>=80} && R("due")==0,"Champion coaching"))
                        {
                            Earn("classes");Thank(pupil,5);Thank(coach,3);Move("fatigue",-2,10);
                            Report("Coaching complete",coach!.PersonalName+" held a voluntary class for "+pupil!.PersonalName+". Training +8%.",2);
                        }
                        break;
                    }
                }
                return;
            }
            string? ongoing=R("charterDays")>0?"Wait for the charter benefit to end.":null;
            void Note(string line)=>b.Describe(b.Title,b.Briefing+"\n"+line);
            if(ongoing!=null)Note($"Charter benefit · {R("charterDays")} days");
            switch(s.Number)
            {
                case 466:
                {
                    var region=sim.MandateTown(n,R("signingTown"));var speaker=Worker("speaker");
                    var volunteer=region==null?null:Willing().Where(c=>c!=speaker && c.Position.DistanceTo(region.Center)<=25+era*3).MinBy(c=>c.Wealth);
                    Note($"Provision councils {R("councils")} · {R("mutual")} reviews due");
                    Choice("mutual","Open a joint provision council",$"Use two surplus food and keep the camp speaker, a local steward and reliable meals for three reviews. Gain eight camp loyalty, three district loyalty and 8% storage for {duration} days.",1,
                        Meals?15:0,()=>{
                            Pay(Resource.Food,2);Set("delegate",speaker!.Id);Set("steward",volunteer!.Id);Set("mutual",3);
                            Set("districtOffice",region!.Id);Set("provisioned",R("pacts"));
                        },ongoing??(R("mutual")>0 || region==null || speaker==null || volunteer==null || R("pacts")<=R("provisioned") || !Surplus(2)?
                            "Need a new district pact, a speaker, another willing local and two surplus food.":null));break;
                }
                case 467:
                {
                    var hall=Site("latestHall");
                    var reader=hall==null?null:Willing().FirstOrDefault(c=>c.Id!=R("previous") && c.Id!=R("registrar") &&
                        c.Position.DistanceTo(hall.Position)<22+era*2);
                    Note($"Independent reviews {R("reviews")} · reader #{R("reader")} · {R("appeal")} days left");
                    Choice("appeal","Invite an independent reader",$"Pay {reader?.PersonalName??"a third resident"} two gold to check the closed hearing. Keep the participant willing and the reader near the venue for two days to gain 8% influence for {duration} days.",2,
                        13,()=>{
                            Set("participant",R("previous"));Set("reader",reader!.Id);reader.Wealth+=2;Set("appeal",2);
                            Set("records",hall!.Id);Set("read",R("returns"));
                        },ongoing??(R("appeal")>0 || Worker("previous")==null || hall==null || reader==null || R("returns")<=R("read")?
                            "Requires a closed hearing, continued consent, the original venue and an independent reader.":null));break;
                }
                case 468:
                {
                    var first=Worker("first");var second=Worker("second");
                    int share=R("purse")/4;
                    Note($"Crew relief rounds {R("reliefRounds")} · paid relief {R("reliefPaid")} gold");
                    Choice("pool","Pool a relief share",$"Give each captain {share} gold and split another {2*share} gold between two other low-wealth households. Gain labour standing and 8% hauling for {duration} days.",4*share,
                        s.Census.Unhoused>0 || s.Census.Hungry>0?16:6,()=>{
                            var people=Recipients();first!.Wealth+=share;second!.Wealth+=share;
                            foreach(var c in people){c.Wealth+=share;Thank(c,4);}
                            Add("paid",2*share);Add("reliefPaid",2*share);Set("purse",0);Earn("reliefRounds");
                            MandateRelation(s,(int)PoliticalInterest.Labour,5);
                            Outcome(true,"Crew relief","The league split its receipts between two captains and two households.","","shares");
                        },ongoing??(first==null || second==null || share==0 || R("due")==0 || Recipients().Length<2?
                            "Requires a live export award of at least four, both captains and two other willing households.":null));
                    Citizen[] Recipients()=>Willing().Where(c=>c!=first && c!=second && (first==null || HouseholdAccount(c)!=HouseholdAccount(first)) &&
                        (second==null || HouseholdAccount(c)!=HouseholdAccount(second))).OrderBy(c=>c.Wealth).DistinctBy(HouseholdAccount).Take(2).ToArray();
                    break;
                }
                case 469:
                {
                    var ruin=sim.State.Ruins.GetValueOrDefault(R("last"));var volunteer=Willing().FirstOrDefault();
                    Note($"Recovery accounts published {R("publications")} · latest certified ruin #{R("last")}");
                    Choice("record","Publish an audited recovery",$"Use two timber to display a certified domestic recovery. Earn four scholarship standing and 8% civic construction for {duration} days. The original salvage stays with its carrier.",1,
                        12,()=>{
                            Pay(Resource.Wood,2);Set("published",R("claims"));Earn("publications");Thank(volunteer);
                            MandateRelation(s,(int)PoliticalInterest.Scholarship,4);
                            sim.Record(HistoricalEventKind.Community,n.Id,volunteer!.Id,volunteer.PersonalName,volunteer.Position,
                                $"Presented the certified recovery from {ruin!.Kind} #{ruin.Id}.");
                        },ongoing??(ruin==null || ruin.Nation!=n.Id || ruin.Salvaged<=0 || volunteer==null || R("claims")<=R("published") || !Has(Resource.Wood,2)?
                            "Need a recent certified pickup at a domestic ruin, a volunteer and two timber.":null));break;
                }
                case 470:
                {
                    var clerk=Willing().OrderBy(c=>c.Wealth).FirstOrDefault();
                    Note($"Restitution reviews {R("reviewedClaims")} · {R("arbitration")} days due");
                    Choice("reopen","Order a public settlement review",$"Pay {clerk?.PersonalName??"a willing advocate"} two gold. Maintain adequate meals and keep the docket clear for two days. Reduce partner grievances and gain 8% influence for {duration} days.",2,
                        R("foreignCase")>0?16:12,()=>{
                            Set("arbitration",2);Set("external",R("foreignCase"));Set("advocate",clerk!.Id);clerk.Wealth+=2;
                            Set("appealed",R("settlements"));
                        },ongoing??(R("arbitration")>0 || R("due")!=0 || R("dispute")!=0 || clerk==null || R("settlements")<=R("appealed") || !Meals?
                            "Requires a new settlement, an available advocate, regular meals and a clear docket.":null));break;
                }
                case 471:
                {
                    var sponsor=Worker("patron");var envoy=Worker("envoy");
                    var novice=Willing().Where(c=>c!=sponsor && c!=envoy && c.Id!=R("newcomer")).MinBy(c=>c.Wealth);
                    int seals=System.Numerics.BitOperations.PopCount((uint)R("seals"));
                    Note($"Guild introductions {R("introductions")} · distinct seals {seals}");
                    Choice("patronage","Spend standing on a newcomer",$"Use two standing to sponsor {novice?.PersonalName??"a new member"}. Pay one gold per different seal. Improve labour support and the newcomer’s happiness.",seals, R("standing")>=6?15:6,()=>{
                        Move("standing",-2,10);Set("newcomer",novice!.Id);novice.Wealth+=seals;Thank(novice,3+era);
                        MandateRelation(s,(int)PoliticalInterest.Labour,2*seals);Set("usedTasks",R("tasks"));Add("introductions");
                    },R("tasks")<=R("usedTasks") || R("standing")<2 || seals==0 || sponsor==null || envoy==null || novice==null?
                        "Requires a successful assignment, a new willing resident, both sponsors and two standing.":null);break;
                }
                case 472:
                {
                    var signer=Worker("mediator");var observer=Willing().FirstOrDefault(c=>c!=signer);
                    Note($"Lasting truces {R("lasting")} · observation {R("peaceDays")} days");
                    Choice("observe","Invite an independent observer",$"Spend two surplus food. Defer another summit for three days while both delegates remain willing and fed. Gain regional and labour support and 8% recovery for {duration} days.",1,14,()=>{
                        Pay(Resource.Food,2);Set("signer",signer!.Id);Set("observer",observer!.Id);
                        Set("peaceDays",3);Set("watched",R("truces"));
                    },ongoing??(R("peaceDays")>0 || R("due")>0 || R("truces")<=R("watched") || signer==null || observer==null || !Surplus(2)?
                        "Need a new ratified truce, mediator, independent observer and two spare food.":null));break;
                }
                case 473:
                {
                    var client=sim.Trials(n).Where(c=>sim.CareResident(n,c.Id)!=null && c.Id!=R("lastBuyer")).MinBy(c=>c.Wealth);
                    Note($"Market credits {R("vouchers")} · latest recipient #{R("lastBuyer")}");
                    Choice("voucher","Issue a household credit",$"Sacrifice two potential market income and pay one gold to {client?.PersonalName??"a participating household"}. Lower current strain by {2+era/2} at the existing volume. Once per session.",1,
                        R("strain")>=3?17:0,()=>{
                            Add("trade",-2);Move("strain",-2-era/2,12);Set("redeemed",R("due"));
                            Set("lastBuyer",client!.Id);client.Wealth+=1;Thank(client,4);Add("vouchers");
                        },client==null || R("due")==0 || R("redeemed")==R("due") || R("strain")==0 || R("trade")<2?
                            "Need a strained session, two potential income and a different eligible resident.":null);break;
                }
                case 474:
                {
                    var dock=Site("sharedPort");
                    Citizen? Captain(int key)
                    {
                        var ship=sim.State.Vessels.GetValueOrDefault(key);
                        return ship==null || ship.Nation!=n.Id || ship.Health<=0 || dock==null || ship.Position.DistanceTo(dock.Position)>18?
                            null:sim.LivingCrew(ship).FirstOrDefault();
                    }
                    var a=Captain(R("shipA"));var z=Captain(R("shipB"));
                    Note($"Shared base agreements {R("bases")} · last assembly #{R("sharedPort")}");
                    Choice("base","Sign a shared base agreement",$"Pay one gold each to the two crew representatives while both ships remain at their meeting port. Gain 8% sailing for {duration} days. No orders change.",2,16,()=>{
                        a!.Wealth+=1;z!.Wealth+=1;Thank(a,4);Thank(z,4);Set("hosted",R("convoys"));Earn("bases");
                    },ongoing??(dock==null || !IsPort(dock.Kind) || a==null || z==null || a==z || R("convoys")<=R("hosted")?
                        "Needs two distinct eligible crews still present at the latest completed assembly.":null));break;
                }
                case 475:
                {
                    var coach=Worker("title");var learner=Willing().Where(c=>c!=coach && c.Id!=R("low") && c.Id!=R("high") && c.Health>=80).MinBy(c=>c.Experience);
                    Note($"Coaching classes {R("classes")} · tuition {R("tuition")} reviews");
                    Choice("coach","Offer a champion’s class",$"Pay the title holder two gold. A fit, willing newcomer and champion must attend for two reviews between exhibitions. Earn 8% training for {duration} days.",2,14,()=>{
                        coach!.Wealth+=2;Set("coach",coach.Id);Set("pupil",learner!.Id);Set("tuition",2);Set("coached",R("bouts"));
                    },ongoing??(R("tuition")>0 || R("bouts")<=R("coached") || R("due")>0 || coach is not {Health:>=80} || learner==null?
                        "Need a new completed bout, willing title holder and a fit newcomer between exhibitions.":null));break;
                }
            }
        }
    }
}

internal static class OutlawCases
{
    internal static bool Valid(SeatState s)
    {
        int V(string k)=>s.Read(k);
        bool Pair(string a,string b)=>V(a)>0 && V(b)>0 && V(a)!=V(b);
        return V("charterDays")<=8 && s.Accounts.Count<=128 && s.Accounts.Values.All(x=>x is >=0 and <=1000000) && (s.Number switch
        {
            466=>V("mutual")<=3 && V("provisioned")<=V("pacts") && (V("mutual")==0 || Pair("delegate","steward") && V("districtOffice")>0),
            467=>V("appeal")<=2 && V("read")<=V("returns") && (V("appeal")==0 || Pair("participant","reader") && V("records")>0),
            468=>V("reliefRounds")<=V("shares") && V("reliefPaid")<=V("paid"),
            469=>V("publications")<=V("published") && V("published")<=V("claims"),
            470=>V("appealed")<=V("settlements") && V("arbitration")<=2 && V("external")<=WorldSettings.MaximumNations && (V("arbitration")==0 || V("advocate")>0),
            471=>V("introductions")<=V("usedTasks") && V("usedTasks")<=V("tasks"),
            472=>V("peaceDays")<=3 && V("watched")<=V("truces") && (V("peaceDays")==0 || Pair("observer","signer")),
            473=>V("trade")<=V("volume")*2,
            474=>V("bases")<=V("hosted") && V("hosted")<=V("convoys"),
            475=>V("tuition")<=2 && V("coached")<=V("bouts") && (V("tuition")==0 || Pair("coach","pupil")),
            _=>false
        });
    }
}

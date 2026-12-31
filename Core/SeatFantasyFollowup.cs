namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class TransitOffice
    {
        void ExpeditionDecisions()
        {
            if(!Active||!Ours(Person("carrier"))||Person("carrier") is not {} carrier)return;
            if(s.Number==596)
            {
                var rider=Person("rider");
                Choice("bivouac","Share a trail ration",
                    "Spend two surplus food near the expedition. Each party member recovers twelve fatigue. Extend the deadline two days without crediting time on location.",0,
                    carrier.Fatigue>50||rider?.Fatigue>50||R("until")-Day<=2?16:0,()=>{
                        sim.SpendNear(n.Id,Resource.Food,2,carrier.Position);carrier.Fatigue=Math.Max(0,carrier.Fatigue-12);rider!.Fatigue=Math.Max(0,rider.Fatigue-12);
                        Add("until",2);Set("bivouac",1);Add("camps");
                    },R("bivouac")!=0||!Ours(rider)||carrier.Position.DistanceTo(rider!.Position)>12||!sim.SameShore(carrier.Position,rider.Position)||
                    !Spare(2,carrier.Position)?"One camp per expedition. Keep the party together near surplus food.":null);
            }
            else
                Choice("sledge","Build a summit sledge",
                    "Spend three timber near the courier to reinforce this load. Protect two extra days of supplies on delivery. The heavier journey adds ten fatigue.",0,
                    R("stores")<4?15:0,()=>{
                        sim.SpendNear(n.Id,Resource.Wood,3,carrier.Position);carrier.Fatigue+=10;Set("sledge",1);Add("sledges");
                    },R("sledge")>0||carrier.Fatigue>=60||!sim.CanPayNearby(n.Id,new(){[Resource.Wood]=3},carrier.Position)?
                    "One sledge per trip. A rested courier needs three timber within reach.":null);
        }
    }

    private sealed partial class Stewardship
    {
        void FantasyChoices()
        {
            IEnumerable<Citizen> Fellows(Point at)=>Willing().Where(c=>c.Fatigue<60&&c.Position.DistanceTo(at)<=22+era*5&&sim.SameShore(c.Position,at));
            switch(s.Number)
            {
                case 597 when R("light")>0:
                {
                    var scholar=Fellows(n.Capital).MinBy(c=>c.CareerStudy?.Work??0);
                    Choice("gloss","Annotate a transformation",
                        $"Spend two glimmer on {scholar?.PersonalName} for {3+era} study. Their notes extend the next inscription window by two days.",0,
                        R("book")<7&&R("light")>=4?12:0,()=>{
                            Move("light",-2);Set("gloss",1);Add("study",3+era);scholar!.Fatigue+=6;
                            if(sim.HasAges){var study=scholar.CareerStudy??=new(){Field=ResearchField.Scholarship};study.Work=Math.Min(1000000,study.Work+3+era);study.TrainedDay=Day;}
                        },Booked||R("light")<2||R("gloss")>0||R("book")==7||scholar==null?"Needs two glimmer, an idle lodge, a scholar and another unknown rune.":null);
                    break;
                }
                case 598 when R("ward")>=3&&Town() is {} town:
                {
                    var envoy=Fellows(town.Center).Where(c=>sim.AtHomeIn(c,town)).MinBy(c=>c.Happiness);
                    Choice("oath","Call a district assembly",
                        $"Exchange two ward days for four district loyalty. Local speaker {envoy?.PersonalName} gains five happiness.",0,
                        town.Loyalty<60?14:0,()=>{
                            Add("ward",-2);MandateLoyalty(town,4);Thank(envoy,5);Set("oath",1);Add("assemblies");
                        },envoy==null||R("oath")!=0?"One assembly per ward with a local resident.":null);
                    break;
                }
                case 599 when Booked&&Site("hall") is {} hall&&Worker("smith") is {} smith:
                {
                    var assistant=Fellows(hall.Position).Where(c=>c!=smith).MinBy(c=>c.Age);
                    Choice("inlay","Teach a stone inlay",
                        $"Use two stone at the hall and pay {assistant?.PersonalName} two gold. Both gain six fatigue. Add {1+R("depth")} workmanship.",2,
                        R("work")<6&&Meals?13:0,()=>{
                            Pay(Resource.Stone,2,hall);assistant!.Wealth+=2;assistant.Fatigue+=6;smith.Fatigue+=6;
                            Set("aide",assistant.Id);Add("work",1+R("depth"));Add("inlays");
                        },R("work")>=9||R("aide")!=0||assistant==null||smith.Fatigue>=60||!Meals||!Has(Resource.Stone,2,hall)?
                        "Needs two rested craftspeople, two local stone and unfinished work.":null);
                    break;
                }
                case 600 when Booked:
                {
                    int missed=R("term")-(R("due")-Day)-R("quiet");
                    Choice("renewal","Negotiate a restoration period",
                        $"Spend four timber. Allow three more days to meet the original quiet-day target after {missed} excess harvest days. Lose two trust.",0,
                        missed>=2?16:0,()=>{
                            Pay(Resource.Wood,4);Set("renewal",1);Add("due",3);Report("Extended pledge","The grove received three restoration days.",-2);
                        },missed<2||R("renewal")!=0||!Has(Resource.Wood,4)?"Only once after two missed days, with four timber.":null);
                    break;
                }
                case 601 when Booked&&Worker("first") is {} a&&Worker("second") is {} z:
                {
                    bool first=R("score0")<=R("score1");var learner=first?a:z;
                    Choice("rematch","Offer the lower scorer a second trial",
                        $"Spend two timber and ten fatigue for {learner.PersonalName} to retake the service test. Replace the first mark even if lower.",0,
                        Math.Min(R("score0"),R("score1"))<=2?17:0,()=>{
                            Pay(Resource.Wood,2);learner.Fatigue+=10;Set("retrial",learner.Id);
                            Set(first?"score0":"score1",1+sim.RandomInt(Day*31+learner.Id*17,7));Add("rematches");
                        },R("retrial")!=0||R("score0")==0||R("score1")==0||learner.Fatigue>=60||!Has(Resource.Wood,2)?
                            "Complete both trials, then offer one rested contestant a second attempt.":null);
                    break;
                }
                case 603 when R("memory")>=3:
                {
                    var mourner=Fellows(n.Capital).MinBy(c=>c.Happiness);
                    Choice("vigil","Hold a personal vigil",
                        $"Give up two public remembrance days. {mourner?.PersonalName} gains eight happiness and twelve rest.",0,
                        mourner?.Happiness<60?12:0,()=>{
                            Add("memory",-2);Thank(mourner,8);mourner!.Fatigue=Math.Max(0,mourner.Fatigue-12);
                            Set("vigil",mourner.Id);Add("vigils");
                        },mourner==null||R("vigil")>0?"One willing attendee per remembrance.":null);
                    break;
                }
                case 604 when Booked&&Worker("mentor") is {} mentor:
                {
                    var peer=Fellows(mentor.Position).FirstOrDefault(c=>c!=mentor);
                    Choice("colloquium","Share notes across the colleges",
                        $"Pay {peer?.PersonalName} two gold. Spend four notes to reduce rivalry by three without cancelling the current study.",2,
                        R("rivalry")>=3?15:0,()=>{
                            peer!.Wealth+=2;peer.Fatigue+=6;Add("notes",-4);Move("rivalry",-3,6);Set("peer",peer.Id);Add("colloquia");
                        },R("rivalry")==0||R("notes")<4||R("peer")!=0||peer==null?"One exchange per project. Needs four notes, a willing peer and outstanding rivalry.":null);
                    break;
                }
                case 605 when Booked&&Site("site") is {} site:
                {
                    var steward=Fellows(site.Position).FirstOrDefault(c=>c.Id!=R("architect"));
                    Choice("convoy","Arrange a combined delivery",
                        $"Pay {steward?.PersonalName} two gold for a double shift. Deliver twelve stone and ten timber at once. Add eight fatigue.",2,
                        R("due")-Day<=8?15:0,()=>{
                            Pay(Resource.Stone,12,site);Pay(Resource.Wood,10,site);Add("stone");Add("timber");Set("convoy",steward!.Id);
                            steward.Fatigue+=8;steward.Wealth+=2;Add("convoys");
                        },R("stone")==3||R("timber")==2||R("convoy")!=0||steward==null||!Has(Resource.Stone,12,site)||!Has(Resource.Wood,10,site)?
                        "Requires a steward and both local materials. One combined shift per monument.":null);
                    break;
                }
                case 606 when Booked:
                {
                    var speaker=Fellows(n.Capital).MaxBy(c=>c.Happiness);
                    Choice("pledge","Make a smaller binding offer",
                        $"Pay {speaker?.PersonalName} two gold to negotiate a guaranteed reduction of one. This replaces an appeal and shortens favour by one additional day.",2,
                        R("demand")>=5?16:0,()=>{
                            speaker!.Wealth+=2;Set("advocate",speaker.Id);Set("appeal",1);Add("demand",-1);Add("pledges");
                        },R("appeal")!=0||speaker==null||R("demand")<=2?"Choose this before appealing, with a local speaker.":null);
                    break;
                }
                case 607 when R("permit")>2:
                {
                    var keeper=Worker("keeper");var deputy=Fellows(n.Capital).FirstOrDefault(c=>c!=keeper&&c.Id!=n.Leader?.Citizen);
                    Choice("deputy","Rotate the licence supervisor",
                        $"Spend two licence days to appoint {deputy?.PersonalName}. Pay two gold. The outgoing supervisor rests for sixteen fatigue.",2,
                        keeper?.Fatigue>=55?12:0,()=>{
                            Add("permit",-2);Set("keeper",deputy!.Id);deputy.Wealth+=2;Set("rotated",1);Add("deputies");
                            keeper!.Fatigue=Math.Max(0,keeper.Fatigue-16);
                        },keeper==null||deputy==null||R("rotated")!=0||s.Trust<40?"Needs public trust and two eligible supervisors. One handover per licence.":null);
                    break;
                }
                case 608 when Booked:
                {
                    var warden=Fellows(n.Capital).MinBy(c=>c.Fatigue);
                    Choice("watch","Appoint a woodland watcher",
                        $"Pay {warden?.PersonalName} two gold. Ease the next two excessive harvest losses by two affinity each. Each intervention adds eight fatigue.",2,
                        n.Production[(int)Resource.Wood]>R("limit")?16:0,()=>{
                            warden!.Wealth+=2;Set("warden",warden.Id);Set("guard",2);
                        },R("warden")!=0||warden==null?"One rested watcher per cycle.":null);
                    break;
                }
                case 609 when Worker("hero") is {} hero&&R("level")>0&&!Booked:
                {
                    var junior=Fellows(hero.Position).Where(c=>c!=hero).MinBy(c=>c.Age);
                    Choice("relay","Train the next champion",
                        $"Pay {junior?.PersonalName} two gold and transfer one level of experience. Reset the deed record. The veteran gains five happiness.",2,
                        hero.Age>=sim.Rules.RetirementAge-3?15:0,()=>{
                            Set("hero",junior!.Id);junior.Wealth+=2;Set("level",1);Set("deedsMask",0);Thank(hero,5);Add("relays");
                        },junior==null||junior.Age>=hero.Age?"Needs a younger, willing successor close to the veteran.":null);
                    break;
                }
                case 610 when Booked&&R("paid")==0:
                {
                    int cost=R("pact")==1?8:12;
                    Choice("barter","Exchange stone for the seal",
                        $"Deliver {cost} stone instead of gold. Satisfy the debt and give up the last two days of the benefit.",0,
                        n.Treasury<s.Reserve+R("price")?17:0,()=>{
                            Pay(Resource.Stone,cost);Set("paid",R("price"));Add("due",-2);Add("barters");
                        },R("due")<=Day+2||!Has(Resource.Stone,cost)?"Three days must remain, with sufficient local stone.":null);
                    break;
                }
            }
        }
    }
}

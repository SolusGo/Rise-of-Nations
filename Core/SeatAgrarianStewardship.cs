namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class Stewardship
    {
        void RuralFollowup()
        {
            void Note(string message)=>b!.Describe(b.Title,b.Briefing+"\n"+message);
            bool Ready(Citizen c,Point point)=>c.Fatigue<55&&c.Position.DistanceTo(point)<=24+4*era&&sim.SameShore(c.Position,point);
            switch(s.Number)
            {
                case 291 when R("due")>0&&Town() is {} town:
                {
                    var first=Worker("planter");var second=Worker("helper");
                    bool swapFirst=first==null||second!=null&&first.Fatigue>second.Fatigue;
                    var off=swapFirst?first:second;
                    var relief=Willing().Where(c=>c.Id!=R("planter")&&c.Id!=R("helper")&&Ready(c,town.Center))
                        .OrderBy(c=>c.Fatigue).FirstOrDefault();
                    Choice("relief","Pay a replacement planter",
                        $"Pay {relief?.PersonalName??"a local"} two gold to cover the absent or exhausted planter. Keep completed days. One substitution per agreement.",2,
                        off==null||off.Fatigue>=65?17:0,()=>{
                            Set(swapFirst?"planter":"helper",relief!.Id);relief.Wealth+=2;Set("relieved",1);Add("reliefs");
                        },R("relieved")!=0||off?.Fatigue<50?"Requires an uncovered vacancy or a planter at 50 fatigue.":relief==null?"A rested local volunteer is needed.":null);
                    break;
                }
                case 292 when Site("grove") is {} grove:
                {
                    var heir=Worker("heir");
                    Note($"Fruit supports remaining {R("supports")} · harvests with trained successors {R("trained")}.");
                    Choice("trellis","Train the successor in pruning",
                        $"Use three local timber and eight fatigue from {heir?.PersonalName??"the heir"}. For up to two harvests their presence adds {1+era} fruit. Supports expire on succession.",1,
                        !Crisis&&n.Amount(Resource.Wood)>=12?11:0,()=>{
                            Pay(Resource.Wood,3,grove);heir!.Fatigue+=8;Set("supports",2);Set("pruner",heir.Id);
                        },R("supports")>0||Worker("keeper")==null||heir==null||!Ready(heir,grove.Position)?"Needs active stewardship, a rested local heir and no installed supports.":
                        !Has(Resource.Wood,3,grove)?"Deliver three timber near the grove.":null);
                    break;
                }
                case 293 when R("due")>0&&Site("depot") is {} depot:
                {
                    var keeper=Worker("keeper");
                    var recipient=sim.Trials(n).Where(c=>c!=keeper&&CareReceiver(n,c)&&c.Hunger>=10&&c.Position.DistanceTo(depot.Position)<=16+era*3&&
                        sim.SameShore(c.Position,depot.Position)).MaxBy(c=>c.Hunger);
                    var meal=sim.CollectiveMeal(n,recipient,3);
                    Choice("portion","Distribute a communal serving",
                        $"Use one qualifying day to serve {recipient?.PersonalName??"a hungry neighbour"} from surplus at the selected store. Preserve the original stock target and three days of food.",0,
                        R("round")>=3||recipient?.Hunger>=25?13:0,()=>{
                            Move("round",-1,6);Report("Granary portion",sim.CollectiveServe(n,recipient!,meal.Store,meal.Kind,"portions"),1);
                        },R("round")==0||keeper==null?"Needs a keeper and a confirmed delivery day.":meal.Reason??
                        (sim.HasLocalInventories&&(sim.HasFood?meal.Store!=depot.Id:recipient==null||sim.StoresNear(n.Id,Resource.Food,recipient.Position,LocalReach).FirstOrDefault()!=depot||sim.FactoryStock(depot,Resource.Food)<sim.Rules.Meal)?"Stock the selected pantry near this resident.":null));
                    break;
                }
                case 294 when Site("pen") is {} pen:
                {
                    var herd=Stock(pen);var hand=Willing().Where(c=>Ready(c,pen.Position)).MinBy(c=>c.Fatigue);
                    Note($"Night watch {R("guard")} reviews remaining · rotations still due at each change of season.");
                    Choice("watch","Assign the seasonal night watch",
                        $"Pay {hand?.PersonalName??"a drover"} two gold. For {2+era} reviews, ease grazing pressure and restore two points of animal health per day at four fatigue. Moving ends the watch.",2,
                        herd?.Health<.9f||R("stress")>=3?13:0,()=>{
                            hand!.Wealth+=2;Set("guard",2+era);Set("drover",hand.Id);Set("watchPen",pen.Id);Set("watchSeason",SeasonIndex+1);
                        },R("travel")>0||R("guard")>0||R("expires")<=SeasonIndex||R("watchSeason")==SeasonIndex+1?
                            "One watch per season at a stationary licensed pasture.":hand==null||sim.HasFood&&!(herd?.Count>0)?"Needs a nearby volunteer and a herd in food campaigns.":null);
                    break;
                }
                case 295 when R("policy")!=0:
                {
                    int floor=R("floor");
                    var hungry=sim.Trials(n).Where(c=>CareReceiver(n,c)&&c.Hunger>=12).MaxBy(c=>c.Hunger);
                    var meal=sim.CollectiveMeal(n,hungry,floor);
                    Choice("issue","Issue a domestic grain serving",
                        $"Serve {hungry?.PersonalName??"a household"} from reachable stock above the {floor}-day reserve. Delay the guarantee by one day once. Treaty obligations stay in force.",0,
                        hungry?.Hunger>=15?16:0,()=>{
                            if(R("due")>0&&R("extension")==0){Set("extension",1);Add("due");}
                            Risk(-1);Report("Domestic distribution",sim.CollectiveServe(n,hungry!,meal.Store,meal.Kind,"issues"),1);
                        },meal.Reason);
                    break;
                }
                case 296 when Site("bed") is {} bed&&R("due")>0:
                {
                    Note($"Lined turns remaining {R("lining")} · water saved {R("saved")}.");
                    Choice("line","Line the field channels",
                        "Use two stone near the field. The next two successful flood days each use one water instead of two. Lining lasts only for this turn.",0,
                        R("water")<=3||SeasonNow==Season.Summer?14:0,()=>{
                            Pay(Resource.Stone,2,bed);Set("lining",2);Set("lined",1);
                        },R("lined")>0||!Has(Resource.Stone,2,bed)?"One lining per paddy turn, using two stone.":null);
                    break;
                }
                case 297 when R("due")>0&&Town() is {} district:
                {
                    var taster=Willing().Where(c=>c.Id!=R("grower")&&Ready(c,district.Center)).MaxBy(c=>c.Worked);
                    Choice("blend","Invite a regional blender",
                        $"Pay {taster?.PersonalName??"a second grower"} two gold and use two surplus food. Gain two quality, three in an agricultural district. Shorten the tasting window by two days.",2,
                        R("quality") is >=4 and <7?12:0,()=>{
                            Pay(Resource.Food,2);taster!.Wealth+=2;taster.Fatigue+=6;Set("blender",taster.Id);
                            Move("quality",district.Speciality==SettlementSpeciality.Agriculture?3:2,20);Add("due",-2);Add("blends");
                        },R("blender")!=0||R("quality") is 0 or >=20||Day+3>=R("due")?"One blend after quality begins and at least four days before expiry.":
                        Worker("grower")==null||taster==null||!Surplus(2)?"Needs two willing growers and a food surplus.":null);
                    break;
                }
                case 298 when R("size")>1:
                {
                    var representative=Worker("representative");
                    Choice("returnPlot","Return a plot to public use",
                        "Release one farm. Extend public access by two days, improve representative happiness by four and ease two pressure. Reduce the estate’s harvest bonus.",0,
                        Production<R("size")||R("access")<2?14:0,()=>{
                            Add("size",-1);Move("access",2,8);Thank(representative,4);Risk(-2);Add("returns");
                        },representative==null?"Restore worker representation first.":null);
                    break;
                }
                case 299 when Site("hive")!=null:
                    Choice("comb","Set aside a winter comb",
                        $"Use three nectar for {2+era} lean days of feed. Forgo this season’s extraction and ease two pressure. No food leaves household stores.",0,
                        R("feed")<2&&(SeasonNow==Season.Autumn||!Meals)?15:0,()=>{
                            Move("nectar",-3);Move("feed",2+era,6);Set("taken",SeasonIndex+1);Risk(-2);Add("combs");
                        },Winter||R("nectar")<3||R("taken")==SeasonIndex+1||R("feed")==6?"Needs unclaimed nectar in a flowering season and room for feed.":null);
                    break;
                case 300 when R("due")>0&&Site("farm") is {} field:
                {
                    var relief=Willing().Where(c=>c.Id!=R("operator")&&Ready(c,field.Position)).MaxBy(c=>c.Worked);
                    Choice("overlap","Schedule a shared maintenance shift",
                        $"Pay {relief?.PersonalName??"a relief operator"} two gold. An active pair halves wear at inspection and costs the assistant eight fatigue. If the operator leaves, the assistant takes over instead.",2,
                        Worker("operator")==null||R("wear")>=3?15:0,()=>{
                            relief!.Wealth+=2;Set("assistant",relief.Id);Set("shared",1);
                        },R("shared")!=0||relief==null?"One local rested assistant per shift.":null);
                    break;
                }
            }
        }

        void GrazingWatch()
        {
            if(R("guard")==0)return;
            var pen=Site("pen");var hand=Worker("drover");var herd=Stock(pen);
            if(pen==null||pen.Id!=R("watchPen")||R("travel")!=0||R("expires")<=SeasonIndex||hand==null||hand.Fatigue>=70||
                hand.Position.DistanceTo(pen.Position)>24+era*4||!sim.SameShore(hand.Position,pen.Position)||sim.HasFood&&!(herd?.Count>0))
            {Set("guard",0);Report("Watch ended","The grazing watch was interrupted.");return;}
            if(herd!=null)herd.Health=Math.Min(1,herd.Health+.02f);
            hand.Fatigue+=4;Risk(-1);Add("guard",-1);Add("watched");
        }
    }
}

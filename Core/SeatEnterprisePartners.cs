using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class Enterprise
    {
        private bool Nearby(Citizen c,Point at)=>c.Position.DistanceTo(at)<=20+3*era;
        private Citizen? Representative(Point at,int except=0)=>sim.Trials(n).FirstOrDefault(c=>
            c.Id!=except && Nearby(c,at) && sim.CareVolunteer(n,c.Id)!=null);
        private void Partners()
        {
            void Note(string line)=>b!.Describe(b.Title,b.Briefing+"\n"+line);
            int term=4+era;
            if(R("businessDays")>0)Note($"Partnership benefit · {R("businessDays")} days");
            switch(s.Number)
            {
                case 191:
                {
                    var town=Town();var rep=town==null?null:Representative(town.Center);
                    Dictionary<Resource,float> wood=new(){{Resource.Wood,2}};
                    Note($"Site walks {R("walks")} · public models {R("models")} · extra hearing {(R("modelShown")==0?"available":"used")}");
                    // In craft and guild economies a volunteer can replace
                    // part of an expensive draft. Industrial offices leave
                    // the one-point visit as a manual option.
                    Offer("walk","Walk the site · "+(rep?.PersonalName??"local delegate"),
                        "Spend today’s decision surveying the district with a volunteer. Add one presentation point without a drafting fee.",0,era<2?8:0,
                        ()=>{Move("jury",1);Add("walks");},
                        town==null || R("plan")!=0 || R("jury")>=R("threshold")?"Choose a district still seeking jury approval.":
                        rep==null?"A willing local delegate must be near the selected district.":null);
                    Offer("model","Consult · "+(rep?.PersonalName??"local delegate"),
                        "Build a district model using two local wood. Gain two days for this contract and two loyalty. Once per commission.",1,
                        R("days")<=4?14:4,()=>{
                            Pay(wood,town!.Center);Add("models");Set("modelShown",1);MandateLoyalty(town,2);
                            Move("days",2,14);Risk(-2);rep!.Happiness=Math.Min(100,rep.Happiness+3);
                        },town==null || R("days")==0 || R("modelShown")!=0 || rep==null || !Stock(wood,town.Center)?
                            "Need an unreviewed live commission, a willing district representative and two local wood.":null);
                    break;
                }
                case 192:
                {
                    Dictionary<Resource,float> spares=new(){{Resource.Wood,2}};
                    Note($"Fleet inspections {R("inspections")} · last delivery serviced {R("serviced")}/{R("deliveries")}");
                    Offer("service","Service the accepted fleet",$"Use two wood to maintain the latest vehicle. Gain 6% {(R("customer")==2?"march speed":"hauling")} for {term} days and clear three risk.",1,
                        R("risk")>1?13:10,()=>{
                            Pay(spares);Set("serviced",R("deliveries"));Set("fleet",R("customer"));Add("inspections");
                            Set("businessDays",term);Risk(-3);
                        },R("businessDays")>0 || R("deliveries")<=R("serviced") || !Stock(spares) || !ServiceProof()?
                            "Needs a new accepted delivery, its proving infrastructure, spare timber and no ongoing service benefit.":null);
                    break;
                }
                case 193:
                {
                    var client=Customers().Where(c=>Nearby(c,n.Capital) && (c.LastClothedDay==0 || Day-c.LastClothedDay>4) &&
                        sim.CareResident(n,c.Id)!=null).MinBy(c=>c.Wealth);
                    Note($"Community garments issued {R("relief")}");
                    Offer("wardrobe","Outfit · "+(client?.PersonalName??"local resident"),
                        "Give the least wealthy eligible resident a garment instead of selling it. Restore clothing, happiness and labour support.",0,
                        client?.Wealth<3 && n.MissedPay is not {Count:>0} || R("pattern")!=(int)sim.CurrentSeason+1?14:5,()=>{
                            Move("rack",-1);Add("relief");client!.LastClothedDay=Day;client.Happiness=Math.Min(100,client.Happiness+3+era);
                            Risk(-2);MandateRelation(s,(int)PoliticalInterest.Labour,2);
                        },R("rack")==0 || client==null?"Needs a garment and a nearby resident due new clothing.":null);
                    break;
                }
                case 194:
                {
                    var a=Person("family1");var z=Person("family2");
                    Note($"Joint charters {R("charters")} · {R("debate")} hearing days");
                    Offer("charter","Negotiate a joint charter",$"Spend one endorsement from each house. Keep both sponsors present for two days. Each caucus gains {5+era} standing and trade rises by 6% for {term} days.",2,13,()=>{
                            Add("vote1",-1);Add("vote2",-1);Set("delegateA",a!.Id);Set("delegateB",z!.Id);Set("debate",2);
                        },R("vote1")==0 || R("vote2")==0 || a==null || z==null || R("debate")>0 || R("businessDays")>0?
                            "Need two present sponsors, their endorsements and no charter in progress.":null);
                    break;
                }
                case 195:
                    Note($"Service audits {R("audits")} · {R("auditDays")} days of uninterrupted service due");
                    Offer("uptime","Guarantee the installed suite",$"Keep the same active services running for three days to restore six maintenance credits and gain 6% research for {term} days. An outage adds four risk.",2,
                        R("credit")>=3*Modules()?9:0,()=>{Set("auditMask",R("modules"));Set("auditDays",3);},
                        R("active")==0 || R("active")!=R("modules") || R("auditDays")>0 || R("businessDays")>0?
                            "Need a fully active suite and no ongoing guarantee.":null);
                    break;
                case 196:
                {
                    int dest=R("cash0")<R("cash1")?0:1;
                    int transfer=Math.Min(1+era,(R("cash"+(1-dest))-R("cash"+dest))/2);
                    var from=Host(1-dest);var to=Host(dest);
                    Note($"Working capital transferred {R("balanced")} gold");
                    Offer("balance","Equalise branch accounts",$"Move {transfer} gold from {from?.Name??"one branch"} to {to?.Name??"another branch"}. Keep both trading and clear two risk.",0,
                        R("cash"+dest)<=1?16:0,()=>{
                            Add("cash"+(1-dest),-transfer);Add("cash"+dest,transfer);Add("balanced",transfer);Risk(-2);
                        },transfer<=0 || from==null || to==null || !Available(from) || !Available(to)?
                            "Needs two accessible branches and a difference of at least two gold.":null);
                    break;
                }
                case 197:
                    Note($"Independent trials passed {R("replications")} · {R("replicate")} production days due");
                    Offer("replicate","Commission an independent trial",$"Produce qualifying output on both of the next two days. Earn three extra lab days and 6% research for {term} days. A lapse costs four risk.",2,13,
                        ()=>{Set("replicate",2);Set("tested",1);},
                        R("track")==0 || R("prototype")==0 || R("trials")==0 || R("lab")<3 || R("tested")>0 || R("businessDays")>0?
                            "Requires an unreviewed working prototype, the first trial, three lab days and no running benefit.":null);
                    break;
                case 198:
                {
                    var shop=Site("shop");int price=s.Read("margin",2);
                    var buyer=shop==null?null:Buyer(price,shop.Position);var patron=sim.CareResident(n,R("patron"));
                    Dictionary<Resource,float> order=new(){{Resource.Textiles,1}};
                    Note($"Price guarantees honoured {R("honoured")} · {(R("hold")==0?"none outstanding":$"{patron?.PersonalName} at {R("quote")} gold · {R("hold")} days")}");
                    Offer("hold","Quote · "+(buyer?.PersonalName??"local buyer"),
                        "Lock today’s price for three days. The customer keeps their gold until collection. Missing the quote adds three risk.",0,
                        shop!=null && !Stock(order,shop.Position)?8:0,()=>{
                            Set("patron",buyer!.Id);Set("quote",price);Set("counter",shop!.Id);Set("hold",3);
                        },buyer==null || R("hold")>0 || sim.CareResident(n,buyer.Id)==null?"Need a free counter and a willing buyer.":null);
                    Offer("collect","Honour the guaranteed price","Use one local textile. Charge the quoted amount even if prices changed. Gain 16 satisfaction.",0,15,()=>{
                        Pay(order,shop!.Position);Sale(patron!,R("quote"),5);patron!.LastClothedDay=Day;Set("hold",0);
                        Add("sales");Add("honoured");Set("last",Day);Risk(-4);Set("satisfaction",Math.Min(100,s.Read("satisfaction",50)+16));
                    },R("hold")==0 || shop==null || shop.Id!=R("counter") || patron==null || patron.Wealth<R("quote")+1 ||
                        patron.Id==R("previousBuyer") || !Nearby(patron,shop.Position) || !Stock(order,shop.Position)?
                            "Needs a local textile, the original counter and a returning customer able to pay.":null);
                    break;
                }
                case 199:
                {
                    var hub=Site("hub");var lot=Batch(hub);
                    var recipient=hub==null?null:sim.Trials(n).Where(c=>sim.CareResident(n,c.Id)!=null && c.Hunger>=20 &&
                        c.Position.DistanceTo(hub.Position)<=(R("cold")>0?28+era*3:18)).MaxBy(c=>c.Hunger);
                    Note($"Emergency portions delivered {R("aid")} · {(R("cold")>0?28+era*3:18)} tile reach");
                    Offer("aid","Emergency ration · "+(recipient?.PersonalName??"hungry resident"),
                        $"Use one {lot.Kind} above the reserve to reduce hunger by 20. Dispatch cover reaches farther households.",1,15,()=>{
                            IssueLot(hub!,lot.Kind);recipient!.Hunger=Math.Max(0,recipient.Hunger-20);
                            Add("portions");Add("aid");Risk(-4);Set("last",Day);Trust(2);
                        },!lot.Available || recipient==null?"Requires surplus, a distribution hub and a resident with at least 20 hunger within reach.":null);
                    break;
                }
                case 200:
                {
                    var buyer=Customers().Where(c=>c.Home>0 && c.Home!=R("previousHome") &&
                        World.Buildings.TryGetValue(c.Home,out var home) && home.Kind==B.House && Usable(home) && Nearby(c,home.Position)).MinBy(c=>c.Wealth);
                    Note($"Household grants completed {R("grants")} · inspection in {R("visit")} days");
                    Offer("grant","Furnishing grant · "+(buyer?.PersonalName??"tenant"),
                        $"Commit one piece without a sale. Keep the household intact for two days to gain {5+era} resident happiness and labour support.",1,
                        buyer?.Wealth<3 || R("risk")>=3?13:5,()=>{
                            Move("stock",-1,5);Set("tenant",buyer!.Id);Set("address",buyer.Home);Set("previousHome",buyer.Home);Set("visit",2);
                        },R("stock")==0 || R("visit")>0 || buyer==null?"Requires stock and a different occupied home with a resident nearby.":null);
                    break;
                }
                case 201:
                {
                    var inn=Site("hotel"+R("room"));var guide=inn==null?null:Representative(inn.Position,R("guest"));
                    Note($"Guided departures {R("tours")} · guide {Person("guide")?.PersonalName??"none"}");
                    Offer("tour","Arrange a tour · "+(guide?.PersonalName??"guide"),
                        $"Sponsor a willing local guide. If the booking succeeds with the guide present, gain 6% influence for {term} days.",2,13,()=>{
                            Set("guide",guide!.Id);Set("lodging",inn!.Id);Set("departure",R("stays"));
                        },guide==null || R("stay")==0 || R("guide")>0 || R("businessDays")>0?
                            "Requires active guests, an available guide and no outstanding tour.":null);
                    break;
                }
                case 202:
                {
                    var school=Sites().Where(x=>x.Kind is B.School or B.University && sim.SiteOperational(x)).MinBy(x=>x.Id);
                    Note($"Classroom installations {R("lessons")} · {R("training")} teaching days due");
                    Offer("classroom","Install at "+(school==null?"a school":$"{school.Kind} #{school.Id}"),
                        $"Donate a fully tested device to a staffed teaching facility for two days of instruction. Gain 6% research for {term} days.",1,
                        R("batch")==1?13:7,()=>{
                            Move("batch",-1,8);Set("classroom",school!.Id);Set("training",2);
                        },school==null || R("batch")==0 || R("rushed")>0 || R("testing")>0 || R("training")>0 || R("businessDays")>0?
                            "Requires an operational school or university, an unhurried tested device and no ongoing programme.":null);
                    break;
                }
            }
        }

        private void IssueLot(Building hub,FoodKind kind)
        {
            if(sim.HasFood)
            {
                sim.TakeFood(n.Id,sim.HasLocalInventories?hub.Id:0,kind,1);
                n.UsedToday[(int)Resource.Food]+=1;
            }
            else sim.SpendNear(n.Id,Resource.Food,1,hub.Position);
        }
        private bool TrialWork()=>R("track") switch{
            1=>n.Production[(int)Resource.Wood]>=1,
            2=>n.Production[(int)Resource.Food]>=1,
            3=>n.Research.Completed.Count>R("research") || s.Census.Members[(int)PoliticalInterest.Scholarship]>0,
            _=>false};
        private void ReviewPartners()
        {
            if(R("businessDays")>0)Add("businessDays",-1);
            void Outcome(string title,bool good,string reward)
            {
                if(good){Risk(-2);Set("businessDays",4+era);}
                else Risk(4);
                Report(title,good?reward:"Conditions lapsed. Committed resources were spent and risk rose by four.",good?2:-2);
            }
            bool Due(string key,bool ok)
            {
                if(ok)Add(key,-1);else Set(key,0);
                return R(key)==0;
            }
            switch(s.Number)
            {
                case 194 when R("debate")>0:
                {
                    bool ok=Person("delegateA")!=null && Person("delegateB")!=null && R("family1")==R("delegateA") && R("family2")==R("delegateB");
                    if(!Due("debate",ok))break;
                    if(ok)
                    {
                        Add("charters");
                        MandateRelation(s,(int)PoliticalInterest.Commerce,5+era);
                        MandateRelation(s,(int)PoliticalInterest.Regional,5+era);
                    }
                    Outcome("Joint charter",ok,"Both houses ratified the charter. Trade +6%.");break;
                }
                case 195 when R("auditDays")>0:
                {
                    bool ok=R("active")==R("auditMask");
                    if(!Due("auditDays",ok))break;
                    if(ok){Add("audits");Move("credit",6,20);}
                    Outcome("Service audit",ok,"Research +6%. Six maintenance credits restored within capacity.");break;
                }
                case 197 when R("replicate")>0:
                {
                    bool ok=R("prototype")>0 && TrialWork();
                    if(!Due("replicate",ok))break;
                    if(ok){Add("replications");Move("lab",3,15);}
                    Outcome("Independent trial",ok,"Three extra lab days and 6% research.");break;
                }
                case 198 when R("hold")>0:
                    if(Due("hold",Site("shop")?.Id==R("counter") && sim.CareResident(n,R("patron"))!=null))
                    {Risk(3);Report("Price guarantee","The order expired without payment.",-1);}
                    break;
                case 200 when R("visit")>0:
                {
                    var tenant=sim.CareResident(n,R("tenant"));var home=Site("address");
                    bool ok=home?.Kind==B.House && tenant?.Home==R("address");
                    if(!Due("visit",ok))break;
                    if(ok)
                    {
                        Add("grants");Risk(-4);tenant!.Happiness=Math.Min(100,tenant.Happiness+5+era);
                        MandateRelation(s,(int)PoliticalInterest.Labour,4);
                    }
                    else Risk(3);
                    Report("Household grant",ok?"The family retained their furniture.":"The original household moved. The grant was spent.",ok?2:-2);break;
                }
                case 201 when R("guide")>0:
                {
                    var guide=sim.CareVolunteer(n,R("guide"));var inn=Site("lodging");
                    bool ok=guide!=null && inn!=null && Nearby(guide,inn.Position);
                    if(ok && R("stay")>0)break;
                    ok&=R("stays")>R("departure");
                    if(ok){Add("tours");guide!.Happiness=Math.Min(100,guide.Happiness+4);}
                    Set("guide",0);Outcome("Tour departure",ok,"Guests completed their tour. Influence +6%.");break;
                }
                case 202 when R("training")>0:
                {
                    bool ok=Site("classroom") is {Kind:B.School or B.University} school && sim.SiteOperational(school);
                    if(!Due("training",ok))break;
                    if(ok)Add("lessons");
                    Outcome("Classroom devices",ok,"The teaching staff completed instruction. Research +6%.");break;
                }
            }
        }
    }
}

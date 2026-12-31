using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;
public sealed partial class Simulation
{
    private sealed partial class TransitOffice
    {
        void RoyalCourt()
        {
            int ruler=n.Leader?.Citizen??0;
            if(b==null)
            {
                if(R("session")>0)
                {
                    if(ruler!=R("presiding")||Site("camp")==null){Set("session",0);Risk(6);}
                    else Add("session",-1);
                }
                TravelDay("sessions","The sovereign convened the travelling court.","The sovereign or a safe court venue became unavailable.",place=>{
                    if(R("rest")<2)return null;
                    if(sim.SettlementOf(place) is {} town)MandateLoyalty(town,4);
                    Set("presiding",ruler);Set("session",5+era);Set("agenda",R("motion"));return true;
                },ruler==0||ruler!=R("carrier"));return;
            }
            var leader=Volunteers().FirstOrDefault(c=>c.Id==ruler);
            CampBoard("The travelling court",$"Sovereign {n.Leader?.Name??"vacant"} · active services {R("session")} days · next agenda {(R("motion")==2?"diplomacy":"public works")}\nThe actual sovereign travels while free of duties. Two court days establish local services. Packing ends the previous session. The permanent capital remains unchanged.",
                "A roaming crown",R("sessions")>=3,"court","Charter a travelling court",4,()=>Set("motion",1));
            Choice("motion","Change the royal agenda","Choose public construction or foreign influence for the next court.",0,0,
                ()=>Set("motion",3-R("motion")),Charter==0||Active?"Only between royal journeys.":null);
            foreach(var site in Sites().Where(x=>x.Kind is B.TownHall or B.MeetingHouse or B.CivicOffice).Take(12))
                Stage(site,"Travel with the royal seal.",leader==null||site.Id==R("camp")?"Requires an available sovereign and a new venue.":null,2,8,
                    depart:()=>Set("session",0),traveller:leader);
        }

        void Relocation()
        {
            if(b==null)
            {
                if(!Active&&R("vote")>0&&Day>=R("expires")){Set("vote",0);Risk(6);Report("Mandate lapsed","The seasonal departure was not organised.",-2);}
                TravelDay("mandates","The relocation vote was honoured.","The elected party did not reach its destination.",place=>{
                    Set("season",SeasonCode);if(sim.SettlementOf(place) is {} district)MandateLoyalty(district,5);return true;
                });return;
            }
            var voters=sim.Trials(n).Where(c=>MandateCivilian(c)&&c.Migration==null).ToArray();
            CampBoard("Seasonal relocation ballot",$"Last vote {R("yes")}/{R("votes")} · destination #{R("vote")} · depart before {R("expires")} · {voters.Length} delegates\nAn absolute majority of the participating delegates must support a stop before two representatives move. Hunger and low happiness reduce support. One completed relocation per season.",
                "Travelling mandate",R("mandates")>=3,"register","Open the delegate register");
            foreach(var place in Sites().Where(x=>x.Kind is B.TownHall or B.MeetingHouse or B.House or B.School).Take(10))
            {
                int votes=voters.Count(c=>c.Hunger<20&&c.Happiness+sim.RandomInt(c.Id+place.Id*31+SeasonCode*91,14)>=52);
                Choice("vote"+place.Id,"Ballot · "+place.Kind+" #"+place.Id,$"{votes} of {voters.Length} in favour. Losers may submit another candidate.",0,
                    votes*2>voters.Length?12:0,()=>{
                        Set("yes",votes);Set("votes",voters.Length);
                        if(votes*2<=voters.Length){Risk(2);return;}
                        Set("vote",place.Id);Set("expires",Day+4+era);
                    },Charter==0||R("vote")>0||Active||voters.Length<3||R("season")==SeasonCode||place.Id==R("camp")?
                        "Requires three delegates, a new site and no pending vote this season.":null);
                if(place.Id==R("vote"))Stage(place,"Fulfil the ballot with two representatives.",provisions:2,pair:true,depart:()=>Set("vote",0));
            }
            Choice("adjourn","Adjourn the ballot","Cancel the pending vote for two trust.",0,0,()=>{
                Set("vote",0);Report("Ballot adjourned","The delegates requested a new destination.",-2);
            },R("vote")==0?"No ballot.":null);
        }

        void Grazing()
        {
            var origin=Site("origin");
            Herd? Animals(Building? place)=>sim.HasFood&&place!=null&&sim.Food.Herds.TryGetValue(place.Id,out var h)&&h.Nation==n.Id?h:null;
            if(b==null)
            {
                TravelDay("drives","The negotiated herd circuit reached a new pasture.","The receiving pasture, consent or stock drive failed.",place=>{
                    if(origin==null)return false;
                    if(sim.HasFood)
                    {
                        var herd=Animals(place);
                        if(herd==null)return false;
                        if(R("drive")==0)
                        {
                            if(!sim.TradeStock(n.Id,n.Id,origin.Id,place.Id,1,0))return false;
                            Set("drive",1);Set("base",herd.Count);return null;
                        }
                        if(sim.Food.Drives.Any(d=>d.Origin==origin.Id))return null;
                        if(herd.Count<=R("base"))return false;
                    }
                    if(!sim.HasFood&&R("rest")<2)return null;
                    Set("origin",place.Id);Set("season",SeasonCode);Set("drive",0);return true;
                });return;
            }
            var start=Animals(origin);
            CampBoard("Negotiated grazing circuit",$"Origin #{R("origin")} · agreement #{R("lease")} · drives {R("drives")}\nFirst secure a pasture. Negotiate each leg before dispatching a herder. With husbandry enabled a real adult travels between compatible pens after the herder arrives. Classic grazing requires a two-day inspection. An existing stock drive continues under Husbandry after recall.",
                "Connected pastures",R("drives")>=3,"circuit","Open a grazing council",4);
            foreach(var pen in Sites().Where(x=>x.Kind==B.Pasture).Take(10))
            {
                var end=Animals(pen);
                bool compatible=!sim.HasFood||start!=null&&end!=null&&start.Adults>Math.Max(2,start.Protected)&&
                    start.Species==end.Species&&end.Count<end.Housing&&end.Pasture>=.35f;
                Choice("pen"+pen.Id,(origin==null?"Establish a home pasture #":"Negotiate grazing at #")+pen.Id,
                    "The negotiation preserves breeding pairs and uses two surplus food.",0,12,()=>{
                        Use(Resource.Food,2);
                        if(origin==null)Set("origin",pen.Id);else Set("lease",pen.Id);
                    },Charter==0||Active||pen==origin||R("lease")!=0||R("season")==SeasonCode||!Spare(2,n.Capital)||
                        origin!=null&&!compatible?"Requires a free season, suitable pasture and provisions.":null);
                if(pen.Id==R("lease"))
                    Stage(pen,"Inspect grazing and dispatch one adult.",!compatible?"The herd cannot travel yet.":null,2,10,
                        depart:()=>{Set("lease",0);Set("drive",0);});
            }
            Choice("cancel","Relinquish an agreement","Release the next destination without moving animals.",0,Site("lease")==null?12:0,
                ()=>Set("lease",0),Active||R("lease")==0?"No unused agreement.":null);
        }

        void Pedlars()
        {
            if(b==null)
            {
                TravelDay("sales","The mobile stall made a household sale.","The caravan could not reach an eligible customer.",place=>{
                    var buyer=Hosts(place).Where(c=>c.Wealth>=R("price")+1&&c.Id!=R("buyer")).MaxBy(c=>c.Wealth);
                    if(buyer==null)return null;
                    buyer.Wealth-=R("price");Person("carrier")!.Wealth+=R("price");Encourage(buyer,5);
                    Set("buyer",buyer.Id);Add("revenue",R("price"));Set("cargo",0);return true;
                });return;
            }
            CampBoard("The travelling shop",$"Price {R("price")} · revenue paid to merchants {R("revenue")} · last household buyer #{R("buyer")}\nLoad a parcel of two timber and seek a different household customer. Actual payment passes from a buyer with at least one spare gold to the merchant. No permanent market is needed.",
                "Travelling customers",R("sales")>=4,"caravan","Equip a mobile shop",3,()=>Set("price",2));
            Choice("price","Change the asking price","Cycle prices from one through four gold. Lower prices reach more households.",0,0,
                ()=>Set("price",R("price")%4+1),Active||Charter==0?"Set the price between journeys.":null);
            foreach(var site in Sites().Where(x=>x.Kind is B.House or B.TownHall or B.Farm or B.MeetingHouse).Take(10))
            {
                int potential=Hosts(site).Count(c=>c.Wealth>=R("price")+1&&c.Id!=R("buyer"));
                Stage(site,potential+" eligible buyers nearby. Load two timber.",!Have(Resource.Wood,2)?"Requires two timber.":null,
                    priority:potential>0?12:0,depart:()=>{Use(Resource.Wood,2);Set("cargo",1);});
            }
        }

        void Tutors()
        {
            if(b==null)
            {
                TravelDay("lessons","A visiting scholar taught a local resident in exchange for board.","The host, lodging or pupil was unavailable.",place=>{
                    var pupil=Hosts(place).FirstOrDefault(c=>c.Id!=R("pupil"));
                    if(sim.Residents(place.Id)>=sim.Capacity(place)||!SecureMeals||pupil==null)return null;
                    Add("taught");
                    if(R("taught")<2)return null;
                    if(!Spare(1,place.Position))return null;
                    sim.SpendNear(n.Id,Resource.Food,1,place.Position);
                    var tutor=Person("carrier")!;tutor.Hunger=Math.Max(0,tutor.Hunger-5);Set("pupil",pupil.Id);
                    Encourage(pupil,5);MandateRelation(s,2,3);return true;
                });return;
            }
            CampBoard("Travelling lessons",$"Instruction days {R("taught")}/2 · last pupil #{R("pupil")} · lessons {R("lessons")}\nA scholar needs an unoccupied bed, a nearby pupil and a surplus meal from the host community. Two instruction days complete the exchange. No permanent residence is displaced.",
                "A travelling school",R("lessons")>=4,"books","Pack a travelling library");
            foreach(var site in Sites().Where(x=>x.Kind is B.TownHall or B.House).Take(10))
                Stage(site,"Two days of instruction for accommodation and a meal.",sim.Capacity(site)<=sim.Residents(site.Id)?
                    "The host has no spare bed.":null,priority:Hosts(site).Any()?11:0,depart:()=>Set("taught",0));
        }

        void Workshops()
        {
            if(b==null)
            {
                TravelDay("contracts","The mobile workshop fulfilled a local repair contract.","The contract expired without sufficient timber or a working site.",place=>{
                    if(R("rest")<2)return null;
                    if(!Have(Resource.Wood,2,place))return null;
                    float repair=Math.Min(12+era*4,sim.MaxStructureHealth(place)-place.Health);
                    if(repair<=0||place.Improvement!=null)return false;
                    Use(Resource.Wood,2,place);place.Health+=repair;Set("lastrepair",(int)MathF.Ceiling(repair));
                    if(place.Settlement!=0&&R("previous")>0&&R("previous")!=place.Settlement)Add("towns");
                    Set("previous",place.Settlement);return true;
                });return;
            }
            CampBoard("Mobile workshop contracts",$"Contracts {R("contracts")} · last repair {R("lastrepair")} · district transfers {R("towns")}\nA travelling artisan produces replacement parts on site from two local timber. Two days of work restore up to {12+era*4} structure health. Active improvements are excluded.",
                "Intercity guild",R("contracts")>=3&&R("towns")>0,"kit","Commission a portable workbench");
            Choice("study","Teach a repair class","Three timber improve Industry standing by three.",1,0,
                ()=>{Use(Resource.Wood,3);MandateRelation(s,7,3);},Charter==0||!Have(Resource.Wood,3)?"Need a portable bench and three timber.":null);
            foreach(var site in Sites().Where(x=>x.Kind!=B.Road&&x.Health<sim.MaxStructureHealth(x)&&x.Improvement==null).Take(10))
                Stage(site,"Begin a two-day parts order.",!Have(Resource.Wood,2,site)?"Needs two timber near the customer.":null);
        }
    }
}

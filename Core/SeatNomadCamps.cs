using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;
public sealed partial class Simulation
{
    private sealed partial class TransitOffice
    {
        void PolarCamp()
        {
            int burn=sim.CurrentSeason==Season.Winter?3:sim.CurrentSeason==Season.Autumn?2:1;
            if(b==null)
            {
                if(!Active)return;
                bool cold=R("fuel")<burn;
                Set("fuel",Math.Max(0,R("fuel")-burn));
                TravelDay("reports","Field observations were returned from the research camp.","An exposed camp ran short of fuel, supplies or time.",
                    _=>R("rest")>=3&&SecureMeals?true:null,cold);return;
            }
            CampBoard("Arctic research camps",$"Fuel {R("fuel")}/24 · current burn {burn} per day · reports {R("reports")}\nEquip a temporary camp beyond the capital. Keep it supplied for three days on site. Autumn consumes twice the fuel of summer and winter three times.",
                "Polar research institute",R("reports")>=3,"research","Commission field tents");
            Choice("heat","Pack heating supplies","Use three timber to add nine fuel. Camps can carry twenty-four.",0,R("fuel")<burn*4?15:0,
                ()=>{Use(Resource.Wood,3);Set("fuel",Math.Min(24,R("fuel")+9));},Charter==0||R("fuel")>=24||!Have(Resource.Wood,3)?"Requires a camp charter, space and timber.":null);
            foreach(var site in Sites().Where(x=>x.Kind is B.School or B.ResearchInstitute or B.Warehouse or B.House).Take(10))
                Stage(site,"Three observation days required.",R("fuel")<burn||site.Position.DistanceTo(n.Capital)<14||site.Id==R("camp")?
                    "Bring fuel and choose a new outpost at least fourteen metres from the capital.":null,sim.CurrentSeason==Season.Winter?4:2,8);
        }

        void Desert()
        {
            int capacity=6+era+R("wells")*2;
            int burn=sim.CurrentSeason==Season.Summer?2:1;
            if(b==null)
            {
                if(!Active)return;
                bool dry=R("water")<burn;Set("water",Math.Max(0,R("water")-burn));
                TravelDay("crossings","The caravan reached a trading destination.","Water ran out or the trade stop closed.",place=>{
                    sim.EarnMarketIncome(n,Math.Min(5,2+R("water")/3));Set("water",Math.Min(capacity,R("water")+2));
                    if(place.Kind==B.Marketplace)Add("markets");return true;
                },dry);return;
            }
            CampBoard("Water and crossing schedule",$"Water {R("water")}/{capacity} · daily use {burn} · markets {R("markets")}\nSummer doubles consumption. Load only enough water for the route. Long journeys leave a smaller margin for sale. Each trading post provides two water on arrival.",
                "Caravan crossroads",R("crossings")>=4&&R("markets")>0,"water","Purchase waterskins",3,()=>Set("water",capacity));
            Choice("expand","Fit larger containers","Use three timber to increase capacity by two, up to twice.",0,R("wells")==0?5:0,
                ()=>{Use(Resource.Wood,3);Add("wells");},Active||Charter==0||R("wells")>=2||!Have(Resource.Wood,3)?"Needs a stationary caravan, timber and space.":null);
            Choice("refill","Refill at the depot","Fill the caravan to capacity before departure.",1,R("water")<burn*3?14:0,
                ()=>Set("water",capacity),Active||Charter==0||R("water")>=capacity?"Refill between trips.":null);
            foreach(var place in Sites().Where(x=>x.Kind is B.TownHall or B.Marketplace or B.Warehouse or B.FreightStation).Take(10))
                Stage(place,"Water is spent each travelling day.",place.Id==R("camp")||R("water")<burn?"Choose another stop and refill if needed.":null,
                    priority:place.Kind==B.Marketplace?12:9);
        }

        void Frontier()
        {
            int focus=R("focus"),distance=R("reach");
            if(b==null)
            {
                TravelDay("districts","The frontier survey moved development to an outer district.","The field survey lost access to the outpost.",place=>{
                    if(!SecureMeals)return null;
                    var region=sim.SettlementOf(place);
                    if(region!=null&&!region.Capital)
                    {
                        MandateLoyalty(region,4);
                        sim.SetLocalPriority(n.Id,region.Id,focus==1?LocalPriority.Food:LocalPriority.PublicWorks);
                    }
                    Set("reach",(int)place.Position.DistanceTo(n.Capital));Set("frontier",place.Settlement);return true;
                });return;
            }
            CampBoard("Expanding settlement frontier",$"Survey radius {distance} m · target {(focus==1?"food":"public works")} · latest district #{R("frontier")}\nMove beyond the previous survey radius. An active noncapital governor receives the selected priority where permitted. Chartered food protections remain in effect.",
                "Three frontiers",R("districts")>=3,"survey","Commission frontier surveys",3,()=>Set("focus",1));
            Choice("priority","Switch development priority","Alternate between harvests and construction. Affects the national programme and the next surveyed governor.",0,
                !SecureMeals&&focus!=1?14:0,()=>Set("focus",3-focus),Charter==0||Active?"Change priorities between surveys.":null);
            foreach(var site in Sites().Where(x=>x.Kind is B.TownHall or B.House or B.Farm or B.Warehouse or B.CivicOffice)
                .OrderBy(x=>x.Position.DistanceTo(n.Capital)).Where(x=>x.Position.DistanceTo(n.Capital)>distance+5).Take(8))
                Stage(site,$"Extend the frontier to {(int)site.Position.DistanceTo(n.Capital)} metres.",provisions:2);
        }

        void Institutions()
        {
            if(b==null)
            {
                if(R("service")>0){if(Site("camp")==null){Set("service",0);Risk(6);}else Add("service",-1);}
                TravelDay("moves","The travelling office is open at its new seasonal camp.","The packed institution did not arrive.",place=>{
                    Set("service",6+era);Set("season",SeasonCode);Set("office",R("plan"));return true;
                });return;
            }
            string[] names=["Closed","Clinic","Archive"];
            CampBoard("Portable administration",$"Current {names[R("office")]} · service days {R("service")} · next {names[R("plan")]}\nMove a clinic for recovery or an archive for research. Packing ends the old service. Transfer once per season. Losing the host building closes the office.",
                "Seasonal services",R("moves")>=4,"pack","Commission a travelling office",3,()=>Set("plan",1));
            Choice("change","Change the next service","Alternate the next administration between clinic and archive without interrupting the current one.",0,0,
                ()=>Set("plan",3-R("plan")),Active||Charter==0?"Await the travelling office.":null);
            foreach(var site in Sites().Where(x=>x.Kind is B.TownHall or B.MeetingHouse or B.School or B.CivicOffice).Take(10))
                Stage(site,"Pack the office and reopen it for "+(6+era)+" days.",site.Id==R("camp")||SeasonCode==R("season")?
                    "Requires a different camp in a new season.":null,2,depart:()=>Set("service",0));
        }

        void Oasis()
        {
            var steward=Person("steward");
            if(b==null)
            {
                if(R("access")>0)
                {
                    if(Site("camp")==null||steward==null||steward.Happiness<40){Set("access",0);Risk(6);}
                    else Add("access",-1);
                }
                TravelDay("leases","The host confirmed temporary use rights.","The host or resource site withdrew consent.",place=>{
                    if(steward==null||steward.Happiness<45)return false;
                    if(R("rest")<2)return null;
                    Set("access",4+era);Set("resource",place.Kind is B.Farm or B.TerracedReservoir?1:2);
                    Encourage(steward);return true;
                });return;
            }
            var host=sim.Trials(n).Where(c=>MandateCivilian(c)&&c.Happiness>=45&&c.Hunger<20).MaxBy(c=>c.Happiness);
            CampBoard("Temporary access agreements",$"Steward {steward?.PersonalName??"vacant"} · access days {R("access")} · rights {(R("resource")==1?"food":"storage")}\nAn independent resident acts as host. Secure two days of consent for a temporary food or storage lease. An unhappy host can withdraw access. No property changes ownership.",
                "Oasis network",R("leases")>=4,"council","Charter an access council");
            Choice("nominate","Nominate "+host?.PersonalName,"Appoint a consenting steward to negotiate the next lease.",0,
                steward==null||steward.Happiness<45?14:0,()=>Set("steward",host!.Id),
                Active||R("access")>0||Charter==0||host==null||steward==host?"A different host or an expired agreement is required.":null);
            foreach(var place in Sites().Where(x=>x.Kind is B.Farm or B.Pasture or B.Warehouse or B.TerracedReservoir).Take(8))
            {
                var delegateCandidate=Volunteers().FirstOrDefault(c=>c!=steward);
                Stage(place,"Send a delegate to secure temporary use.",steward==null||R("access")>0||delegateCandidate==null||steward.Happiness<45?
                    "Requires a consenting host, separate delegate and no existing lease.":null,2,traveller:delegateCandidate);
            }
        }

        void Steppe()
        {
            bool Mounts(Building? pen)=>pen!=null&&(!sim.HasFood||sim.Food.Herds.TryGetValue(pen.Id,out var herd)&&
                herd.Species==StockKind.Horses&&herd.Adults>=2&&herd.Pasture>=.3f&&herd.Health>=.6f);
            if(b==null)
            {
                TravelDay("assemblies","Both households attended a seasonal assembly.","The riders or their grazing lands were unavailable.",place=>{
                    if(!Mounts(place))return false;
                    if(sim.HasFood)sim.Food.Herds[place.Id].Pasture-=.1f;
                    Set("season",SeasonCode);Set("family",Person("carrier")!.Household);Set("other",Person("rider")!.Household);
                    if(sim.SettlementOf(place) is {} district)MandateLoyalty(district,3);
                    return true;
                });return;
            }
            var household=Volunteers().FirstOrDefault();
            var second=Volunteers().FirstOrDefault(c=>c!=household&&(c.Household==0||c.Household!=household?.Household));
            CampBoard("Seasonal mounted assembly",$"Households {R("family")} and {R("other")} · assemblies {R("assemblies")}\nTwo volunteers from distinct households assemble at a different pasture each season. With husbandry, require two healthy adult horses and 30% grazing condition. The assembly consumes ten pasture points.",
                "Households united",R("assemblies")>=3,"saddle","Open a mounting roster");
            Choice("fodder","Rest the grazing ground","Use two surplus food to restore 20% of the previous pasture.",0,4,()=>{
                Use(Resource.Food,2);var herd=sim.Food.Herds[R("camp")];herd.Pasture=Math.Min(1,herd.Pasture+.2f);
            },!sim.HasFood||!sim.Food.Herds.TryGetValue(R("camp"),out var old)||old.Nation!=n.Id||old.Pasture>=1||!Spare(2,n.Capital)?"Needs a stocked, grazed pasture and fodder.":null);
            foreach(var pen in Sites().Where(x=>x.Kind==B.Pasture).Take(10))
                Stage(pen,"Assemble two households and rotate grazing.",second==null||SeasonCode==R("season")||pen.Id==R("camp")||!Mounts(pen)?
                    "Needs a new season, available riders and fresh grazing.":null,3,pair:true,traveller:household,companion:second);
        }
    }
}

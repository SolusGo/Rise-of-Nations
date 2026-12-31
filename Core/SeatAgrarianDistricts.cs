using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class Stewardship
    {
        void Union()
        {
            var town=Town();
            if(b==null)
            {
                if(R("due")==0)return;
                var a=Worker("planter");var h=Worker("helper");
                if(Production>=2&&town!=null&&a!=null&&h!=null&&a.Fatigue<70&&h.Fatigue<70&&Meals)Add("days");
                if(!Due)return;
                bool kept=R("days")>=3&&town!=null&&a!=null&&h!=null;
                if(kept){Thank(a);Thank(h);MandateLoyalty(town!,4);}
                Outcome(kept,"Labour exchange","Both households shared a harvest. Loyalty +4.","Three productive days or both volunteers were missing.","harvests");
                return;
            }
            var workers=Willing().OrderBy(c=>town==null?0:c.Position.DistanceTo(town.Center)).Take(2).ToArray();
            Show("Planting congress",$"{town?.Name??"Choose a district"} · planting days {R("days")}/3 · due {R("due")} · labour exchanges {R("harvests")}\nTwo consenting residents coordinate planting and harvest. Reach two food output on three days. Either volunteer can withdraw. Fatigue of 70 interrupts work.",
                "United harvest",R("harvests")>=4,"A planting agreement broke down. Convene a mediation.");
            AgrarianTowns("region","Invite the nearest willing planters to this regional agreement.",_=>Set("days",0));
            Choice("accord","Agree on shared labour",$"Appoint {string.Join(" and ",workers.Select(c=>c.PersonalName))} for {5+era} days. Increase harvest efficiency by 12%.",3,
                Production>=2?12:0,()=>{Set("relieved",0);Set("planter",workers[0].Id);Set("helper",workers[1].Id);Set("days",0);Set("due",Day+5+era);},
                town==null||workers.Length<2||R("due")>0?"Requires a district and two willing adults outside an agreement.":null);
            Choice("mediate","Mediate a labour dispute","End the current commitment and clear six pressure at two trust cost.",0,Crisis?16:0,
                ()=>{Set("due",0);Risk(-6);Report("Arbitration","The agreement was released.",-2);},R("due")==0&&!Crisis?"No dispute.":null);
        }

        void Orchard()
        {
            var grove=Site("grove");
            var keeper=Worker("keeper");
            var heir=Worker("heir");
            if(b==null)
            {
                if(R("grove")==0)return;
                if(grove==null||keeper==null||heir==null||heir.Id!=R("pruner"))Set("supports",0);
                if(grove==null){Set("grove",0);Risk(6);Report("Orchard loss","The orchard site was lost.",-3);return;}
                if(keeper==null&&heir!=null){Set("keeper",heir.Id);Set("heir",0);Add("successions");keeper=heir;Report("Orchard succession",heir.PersonalName+" inherited the nursery.",2);}
                if(keeper==null||!Meals){Risk(2);return;}
                Add("age");
                if(R("age")<24||SeasonNow!=Season.Autumn||Day< R("next"))return;
                int size=4+era+(heir!=null?2:0)+(R("supports")>0?1+era:0);
                if(Grow(grove,FoodKind.Fruits,size))
                {if(R("supports")>0){Add("supports",-1);Add("trained");}Set("next",Day+24);Add("vintages");Risk(-3);Thank(keeper);Report("Orchard harvest",$"{size} fruit entered storage.",2);}
                else Risk(1);
                return;
            }
            var people=Willing().OrderByDescending(c=>c.Age).ToArray();
            var junior=people.LastOrDefault(c=>c.Id!=R("keeper"));
            Show("Succession nursery",$"Orchard #{R("grove")} · {R("age")} days · keeper {keeper?.PersonalName??"vacant"} · heir {heir?.PersonalName??"vacant"} · yields {R("vintages")}\nTend the grove a full 24-day year before the first autumn harvest. A successor protects continuity and adds two fruit.",
                "Generational orchard",R("vintages")>=2&&R("successions")>0,"The grove needs a keeper or storage. Renew the stewardship.");
            foreach(var site in Sites().Where(x=>x.Kind is B.TownHall or B.Farm or B.Farmhouse).Take(8))
                Choice("plant"+site.Id,"Plant by "+site.Kind+" #"+site.Id,"Consume eight local timber. Appoint the eldest willing keeper.",0,10,
                    ()=>{Pay(Resource.Wood,8,site);Set("grove",site.Id);Set("supports",0);Set("keeper",people[0].Id);Set("age",0);Set("next",0);Set("heir",0);},
                    grove!=null||people.Length==0||!Has(Resource.Wood,8,site)?"Needs a vacant nursery, a keeper and eight nearby timber.":null);
            Choice("graft","Graft succession stock","Appoint "+junior?.PersonalName+" as successor, or as keeper if vacant. Clear eight pressure.",4,Crisis||heir==null?14:0,
                ()=>{Set("supports",0);if(keeper==null&&junior!.Id==R("heir"))Set("heir",0);Set(keeper==null?"keeper":"heir",junior!.Id);Risk(-8);},grove==null||junior==null||heir!=null&&keeper!=null&&!Crisis?"No vacancy or successor.":null);
            Choice("pass","Hand over the grove","Let the trained heir succeed now. Maturity is retained.",0,keeper?.Age>60?11:0,
                ()=>{Set("supports",0);Set("keeper",heir!.Id);Set("heir",0);Add("successions");},grove==null||heir==null?"Name an heir first.":null);
        }

        void Commune()
        {
            var steward=Worker("keeper");var store=Site("depot");
            float Stocked(Building site)=>sim.HasLocalInventories?sim.FactoryStock(site,Resource.Food):n.Amount(Resource.Food);
            if(b==null)
            {
                if(R("due")==0)return;
                if(steward!=null&&store!=null&&Production>0&&Meals&&Stocked(store)>R("base"))Move("round",1,6);
                if(!Due)return;
                bool success=R("round")>=2&&steward!=null&&store!=null;
                if(success)Thank(steward,5);
                Outcome(success,"Communal granary","The reserve grew under shared custody.","Storage or the volunteer rota failed.","rounds");
                return;
            }
            var candidate=Willing().FirstOrDefault(c=>c.Id!=R("keeper"));
            Show("Shared field granary",$"Store #{R("depot")} · keeper {steward?.PersonalName??"vacant"} · qualifying days {R("round")}/2 · final day {R("due")}\nRotate keepers. Raise stock above its starting level on two production days. Each successful round grants 3% storage up to 12%.",
                "Common abundance",R("rounds")>=4,"The store fell short. Release the rota and invite a new keeper.");
            foreach(var site in Sites().Where(x=>sim.DepotCapacity(x,Resource.Food)>0).Take(10))
                Choice("granary"+site.Id,"Pool at "+site.Kind+" #"+site.Id,"Measure deliveries at this store. National campaigns use common stores.",0,store==null?9:0,
                    ()=>Set("depot",site.Id),R("due")!=0||site==store?"Cannot change the active store.":null);
            Choice("rota","Schedule "+candidate?.PersonalName,$"Appoint a different keeper for {4+era} days. Meals must remain reliable.",3,Production>0?11:0,
                ()=>{Set("base",(int)Math.Ceiling(Stocked(store!)));Set("keeper",candidate!.Id);Set("due",Day+4+era);Set("round",0);},
                store==null||candidate==null||R("due")>0?"Needs a designated store and willing replacement.":null);
            Choice("release","Release storage duties","Stand down the rota. Clear six pressure and lose two trust.",0,Crisis?16:0,
                ()=>{Set("due",0);Risk(-6);Report("Granary review","The rota stood down.",-2);},!Crisis&&R("due")==0?"No rota or emergency.":null);
        }

        void Pastoral()
        {
            var pen=Site("pen");
            if(b==null)
            {
                if(pen==null&&R("pen")>0){Set("travel",0);Set("pen",0);Risk(6);return;}
                if(R("pen")==0)return;
                if(R("travel")>0)
                {
                    if(sim.HasFood&&sim.Food.Drives.Any(d=>d.Origin==R("pen")))return;
                    var next=Site("travel");
                    bool arrived=next!=null&&(!sim.HasFood||Stock(next)?.Count>R("base"));
                    Set("travel",0);
                    if(arrived){Set("pen",next!.Id);Set("season",SeasonIndex);Risk(-5);Add("moves");Report("Grazing transfer","The herd reached its seasonal pasture.",2);}
                    else Risk(6);
                    return;
                }
                if(SeasonIndex>R("season")||Stock(pen)?.Pasture<.25f)Risk(2);
                return;
            }
            var pens=Sites().Where(x=>x.Kind==B.Pasture).Take(10).ToArray();
            Show("Seasonal grazing rights",$"Current pen #{R("pen")} · transfer #{R("travel")} · moves {R("moves")} · last rotation {R("season")}\nMove once per season. Husbandry campaigns use a physical stock drive between compatible pens, protecting breeding pairs. Classic campaigns rotate pasture access.",
                "The long drove",R("moves")>=4,"Overgrazing. Rest the pen or move stock.");
            Choice("permit","Grant grazing rights",$"Open access for {4+era} seasonal changes. Clear six pressure.",3,R("expires")<=SeasonIndex||Crisis?14:0,
                ()=>{Set("expires",SeasonIndex+4+era);Risk(-6);},R("expires")>SeasonIndex&&!Crisis?"Permit active.":null);
            foreach(var next in pens)
            {
                var from=Stock(pen);var to=Stock(next);
                bool compatible=!sim.HasFood||from!=null&&to!=null&&from.Species==to.Species&&from.Adults>Math.Max(2,from.Protected)&&to.Count<to.Housing;
                Choice("pen"+next.Id,(pen==null?"Nominate":"Move to")+" pasture #"+next.Id,"Nominate the first pasture or transfer one adult. Unreachable routes keep the herd at origin.",0,
                    pen==null||SeasonIndex>R("season")?11:0,()=>{
                        if(pen==null){Set("pen",next.Id);Set("season",SeasonIndex);return;}
                        if(sim.HasFood&&!sim.TradeStock(n.Id,n.Id,pen.Id,next.Id,1,0)){Report("Drive blocked","No compatible route or receiving stall.");return;}
                        Set("travel",next.Id);Set("base",to?.Count??0);
                    },R("expires")<=SeasonIndex||next==pen||R("travel")>0||pen!=null&&(!compatible||SeasonIndex<=R("season"))?
                        "Requires current rights, a new season and a compatible pen.":null);
            }
            Choice("rest","Buy winter fodder","Consume two spare food. Recover 20% pasture condition and clear six pressure.",0,Crisis?15:0,
                ()=>{Pay(Resource.Food,2,pen);if(Stock(pen) is {} h)h.Pasture=Math.Min(1,h.Pasture+.2f);Risk(-6);Set("season",SeasonIndex);},
                pen==null||R("travel")>0||!Surplus(2,4,pen)?"Requires a stationary herd and surplus food.":null);
            Choice("lapse","Relinquish grazing rights","Allow the pasture to rest. No animals are removed.",0,0,
                ()=>{Set("pen",0);Set("expires",0);},R("expires")==0||R("travel")>0?"No available permit.":null);
        }

        void Grain()
        {
            int floor=s.Read("floor",5);
            float reserve=floor*sim.Rules.Meal*Math.Max(1,s.Census.Adults);
            if(b==null)
            {
                if(R("policy")>0&&(!Meals||n.Amount(Resource.Food)<reserve))Risk(2);
                if(R("due")==0)return;
                var agreement=sim.State.Treaties.Values.FirstOrDefault(t=>t.Proposer==R("partner")-1&&t.Receiver==n.Id&&
                    t.Kind==TreatyKind.GrainSupply&&t.LastDeliveryDay>=R("start")&&t.GrainDelivered>0);
                bool ok=agreement!=null&&Meals&&n.Amount(Resource.Food)>=reserve;
                if(ok||Due)Outcome(ok,"Grain agreement","A grain shipment cleared with the reserve intact.","No qualifying delivery before expiry.","shipments");
                return;
            }
            Show("Grain guarantee",$"Protected target {floor} days · {reserve:0.#} food · stock {n.Amount(Resource.Food):0.#} · partner #{R("partner")-1} · due {R("due")}\nUse a Grain Supply agreement to deliver abroad while keeping domestic stock above target. With food logistics, adopting a target sets protected trade and emergency days.",
                "Breadbasket",R("shipments")>=3,"A shortage or missed shipment. Suspend commitments.");
            foreach(int days in new[]{5,10,15})
                Choice("floor"+days,"Protect "+days+" days","Set a domestic reserve target. With food logistics, trade only above this level.",0,days==5&&R("policy")==0?10:0,()=>{
                    Set("floor",days);Set("policy",1);
                    if(sim.HasFood){var policy=sim.FoodPlan(n.Id);policy.ReserveDays=days;policy.EmergencyDays=Math.Min(5,days);policy.Trade=FoodTrade.Protect;}
                },R("due")!=0||R("policy")>0&&days==floor?"Active commitment or current target.":null);
            foreach(var host in sim.State.Nations.Where(x=>x.Id!=n.Id&&x.AbsorbedBy==null&&sim.KnowsNation(n.Id,x.Id)))
            {
                string key=host==sim.State.Nations.FirstOrDefault(x=>x.Id!=n.Id&&x.AbsorbedBy==null&&sim.KnowsNation(n.Id,x.Id))?"embassy":"negotiation"+host.Id;
                bool trading=sim.State.Treaties.Values.Any(t=>t.Receiver==n.Id&&t.Proposer==host.Id&&t.Ended==null&&t.Kind==TreatyKind.GrainSupply);
                Choice(key,"Guarantee exports to "+host.Name,$"Record the next grain shipment during {7+era} days. The agreement itself requires diplomacy.",4,trading?11:0,
                    ()=>{Set("extension",0);Set("partner",host.Id+1);Set("start",Day+1);Set("due",Day+7+era);},
                    R("due")!=0||R("policy")==0||!Meals||n.Amount(Resource.Food)<reserve+3?"Set a sustainable reserve and finish the previous commitment.":null);
            }
            Choice("suspend","Suspend the guarantee","Withdraw the domestic guarantee for two trust. Clear six pressure. Existing treaties remain binding.",0,Crisis?15:0,
                ()=>{Set("due",0);Risk(-6);Report("Grain review","Guarantee suspended.",-2);},!Crisis&&R("due")==0?"No pressure or commitment.":null);
        }
    }
}

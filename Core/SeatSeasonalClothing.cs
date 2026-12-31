using B=Sovereign.Core.BuildingKind;
using Rsrc=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed record CollectionInspection(string Design,int Rack,int Price,float Cloth,string Customer,
    int LastDay,string Next,int OpeningDay,string SoldIn);

public sealed partial class Simulation
{
    public CollectionInspection? InspectCollection(int nation)
    {
        var n=State.Nations[nation];
        return n.Seat.Number==193 ? new Enterprise(this,n,null).InspectCollection() : null;
    }

    private sealed partial class Enterprise
    {
        // A sale and a donation both satisfy a real resident's clothing need.
        private Citizen? GarmentBuyer(int price)=>Customers().Where(c=>c.Id!=R("previousBuyer") && sim.CareResident(n,c.Id)!=null &&
            Nearby(c,n.Capital) && c.Wealth>=price+1 && (c.LastClothedDay==0 || Day-c.LastClothedDay>=5))
            .OrderBy(c=>c.LastClothedDay).ThenByDescending(c=>c.Wealth).ThenBy(c=>c.Id).FirstOrDefault();

        private float ClothAvailable()=>sim.HasLocalInventories ?
            sim.AvailableNearby(n.Id,Rsrc.Textiles,n.Capital) : n.Amount(Rsrc.Textiles);

        public CollectionInspection InspectCollection()
        {
            int price=s.Read("ask",2),mask=R("seasons");
            return new(R("pattern")==0?"No design":((Season)(R("pattern")-1)).ToString(),R("rack"),price,
                ClothAvailable(),GarmentBuyer(price)?.PersonalName??"No eligible buyer",Day+sim.DaysToNextSeason-1,
                R("preview")==0?"None":((Season)(R("preview")-1)).ToString(),R("unveil"),
                mask==0?"None":string.Join(", ",Enum.GetValues<Season>().Where(season=>(mask&(1<<(int)season))!=0)));
        }

        private void ReviewCollection()
        {
            // Cloth was cut when the order was placed. Never debit again at
            // dawn, and never relabel old stock as a sale for the new season.
            int due=R("unveil"),rack=R("rack");
            if(due>0 && due<=Day)
            {
                if(rack>0){Add("unsold",rack);Risk(2*rack);}
                int design=R("preview");
                Set("pattern",design);Set("rack",2);Set("ask",2);
                Set("preview",0);Set("unveil",0);Add("launches");
                Report("Collection opened",$"{(Season)(design-1)} · two garments unpacked. {rack} old garments written off.",0);
            }
            if(R("rack")>0 && R("pattern")!=1+(int)sim.CurrentSeason)
            {Move("rack",-1);Risk(2);Add("unsold");}
        }

        // Follow the existing hand-loom recipe (two wood per textile).
        // Output must fit in a real store, where ordinary freight, retail
        // and construction can draw on it before the next decision.
        private void HandLoom(float cloth,bool needed)
        {
            var wood=new Dictionary<Rsrc,float>{{Rsrc.Wood,4}};
            var room=Sites().FirstOrDefault(x=>(x.Kind is B.TownHall or B.Marketplace) &&
                x.Position.DistanceTo(n.Capital)<=20 && sim.FactoryFreeSpace(x,Rsrc.Textiles)>=2 &&
                (!sim.HasLocalInventories || sim.StoreReachable(n.Id,n.Capital,sim.BuildingEntrance(x),LocalReach)));
            var weaver=room==null?null:Representative(room.Position);
            bool surplus=n.Amount(Rsrc.Wood)>=4+sim.Rules.Buildings[B.House].Cost.GetValueOrDefault(Rsrc.Wood);
            Offer("weave","Hand loom · "+(weaver?.PersonalName??"local weaver"),
                "Weave four nearby wood into two textiles"+(room==null?".":$" at {sim.Rules.Buildings[room.Kind].Name} #{room.Id}.")+
                " Cut them in a later decision. Other users can take the cloth first.",0,
                needed && surplus && n.MealCoverage>=.98f?10:0,()=>{
                    Pay(wood,room!.Position);
                    if(sim.HasLocalInventories)
                    {
                        room.Inventory??=new float[Nation.ResourceCount];
                        room.Inventory[(int)Rsrc.Textiles]+=2;
                        n.Stock[(int)Rsrc.Textiles]+=2;n.ProducedToday[(int)Rsrc.Textiles]+=2;
                    }
                    else n.Store(Rsrc.Textiles,2,sim.Storage(n.Id,Rsrc.Textiles));
                    Add("woven",2);Set("weaver",weaver!.Id);
                },R("pattern")==0?"Choose a pattern first.":cloth>=2?"Use the available textiles first.":
                room==null?"Make room for two textiles in a reachable town hall or market.":
                weaver==null?"Needs a willing resident near the loom.":!Stock(wood,room.Position)?"Needs four local wood.":null);
        }

        // One textile supplies patch material for a small fitting session.
        // This service satisfies a clothing need but does not sell a new design.
        private void RepairClothing(float cloth,int rack,bool packed)
        {
            if(R("pattern")==0)return;
            int count=R("mended"),income=R("repairFees");
            var tailor=Representative(n.Capital);
            var clients=Customers().Where(c=>c.Id!=tailor?.Id && c.Id!=R("previousBuyer") &&
                Nearby(c,n.Capital) && c.Wealth>=4 && (c.LastClothedDay==0 || Day-c.LastClothedDay>=5) &&
                sim.CareResident(n,c.Id)!=null).OrderByDescending(c=>c.Wealth).ThenBy(c=>c.Id).Take(4).ToArray();
            var scraps=new Dictionary<Rsrc,float>{{Rsrc.Textiles,1}};
            // Let the delegate use surplus fabric between designs. Protect
            // the next pair and leave the last three days for a launch.
            bool spare=cloth>=3 && sim.DaysToNextSeason>3 && R("pattern")!=1+(int)sim.CurrentSeason;
            b!.Describe(b.Title,b.Briefing+$"\nMended {count} · service fees {income} gold");
            Offer("mend","Mend work clothes · "+(tailor?.PersonalName??"tailor needed"),
                $"Use one local textile for {clients.Length} fittings. Each client pays two gold, keeps two or more and waits five days for another outfit. Repairs earn no season credit.",
                0,spare && n.MissedPay is {Count:>0} && clients.Length>=2 && !packed && rack==0 && n.MealCoverage>=.99f?12:0,()=>{
                    Pay(scraps);
                    foreach(var c in clients){Sale(c,2,2);c.LastClothedDay=Day;}
                    Add("mended",clients.Length);Add("repairFees",clients.Length*2);Add("fittings");
                    Set("tailor",tailor!.Id);
                },tailor==null?"Needs a willing tailor near the capital.":clients.Length==0?"No nearby clients due clothing with four gold.":
                    cloth<1 || !Stock(scraps)?"Supply a local textile for patches.":null);
        }

        private void Clothing()
        {
            int current=1+(int)sim.CurrentSeason,next=current%4+1,left=sim.DaysToNextSeason;
            int pattern=R("pattern"),rack=R("rack"),price=s.Read("ask",2),due=R("unveil");
            var bill=new Dictionary<Rsrc,float>{{Rsrc.Textiles,2}};
            bool fashionable=pattern==current,packed=due!=0;
            var buyer=GarmentBuyer(price);
            float cloth=ClothAvailable();
            string launch=packed?$"Two packed for {(Season)(R("preview")-1)} · day {due}. Clear the rack first.":
                $"Season ends on day {Day+left-1}. Pack the next pair in the last three days.";
            Show("Seasonal collection",$"{sim.CurrentSeason} · {(pattern==0?"no pattern":((Season)(pattern-1)).ToString())} · rack {rack}/12 · {price} gold · sold {R("sold")}\nLocal textiles {cloth:0.#} · written off {R("unsold")} · {launch}",
                "Four seasons in fashion",R("seasons")==15,"Old stock damaged confidence. Retire the collection or distribute garments.");
            foreach(int season in new[]{1,2,3,4})
                Offer(season==current?"pattern":"season"+season,"Design · "+(Season)(season-1),
                    "Replace the pattern on an empty rack. In-season sales give four happiness and count toward the four-season award.",4,
                    season==current && (pattern==0 || left>=3)?7:0,()=>{Set("pattern",season);Set("ask",2);},
                    packed?"The next design is already packed.":rack>0 || pattern==season?"Finish the current collection first.":null);

            bool prepare=!packed && pattern!=0 && left<=3 && rack<=10;
            bool cut=fashionable && buyer!=null && rack==0 && left>=3;
            RepairClothing(cloth,rack,packed);
            HandLoom(cloth,!packed && pattern!=0 && rack==0 && (left<=3 || buyer!=null));
            Offer("sew","Cut a pair of garments","Use two nearby textiles. An older design loses a garment each dawn out of season.",0,cut?11:0,
                ()=>{Pay(bill);Move("rack",2);Add("cut",2);},packed?"Wait for the packed collection to open.":
                pattern==0 || rack>10 || !Stock(bill)?"Needs a design, two local textiles and rack space.":null);
            Offer("preview","Pack the "+(Season)(next-1)+" launch",
                $"Pay for the design and cut two local textiles now. Open on day {Day+left} at two gold. Each old piece left on the rack then is lost and adds two risk.",3,
                prepare && rack<left && (left<3 || !cut)?12:0,()=>{
                    Pay(bill);Set("preview",next);Set("unveil",Day+left);Add("cut",2);Add("packed");
                },packed?"A collection is already packed.":pattern==0?"Choose a design first.":left>3?"Open during the last three days of the season.":
                rack>10?"Leave two spaces for the launch.":!Stock(bill)?"Needs two local textiles.":null);
            Offer("sell","Offer to "+(buyer?.PersonalName??"a resident"),$"Sell one garment for {price} gold. Buyers keep one gold and wait five days between outfits.",0,13,()=>{
                Sale(buyer!,price,fashionable?4:1);buyer!.LastClothedDay=Day;
                Move("rack",-1);Add("sold");Add("receipts",price);Risk(-1);
                if(fashionable)Set("seasons",R("seasons")|(1<<(current-1)));
            },buyer==null || rack==0?"Needs a garment and a different nearby buyer due an outfit who can afford the price.":null);
            Offer("price","Reprice the collection",$"Change the ticket price to {(price>=2?1:2+era/2)} gold.",0,
                buyer==null && price>1 && rack>0 && left>1 && GarmentBuyer(1)!=null?10:0,
                ()=>Set("ask",price>=2?1:2+era/2));
            Offer("clear","Retire the collection","Discard the rack, lose two trust and clear eight risk. Packed garments are safe.",0,R("risk")>=6?15:0,
                ()=>{Add("discarded",rack);Set("rack",0);Set("pattern",0);Risk(-8);Trust(-2);},rack==0 && R("risk")==0?"No stock or complaints.":null);
        }
    }
}

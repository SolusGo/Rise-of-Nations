using B=Sovereign.Core.BuildingKind;
using Rsrc=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void CheckCollections(Balance rules)
    {
        static void Refuse(RuralTrial test,string order)
        {
            string original=test.Sim.Save();
            test.Need(test.Sim.DecideSeat(0,order)!=null && test.Sim.Save()==original,"Failed "+order+" changed the world.");
        }
        RuralTrial Start(int age,bool local)
        {
            var g=new RuralTrial(RuralStart(rules,193,local:local,age:age));
            foreach(var person in g.Sim.Trials(g.N))
            {
                person.Happiness=80;person.Wealth=20;person.LastClothedDay=0;
            }
            return g;
        }
        foreach(int age in new[]{1,5,8,11,14,0})
        {
            bool local=age is 1 or 8 or 14;
            var g=Start(age,local);
            var hall=g.Sim.State.Buildings.Values.First(x=>x.Nation==0 && x.Kind==B.TownHall);
            g.N.Stock[(int)Rsrc.Textiles]=0;
            if(local)hall.Inventory![(int)Rsrc.Textiles]=0;
            Refuse(g,"weave");g.Act("pattern");g.Next();Refuse(g,"sew");Refuse(g,"preview");
            float wood=g.N.Amount(Rsrc.Wood);
            g.Act("weave");
            g.Need(Math.Abs(g.N.Amount(Rsrc.Wood)+4-wood)<.001 && g.N.Amount(Rsrc.Textiles)==2 &&
                (!local || g.Sim.LocalStock(hall,Rsrc.Textiles)==2),"Missing loom debit or physical cloth.");
            g.Next();Refuse(g,"weave");g.Act("sew");g.Next();
            g.Need(g.N.Amount(Rsrc.Textiles)==0 && g.R("rack")==2,"Cut stock did not balance.");
            double cash=g.N.Treasury;g.Act("sell");
            int first=g.R("previousBuyer");
            g.Need(g.N.Treasury==cash+2 && g.Sim.State.Citizens[first].Wealth==18 &&
                g.Sim.State.Citizens[first].LastClothedDay==g.Sim.Day && g.R("seasons")==1,"Wrong customer or medal.");
            g.Next();g.Act("weave");g.Next();
            int deadline=g.Sim.Day;
            g.Need(g.Sim.DaysToNextSeason==1 && g.Sim.NationalBulletins(false).Any(x=>x.Title=="End of season" &&
                x.Deadline==deadline),"Missing last-day reminder.");
            // Close the old rack first in a separate branch. Delegation must
            // place exactly the same launch when there is room on the shelf.
            var empty=Start(age,local);
            empty.Act("pattern");empty.Next();empty.Act("weave");empty.Next(3);
            var auto=new RuralTrial(Load(rules,empty.Sim.Save()));
            empty.Act("preview");
            auto.S.DelegateActions=true;auto.Sim.RunDelegation(auto.N,auto.Sim.SeatOptions(0));auto.S.DelegateActions=false;
            empty.Need(empty.Sim.Save()==auto.Sim.Save(),"Manual and delegated packing differ.");
            empty.Next();Refuse(empty,"preview");Refuse(empty,"sell");Refuse(empty,"sew");Refuse(empty,"wardrobe");
            empty.Next();
            empty.Need(empty.R("rack")==2 && empty.R("pattern")==2 && empty.R("risk")==0,"Empty shop failed to launch.");

            cash=g.N.Treasury;g.Act("preview");Refuse(g,"preview");
            g.Need(g.N.Treasury==cash-3 && g.R("rack")==1 && g.N.Amount(Rsrc.Textiles)==0 &&
                g.Sim.InspectCollection(0) is {Next:"Summer",OpeningDay:7} &&
                g.Sim.NationalBulletins(false).Any(x=>x.Title=="Collection launch" && x.Deadline==deadline),
                "Wrong opening date, fee or packing cost.");
            var copy=new RuralTrial(Load(rules,g.Sim.Save()));
            foreach(var t in new[]{g,copy})
            {
                t.Next();
                t.Need(t.R("pattern")==2 && t.R("rack")==2 && t.R("unsold")==1 && t.R("risk")==2 &&
                    t.R("launches")==1 && t.R("unveil")==0 && t.R("preview")==0 && t.N.Treasury==cash-3 &&
                    t.Sim.NationalBulletins(false).All(x=>x.Title!="Collection launch"),"Stale rack, double fee or missing launch.");
                t.Act("sell");t.Next();
                t.Need(t.R("previousBuyer")!=first && t.R("seasons")==3 && t.R("receipts")==4 &&
                    t.R("rack")==1 && t.R("launches")==1,"Customer cooldown or duplicate launch.");
                t.Act("wardrobe");t.Next();t.Act("weave");t.Next();
                t.Need(t.R("rack")==0 && t.R("relief")==1 && t.R("sold")==2,"Donation counted as a sale.");
                t.Act("preview");t.Next(3);t.Act("sell");t.Next();t.Act("wardrobe");
                t.Next();t.Act("weave");t.Next();t.Act("preview");t.Next(3);t.Act("sell");
                t.Need(t.R("seasons")==15 && t.S.Honours.Count==1 && t.R("sold")==4 && t.R("launches")==3,
                    "Four matching seasons did not earn exactly one honour.");
                t.Next();t.Act("wardrobe");t.Next();t.Act("weave");t.Next();t.Act("preview");t.Next(3);
                t.Need(t.Sim.Date.DayOfYear==1 && t.R("pattern")==1 && t.R("rack")==2 && t.R("launches")==4 &&
                    t.R("cut")==t.R("rack")+t.R("sold")+t.R("relief")+t.R("unsold"),"Winter rollover lost garments.");
            }
            g.Need(g.Sim.Save()==copy.Sim.Save(),"Collection save replay diverged.");
            Console.WriteLine($"Clothing · {age} · {(local?"local":"national")} · manual and automatic launch, four seasons and annual rollover.");
        }
        var broke=Start(0,false);
        broke.Act("pattern");broke.Next();broke.Act("weave");broke.Next();broke.Act("sew");broke.Next();
        foreach(var c in broke.Sim.Trials(broke.N))c.Wealth=2;
        Refuse(broke,"sell");broke.Act("price");broke.Next();broke.Act("sell");
        broke.Need(broke.Sim.State.Citizens[broke.R("previousBuyer")].Wealth==1,"Spent a buyer's last gold.");
        var invalid=Start(0,true);
        var store=invalid.Sim.State.Buildings.Values.First(x=>x.Nation==0 && x.Kind==B.TownHall);
        invalid.Act("pattern");invalid.Next();
        var inv=store.Inventory!;
        float before=inv[(int)Rsrc.Wood];
        inv[(int)Rsrc.Wood]=0;
        Refuse(invalid,"weave");
        inv[(int)Rsrc.Wood]=before;
        invalid.Act("weave");invalid.Next(3);
        float material=inv[(int)Rsrc.Textiles];
        inv[(int)Rsrc.Textiles]=0;
        Refuse(invalid,"preview");
        inv[(int)Rsrc.Textiles]=material;
        invalid.Act("preview");
        foreach(var (key,value) in new[]{("unveil",31),("preview",1),("packed",0),("rack",11),("cut",1),("seasons",15),("ask",0)})
        {
            var damaged=new RuralTrial(Load(rules,invalid.Sim.Save()));
            damaged.S.Set(key,value);
            bool refused=false;
            try{Load(rules,damaged.Sim.Save());}catch(InvalidDataException){refused=true;}
            invalid.Need(refused,"Accepted damaged "+key);
        }
        foreach(bool local in new[]{false,true})
        {
            var work=Start(1,local);Refuse(work,"mend");work.Act("pattern");work.Next();
            var hall=work.Sim.State.Buildings.Values.First(x=>x.Nation==0 && x.Kind==B.TownHall);
            work.N.Stock[(int)Rsrc.Textiles]=0;
            if(local)hall.Inventory![(int)Rsrc.Textiles]=0;
            Refuse(work,"mend");work.Act("weave");work.Next();
            var people=work.Sim.Trials(work.N).ToArray();
            foreach(var c in people)c.Wealth=3;
            Refuse(work,"mend");
            foreach(var c in people)c.Wealth=5;
            var branch=new RuralTrial(Load(rules,work.Sim.Save()));
            double cash=work.N.Treasury;
            work.Act("mend");branch.Act("mend");
            int served=work.R("mended"),fee=work.R("repairFees");
            work.Need(work.Sim.Save()==branch.Sim.Save() && served is >=1 and <=4 && fee==2*served &&
                work.N.Treasury==cash+fee && people.Count(c=>c.Wealth==3 && c.LastClothedDay==work.Sim.Day)==served &&
                people.Single(c=>c.Id==work.R("tailor")).Wealth==5 && work.N.Amount(Rsrc.Textiles)==1 &&
                (!local||work.Sim.LocalStock(hall,Rsrc.Textiles)==1) && work.R("sold")==0 && work.R("seasons")==0,
                "Repairs failed to conserve cloth, wealth, customer eligibility or season credit.");
            branch.S.Set("repairFees",fee+1);
            bool invalidFee=false;
            try{Load(rules,branch.Sim.Save());}catch(InvalidDataException){invalidFee=true;}
            work.Need(invalidFee,"Invented alteration fee accepted.");
        }
        Console.WriteLine("Mending verified local and national fabric, household receipts, the tailor, season credit and paired saves.");
        Console.WriteLine("Seven malformed collections rejected. Missing local inputs, clearance pricing and last gold verified.");
    }
}

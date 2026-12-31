namespace Sovereign.Core;

internal static class SeatVentureChecks
{
    public static void Run(Balance rules)
    {
        Simulation.CheckVentureInstitutions(rules);
        Simulation.BusinessScenarios(rules,215,225);
    }
}

public sealed partial class Simulation
{
    internal static void CheckVentureInstitutions(Balance rules)
    {
        string[] actions=["atelier","prototype","licence","lot","audit","vacancy","contract","tooling","schedule","pitch","acquire"];
        List<Exception> failures=[];
        for(int id=215;id<=225;id++)
        try { CheckVenture(id); }
        catch(Exception failure){failures.Add(new InvalidOperationException($"Government {id} · {failure.Message}",failure));}
        if(failures.Count>0)throw new AggregateException(failures);
        void CheckVenture(int id)
        {
            void Verify(bool ok,string why)
            {
                if(!ok)throw new InvalidOperationException($"{id} · {why}");
            }
            var profiles=rules.Nations.CampaignProfiles(3,42);
            profiles[0]=profiles[0] with {Government=rules.Nations.Governments.Single(p=>p.Value.CatalogueNumber==id).Key,Traits=[]};
            var sim=New(rules,42,profiles,new WorldSettings(LocalStores:id==223,Diplomacy:id==223));
            var n=sim.State.Nations[0];var s=n.Seat;
            n.SetTreasury(300);
            int R(string key)=>s.Read(key);
            void Act(string act,int receipts=0)
            {
                var pick=sim.SeatOptions(0).Choices.Single(x=>x.Id==act);
                double before=n.Treasury;
                string? problem=sim.DecideSeat(0,act);
                Verify(problem==null && n.Treasury==before-pick.Gold+receipts,$"{act} · {problem}");
                Verify(sim.DecideSeat(0,act)!=null && n.Treasury==before-pick.Gold+receipts,"repeat allowed");
            }
            void Dawn(int days=1)
            {
                while(days-->0)
                {
                    sim.State.Tick+=(long)(rules.TickRate*rules.SecondsPerDay);
                    sim.InstitutionDay(n);
                    SeatVentureRules.Validate(s);
                }
            }
            foreach(var c in sim.Trials(n))c.Happiness=85;
            Act(actions[id-215]);
            sim=Load(rules,sim.Save());n=sim.State.Nations[0];s=n.Seat;
            Dawn();
            switch(id)
            {
                case 215:
                {
                    float wood=n.Amount(Resource.Wood);
                    Act("carve");Dawn();Verify(n.Amount(Resource.Wood)==wood-2,"atelier inputs");
                    var patron=sim.Trials(n).First(c=>c.Unit==null);patron.Wealth=100;patron.Happiness=95;
                    n.SetTreasury(20);Act("release",3);
                    Verify(R("prestige")==1 && R("pieces")==0 && patron.Wealth==97 && n.Treasury==23,"private sale");
                    break;
                }
                case 216:
                {
                    var farm=sim.ReviewSites(0).FirstOrDefault(x=>x.Nation==0 && x.Kind==BuildingKind.Farm && x.Complete)
                        ??sim.AddBuilding(0,BuildingKind.Farm,n.Capital,1);
                    var farmer=sim.Trials(n).First(c=>c.Unit==null);sim.Assign(farmer,farm);
                    Act("reaper");Dawn();Verify(R("hours")==1,"operating trial");
                    sim.State.Buildings[R("farm")].Health=0;Dawn();Verify(R("idle")==1 && R("hours")==1,"damaged farm");Act("recall");break;
                }
                case 217:
                {
                    Act("canteen");
                    var op=sim.State.Citizens[R("operator")];op.Happiness=5;
                    Dawn();Verify(R("region")==0 && R("format")==0,"operator withdrawal");break;
                }
                case 218:
                {
                    foreach(var person in sim.State.Citizens.Values.Where(x=>x.Nation==0))person.Wealth=0;
                    Act("premium");Dawn(2);Verify(R("passed")==1 && R("lot")==1,"failed lot");
                    Dawn(2);var timber=n.Amount(Resource.Wood);Act("lot");Verify(n.Amount(Resource.Wood)==timber,"double consignment");
                    n.SetTreasury(20);
                    foreach(var person in sim.Trials(n)){person.Wealth=50;person.Happiness=95;}
                    Dawn(3);Verify(R("auctions")==1 && R("lot")==0 && n.Treasury==20+R("proceeds"),"clearing price");break;
                }
                case 219:
                    Act("plan");s.Census.Unhoused=0;s.Census.Hungry=0;Dawn(12);
                    Verify(R("resolved")==1 && R("issue")==0,"mandate assessment");break;
                case 220:
                {
                    n.Administration.ProduceFood=true;n.Administration.Paused=false;
                    sim.AddBuilding(0,BuildingKind.Farm,n.Capital,1);
                    if(R("post")==0) {Act("refresh");Dawn();}
                    Act("place");var worker=sim.State.Citizens[R("hire")];
                    Verify(worker.Workplace==R("post"),"job assignment");Dawn(3);
                    Verify(R("placements")==1 && R("turnover")==0,"probation");break;
                }
                case 221:
                {
                    var guard=sim.Trials(n).First(c=>c.Id!=n.Leader?.Citizen);
                    guard.Unit=UnitKind.Militia;guard.Position=sim.State.Settlements[R("client")].Center;
                    Act("guard");Dawn(12);Verify(R("contracts")==1 && R("client")==0,"protection period");break;
                }
                case 222:
                    Act("wings");Dawn();Act("wings");Dawn();Act("controls");Dawn();
                    Verify(sim.DecideSeat(0,"assemble")!=null,"uninspected wings");Act("inspect");Dawn();Act("assemble");Dawn(6);
                    Verify(R("airframes")==1 && R("wings")==1 && R("controls")==0,"assembly materials");break;
                case 223:
                {
                    var cargo=new Treaty{Id=sim.State.NextDiplomaticId++,Proposer=1,Receiver=0,Kind=TreatyKind.GrainSupply,Expires=sim.Day+60,SeaDeliveries=2};
                    sim.State.Treaties.Add(cargo.Id,cargo);Act("book");Dawn();
                    Verify(cargo.PreferSea && R("landings")==0,"retrospective delivery");
                    cargo.SeaDeliveries++;Dawn(2);Verify(R("landings")==1 && R("cargo")==0,"duplicate delivery");
                    Act("schedule");Dawn(20);Verify(R("late")==1,"missed booking");break;
                }
                case 224:
                    Act("art");Dawn();Act("motion");Dawn();Verify(sim.DecideSeat(0,"premiere")!=null,"incomplete film");
                    Act("art");Dawn();Act("premiere");Verify(R("films")==1 && R("project")==0,"screening");break;
                case 225:
                    int site=R("unit0");Verify(site!=0 && R("integration")==3,"first acquisition");Act("integrate");Dawn();
                    sim.State.Buildings[site].Health=0;Dawn();Verify(R("lost")==1,"lost subsidiary");Act("divest");
                    Verify(R("unit0")==0 && sim.State.Buildings.ContainsKey(site),"operating rights");break;
            }
            SeatVentureRules.Validate(s);
        }
        Console.WriteLine("Venture · 11 decision, persistence and consequence scenarios passed.");
    }
}

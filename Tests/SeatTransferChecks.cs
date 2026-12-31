using System.Text.Json;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Every outgoing charter, using a funded but otherwise legal opening.
    // Preserve an actual construction order, an infantry patrol, research,
    // cabinet and stores through constitutional settlement and the next load.
    internal static void CheckSeatTransfers(Balance rules)
    {
        int transfers=0,blocked=0,completed=0,started=0,protectedHeirs=0;
        var errors=new List<string>();
        foreach(var (identity,rule) in rules.Nations.Governments.OrderBy(g=>g.Value.CatalogueNumber))
        {
            try
            {
                int id=rule.CatalogueNumber;
                void Need(bool ok,string problem){if(!ok)throw new InvalidOperationException(problem);}
                var profiles=rules.Nations.CampaignProfiles(3,42);
                profiles[0]=profiles[0] with {Government=identity,Traits=[rule.SignatureTraits[0]]};
                var sim=New(rules,42,profiles,new WorldSettings(Diplomacy:true,Food:id==441?new FoodSettings():null,
                    RoyalLegacy:true,CharterVictories:true));
                var n=sim.State.Nations[0];var s=n.Seat;
                n.SetTreasury(500);
                var action=sim.SeatOptions(0).Choices.Where(o=>o.Problem==null).MaxBy(o=>o.Priority);
                Need(action!=null && sim.DecideSeat(0,action.Id)==null,"No opening decision.");
                var home=sim.State.Buildings.Values.Single(x=>x.Kind==BuildingKind.TownHall && x.Nation==0);
                n.Stock[(int)Resource.Wood]=120;n.Stock[(int)Resource.Stone]=100;
                Need(sim.CommissionSeatProject(0,home.Id)==null,"Project unavailable.");
                var builder=sim.AddCitizen(0,n.Capital,24);
                Need(sim.OrderConstruction(0,[builder.Id],home.Id)==1,"No builders.");
                sim.WorkOnImprovement(builder,home,home.Improvement!,id%2==0?20:1);
                if(s.Project!.Ready){sim.SeatProjectDay(n);completed++;}else started++;
                var troops=sim.TrialRanks(0,3,n.Capital+new Point(0,8),UnitKind.Infantry,3);
                var company=sim.FormCompany(0,troops.Select(c=>c.Id),"Civic guard")!;
                var patrol=troops.First(c=>c.Id!=company.Commander);
                patrol.Orders.Add(new(Order.Patrol,n.Capital+new Point(32,0),Formation.Column));
                var minister=sim.AddCitizen(0,n.Capital,32);
                n.Ministry.Cabinet[Portfolio.Culture]=new(minister.Id,sim.Day,60,70,0,0);
                n.Ministry.Approval=88;
                var topic=rules.Technologies.First(t=>t.Value.Requires.Length==0).Key;
                Need(sim.QueueTechnology(0,topic)==null,"Research unavailable.");
                sim.RefreshAssignments();sim.RefreshPeople();
                var leader=n.Leader!.Citizen;
                var oldTitle=sim.Policy(0).Government.LeaderTitle;
                int heir=n.Ministry.CrownHeir,spouse=s.Read("consort");
                var target=identity==Government.Parliamentary?Government.Monarchy:Government.Parliamentary;
                var notice=sim.CheckCharter(0,target);
                if(notice!=null)
                {
                    Need(s.Read("bond")>0 || s.Read("arrears")>0,notice);
                    string snapshot=sim.Save();
                    Need(sim.AdoptCharter(0,target)!=null && sim.Save()==snapshot,"Refused transfer mutated the nation.");
                    blocked++;continue;
                }
                var stocks=n.Stock.ToArray();int population=sim.Population(0);
                double cash=n.Treasury;
                int reimbursement=s.Number switch{357=>s.Read("budget"),657=>s.Read("escrow"),
                    >=226 and <=240=>s.Read("pool")-s.Read("deposit")-s.Read("debt")-s.Read("share0")-s.Read("share1")-s.Read("share2"),_=>0};
                var history=JsonSerializer.Serialize(n.Ministry.History);
                var laws=s.Statutes.ToArray();
                var appointment=n.Ministry.Cabinet[Portfolio.Culture];
                string? error=sim.AdoptCharter(0,target);
                Need(error==null,error??"Transfer failed.");
                if(heir>0)protectedHeirs++;
                foreach(var g in new[]{sim,Load(rules,sim.Save())})
                {
                    var current=g.State.Nations[0];var government=current.Seat;
                    var changed=government.Transitions?.Single();
                    Need(changed!=null && changed.From==id && changed.To==rules.Nations.Governments[target].CatalogueNumber &&
                        changed.Consort==spouse && changed.Heir==heir && changed.PriorTitle==oldTitle &&
                        changed.NewTitle==g.Policy(0).Government.LeaderTitle && changed.Project==home.Id,
                        "Incomplete constitutional record.");
                    Need(current.Profile!.Government==target && current.Profile.Traits.Length==0 && current.Leader?.Citizen==leader &&
                        current.Ministry.Cabinet[Portfolio.Culture]==appointment && JsonSerializer.Serialize(current.Ministry.History)==history &&
                        government.Statutes.SequenceEqual(laws) && g.Population(0)==population,"Lost office, population, legislation or cabinet.");
                    Need(government.Project is {Active:false,Strength:0} project && project.Host==home.Id && project.Number==id &&
                        (project.Ready || g.State.Buildings[home.Id].Improvement is {Kind:ImprovementKind.Institution,Progress:>0 and <1}),
                        "Historic rooms lost work or applied benefits.");
                    Need(g.State.Companies.ContainsKey(company.Id) && g.State.Citizens[patrol.Id] is {Orders:[{Order:Order.Patrol,Formation:Formation.Column}]} &&
                        g.State.Citizens[patrol.Id].Company==company.Id && current.Research.Queue.Contains(topic),"Lost company, order or research.");
                    Need(current.Stock.Where((v,k)=>k!=(int)Resource.Gold && v!=stocks[k]).Count()==0,"Stock changed.");
                    Need(Math.Abs(current.Treasury-(cash-TransitionGold+reimbursement))<.001,$"Treasury changed {cash} to {current.Treasury}.");
                    Need(g.AdoptCharter(0,identity)!=null && g.SeatOptions(0).Title!="National institutions","Immediate second transition or lost board.");
                }
                if(!s.Project.Ready)
                {
                    var resumed=Load(rules,sim.Save());
                    var oldSite=resumed.State.Buildings[home.Id];
                    resumed.WorkOnImprovement(resumed.State.Citizens[builder.Id],oldSite,oldSite.Improvement!,20);
                    Need(oldSite.Improvement==null && resumed.State.Nations[0].Seat.Project is {Ready:true,Active:false,Strength:0} prior &&
                        prior.Status.Contains("dormant"),"Builders could not complete the dormant institution.");
                }
                transfers++;
            }
            catch(Exception e){errors.Add($"#{rule.CatalogueNumber} {e.Message}");}
        }
        Console.WriteLine($"Transfer trials · {transfers} changed, {blocked} blocked by commitments, {completed} finished sites, {started} active jobs, {protectedHeirs} heirs logged.");
        if(errors.Count>0)throw new InvalidOperationException($"{errors.Count} failed · "+string.Join(" · ",errors.Take(14)));
        if(transfers+blocked!=765 || completed+started!=765)throw new InvalidOperationException("Incomplete transfer matrix.");
    }
}

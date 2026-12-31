namespace Sovereign.Core;

internal static class SeatKinChecks
{
    public static void Run(Balance rules)
    {
        Simulation.CheckKinInstitutions(rules);
        Simulation.CheckKinPromises(rules);
    }
}

public sealed partial class Simulation
{
    internal static void CheckKinInstitutions(Balance rules)
    {
        static void Verify(bool ok,string why)
        {
            if(!ok)throw new InvalidOperationException("Kinship · "+why);
        }
        string[] actions=["feast","survey","shelter","levee","muster","elder","circle","trials","survey","rotate",
            "crossing","archive","outreach","visit","nominate","invite","waystation","watch","train","envoy"];
        for(int id=101;id<=120;id++)
        {
            var profiles=rules.Nations.CampaignProfiles(3,42);
            profiles[0]=profiles[0] with {Government=rules.Nations.Governments.Single(p=>p.Value.CatalogueNumber==id).Key,Traits=[]};
            var sim=New(rules,42,profiles,new WorldSettings(Food:id is 109 or 110 or 118?new FoodSettings():null));
            var n=sim.State.Nations[0];var s=n.Seat;
            n.SetTreasury(300);
            int R(string key)=>s.Read(key);
            void Act(string act)
            {
                var pick=sim.SeatOptions(0).Choices.Single(x=>x.Id==act);
                double before=n.Treasury;
                string? problem=sim.DecideSeat(0,act);
                Verify(problem==null && n.Treasury==before-pick.Gold,$"{id}/{act} · {problem}");
                Verify(sim.DecideSeat(0,act)!=null,"repeat allowed");
            }
            void Reload()
            {
                var saved=sim.Save();sim=Load(rules,saved);
                n=sim.State.Nations[0];s=n.Seat;
            }
            // Control treasury, households and weather while exercising multiple terms.
            void Dawn(int days=1)
            {
                while(days-->0)
                {
                    sim.State.Tick+=(long)(rules.TickRate*rules.SecondsPerDay);
                    sim.InstitutionDay(n);
                    SeatKinRules.Validate(s);
                }
            }
            Act(actions[id-101]);Reload();Dawn();
            switch(id)
            {
                case 101:
                    Act("accord");Verify(R("accords")==1 && R("meeting")==0,"unclosed accord");
                    Dawn();Act("feast");Dawn(6);Verify(R("feud")==1,"expired feast");
                    Act("reconcile");Verify(R("feud")==0,"unresolved claim");break;
                case 102:
                    Act("enclose");Dawn();Act("appeal");Verify(R("disputes")==0,"boundary appeal");break;
                case 103:
                    Act("fuel");int start=R("fuel");Dawn(24);
                    Verify(R("shelters")==1 && R("fuel")<=start && R("warmDays")+R("fuel")>0,"heating register");break;
                case 104:
                    Act("gates");Dawn();Verify(R("watered")>0,"irrigating fields");break;
                case 105:
                    Act("aux");Dawn(3);Verify(R("honoured")+R("arrears")==1 && R("pledge")==0,"service not assessed");break;
                case 106:
                    Act("apprentice");Dawn(3);Act("record");Dawn();Act("pass");Verify(R("transfers")==1,"knowledge transfer");break;
                case 107:
                    Act("steward");int heir=R("steward");Dawn();Act("handover");Verify(heir==R("matriarch"),"household successor");break;
                case 108:
                    Act("backdefender");Dawn(2);Verify(R("trials")==1 && R("winner")>0,"unfinished contest");break;
                case 109:
                    var herd=sim.Food.Wildlife.First(g=>g.Role==WildRole.Hunt && g.Count>1);
                    s.Set("herd",herd.Id);s.Set("quota",1);
                    Verify(sim.WildAllowance(0,herd)==1,"hunt cap");
                    sim.HarvestWild(0,herd,1);Verify(sim.WildAllowance(0,herd)==0,"additional catch");
                    Reload();herd=sim.WildById(R("herd"))!;Verify(sim.WildAllowance(0,herd)==0,"reload hunt cap");
                    Dawn();Verify(sim.WildAllowance(0,herd)==1,"quota never renewed");break;
                case 110:
                    var plant=sim.Food.Wildlife.First(g=>g.Role==WildRole.Forage && g.Count>0);
                    s.Set("east",plant.Position.X>=n.Capital.X?0:1);
                    Verify(sim.WildAllowance(0,plant)==0,"resting sector");
                    Act("fallow");Verify(sim.WildAllowance(0,plant)>0,"expired restriction");break;
                case 111:
                    Act("ferry");Dawn(2);Verify(R("returns")>0,"landing disconnected");break;
                case 112:
                    var caretaker=sim.State.Citizens[R("custodian")];float cash=caretaker.Wealth;
                    Act("honour");Verify(caretaker.Wealth==cash+3 && R("vow")==0,"family promise");break;
                case 113:
                    Act("ward");Verify(R("grove")>0,"forest not marked");Dawn();Act("remove");Verify(R("grove")==0,"no release");break;
                case 114:
                    Act("pledge");Dawn(4);Verify(R("ties")==1 && R("pledged")==0,"household exchange");break;
                case 115:
                    Act("slate");Dawn(5);Verify(R("seasons")==1,"delegate not seated");break;
                case 116:
                    Dawn(2);Verify(R("gatherings")+R("misses")==1,"quorum not counted");break;
                case 117:
                    Verify(R("transit")==1,"station closed");Dawn(7);Verify(R("transit")==0,"out of supplies");break;
                case 118:
                    var fish=sim.Food.Wildlife.First(g=>g.Role==WildRole.Fish && g.Count>0);
                    Act("sanctuary");Verify(sim.WildAllowance(0,fish)==0,"closure");Dawn(3);
                    Verify(sim.WildAllowance(0,fish)>0,"closure stuck");break;
                case 119:
                    Act("listen");for(int i=0;i<3;i++){Dawn();Act("recital");}
                    Dawn();Act("relay");Verify(R("relays")==1 && R("verses")==0,"story relay");break;
                case 120:
                    Act("give");Reload();
                    var receiver=sim.State.Citizens[R("recipient")];receiver.Happiness=80;
                    double gold=n.Treasury;float money=receiver.Wealth;
                    Dawn(5);Verify(R("returns")==1 && n.Treasury==gold+2 && receiver.Wealth==money-2,"gift return");
                    Reload();Dawn(2);Verify(n.Treasury==gold+2,"return duplicated");break;
            }
        }
        Console.WriteLine("Twenty kinship institutions checked across days and reloads, including wildlife quotas, seasonal succession and gift conservation.");
    }
}

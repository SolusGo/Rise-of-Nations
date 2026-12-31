using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void CheckKinPromises(Balance rules)
    {
        var failures=new List<string>();
        for(int number=101;number<=120;number++)
        {
            try{Scenario(number);}
            catch(Exception problem){failures.Add($"#{number} {problem.Message}");}
        }
        if(failures.Count>0)throw new InvalidOperationException(string.Join(" · ",failures));
        foreach(int age in new[]{1,4,7,10,13})
        {
            var sim=Start(102,age);var n=sim.State.Nations[0];var s=n.Seat;
            n.SetTreasury(250);s.DelegateActions=true;
            for(int i=0;i<3;i++)
            {
                sim.State.Tick=(long)Math.Ceiling((s.Founded+1+i)*rules.TickRate*rules.SecondsPerDay);
                sim.ReviewSeat(n);
            }
            if(s.Read("reach")!=30+(age-1)/3*5 || s.Read("watchUntil")<=sim.Day)
                throw new InvalidOperationException($"Age {age} failed to delegate the boundary watch.");
        }
        Console.WriteLine("Kinship agreements checked across all twenty boards, with five delegated age cases.");
        Simulation Start(int number,int age=0)
        {
            var profiles=rules.Nations.CampaignProfiles(3,42);
            profiles[0]=profiles[0] with {Government=rules.Nations.Governments.Single(g=>g.Value.CatalogueNumber==number).Key,Traits=[]};
            return New(rules,42,profiles,new WorldSettings(Ages:age==0?null:new AgesSettings(age,age),
                LocalStores:number is 103 or 117,Food:number is 109 or 120?new FoodSettings():null));
        }
        void Scenario(int number)
        {
            var game=Start(number);
            var world=game.State;var n=world.Nations[0];var s=n.Seat;n.SetTreasury(300);
            var hall=world.Buildings.Values.Single(x=>x.Nation==0 && x.Kind==B.TownHall);
            var pool=game.Trials(n).Where(p=>game.CareVolunteer(n,p.Id)!=null).ToArray();
            int V(string key)=>s.Read(key);
            void Need(bool live,string comment){if(!live)throw new InvalidOperationException(comment);}
            void Act(string id)
            {
                var charge=game.SeatOptions(0).Choices.SingleOrDefault(x=>x.Id==id);
                double cash=n.Treasury;
                string? issue=game.DecideSeat(0,id);
                Need(issue==null && charge!=null && n.Treasury==cash-charge.Gold,id+" failed · "+issue);
                Need(game.DecideSeat(0,id)!=null && n.Treasury==cash-charge!.Gold,"Decision paid twice.");
                SeatKinRules.Validate(s);
            }
            void Next(int count=1)
            {
                while(count-->0)
                {
                    world.Tick=(long)Math.Ceiling(game.Day*rules.SecondsPerDay*rules.TickRate);
                    game.InstitutionDay(n);SeatKinRules.Validate(s);
                }
            }
            string Find(string prefix)=>game.SeatOptions(0).Choices.FirstOrDefault(c=>c.Id.StartsWith(prefix,StringComparison.Ordinal) && c.Problem==null)?.Id
                ??throw new InvalidOperationException("Missing "+prefix);
            void Persist()
            {
                var copy=Load(rules,game.Save());
                Need(copy.State.Nations[0].Seat.Accounts.SequenceEqual(s.Accounts) && copy.SeatOptions(0).Briefing==game.SeatOptions(0).Briefing,
                    "Changed the agreement during a round trip.");
            }
            switch(number)
            {
                case 101:
                {
                    Act("feast");Next();var left=world.Citizens[V("left")];left.Happiness=40;float cash=left.Wealth;
                    Need(game.DecideSeat(0,"accord")!=null,"An unwilling household was ignored.");
                    Act("grant1");Next();Need(left.Wealth==cash+2 && game.DecideSeat(0,"grant1")!=null,"Grant duplication.");
                    Act("accord");Need(V("accords")==1,"Household remained blocked after mediation.");break;
                }
                case 102:
                {
                    Act("survey");Next();Act("commons");Next();float wood=n.Amount(R.Wood);
                    Act("watchpost");Persist();Next(3);Need(V("watches")==1 && V("kinService")>0 && n.Amount(R.Wood)==wood-3,"Guard payment or term.");
                    Next(6);Act("watchpost");world.Citizens[V("watchA")].Health=0;Next();Need(V("disputes")==1,"Missing guard credited.");
                    Act("appeal");Need(V("disputes")==0,"Appeal failed.");break;
                }
                case 103:
                {
                    Act("shelter");Next();Act("fuel");Next();pool[0].Hunger=24;s.Set("exposed",4);
                    float food=n.Amount(R.Food);Act("supper");
                    Need(pool[0].Hunger<24 && n.Amount(R.Food)<food && V("exposed")==2 && V("fuel")==2,"No local fuel or food debited.");break;
                }
                case 104:
                {
                    var site=game.WorksTestSite(B.Farm);Act("levee");Next();Act("gates");Next();
                    Act("branch-"+site.Id);Next(3);Need(V("allotments")==1 && V("kinService")>0,"Staffed field missed water.");
                    Next(5);s.Set("water",4);Act("branch-"+site.Id);site.Health=0;Next();Need(V("dry")>0 && V("channel")==0,"Lost farm still earned credit.");break;
                }
                case 105:
                    Act("muster");Next();Act("aux");Next();Act("oath");Persist();Next(2);
                    Need(V("oathsKept")==1 && V("oath")==0 && V("honoured")==1,"Muster did not fulfil the oath.");break;
                case 106:
                {
                    Act("elder");Next();Act("apprentice");Next(3);Act("record");Next();
                    int i=(int)LeadershipSkill.Foresight;var term=n.Ministry.Current!;term.Skills[i]=50;
                    int notes=V("notes");Act("teach"+i);Next();
                    Need(V("notes")==notes-2 && term.Skills[i]>50 && game.DecideSeat(0,"teach"+i)!=null,"Lessons reused.");break;
                }
                case 107:
                {
                    Act("circle");world.Citizens[V("matriarch")].Home=hall.Id;Next();Act("visits");Next();
                    hall.Health-=32;float wood=n.Amount(R.Wood),hp=hall.Health;int visits=V("visits");Act("mend-"+hall.Id);
                    Need(hall.Health>hp && wood-n.Amount(R.Wood)==2 && V("visits")==visits-2,"Unpaid household repairs.");break;
                }
                case 108:
                {
                    pool[0].ServiceDays=9;pool[0].Experience=5;Act("trials");Next(3);
                    var winner=world.Citizens[V("winner")];float cash=winner.Wealth;Act("standard");Next();
                    Need(winner.Wealth==cash+2 && V("standard")==winner.Id && game.DecideSeat(0,"standard")!=null &&
                        world.History.Any(e=>e.Kind==HistoricalEventKind.Honour && e.Subject==winner.Id),"False or duplicated honours.");
                    Next(5);Need(V("standard")==0,"Expired standard remained active.");break;
                }
                case 109:
                {
                    var herd=game.Food.Wildlife.First(g=>g.Role==WildRole.Hunt && g.Count>1 && !g.Traits.Predator);
                    herd.Position=n.Capital;Act("survey");Next();s.Set("herd",herd.Id);Act("warden");
                    Need(game.WildAllowance(0,herd)==0,"Hunt permitted during a census.");Next(3);
                    Need(V("censuses")==1 && V("rest")==0,"Lost the seasonal count.");break;
                }
                case 110:
                    Act("rotate");Next();Act("extend");Next();Act("tend");Next(2);
                    Need(V("recoveries")==1 && V("exhaustion")==0 && V("permit")==0,"Caretaker failed.");break;
                case 111:
                    Act("crossing");Next();Act("ferry");Next();Act("circuit");Persist();Next(2);
                    Need(V("voyages")==1 && V("returns")==3,"Consecutive ferries not delivered.");break;
                case 112:
                {
                    Act("archive");Next();Act("bequest");Persist();int heir=V("successor");world.Citizens[V("custodian")].Health=0;
                    Next();Need(V("custodian")==heir && V("inherited")==1,"Lost the nominated heir.");float money=world.Citizens[heir].Wealth;
                    Act("honour");Need(world.Citizens[heir].Wealth==money+3 && V("vow")==0,"Inheritance not transferred.");break;
                }
                case 113:
                {
                    game.Terrain.Deposits.Add(new(DepositKind.Forest,hall.Position,4));Act("ward");
                    s.Set("grove",game.Terrain.Deposits.Count);Next();Act("buffer");Next();int size=V("buffer");Act("gather");Next();
                    Need(V("gathered")==1 && V("buffer")==size-3 && game.DecideSeat(0,"gather")!=null,"Grove attendance or repeat credit.");break;
                }
                case 114:
                {
                    Act("visit");Next();var house=game.WorksTestSite(B.House);
                    var town=game.AddSettlement(0,house.Position,house.Id,"Visiting town");house.Settlement=town.Id;
                    hall.Settlement=game.VotingTowns(n).First(x=>x.Capital).Id;
                    world.Citizens[V("guest")].Home=hall.Id;world.Citizens[V("host")].Home=house.Id;
                    Act("pledge");Next();Act("union");Next(3);
                    Need(V("unions")==1 && V("ties")==1 && V("breach")==0,"Two-town charter failed.");break;
                }
                case 115:
                    Act("nominate");Next();n.MealCoverage=1;Act("programme");Next(2);
                    Need(V("programmes")==1 && game.DecideSeat(0,"programme")!=null,"Repeat programme in one term.");break;
                case 116:
                {
                    Act("invite");Next(3);float cash=pool.Sum(c=>c.Wealth);Act("grant");Next();
                    Need(V("reliefGrants")>0 && Math.Abs(pool.Sum(c=>c.Wealth)-cash-V("reliefGrants"))<.001 &&
                        game.DecideSeat(0,"acclaim")!=null,"Gathering spent two mandates or lost money.");break;
                }
                case 117:
                {
                    var road=game.WorksTestSite(B.Road);road.Health-=20;
                    Act("waystation");Next();int packs=V("supplies");float timber=n.Amount(R.Wood),hp=road.Health;
                    Act("pass-"+road.Id);Need(road.Health>hp && packs-V("supplies")==2 && timber-n.Amount(R.Wood)==2,"Missing road repair costs.");break;
                }
                case 118:
                {
                    Act("watch");Next();float cash=pool.Sum(c=>c.Wealth);s.Set("pressure",1);Act("relief");
                    Need(pool.Sum(c=>c.Wealth)==cash+2 && V("pressure")==0 && V("watch")==6,"Rescue shifts incorrect.");
                    world.Citizens[V("lookoutA")].Health=0;Next();Need(V("pressure")==1 && V("lookoutA")==0,"Absent household credited.");break;
                }
                case 119:
                {
                    Act("train");Next();Act("listen");Next();Act("recital");Next();
                    game.Record(HistoricalEventKind.Honour,0,pool[0].Id,pool[0].Name,n.Capital,"Service");
                    var id=Find("remember-");Act(id);Next();Need(game.DecideSeat(0,id)!=null,"History reused.");
                    world.Citizens[V("narrator")].Health=0;Next();
                    Need(V("verses")==1 && V("memory")==1 && V("forgotten")==1,"Loss of narrator ignored.");Act("train");break;
                }
                case 120:
                {
                    Act("envoy");Next();var guest=pool.First(c=>HouseholdAccount(c)!=HouseholdAccount(world.Citizens[V("envoy")]));
                    guest.Hunger=27;guest.Wealth=3;float food=n.Amount(R.Food);double treasury=n.Treasury;Act("provisions");
                    Need(food>n.Amount(R.Food) && guest.Hunger<27 && V("supperGifts")==1,"No ceremonial meal debited.");
                    Next();Need(game.DecideSeat(0,"give")!=null,"Overlapping gifts.");Act("forgive");Next(6);
                    Need(n.Treasury==treasury && guest.Wealth==3 && V("returns")==0,"Waived return debited.");break;
                }
            }
            s.Set("kinService",9);
            try{SeatKinRules.Validate(s);throw new InvalidOperationException("Accepted an invalid benefit period.");}
            catch(InvalidDataException){}
        }
    }
}

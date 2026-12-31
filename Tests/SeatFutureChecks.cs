namespace Sovereign.Core;

internal static class SeatFutureChecks
{
    public static void Run(Balance rules)=>Simulation.CheckFutureInstitutions(rules);
}

public sealed partial class Simulation
{
    internal static void CheckFutureInstitutions(Balance rules)
    {
        string[] initial=["frontier","rights","network","panel","span","collector","candidate","archive","optics","trust","bench","fleet","mandate","custody","assembly"];
        string[] invalid=["days","study","power","term","stage","rings","flight","archive","catalogue","deposit","kits","wear","supply","term","branch"];
        var errors=new List<Exception>();
        foreach(int age in new[]{0,1,14})
        for(int id=641;id<=655;id++)
        {
            try{Example(id,age);}catch(Exception e){errors.Add(new InvalidOperationException($"Future #{id}, age {age} · {e.Message}",e));}
        }
        if(errors.Count>0)throw new AggregateException(errors);
        FutureFollowup(rules);
        Console.WriteLine("Future institutions · 45 starts with decision costs, recovery, bounded registers and save parity.");

        void Example(int id,int age)
        {
            var profiles=rules.Nations.CampaignProfiles(3,42);
            profiles[0]=profiles[0] with {Government=rules.Nations.Governments.Single(p=>p.Value.CatalogueNumber==id).Key,Traits=[]};
            var sim=New(rules,42,profiles,new WorldSettings(Diplomacy:id==654,Ages:age==0?null:new AgesSettings(age,age)));
            var n=sim.State.Nations[0];
            n.SetTreasury(400);
            foreach(var c in sim.Trials(n)){c.Happiness=86;c.Fatigue=0;}
            int V(string k)=>n.Seat.Read(k);
            static void Require(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
            void Reject(string key)
            {
                double gold=n.Treasury;
                Require(sim.DecideSeat(0,key)!=null&&gold==n.Treasury,"Invalid order accepted or charged · "+key);
            }
            void Act(string key,int returned=0)
            {
                var option=sim.SeatOptions(0).Choices.Single(x=>x.Id==key);
                double gold=n.Treasury;
                var error=sim.DecideSeat(0,key);
                Require(error==null&&n.Treasury==gold-option.Gold+returned,$"{key} failed · {error}");
                Reject(key);SeatFutureRules.Validate(n.Seat);
            }
            void Next(int count=1)
            {
                while(count-->0)
                {
                    sim.State.Tick+=(long)(rules.TickRate*rules.SecondsPerDay);
                    sim.InstitutionDay(n);SeatFutureRules.Validate(n.Seat);
                }
            }
            void Reload()
            {
                string data=sim.Save();
                var copy=Load(rules,data);
                Require(copy.Save()==data&&copy.SeatOptions(0).Briefing==sim.SeatOptions(0).Briefing,"Save or board changed after reload.");
                sim=copy;n=sim.State.Nations[0];
            }
            Act(initial[id-641]);Reload();Next();
            switch(id)
            {
                case 641:
                    Next(V("days"));Require(V("misses")==1,"Missed frontier retained.");
                    Act("frontier");Next();
                    var explorer=sim.Trials(n).First(ScienceWilling);
                    Point origin=explorer.Position;
                    explorer.Position=n.Capital+new Point(8,0);
                    Act("record");Require(V("range")>=8&&V("last")>0&&V("records")==1,"Unverified frontier.");explorer.Position=origin;break;
                case 642:
                    Act("path1");Next(3);Require(V("choices")==1,"Reflection incomplete.");
                    sim.State.Citizens[V("member")].Happiness=43;Next();Require(V("withdrawals")==1&&V("path")==0,"Withdrawal ignored.");break;
                case 643:
                    Act("service2");Next(V("power"));Require(V("days")>=4&&V("power")==0,"Virtual service never expired.");
                    Act("connect");Next();Act("paper");Require(V("host")==0,"Host retained.");break;
                case 644:
                    Act("accept1");Next();Reject("accept2");Next(3);Act("accept2");Next(4);
                    Require(V("decisions")==2&&V("dissent")==3,"Conflicting advice ignored.");Act("review");Require(V("dissent")==0,"Review failed.");break;
                case 645:
                    float wood=n.Amount(Resource.Wood),stone=n.Amount(Resource.Stone);
                    Reject("assemble");Act("deliver2");Next();Reject("deliver2");Act("deliver1");Next();
                    n.Production[(int)Resource.Wood]=n.Production[(int)Resource.Stone]=1;
                    Act("assemble");Next(3);Require(V("works")==1&&n.Amount(Resource.Wood)==wood-9&&n.Amount(Resource.Stone)==stone-6,"Material debit or joint output.");break;
                case 646:
                    Reject("feed");Act("ring");Next(V("work"));
                    Require(V("rings")==1&&V("align")==11&&V("light")==1,"Ring did not begin collecting on completion.");
                    Next(11);Require(V("align")==0&&V("light")==12,"Collector did not expire after twelve active days.");
                    Next();Require(V("light")==12,"Offline collector generated light.");
                    Act("align");Next(6);Act("feed");Require(V("grid")==4&&V("dispatches")==1,"Power delivery.");break;
                case 647:
                    Reject("fly");Act("crew");Next();float load=n.Amount(Resource.Wood);Act("seal");Next();
                    Reject("seal");Act("fly");Reload();Next(V("flight"));Require(V("launches")==1&&n.Amount(Resource.Wood)==load-6&&V("candidate")==0,"Manifest reused.");break;
                case 648:
                    sim.Record(HistoricalEventKind.Office,0,n.Leader!.Citizen,"Archivist",n.Capital,"Accession");
                    sim.Record(HistoricalEventKind.Office,1,1,"Foreign clerk",n.Capital,"Private");
                    sim.AddBuilding(0,BuildingKind.School,n.Capital+new Point(12,0),1);
                    Act("index");Require(sim.State.History[V("index")-1].Nation==0,"Foreign record exposed.");Next();Act("mirror");
                    var host=sim.State.Buildings[V("primary")];float health=host.Health;int backup=V("mirror");
                    host.Health=0;Next();host.Health=health;Require(V("primary")==backup&&V("mirror")==0,"Independent copy lost.");
                    Act("mirror");Require(V("copies")==1,"Duplicated record.");break;
                case 649:
                    int band=sim.Day%3+1;
                    Reject("observe");Act("aim"+band);Next();Act("observe");Next();
                    Reject("aim"+band);Require(V("observations")==1,"Repeat observation.");break;
                case 650:
                    double baseline=n.Treasury;
                    Act("seal1");Next();Reject("open");Reload();Next(CampaignDate.DaysPerYear-1);Act("open",6);
                    Require(V("opened")==1&&V("deposit")==0&&n.Treasury==baseline,"Deposit lost.");Next();Reject("open");break;
                case 651:
                    Act("pattern1");Next();float before=n.Amount(Resource.Wood);
                    Act("copy");Next();Reject("pattern2");Act("fit");Next();Reject("fit");
                    Require(V("kits")==2&&V("used")==1&&n.Amount(Resource.Wood)==before-3,"Template duplicated material.");break;
                case 652:
                    Act("carry");Next(3);Require(V("wear")==8&&V("cargo")==7,"Fleet distribution.");
                    int shifts=V("shifts");Next();Require(V("shifts")==shifts,"Worn fleet active.");Act("repair");Require(V("wear")==0,"Maintenance failed.");break;
                case 653:
                    sim.AddBuilding(0,BuildingKind.House,n.Capital+new Point(17,0),1);
                    Act("station");Next();Reject("local");Act("supply");Next(4);Act("supply");Next(4);Act("local");
                    Require(V("councils")==1&&V("local")==1,"Outpost self-government.");break;
                case 654:
                    sim.Record(HistoricalEventKind.Technology,0,n.Leader!.Citizen,"Public history",n.Capital,"Catalogue");
                    Act("record");Next();Act("reserve");Next();Reject("joint");
                    var (pact,problem)=sim.ProposeTreaty(0,1,TreatyKind.ResearchPact,12);
                    Require(pact!=null&&sim.AnswerTreaty(1,pact.Id,true)==null,problem??"Pact failed.");
                    Act("joint");Next();Reject("release");Next(5);Require(V("agreements")==1,"Joint accord incomplete.");Act("release");break;
                case 655:
                    n.Seat.Trust=n.Seat.Legitimacy=0;Act("trial2");Next(5);
                    Require(V("strain")==5&&V("policy")==0,"Unpopular automation accepted.");Act("review");Next();
                    n.Seat.Trust=n.Seat.Legitimacy=100;Act("trial1");Next();Act("hearing");Next(4);
                    Require(V("transitions")==1&&V("policy")==1,"Supported transition failed.");break;
            }
            Reload();
            n.Seat.Set(invalid[id-641],99);bool refused=false;
            try{SeatFutureRules.Validate(n.Seat);}catch(InvalidDataException){refused=true;}
            Require(refused,"Invalid future register accepted.");
        }
    }
}

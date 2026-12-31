namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Drive the real board, using controlled daily production, meals, census
    // candidates, and host contacts. No time or cash shortcut inside a decision.
    internal static void CheckFaithServices(Balance rules,int first)
    {
        RuralTrial Start(int number,int age=0)
        {
            var setup=rules.Nations.CampaignProfiles(3,42);
            setup[0]=setup[0] with {Government=rules.Nations.Governments.Single(x=>x.Value.CatalogueNumber==number).Key,Traits=[]};
            var game=New(rules,42,setup,WorldSettings.Standard with
            {Diplomacy=number is 147 or 150,Ages=age==0?null:new AgesSettings(Start:age)});
            var g=new RuralTrial(game);
            g.N.SetTreasury(500);g.N.MealCoverage=1;
            g.N.Stock[(int)Resource.Wood]=20;g.N.Stock[(int)Resource.Stone]=20;g.N.Stock[(int)Resource.Food]=80;
            int i=0;
            foreach(var c in game.Trials(g.N))
            {
                c.Health=number==142?80:100;c.Happiness=85;c.Hunger=0;c.Wealth=16;
                if(number is 155 or 165)c.Belief=(Belief)(i++%4);
            }
            g.Validate();
            return g;
        }
        static void Play(RuralTrial g,params string[] choices)
        {
            foreach(var id in choices){if(id.EndsWith('-'))g.First(id);else g.Act(id);g.Next();}
        }
        static Citizen Person(RuralTrial g,int id)=>g.Sim.State.Citizens[id];
        static void Reject(RuralTrial g,string id)
        {
            double cash=g.N.Treasury;
            var ledger=g.S.Accounts.ToArray();
            g.Need(g.Sim.DecideSeat(0,id)!=null && g.N.Treasury==cash && g.S.Accounts.SequenceEqual(ledger),
                "Invalid or duplicate decision billed · "+id);
        }
        void Replay(RuralTrial g,string id,Action<RuralTrial> verify,Action<RuralTrial>? interrupt=null,
            Action<RuralTrial>? before=null,bool delegated=false)
        {
            var pick=g.Sim.SeatOptions(0).Choices.Single(x=>x.Id==id);
            double cash=g.N.Treasury;
            if(delegated)
            {
                g.S.DelegateActions=true;g.Sim.RunDelegation(g.N,g.Sim.SeatOptions(0));
                g.Need(g.S.Log.Last().Subject==pick.Name,"Delegate ignored "+id);
            }
            else g.Act(id);
            int days=g.R("riteDays");
            g.Need(days>0 && g.N.Treasury==cash-pick.Gold,"Incorrect charge or deadline · "+id);
            Reject(g,id);
            g.S.Set("riteDays",15);
            bool rejected=false;
            try{g.Validate();}catch(InvalidDataException){rejected=true;}
            g.Need(rejected,"Out-of-range service accepted.");g.S.Set("riteDays",days);g.Validate();
            var save=g.Sim.Save();
            var copy=new RuralTrial(Load(rules,save));
            g.Need(g.Sim.SeatOptions(0).Briefing==copy.Sim.SeatOptions(0).Briefing,"Offer changed on load.");
            if(interrupt!=null)
            {
                var other=new RuralTrial(Load(rules,save));
                interrupt(other);
                other.Need(other.R("riteDays")==0 && other.R("riteWins")==0,"Interrupted decision completed · "+id);
            }
            foreach(var trial in new[]{g,copy})
            {
                before?.Invoke(trial);
                trial.Next(days);
                trial.Need(trial.R("riteDays")==0 && trial.R("riteA")==0 && trial.R("riteB")==0 && trial.R("riteWins")==1,
                    "Missing settlement · "+id+" · "+trial.S.Log.Last().Text);
                verify(trial);
            }
            g.Need(g.S.Accounts.SequenceEqual(copy.S.Accounts) && g.S.Relations.SequenceEqual(copy.S.Relations) &&
                g.S.Log.SequenceEqual(copy.S.Log) && g.S.Trust==copy.S.Trust && g.S.Legitimacy==copy.S.Legitimacy &&
                g.N.Treasury==copy.N.Treasury && g.N.Stock.SequenceEqual(copy.N.Stock) &&
                g.Sim.State.Citizens.Values.Select(c=>(c.Id,c.Health,c.Happiness,c.Wealth,c.Hunger,c.Belief))
                    .SequenceEqual(copy.Sim.State.Citizens.Values.Select(c=>(c.Id,c.Health,c.Happiness,c.Wealth,c.Hunger,c.Belief))),
                "Service outcomes diverged on reload · "+id);
        }
        static void Withdraw(RuralTrial g)
        {
            Person(g,g.R("riteB")).Happiness=20;g.Next();
        }
        if(first==136)
        {
            var charge=Start(136);Reject(charge,"scrutiny");Play(charge,"interpret");
            Replay(charge,"scrutiny",g=>g.Need(g.R("authority")==75 && g.R("kept")==1,"Daily reading not honoured."),
                g=>{g.N.MealCoverage=.3f;g.Next();g.Need(g.R("authority")==48 && g.R("days")>0,"Lapse did not leave the original promise active.");},
                delegated:true);
            var archive=Start(137);Play(archive,"copy","restore");
            Replay(archive,"recite",g=>g.Need(g.R("days")==5 && g.R("copies")==1,"Protection was not extended."),
                g=>{Person(g,g.R("riteA")).Happiness=20;g.Next();});
            var care=Start(138);Play(care,"hospice");
            var patient=care.Sim.Trials(care.N).First();patient.Health=60;Play(care,"wound");
            Replay(care,"aftercare",g=>g.Need(Person(g,patient.Id).Health==84 && g.R("kits")==2,"Aftercare debit or recovery failed."),
                g=>{g.Sim.State.Buildings[g.R("riteB")].Health=0;g.Next();});
            var garden=Start(139);garden.Output(40);garden.N.Consumption[0]=1;
            Play(garden,"cloister");garden.Next();
            Replay(garden,"novitiate",g=>g.Need(g.R("service")==2 && g.R("stores")==2,"Gardener failed to consume two stores."),Withdraw);
            var oracle=Start(140);Play(oracle,"consult","provisions");oracle.N.Ministry.Approval=35;
            Replay(oracle,"second-sign",g=>g.Need(g.R("averted")==1 && g.R("hedge")==0,"Second risk missing."),
                g=>{g.N.Ministry.Approval=85;g.Next();});
            var road=Start(141);Play(road,"hostel","festival");
            Replay(road,"farewell",g=>g.Need(g.R("division")==1,"Missing hospitality respite."),Withdraw);
            var debate=Start(142);Play(debate,"care","ratify");
            Replay(debate,"minority",g=>g.Need(g.R("division")==0 && g.R("rule")==2,"Minority hearing repealed the reform."),Withdraw);
            var crown=Start(143);Play(crown,"nominate-","witness");
            int heir=crown.R("nominee");
            Replay(crown,"attest",g=>g.Need(g.R("successions")==1 && g.N.Leader?.Citizen==heir,"Recognition did not follow accession."),
                Withdraw,g=>g.Need(g.Sim.RetireLeader(0)==null,"Could not retire the ruler."));
            var shrine=Start(144);Play(shrine,"endow","endow");
            int grants=shrine.R("shrine0");
            Replay(shrine,"tithe",g=>g.Need(g.R("shrine0")==grants-1 && g.R("shrine1")==1,"Tithe created or destroyed a grant."));
            var hall=Start(145);Play(hall,"foundation");int strain=hall.R("division");
            Replay(hall,"shelter-crew",g=>g.Need(g.R("division")==strain && g.N.Amount(Resource.Wood)==18,"Shelter did not prevent strain or debit wood."),
                g=>{g.Next();g.Act("release");g.Next();});
            var college=Start(146);Play(college,"conclave");
            Replay(college,"disputation",g=>g.Need(g.R("accord")==10 && g.R("elected")==0,"Disputation bypassed electoral procedure."),Withdraw);
            var mission=Start(147);Play(mission,"train");mission.Sim.SynodFixtureContacts();
            var offer=mission.Sim.ProposeTreaty(0,1,TreatyKind.ResearchPact,16);
            mission.Need(offer.Offer!=null && mission.Sim.AnswerTreaty(1,offer.Offer.Id,true)==null,"No research partner.");
            Play(mission,"mission");
            Replay(mission,"translation",g=>g.Need(g.R("visits")==1 && g.R("days")==0,"No published exchange."),g=>{
                Withdraw(g);g.Need(g.R("division")==1 && g.R("visits")==0,"Withdrawal not honoured.");g.Act("review");
                g.Need(g.R("division")==0,"Consent review failed.");
            });
            var vigil=Start(148);Play(vigil,"retreat","settled");
            Replay(vigil,"companion",g=>g.Need(g.R("kept")==1 && g.R("completed")==2,"Vow not kept."),g=>{
                Person(g,g.R("novice")).Happiness=10;g.Next();g.Need(g.R("division")==0,"Withdrawal punished.");
            });
            var prior=Start(149);Play(prior,"chapter","chapter");
            Replay(prior,"exchange",g=>g.Need(g.R("chair")==2 && g.R("duties1")==2 && g.R("run")==0,"Chair not exchanged."),
                g=>{Person(g,g.R("prior1")).Happiness=10;g.Next();});
            var peace=Start(150);Play(peace,"observe","neutral");peace.Sim.SynodFixtureContacts();
            peace.Need(peace.Sim.DeclareWar(1,2,"Frontier dispute")==null,"No third-party conflict.");
            peace.Act("mediation");var talks=peace.Sim.State.DiplomaticOffers[peace.R("offer")];
            peace.Need(peace.Sim.AnswerTreaty(talks.Receiver,talks.Id,true)==null,"Peace offer failed.");peace.Next();
            Replay(peace,"guarantee",g=>g.Need(g.R("standing")==5 && !g.Sim.MayFight(1,2),"Monitoring award failed."),Withdraw);
        }
        else
        {
            var patrons=Start(151);Play(patrons,"foundation","stone");
            Replay(patrons,"guild",g=>g.Need(g.R("fund")==3 && g.R("work")==16 && g.R("stone")==1,"Guild work or patronage incorrect."),Withdraw);
            var school=Start(152);Play(school,"retreat","quiet");school.Next(4);Play(school,"study");
            Replay(school,"apologue",g=>g.Need(g.R("insights")==0 && g.S.Relations[(int)PoliticalInterest.Scholarship]==5,
                "No teaching delivered."),Withdraw);
            var clerics=Start(153);Play(clerics,"bench","election","assent");
            Replay(clerics,"joint-circuit",g=>g.Need(g.S.Relations.Sum()>=4 && g.R("accord")==1,"Joint circuit lost constituent support."),
                g=>{Person(g,g.R("senior")).Happiness=15;g.Next();g.Act("mediate");g.Need(g.R("division")==0,"Mediation failed.");});
            var forecast=Start(154);Play(forecast,"proclaim");
            int authority=forecast.S.Legitimacy;
            Replay(forecast,"falsify",g=>g.Need(g.R("verified")==1 && g.S.Legitimacy==authority+3,"Public forecast failed."),
                g=>{g.N.MealCoverage=.1f;g.Next(g.R("riteDays"));g.Need(g.R("doubt")==1,"Disclosure spared the whole penalty.");});
            var council=Start(155);Play(council,"assembly","assent");
            Replay(council,"round-table",g=>g.Need(g.R("diverse")==1 && Person(g,g.R("voice0")).Happiness==88,"Missing signatory."),
                g=>{Person(g,g.R("voice0")).Happiness=35;g.Next();});
            var bond=Start(156);Play(bond,"bread");
            Replay(bond,"bond",g=>g.Need(g.Sim.Trials(g.N).Count(c=>c.Wealth==20)==1 && g.N.Treasury==492,"Bond was not funded exactly once."),
                g=>{g.N.MealCoverage=.4f;g.Next();g.Need(g.R("breach")==1 && g.Sim.Trials(g.N).All(c=>c.Wealth==16),"Breach paid a grant.");});
            var vault=Start(157);Play(vault,"vault");int original=vault.R("vault");
            var schoolSite=vault.Build(BuildingKind.School);
            Replay(vault,"evacuation",g=>g.Need(g.R("vault")==schoolSite.Id && g.R("rescued")==1 && g.R("atRisk")==0,"Evacuation failed."),
                g=>{g.Sim.State.Buildings[schoolSite.Id].Health=0;g.Next();},
                g=>g.Sim.State.Buildings[original].Health=0);
            var kitchen=Start(158);Play(kitchen,"kitchen","rota");
            foreach(var c in kitchen.Sim.Trials(kitchen.N).Where(c=>c.Id!=kitchen.R("cook")).TakeLast(2))c.Hunger=15;
            Replay(kitchen,"second-table",g=>g.Need(g.R("meals")==2 && Math.Abs(g.N.Amount(Resource.Food)-(80-2*rules.Meal))<.001f,
                "Two servings did not consume two meals."),g=>{g.N.Stock[0]=0;g.Next();g.Need(g.R("meals")==0,"Protected stores bypassed.");});
            var visits=Start(159);Play(visits,"provisions","depart");
            visits.Sim.State.Settlements[visits.R("lastTown")].Loyalty=60;
            Replay(visits,"liaison",g=>g.Need(g.Sim.State.Settlements[g.R("lastTown")].Loyalty==65 && g.R("packs")==2,"Liaison packing failed."),Withdraw);
            var face=Start(160);face.N.Ministry.Approval=80;face.N.Ministry.Current!.Standing=65;
            Play(face,"rally");int fans=face.R("following");
            Replay(face,"audience",g=>g.Need(g.R("following")>fans && g.R("fatigue")==0,"Audience result missing."),
                g=>{g.N.Ministry.Approval=0;g.Next(2);});
            var outpost=Start(161);Play(outpost,"cache","alarm");
            Replay(outpost,"outpost",g=>g.Need(g.R("response")==2 && g.R("kits")==1 && g.R("panic")==0 && g.R("drills")==0,
                "Local response was mistaken for two central kits."),
                g=>{g.N.MealCoverage=1;g.Next();g.Need(g.R("falseAlarms")==1,"False alarm was ignored.");},g=>g.N.MealCoverage=.3f);
            var sky=Start(162);Play(sky,"observe","appoint");
            Replay(sky,"vigil",g=>{
                g.Need(g.R("seasonal")==2 && g.R("charts")==1 && g.R("held")==0,"Observation spent the gathering.");
                g.Act("gather");g.Need(g.R("held")==1,"Gathering unavailable.");
            },Withdraw);
            var preserve=Start(163);Play(preserve,"reserve");
            Replay(preserve,"count",g=>g.Need(g.R("seasons")==1 && g.R("stewardship")==0,"Count renewed the reserve for free."),
                g=>{g.Next();g.Act("lift");g.Next();});
            foreach(var (age,reviews) in new[]{(1,5),(5,4),(8,3),(11,2),(14,1)})
            {
                var archive=Start(164,age);Play(archive,"memorial","keeper");archive.Next(5);
                // Five dawns cross another six-day visit on the earliest start.
                // The visit count and date must match a caretaker working alone.
                var control=new RuralTrial(Load(rules,archive.Sim.Save()));
                control.Next(reviews);
                Replay(archive,"genealogy",g=>g.Need(g.R("observances")==control.R("observances") &&
                    g.R("visit")==control.R("visit"),"The chronicle changed the visit schedule."),
                    before:g=>g.Need(g.R("riteDays")==reviews,"Incorrect family research period."));
            }
            var family=Start(164);Play(family,"memorial","keeper");family.Next(5);
            Replay(family,"genealogy",g=>g.Need(g.Sim.State.History.Any(x=>x.Kind==HistoricalEventKind.Honour &&
                x.Subject==g.R("caretaker") && x.Cause.Contains("memorial")),"The caretaker was not commemorated."),Withdraw);
            var common=Start(165);Play(common,"forum","clinic");
            var injured=common.Sim.Trials(common.N).First(c=>c.Id!=common.R("a") && c.Id!=common.R("b"));injured.Health=65;
            Replay(common,"outreach",g=>g.Need(Person(g,injured.Id).Health==75 && g.R("fund")==4,"Outreach cost or treatment missing."),
                g=>{Withdraw(g);g.Need(g.R("disputes")==1 && g.R("institution")==0,"Withdrawal did not close the shared institution.");});
        }
        foreach(int age in new[]{1,5,8,11,14})
        {
            int stage=age switch{1=>0,5=>1,8=>2,11=>3,_=>4};
            if(first==136)
            {
                var aged=Start(136,age);Play(aged,"interpret");
                aged.Need(aged.R("days")==2+stage,"Reading period, age "+age);
                Replay(aged,"scrutiny",g=>g.Need(g.R("authority")==75,"Daily review, age "+age));
            }
            else
            {
                var aged=Start(151,age);Play(aged,"foundation","stone");
                Replay(aged,"guild",g=>g.Need(g.R("work")==4*(2+stage) && g.R("fund")==3,"Guild work, age "+age));
            }
        }
        Console.WriteLine($"Service reviews · #{first}–{first+14} controlled follow-ups, in-flight reloads and five age bands.");
    }
}

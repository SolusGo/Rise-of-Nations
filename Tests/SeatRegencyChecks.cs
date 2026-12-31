namespace Sovereign.Core;

internal static class SeatRegencyChecks
{
    public static void Run(Balance rules)=>Simulation.CheckRegency(rules);
}

public sealed partial class Simulation
{
    internal static void CheckRegency(Balance rules)
    {
        RuralTrial Start(int id,int age=0,bool hereditary=false,bool diplomatic=false)
        {
            Simulation simulation;
            if(!hereditary&&!diplomatic)simulation=RuralStart(rules,id,age:age);
            else
            {
                var profiles=rules.Nations.CampaignProfiles(3,42);
                profiles[0]=profiles[0] with {Government=Government.RegencyKingdom,Traits=[],
                    Succession=hereditary?SuccessionMode.Hereditary:SuccessionMode.Appointment};
                simulation=New(rules,42,profiles,new WorldSettings(Diplomacy:diplomatic));
            }
            var g=new RuralTrial(simulation);
            g.N.SetTreasury(500);g.N.Stock[(int)Resource.Wood]=20;
            foreach(var c in simulation.Trials(g.N))
            {
                c.Health=95;c.Happiness=75;c.Hunger=0;c.Wealth=9;c.Age=32;
            }
            Town(g).Loyalty=60;Town(g).Residents=5;
            return g;
        }
        static Settlement Town(RuralTrial g)=>g.Sim.VotingTowns(g.N).Single(t=>t.Capital);
        static Citizen CitizenAt(RuralTrial g,string key)=>g.Sim.State.Citizens[g.R(key)];
        static void Play(RuralTrial g,params string[] actions)
        {
            foreach(string id in actions){g.Act(id);g.Next();}
        }
        RuralTrial Copy(RuralTrial g)=>new(Load(rules,g.Sim.Save()));
        static void Reject(RuralTrial g,string action)
        {
            var before=g.S.Accounts.ToArray();var stock=g.N.Stock.ToArray();int acted=g.S.Acted;
            double treasury=g.N.Treasury;
            g.Need(g.Sim.DecideSeat(0,action)!=null&&before.SequenceEqual(g.S.Accounts)&&g.S.Acted==acted&&
                g.N.Treasury==treasury&&g.N.Stock.SequenceEqual(stock),"Blocked order changed accounts · "+action);
        }
        static void Invalid(RuralTrial g,string key,int value)
        {
            g.S.Set(key,value);
            try{g.Validate();}
            catch(InvalidDataException){return;}
            g.Need(false,"Accepted invalid register entry · "+key);
        }
        int stage=0;
        foreach(int age in new[]{1,5,8,11,14})
        {
            var compact=Start(7,age);
            Play(compact,"river","hill");
            if(stage<2)Reject(compact,"diet3");
            int draft=stage<2?stage+1:3;
            compact.Act("diet"+draft);
            compact.Need(compact.R("riverVoice")>0&&compact.R("riverVoice")!=compact.R("hillVoice")&&
                compact.R("unionDue")==compact.Sim.Day+3+stage,"Missing or duplicate delegates.");
            var restored=Copy(compact);
            foreach(var g in new[]{compact,restored})
            {
                g.Next(g.R("unionDue")-g.Sim.Day);
                g.N.Stock[(int)Resource.Wood]=1;Reject(g,"ratify");
                g.N.Stock[(int)Resource.Wood]=2;g.Act("ratify");Reject(g,"ratify");
                g.Need(g.R("unionKind")==draft&&g.R("unionUntil")==g.Sim.Day+5+stage&&g.R("ratified")==1&&
                    g.N.Amount(Resource.Wood)==0&&g.R("river")==0&&g.R("hill")==0&&g.R("riverVoice")==0&&g.R("hillVoice")==0,
                    "Compact consumed the wrong appropriation or retained signers.");
                g.Next();Reject(g,"ratify");Reject(g,"diet1");
                g.Next(g.R("unionUntil")-g.Sim.Day);
                g.Need(g.R("unionKind")==0&&g.R("unionUntil")==0,"An expired charter retained benefits.");
            }
            compact.Need(compact.S.Accounts.SequenceEqual(restored.S.Accounts)&&compact.S.Log.SequenceEqual(restored.S.Log),
                "Union replay diverged.");

            var school=Start(8,age);
            Play(school,"ward");
            school.Act("guardian");
            school.Need(school.R("guardian")!=school.R("ward")&&school.R("guardianDue")==school.Sim.Day+3+stage,"Bad guardianship term.");
            var backup=Copy(school);
            foreach(var g in new[]{school,backup})
            {
                int heir=g.R("ward");
                g.Next();g.N.Stock[(int)Resource.Wood]=1;Reject(g,"wardWorks");
                g.N.Stock[(int)Resource.Wood]=2;Play(g,"wardWorks");Reject(g,"wardProtocol");
                g.Need(g.N.Amount(Resource.Wood)==0&&Town(g).Loyalty==64+stage&&g.R("lessons")==1,"Practical instruction lost a district outcome.");
                Play(g,"audit","teach");g.Next(Math.Max(0,g.R("majority")-g.Sim.Day));
                Play(g,"transfer");
                g.Need(g.N.Ministry.Deputy==heir&&g.N.Ministry.CrownHeir==heir&&g.N.Leader!.Citizen!=heir,"Seal transfer skipped nomination.");
                float before=g.Sim.Policy(0).Adjustment(NationEffect.Housebuilding);
                Play(g,"accession");
                g.Need(g.N.Leader?.Citizen==heir&&g.R("regencyReigns")==1&&g.R("accessionActive")==1&&
                    g.Sim.Policy(0).Adjustment(NationEffect.Housebuilding)>before,"Graduate never took office or lost instruction.");
                Reject(g,"accession");
            }
            school.Need(school.S.Accounts.SequenceEqual(backup.S.Accounts)&&school.N.Leader==backup.N.Leader&&
                school.S.Log.SequenceEqual(backup.S.Log),"Ward replay diverged.");
            stage++;
        }

        var shortage=Start(7);
        Play(shortage,"river","hill","join","river","hill");
        shortage.N.Stock[(int)Resource.Wood]=1;
        var agenda=shortage.Sim.SeatOptions(0);
        var drafts=agenda.Choices.Where(x=>x.Id.StartsWith("diet",StringComparison.Ordinal)).ToArray();
        shortage.Need(drafts.Length==3&&drafts.All(x=>x.Problem==null&&x.Priority==0)&&
            shortage.Sim.RecommendDecision(shortage.N,agenda,out _)?.Id=="join","Insufficient wood did not hold all three drafts for personal review.");
        shortage.Act("diet2");shortage.Next();Reject(shortage,"ratify");
        shortage.N.Stock[(int)Resource.Wood]=2;shortage.Act("ratify");
        shortage.Need(shortage.R("unionKind")==2&&shortage.N.Amount(Resource.Wood)==0,"A manual draft could not use its later delivery.");

        var grant=Start(7);
        var sponsor=grant.Sim.Trials(grant.N).First(c=>c.Id!=grant.N.Leader!.Citizen);
        sponsor.Wealth=25;
        Play(grant,"river","river","river");grant.Warning();
        double gold=grant.N.Treasury;
        grant.Act("riverGrant");grant.Warning(false);
        grant.Need(sponsor.Wealth==28&&grant.R("river")==2&&grant.N.Treasury==gold,"A relief allowance did not spend its previous appropriation.");
        grant.Next();Play(grant,"advance","join");grant.Next(grant.R("repay")-grant.Sim.Day+1);
        grant.Warning();gold=grant.N.Treasury;Play(grant,"reconcile");grant.Warning(false);
        grant.Need(grant.N.Treasury==gold-9&&grant.R("river")==1&&grant.R("loan")==0,"Post-default settlement did not reimburse the lender.");
        Play(grant,"hill","diet1");
        Invalid(Copy(grant),"hillVoice",grant.R("riverVoice"));
        CitizenAt(grant,"hillVoice").Happiness=12;Reject(grant,"ratify");grant.Next();
        grant.Need(grant.R("lapsedDiets")==1&&grant.R("river")==1&&grant.R("hill")==1,"Delegate refusal spent shares.");
        Play(grant,"diet2");grant.Next(grant.R("unionDue")-grant.Sim.Day+1);
        Reject(grant,"ratify");grant.Need(grant.R("lapsedDiets")==2,"Overdue consent stayed valid.");
        Play(grant,"diet1","ratify");
        float benefit=grant.Sim.Policy(0).Adjustment(NationEffect.Trade);
        Play(grant,"river","river","river");grant.Warning();
        grant.Need(grant.Sim.Policy(0).Adjustment(NationEffect.Trade)<benefit,"Secession did not suspend trade.");
        grant.Act("hill");grant.Warning(false);
        grant.Need(grant.Sim.Policy(0).Adjustment(NationEffect.Trade)==benefit,"Fiscal balance failed to restore the charter.");

        var missed=Start(8);
        Play(missed,"ward","guardian");
        Invalid(Copy(missed),"guardian",missed.R("ward"));
        Play(missed,"wardProtocol");
        missed.Next(missed.R("guardianDue")-missed.Sim.Day+1);
        missed.Warning();Reject(missed,"transfer");Reject(missed,"audit");Play(missed,"council");missed.Warning(false);
        missed.Need(missed.R("lessons")==1&&missed.R("missedAudits")==1&&missed.R("guardian")==0,"Lost training or retained delinquent guardian.");
        CitizenAt(missed,"ward").Health=0;missed.Next();missed.Warning();
        missed.Act("dismiss");missed.Warning(false);
        missed.Need(missed.R("heirStudy")==0&&missed.R("lessons")==0,"An orphaned household retained its training.");

        var entrenched=Start(8);
        Play(entrenched,"ward","guardian");
        entrenched.Next(entrenched.R("guardianDue")-entrenched.Sim.Day+1);
        entrenched.Need(entrenched.R("lessons")==0&&entrenched.R("regent")==3,"An early default did not entrench the guardian.");
        Play(entrenched,"teach","teach","teach","teach");Reject(entrenched,"teach");
        var restoredCouncil=Copy(entrenched);
        restoredCouncil.Need(restoredCouncil.R("regent")==7,"The completed curriculum lost influence on reload.");
        Invalid(entrenched,"regent",8);Reject(restoredCouncil,"transfer");
        Play(restoredCouncil,"council","transfer");
        restoredCouncil.Need(restoredCouncil.R("handover")==1&&restoredCouncil.R("regent")==0,"The council failed to release an entrenched household.");

        var succession=Start(8,hereditary:true);
        var child=succession.Sim.Trials(succession.N).First(c=>c.Id!=succession.N.Leader!.Citizen);
        child.Age=15;
        succession.Need(succession.Sim.DesignateSuccessor(0,child.Id)==null,"Could not name the protected minor.");
        Play(succession,"minor","guardian","wardProtocol");
        int regent=succession.R("guardian");
        Play(succession,"entrust");
        succession.Need(succession.N.Leader?.Citizen==regent&&succession.N.Ministry.RegentFor==child.Id&&
            succession.N.Ministry.CrownHeir==child.Id,"Guardian did not take temporary office.");
        Play(succession,"teach");Reject(succession,"transfer");
        var mature=Copy(succession);
        foreach(var g in new[]{succession,mature})
        {
            CitizenAt(g,"ward").Age=16;g.Sim.ReviewLeadership();g.Next();
            g.Need(g.N.Leader?.Citizen==child.Id&&g.N.Ministry.RegentFor==0&&g.R("ward")==0&&g.R("handover")==1&&g.R("regencyReigns")==1,
                "Coming of age did not end the regency.");
        }

        var visit=Start(8,diplomatic:true);
        var proposal=visit.Sim.ProposeTreaty(0,1,TreatyKind.NonAggression);
        visit.Need(proposal.Offer!=null&&visit.Sim.AnswerTreaty(1,proposal.Offer.Id,true)==null,"No peaceful guest.");
        Play(visit,"ward","guardian");
        float trust=visit.Sim.Attitude(1,0).Trust;
        visit.Act("wardProtocol");
        visit.Need(visit.Sim.Attitude(1,0).Trust>trust,"Diplomatic instruction reached no ally.");

        foreach(int id in new[]{7,8})
        {
            var ai=Start(id);ai.N.Computer=true;
            for(int day=0;day<13;day++)
            {
                ai.Sim.RunDelegation(ai.N,ai.Sim.SeatOptions(0));ai.Next();
            }
            ai.Need(id==7?ai.R("ratified")>0:ai.R("regencyReigns")>0,"The delegated court failed to complete its mandate.");
        }
        var human=Start(8);
        Play(human,"ward","teach","teach");human.Next();Play(human,"transfer");
        int ruler=human.N.Leader!.Citizen;human.S.DelegateActions=true;
        human.Sim.RunDelegation(human.N,human.Sim.SeatOptions(0));
        human.Need(human.N.Leader?.Citizen==ruler,"Player delegation silently retired the sovereign.");
    }
}

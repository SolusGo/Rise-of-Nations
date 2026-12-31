namespace Sovereign.Core;

internal static class SeatDynastyChecks
{
    public static void Run(Balance rules)=>Simulation.CheckDynasticSettlement(rules);
}

public sealed partial class Simulation
{
    internal static void CheckDynasticSettlement(Balance rules)
    {
        RuralTrial Start(bool foreign=false)
        {
            var profiles=rules.Nations.CampaignProfiles(3,42);
            profiles[0]=profiles[0] with {Government=Government.Monarchy,Traits=[]};
            var sim=New(rules,42,profiles,new WorldSettings(Diplomacy:foreign));
            var g=new RuralTrial(sim);g.N.SetTreasury(500);
            foreach(var citizen in sim.Trials(g.N))citizen.Happiness=75;
            var town=sim.VotingTowns(g.N).Single(t=>t.Capital);town.Residents=5;town.Loyalty=65;
            return g;
        }
        static Citizen[] Members(RuralTrial g)=>g.Sim.Trials(g.N)
            .Where(c=>c.Id!=g.N.Leader!.Citizen&&c.Id!=g.Sim.PresumptiveHeir(0)!.Id).ToArray();
        static void Dispute(RuralTrial g)
        {
            var choice=Members(g)[0];int rival=g.Sim.PresumptiveHeir(0)!.Id;
            g.Act("heir"+choice.Id);g.Warning();
            g.Need(g.Sim.NationalBulletins(false).Any(x=>x.Group==BulletinGroup.Petition &&
                x.Route==BulletinRoute.Government && x.Deadline==g.Sim.Day+7),
                "The rival petition must show its last playable day even when suggestions are disabled.");
            g.Need(g.R("claimHeir")==choice.Id&&g.R("claimRival")==rival&&g.N.Ministry.DisputeUntil==g.Sim.Day+8,
                "The rival household did not contest a changed succession.");
        }
        static void Succeed(RuralTrial g)
        {
            int named=g.N.Ministry.CrownHeir;
            g.Need(g.Sim.RetireLeader(0)==null&&g.N.Leader?.Citizen==named,"Ordinary hereditary succession failed.");
            g.Next();
        }
        var family=Start();var people=Members(family);
        var spouse=people[1];string wedding="wed"+spouse.Id;
        spouse.Happiness=20;
        family.Need(family.Sim.DecideSeat(0,wedding)!=null&&family.R("consort")==0&&family.N.Treasury==500,"An unwilling match was charged or forced.");
        spouse.Happiness=75;family.Act(wedding);
        family.Need(family.R("consort")==spouse.Id&&family.R("nobles")==62&&family.N.Treasury==488,"The old wedding fee or benefit changed.");
        family.Next();Dispute(family);family.Next();family.Act("endorse"+spouse.Id);family.Next();
        var other=people[2];int original=other.Household;other.Household=spouse.Household;
        family.Need(family.Sim.DecideSeat(0,"endorse"+other.Id)!=null,"A single household signed twice.");
        other.Household=original;family.Act("endorse"+other.Id);family.Next();family.First("hearing");
        var reload=new RuralTrial(Load(rules,family.Sim.Save()));
        foreach(var g in new[]{family,reload})
        {
            g.Next();var town=g.Sim.State.Settlements[g.R("district0")];town.OccupyingNation=1;
            g.Need(g.Sim.DecideSeat(0,"compact")!=null,"An occupied town endorsed the succession.");
            town.OccupyingNation=null;g.Act("compact");g.Warning(false);g.Next();g.Act("grant");
            g.Need(g.Sim.SeatOptions(0).Earned,"Legacy undisputed line award lost.");
            int expected=g.N.Ministry.CrownHeir;Succeed(g);
            g.Need(g.R("recognised")==expected&&g.R("recognitions")==1&&g.R("mourning")==1&&g.R("consort")==0&&
                town.Loyalty==75&&g.R("claimPhase")==0,"The crown did not honour the signed settlement.");
            g.Act("funeral");g.Next();g.Warning(false);
            g.Need(g.R("recognitions")==1&&g.R("mourning")==0,"Recognition repeated on a later review.");
        }
        family.Need(family.S.Accounts.SequenceEqual(reload.S.Accounts)&&family.S.Log.SequenceEqual(reload.S.Log)&&
            family.N.Ministry.Proceedings.SequenceEqual(reload.N.Ministry.Proceedings)&&family.N.Leader==reload.N.Leader&&
            family.N.Treasury==reload.N.Treasury,"A restored royal petition produced a different outcome.");

        var missed=Start();Dispute(missed);missed.Next(7);
        missed.Need(missed.Sim.NationalBulletins(false).Any(x=>x.Title=="Rival claim to the crown" && x.Urgent &&
            x.Timing(missed.Sim.Day)=="Today"),"No final-day warning.");
        missed.Next();missed.Warning();
        missed.Need(!missed.Sim.NationalBulletins().Any(x=>x.Title=="Rival claim to the crown"),"Expired royal deadline.");
        missed.Need(missed.R("claimPhase")==4&&missed.R("nobles")==38,"Ignoring the claim had no consequence.");
        Succeed(missed);missed.Warning();
        missed.Need(missed.R("claimPhase")==5&&missed.R("recognitions")==0,"An unsettled coronation received recognition.");
        double cash=missed.N.Treasury;missed.Act("peers");
        missed.Need(missed.N.Treasury==cash-9&&missed.R("recognitions")==1&&missed.R("claimPhase")==0,"Peers failed to restore recognition.");
        missed.Next();missed.Act("funeral");missed.Warning(false);

        var direct=Start();var nominee=Members(direct)[0];
        direct.Need(direct.Sim.DesignateSuccessor(0,nominee.Id)==null&&direct.R("claimHeir")==nominee.Id,"Ministry nomination bypassed the court.");
        direct.Act("yield");direct.Need(direct.N.Ministry.CrownHeir==0&&direct.R("claimPhase")==0,"Withdrawal failed.");
        direct.Next();Dispute(direct);nominee.Health=0;direct.Sim.RemoveCasualties();direct.Sim.RefreshPeople();direct.Next();
        direct.Need(direct.N.Ministry.CrownHeir==0&&direct.R("claimPhase")==0,"The deceased heir kept a claim.");

        foreach(bool revoke in new[]{false,true})
        {
            var g=Start(true);var sim=g.Sim;
            Dispute(g);g.Next();g.First("endorse");g.Next();g.First("hearing");g.Next();
            g.Need(sim.DecideSeat(0,"witness1")!=null,"A foreign court signed without an agreement.");
            var offer=sim.ProposeTreaty(0,1,TreatyKind.NonAggression);
            g.Need(offer.Offer!=null&&sim.AnswerTreaty(1,offer.Offer.Id,true)==null,"The diplomatic partner could not sign the treaty.");
            sim.ChangeRelation(1,0,12,-10,"Support for the accession");g.Act("witness1");g.Next();
            g.Act("compact");g.Next();float trust=sim.Attitude(1,0).Trust;
            if(revoke)g.Need(sim.RevokeTreaty(0,sim.Agreements(0,1).Single().Id),"Failed to withdraw the treaty.");
            Succeed(g);
            if(revoke)
            {
                g.Need(g.R("claimPhase")==5&&g.R("recognitions")==0,"Expired support was counted on accession.");
                g.First("endorse");g.Next();g.Act("compact");
                g.Need(g.R("recognitions")==1,"Domestic redress required a foreign signature.");
            }
            else g.Need(g.R("recognitions")==1&&sim.Attitude(1,0).Trust>trust,"Treaty witness was not recognised.");
            g.Need(sim.State.Wars.Count==0,"A dynastic petition started an unwanted war.");
        }
        CheckRoyalInheritance(rules);
        Console.WriteLine("Crowned Monarchy · consent, petitions, district support, treaty witnesses, five Age tiers, Timeless, regency, jointure, three generations and estate recovery passed.");
    }

    private static void CheckRoyalInheritance(Balance rules)
    {
        RuralTrial Start(int age=0)
        {
            var g=new RuralTrial(RuralStart(rules,1,age:age));
            foreach(var citizen in g.Sim.Trials(g.N))citizen.Happiness=75;
            var town=g.Sim.VotingTowns(g.N).Single(t=>t.Capital);
            town.Residents=5;town.Loyalty=65;g.N.Stock[(int)Resource.Wood]=20;
            g.N.Ministry.Approval=65;
            return g;
        }
        static Citizen Ruler(RuralTrial g)=>g.Sim.State.Citizens[g.N.Leader!.Citizen];
        static Citizen Child(RuralTrial g,Citizen parent,int age)
        {
            var child=g.Sim.AddCitizen(0,g.N.Capital,age,parent);
            child.Happiness=75;if(age<16)child.MaturesOn=g.Sim.Day+24;
            g.Sim.RefreshPeople();return child;
        }
        static void Die(RuralTrial g,Citizen citizen)
        {
            citizen.Health=0;g.Sim.RemoveCasualties();g.Sim.RefreshPeople();g.Sim.ReviewLeadership();
        }
        foreach(var (age,action,form) in new[]{(1,"oathDeed",1),(5,"charterDeed",2),(9,"civilDeed",3),(0,"civilDeed",3),
            (11,"publicDeed",4),(14,"strategyDeed",5),(16,"ethicsDeed",6)})
        {
            var original=Start(age);
            var parent=Ruler(original);parent.Age=65;
            int child=Child(original,parent,41).Id;
            original.Act("grant");original.Next();original.Act("branch"+child);original.Next();
            if(form==1){original.First("steward");original.Next();}
            if(form==4)
            {
                original.N.Ministry.Approval=49;
                original.Need(original.Sim.DecideSeat(0,action)!=null,"Unpopular public investiture accepted.");
                original.N.Ministry.Approval=65;
            }
            original.First(action);
            original.Need(original.R("deedForm")==form&&original.R("deedHeir")==child,"Wrong form or beneficiary.");
            if(form==2)original.Need(original.N.Amount(Resource.Wood)==18,"Charter timber was not consumed.");
            var reload=new RuralTrial(Load(rules,original.Sim.Save()));
            foreach(var g in new[]{original,reload})
            {
                Die(g,Ruler(g));
                g.Need(Ruler(g).Id==child,"A valid child did not succeed.");
                int skill=(int)DeedSkill(form),before=g.N.Ministry.Current!.Skills[skill];
                g.Next();
                g.Need(g.R("houseGeneration")==2&&g.R("inheritances")==1&&g.R("deedForm")==0&&
                    g.N.Ministry.Current!.Skills[skill]==Math.Min(100,before+DeedTuition(form)),"Deed tuition or descent missing.");
                g.Need(g.Sim.SeatOptions(0).Choices.Single(c=>c.Id=="funeral").Name.Contains("funeral"),"Death did not open a funeral.");
                g.Act("funeral");g.Next();
                var grandchild=Child(g,Ruler(g),19);
                Die(g,Ruler(g));g.Next();
                g.Need(Ruler(g).Id==grandchild.Id&&g.R("houseGeneration")==3&&g.R("houseFounder")==parent.Id&&
                    g.S.Honours.Contains("Three generations of the Crown")&&g.R("inheritances")==1,"Natural descent across two archived parents failed.");
            }
            original.Need(original.S.Accounts.SequenceEqual(reload.S.Accounts)&&original.S.Log.SequenceEqual(reload.S.Log)&&
                original.N.Ministry.Proceedings.SequenceEqual(reload.N.Ministry.Proceedings)&&
                original.N.Ministry.Current!.Skills.SequenceEqual(reload.N.Ministry.Current!.Skills),"A restored estate or lineage diverged.");
        }

        foreach(bool protect in new[]{false,true})
        {
            var g=Start(11);var spouse=g.Sim.Trials(g.N).First(c=>c.Id!=g.N.Leader!.Citizen&&WillSign(c));
            spouse.Age=50;var child=Child(g,spouse,24);float wealth=spouse.Wealth;
            int household=spouse.Household;spouse.Household=Ruler(g).Household;
            g.Need(g.Sim.DecideSeat(0,"wed"+spouse.Id)!=null,"Marriage within one household was accepted.");
            spouse.Household=household;g.Act("wed"+spouse.Id);g.Next();
            if(protect)
            {
                g.Act("jointure");g.Next();
                g.Need(Math.Abs(spouse.Wealth-wealth-6)<.001,"The spouse never received the jointure.");
            }
            g.Act("branch"+child.Id);g.Next();g.Act("grant");g.Next();g.Act("publicDeed");
            g.N.Ministry.Approval=35;
            g.Need(g.Sim.RoyalDeedRisk(g.N)!=null,"An endangered deed showed no warning.");
            g.Need(g.Sim.RetireLeader(0)==null,"Could not retire the founder.");g.Next();
            g.Need(g.R("houseGeneration")==1&&g.R("sequestered")== (protect?0:1)&&g.R("inheritances")==0,
                "The consort's branch was confused with blood descent or received unearned tuition.");
            if(!protect)
            {
                g.Need(g.Sim.DecideSeat(0,"rent")!=null,"A frozen estate still paid rent.");
                var release=new RuralTrial(Load(rules,g.Sim.Save()));
                release.Act("releaseTitles");release.Need(release.R("estates")==0&&release.R("sequestered")==0,"Land release failed.");
                g.Act("confirmTitles");g.Next();g.Act("rent");
                g.Need(g.R("sequestered")==0&&g.R("estates")==1,"Confirmation failed.");
            }
        }
        var ward=Start();int founder=Ruler(ward).Id;
        int minor=Child(ward,Ruler(ward),14).Id;
        ward.Act("grant");ward.Next();ward.Act("branch"+minor);ward.Next();ward.First("steward");ward.Next();
        int deputy=ward.N.Ministry.Deputy;ward.Act("civilDeed");Die(ward,Ruler(ward));ward.Next();
        ward.Need(ward.N.Ministry.RegentFor==minor&&Ruler(ward).Id==deputy&&ward.R("houseBearer")==founder&&ward.R("deedHeir")==minor,
            "A regent took personal possession of the inheritance.");
        int replacement=ward.Sim.Trials(ward.N).First(c=>c.Id!=deputy).Id;
        ward.Need(ward.Sim.DesignateSuccessor(0,0)!=null&&ward.Sim.DesignateSuccessor(0,replacement)!=null&&
            ward.N.Ministry.CrownHeir==minor,"The regent bypassed the ward through the ministry.");
        var retired=new RuralTrial(Load(rules,ward.Sim.Save()));
        retired.Need(retired.Sim.DesignateSuccessor(0,replacement,true)==null&&retired.Sim.RetireLeader(0)==null&&
            Ruler(retired).Id==replacement&&retired.N.Ministry.RegentFor==minor,"Regent retirement stranded the ward.");
        retired.Next();
        retired.Need(retired.R("houseBearer")==founder&&retired.R("deedHeir")==minor,"The second regent seized the deed.");
        var loss=new RuralTrial(Load(rules,ward.Sim.Save()));
        Die(loss,loss.Sim.State.Citizens[minor]);
        loss.Need(loss.N.Ministry.RegentFor==0&&loss.Sim.DesignateSuccessor(0,replacement)==null,"The death of the ward locked the succession.");
        var reform=new RuralTrial(Load(rules,ward.Sim.Save()));
        reform.S.Statutes[122]=0;
        reform.Sim.ApplySuccessionSettlement(reform.N,true);
        reform.Need(reform.N.Ministry.RegentFor==0&&reform.N.Ministry.CrownHeir==0&&
            reform.Sim.DesignateSuccessor(0,replacement)==null,"Adopting appointment left an obsolete regency.");
        var resumed=new RuralTrial(Load(rules,ward.Sim.Save()));
        // An older save could contain a valid regency with a withdrawn heir.
        resumed.N.Ministry.CrownHeir=0;
        var adult=resumed.Sim.State.Citizens[minor];adult.Age=16;adult.MaturesOn=0;resumed.Sim.ReviewLeadership();resumed.Next();
        int term=resumed.N.Leader!.Sequence;
        resumed.Sim.ReviewLeadership();resumed.Sim.ReviewLeadership();
        resumed.Need(Ruler(resumed).Id==minor&&resumed.R("houseGeneration")==2&&resumed.R("inheritances")==1&&resumed.R("inRegency")==0,
            "A temporary regency interrupted the family line.");
        resumed.Need(resumed.N.Leader.Sequence==term,"Coming of age triggered repeated successions.");
        resumed.S.Set("deedForm",7);
        bool rejected=false;
        try{resumed.Validate();}catch(InvalidDataException){rejected=true;}
        resumed.Need(rejected,"An invalid settlement was accepted.");

        // Load a previous register containing only the pre-house marriage fields.
        var prior=Start();prior.First("wed");int partner=prior.R("consort");
        prior.S.Accounts.Remove("spouseA0");prior.S.Accounts.Remove("spouseB0");prior.S.Accounts.Remove("familyReview");
        var migrated=new RuralTrial(Load(rules,prior.Sim.Save()));
        migrated.Next();
        migrated.Need(CrownPartner(migrated.S,Ruler(migrated).Id)==partner&&migrated.N.Treasury==prior.N.Treasury&&
            migrated.R("unions")==prior.R("unions"),"Restoring an older wedding charged a second fee or lost the union.");

        var profiles=rules.Nations.CampaignProfiles(3,42);
        profiles[0]=profiles[0] with {Government=Government.FeudalEmpire,Traits=[],Succession=SuccessionMode.Hereditary};
        var feudal=new RuralTrial(New(rules,42,profiles));
        var junior=Child(feudal,Ruler(feudal),13);
        feudal.Need(feudal.Sim.DesignateSuccessor(0,junior.Id)==null,"A second hereditary charter rejected a ward.");
        Die(feudal,Ruler(feudal));
        feudal.Need(feudal.Sim.DesignateSuccessor(0,0)!=null&&feudal.N.Ministry.RegentFor==junior.Id,"Another hereditary regent withdrew the heir.");
        junior.Nation=1;
        feudal.Sim.ReviewLeadership();
        feudal.Need(feudal.N.Ministry.RegentFor==0&&feudal.N.Ministry.CrownHeir==0,"An emigrating heir kept a regency.");

        var cycle=Start();
        cycle.N.SetTreasury(500);cycle.N.Computer=true;
        foreach(var speaker in cycle.Sim.Trials(cycle.N))speaker.Happiness=20;
        var parentRuler=Ruler(cycle);parentRuler.Happiness=75;parentRuler.Age=61;
        var descendant=Child(cycle,parentRuler,28);
        cycle.Next();
        cycle.Sim.RunDelegation(cycle.N,cycle.Sim.SeatOptions(0));
        cycle.Need(cycle.N.Ministry.CrownHeir==descendant.Id,"An unrelated speaker displaced a direct heir.");
        var willing=cycle.Sim.AddCitizen(0,cycle.N.Capital,22);
        willing.Happiness=75;cycle.Sim.RefreshPeople();
        cycle.Next(6);
        cycle.Need(cycle.R("courtMatch")==willing.Id,"The family census missed the consenting independent household.");
        willing.Happiness=20;
        cycle.Need(cycle.Sim.DecideSeat(0,"wed"+willing.Id)!=null,"An earlier indication of consent overrode a refusal.");
        willing.Happiness=75;
        for(int i=0;i<60;i++)
        {
            cycle.Sim.RunDelegation(cycle.N,cycle.Sim.SeatOptions(0));
            cycle.Next();
        }
        cycle.Need(cycle.R("consort")==willing.Id&&cycle.R("estates")>=2&&cycle.R("nobles")>=50&&
            cycle.R("lastDues")==0&&cycle.S.Acted<cycle.Sim.Day-12,"A stable wealthy household kept cycling rents or missed the marriage.");

        var retirement=Start();
        var outgoing=Ruler(retirement);outgoing.Age=61;
        var incoming=Child(retirement,outgoing,32);
        retirement.Act("grant");retirement.Next();retirement.Act("branch"+incoming.Id);retirement.Next();
        retirement.Act("civilDeed");retirement.Next();
        retirement.Need(retirement.Sim.DecideSeat(0,"retirement")!=null,"A new ruler skipped the first year.");
        retirement.Next(CampaignDate.DaysPerYear);
        incoming.Happiness=20;
        retirement.Need(retirement.Sim.DecideSeat(0,"retirement")!=null,"An unwilling heir was forced to accept office.");
        incoming.Happiness=75;retirement.Act("retirement");
        var successionCopy=new RuralTrial(Load(rules,retirement.Sim.Save()));
        foreach(var g in new[]{retirement,successionCopy})
        {
            g.Need(Ruler(g).Id==outgoing.Id,"The nomination bypassed ordinary succession review.");
            g.Next();g.Sim.ReviewLeadership();g.Next();
            g.Need(Ruler(g).Id==incoming.Id&&g.R("inheritances")==1&&g.R("houseGeneration")==2&&
                g.Sim.State.Citizens.ContainsKey(outgoing.Id),"The lawful retirement lost a living ruler's deed.");
        }

        var automated=Start();automated.S.DelegateActions=true;
        while(automated.Sim.Day<5&&automated.S.Acted==0)automated.Sim.Advance();
        automated.Need(automated.S.Acted>0&&automated.R("houseBearer")==Ruler(automated).Id,"Delegated campaign skipped the royal court.");
        var continued=new RuralTrial(Load(rules,automated.Sim.Save()));
        foreach(var g in new[]{automated,continued})while(g.Sim.Day<6)g.Sim.Advance();
        automated.Need(automated.S.Accounts.SequenceEqual(continued.S.Accounts)&&automated.S.Log.SequenceEqual(continued.S.Log)&&
            automated.N.Leader==continued.N.Leader,"Delegated campaign diverged after a live save.");
    }
}

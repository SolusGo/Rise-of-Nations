using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

internal static class SeatPersonalTrackChecks
{
    public static void Run(Balance rules)=>Simulation.CheckAllPersonalTracks(rules);
}

public sealed partial class Simulation
{
    internal static void CheckAllPersonalTracks(Balance rules)
    {
        var failures=new List<Exception>();
        for(int number=656;number<=695;number++)
        {
            try{Track(number);}
            catch(Exception ex){failures.Add(new InvalidOperationException($"Personal challenge #{number} · {ex.Message}",ex));}
        }
        if(failures.Count>0)throw new AggregateException(failures);
        foreach(int outside in new[]{655,696})
        {
            var other=RuralStart(rules,outside);
            if(other.BeginPersonalGoal(0)==null)throw new InvalidOperationException("Non-character accepted a personal goal.");
        }
        foreach(int number in new[]{683,684,691})
        {
            var game=RuralStart(rules,number);
            if(game.BeginPersonalGoal(0)==null||game.State.Nations[0].Seat.Read("personalState")!=0)
                throw new InvalidOperationException($"#{number} accepted a challenge without diplomacy.");
        }
        var small=rules.Nations.CampaignProfiles(3,42);
        small[0]=small[0] with {Government=Government.TheDiplomat,Traits=[]};
        if(New(rules,42,small,WorldSettings.Standard with {Diplomacy=true}).BeginPersonalGoal(0)==null)
            throw new InvalidOperationException("An undersized congress was offered an impossible goal.");
        // A trade loading three shipments in a day still earns one review.
        var field=RuralStart(rules,693).State.Nations[0].Seat;
        field.Set("days",3);field.Set("grower",8);field.Set("start",7);
        RecordFieldTrial(field,7,9,Resource.Food,7);
        RecordFieldTrial(field,7,8,Resource.Food,6);
        RecordFieldTrial(field,7,8,Resource.Wood,7);
        if(field.Read("fieldTrial")!=0)throw new InvalidOperationException("A different worker or plot earned garden credit.");
        for(int i=0;i<3;i++)RecordFieldTrial(field,7,8,Resource.Food,7);
        if(field.Read("fieldTrial")!=1)throw new InvalidOperationException("A harvest was ignored or counted repeatedly.");

        var trip=new RuralTrial(RuralStart(rules,672));
        trip.Act("atlas");
        trip.Need(trip.Sim.TravelForSurvey(0)!=null,"Travelling without a survey");
        trip.Next();
        trip.Act("survey");
        int traveller=trip.N.Leader!.Citizen;
        var before=trip.Sim.State.Citizens[traveller].Position;
        string? problem=trip.Sim.TravelForSurvey(0);
        trip.Need(problem==null,"Survey order rejected. "+problem);
        trip.Need(trip.Sim.State.Citizens[traveller].Position==before && trip.Sim.TravelForSurvey(0)!=null,
            "Travel was instant or a second order replaced the first.");
        var journey=Load(rules,trip.Sim.Save());
        for(int tick=0;tick<7*rules.TickRate*rules.SecondsPerDay && journey.State.Nations[0].Seat.Read("discoveries")==0;tick++)
            journey.Advance();
        trip.Need(journey.State.Nations[0].Seat.Read("discoveries")==1 &&
            journey.State.Citizens[traveller].Position.DistanceTo(trip.N.Capital)>=14,
            "A leader walking after reload could not finish a survey.");
        var founder=new RuralTrial(RuralStart(rules,659));
        founder.Act("identity");founder.Next();founder.Act("remove");
        founder.Need(founder.Sim.BeginPersonalGoal(0)!=null,"The successor attempted a founder-only challenge.");
        // Real leadership removal must close a live attempt permanently for that term.
        foreach(bool fatal in new[]{false,true})
        {
            var g=new RuralTrial(RuralStart(rules,669));
            g.Need(g.Sim.BeginPersonalGoal(0)==null,"Failed to opt in.");
            g.Act("clock");g.Next();g.Act("run1");g.Next();
            int previous=g.N.Leader!.Citizen;
            if(fatal)
            {
                var actor=g.Sim.State.Citizens[previous];
                actor.Health=0;actor.DeathCause="Illness";g.Sim.RemoveCasualties();g.Sim.RefreshPeople();g.Sim.ReviewLeadership();
                g.Need(g.Sim.State.CitizenArchive.ContainsKey(previous),"Leader death did not enter the archive.");
            }
            else g.Need(g.Sim.RetireLeader(0)==null,"Unable to retire the serving leader.");
            g.Need(g.R("personalState")==3&&g.R("personalEnd")==g.Sim.Day&&g.N.Leader?.Citizen!=previous,
                "Leadership loss left a challenge active.");
            var copy=new RuralTrial(Load(rules,g.Sim.Save()));copy.Next();
            copy.Need(copy.R("personalState")==3&&copy.R("personalOwner")==previous&&copy.R("due")==0,
                "Reload or succession restored the unfinished attempt.");
            copy.Need(copy.Sim.BeginPersonalGoal(0)==null&&copy.R("personalOwner")==copy.N.Leader!.Citizen&&copy.R("personalEnd")==0,
                "A new officeholder could not open a fresh attempt.");
            for(int index=0;index<4;index++)
            {
                copy.Output(2);copy.Act(index%2==0?"run1":"run2");copy.Next(3);
            }
            copy.Need(copy.R("personalState")==2&&copy.R("records")==4,"A successor could not win through fresh national objectives.");
        }
        Console.WriteLine("Personal goals · 40 opt-ins and earned board checks, mentor training, transfer, deaths, retirements and replays passed.");

        void Track(int id)
        {
            var profiles=rules.Nations.CampaignProfiles(id==691?5:3,42);
            profiles[0]=profiles[0] with {Government=rules.Nations.Governments.Single(kv=>kv.Value.CatalogueNumber==id).Key,Traits=[]};
            var start=New(rules,42,profiles,WorldSettings.Standard with {Nations=id==691?5:3,Diplomacy=id is 683 or 684 or 691});
            var first=start.SeatOptions(0);
            if(first.Earned||string.IsNullOrWhiteSpace(first.Achievement)||start.State.Nations[0].Seat.Read("personalState")!=0)
                throw new InvalidOperationException("A new nation lacks an unearned goal.");
            start.State.Nations[0].SetTreasury(500);
            if(start.BeginPersonalGoal(0)!=null||start.BeginPersonalGoal(0)==null)throw new InvalidOperationException("Opt-in was missing or repeatable.");
            var g=new RuralTrial(Load(rules,start.Save()));
            var sim=g.Sim;var n=g.N;var s=g.S;var leader=n.Leader!;
            if(id==685)
            {
                var student=sim.State.Citizens.Values.First(p=>p.Nation==0 && AvailableMinister(n,p) &&
                    !n.Ministry.Cabinet.Values.Any(m=>m.Citizen==p.Id));
                var school=new RuralTrial(Load(rules,sim.Save()));
                school.S.Set("pupil0",student.Id);
                var proposal=school.Sim.PlanCareerOrder(0)??throw new InvalidOperationException("No graduate recommendation.");
                g.Need(proposal.Pupil==student.Id && proposal.Office!=null &&
                    school.Sim.ConfirmCareerOrder(proposal with {Incumbent=-1})!=null &&
                    school.Sim.ConfirmCareerOrder(proposal)==null && school.Sim.ConfirmCareerOrder(proposal)!=null &&
                    school.R("prominent")==0,"Appointment skipped confirmation or bypassed review.");
            }
            if(id==656)
            {
                var change=Load(rules,sim.Save());
                var country=change.State.Nations[0];
                country.Ministry.Approval=85;
                g.Need(change.AdoptCharter(0,Government.Monarchy)==null &&
                    Load(rules,change.Save()).State.Nations[0].Seat.Careers?.Single() is
                        {Charter:656,Won:false,Reason:"Charter changed"},
                    "Charter transition silently discarded an active challenge.");
            }
            int R(string key)=>s.Read(key);
            void Set(string key,int value)=>s.Set(key,value);
            g.Need(R("personalState")==1&&R("personalStart")==sim.Day&&R("personalOwner")==leader.Citizen&&R("personalTerm")==leader.Sequence,
                "The loaded attempt did not belong to its original leader and term.");
            if(id==664)
            {
                // Unlike a finished inheritance, this objective must be attainable
                // before the leader retires. Continue the simulation through transfer.
                const string legacy="Pass a trained skill to a successor";
                s.Honours.Add(legacy);
                g.First("pupil-");var pupil=R("pupil");
                foreach(var skill in Lessons)
                {
                    g.Next();g.Act("teach-"+(int)skill);
                }
                g.Need(R("personalState")==2&&R("graduates")==0&&sim.SeatOptions(0).Earned,"The mentor could not win while in office.");
                g.Next();g.Act("handover");g.Next();
                g.Need(n.Leader?.Citizen==pupil&&R("graduates")==1&&R("personalState")==2,"Skills or the victory did not survive handover.");
                var after=Load(rules,sim.Save()).State.Nations[0].Seat;
                g.Need(after.Honours.Contains(legacy)&&after.Read("personalState")==2&&after.Read("personalOwner")==leader.Citizen,
                    "Handover erased the historic honour or replaced the victor.");
                return;
            }
            // Family tests exercise the underlying actions. Place each board at its
            // own threshold to independently test the common victory gates.
            if(id is >=669 and <=681){Set("founded",1);Set("owner",leader.Citizen);}
            if(id is >=682 and <=695)Set("charter",1);
            switch(id)
            {
                case 656:Set("captain",leader.Citizen);Set("built",1);Set("learned",1);Set("chapters",2);break;
                case 657:Set("prevented",2);break;
                case 658:Set("gains",2);Set("reconciled",1);break;
                case 659:Set("captain",leader.Citizen);Set("generations",2);Set("vigil",4);break;
                case 660:Set("rescues",3);break;
                case 661:Set("infamy",60);Set("opposition",29);break;
                case 662:Set("popularity",85);break;
                case 663:Set("correct",3);break;
                case 665:Set("fulfilled",3);break;
                case 666:Set("days",6);break;
                case 667:for(int i=0;i<3;i++)Set("practice"+i,2);break;
                case 668:Set("papers",3);break;
                case 669:Set("records",4);Set("personal",4);break;
                case 670:Set("decisions",5);Set("personal",5);Set("care",3);Set("duty",2);break;
                case 671:Set("papers",3);Set("personal",3);Set("variety",7);break;
                case 672:Set("discoveries",3);Set("personal",3);Set("charted",7);break;
                case 673:Set("ventures",3);Set("personal",3);break;
                case 674:Set("doctrines",3);Set("personal",3);break;
                case 675:Set("settlements",3);Set("personal",3);break;
                case 676:Set("rounds",3);Set("personal",3);break;
                case 677:Set("exhibits",3);Set("personal",3);Set("variety",7);break;
                case 678:Set("seals",3);Set("personal",3);Set("quality",12);break;
                case 679:Set("shows",3);Set("personal",3);break;
                case 680:Set("landmarks",3);Set("personal",3);break;
                case 681:Set("grade",5);Set("personal",5);Set("ascents",5);break;
                case 682:Set("mask",7);Set("disciplines",3);break;
                case 683:Set("momentum",8);break;
                case 684:Set("duels",3);Set("streak",3);break;
                case 685:Set("prominent",2);Set("alumni",2);break;
                case 686:Set("portfolio",7);Set("patents",3);break;
                case 687:
                    for(int i=0;i<5;i++)
                    {
                        sim.Record(HistoricalEventKind.Office,0,leader.Citizen,leader.Name,n.Capital,"Public record "+i);
                        Set("volume"+i,sim.State.History.Count);
                    }
                    Set("records",5);break;
                case 688:Set("visions",3);break;
                case 689:Set("skills",7);Set("crises",3);break;
                case 690:for(int i=0;i<3;i++)Set("ruling"+i,i+1);Set("precedents",3);break;
                case 691:Set("last",4);Set("summits",3);break;
                case 692:Set("gifts",4);Set("personal",4);break;
                case 693:for(int i=0;i<4;i++)Set("plot"+i,g.Build(B.House,12+i*6,0).Id);Set("gardens",4);break;
                case 694:Set("phases",3);break;
                case 695:Set("story",15);Set("achievements",4);break;
            }
            g.Validate();
            long step=(long)(rules.TickRate*rules.SecondsPerDay);
            sim.State.Tick+=step*2;
            var board=sim.CheckInstitution(n,false);
            g.Need(board.Earned&&board.Achievement==first.Achievement&&R("personalState")==1,"Board did not earn its objective or bypassed the three-day wait.");
            s.Trust=49;sim.State.Tick+=step;sim.CheckInstitution(n,false);
            g.Need(R("personalState")==1,"Low trust incorrectly awarded a personal victory.");
            s.Trust=50;sim.CheckInstitution(n,false);
            g.Validate();
            sim.CheckInstitution(n,false);
            g.Need(s.Careers is {Count:1} && s.Careers[0].Won && s.Careers[0].Reason==first.Achievement &&
                Load(rules,sim.Save()).State.Nations[0].Seat.Careers?.Single()==s.Careers[0],
                "Personal victory was duplicated or lost on reload.");
            g.Need(R("personalState")==2&&R("personalEnd")==sim.Day&&sim.State.VictoryOutcome==null&&sim.BeginPersonalGoal(0)!=null,
                "Valid personal win did not persist independently of national victory.");
        }
    }
}

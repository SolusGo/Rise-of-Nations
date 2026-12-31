namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void CheckEnvoys(Balance rules)
    {
        Simulation Start(int id=241,bool active=true)
        {
            var profiles=rules.Nations.CampaignProfiles(3,42);
            profiles[0]=profiles[0] with {Government=rules.Nations.Governments.Single(g=>g.Value.CatalogueNumber==id).Key,Traits=[]};
            if(id==1)profiles[1]=profiles[1] with {Government=Government.Monarchy,Traits=[]};
            var sim=New(rules,42,profiles,new WorldSettings(Diplomacy:active));
            foreach(var nation in sim.State.Nations){nation.SetTreasury(180);nation.Computer=false;nation.Ministry.Approval=65;}
            if(id==1)
                foreach(var realm in sim.State.Nations.Take(2))
                {
                    var monarch=sim.State.Citizens[realm.Leader!.Citizen];
                    monarch.Age=28;monarch.Happiness=80;monarch.Health=90;monarch.Hunger=0;
                }
            return sim;
        }
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        static void DayOfVisits(Simulation sim,int days=1)
        {
            for(int i=0;i<days;i++)
            {
                sim.State.Tick+=(long)(sim.Rules.SecondsPerDay*sim.Rules.TickRate);
                foreach(var nation in sim.State.Nations)sim.VisitDay(nation);
            }
        }
        static void Pact(Simulation sim,int a,int b,TreatyKind kind)
        {
            var (offer,problem)=sim.ProposeTreaty(a,b,kind,20,kind==TreatyKind.IronSupply?5:0);
            Need(offer!=null && sim.AnswerTreaty(b,offer.Id,true)==null,problem??"Treaty failed.");
        }
        var classic=Start(active:false);
        Need(classic.SendVisit(0,1,VisitKind.Culture)!=null,"Classic diplomacy bypassed.");
        foreach(var kind in Enum.GetValues<VisitKind>())
        {
            var sim=Start(kind==VisitKind.RoyalMarriage?1:kind==VisitKind.Games?357:241);
            var n=sim.State.Nations[0];var host=sim.State.Nations[1];
            if(kind==VisitKind.RoyalMarriage)sim.State.Citizens[host.Leader!.Citizen].Happiness=20;
            string before=sim.Save();
            var initial=sim.PlanVisit(0,1,kind);
            Need(sim.Save()==before,"Diplomatic preview had side effects.");
            if(kind is not (VisitKind.Culture or VisitKind.Recognition or VisitKind.Games))
                Need(initial.Issue!=null,"Missing prerequisite for "+kind);
            switch(kind)
            {
                case VisitKind.RoyalMarriage:
                    sim.State.Citizens[host.Leader!.Citizen].Happiness=80;break;
                case VisitKind.Asylum:case VisitKind.RequestAsylum:
                    var refugee=kind==VisitKind.Asylum?host:n;
                    sim.ReviewExile(refugee,false);DayOfVisits(sim,2);break;
                case VisitKind.Courtesy:
                    host.Leader=host.Leader! with {Sequence=2};
                    if(host.Ministry.Current is {} term)host.Ministry.Current=term with {Term=2};
                    break;
                case VisitKind.CharterExchange:
                case VisitKind.Academy:case VisitKind.Conference:Pact(sim,0,1,TreatyKind.ResearchPact);break;
                case VisitKind.Development:
                    Pact(sim,0,2,TreatyKind.DefensiveAlliance);Pact(sim,1,2,TreatyKind.DefensiveAlliance);break;
                case VisitKind.Trade:
                    Pact(sim,0,1,TreatyKind.IronSupply);
                    sim.State.Treaties.Values.Single().LastDeliveryDay=sim.Day;break;
                case VisitKind.Cabinet:
                    var minister=sim.Trials(n).First(c=>c.Id!=n.Leader!.Citizen);
                    n.Ministry.Cabinet[Portfolio.Culture]=new(minister.Id,1,60,60,0,0);break;
                case VisitKind.Students:
                    foreach(var country in new[]{n,host})
                    {
                        var school=sim.AddBuilding(country.Id,BuildingKind.School,country.Capital+new Point(10,10),1);
                        var student=sim.AddCitizen(country.Id,school.Position,20);
                        student.Happiness=90;student.Workplace=school.Id;student.Activity=Activity.Working;
                    }
                    sim.RefreshSettlementLinks();sim.RefreshAssignments();sim.RefreshPeople();break;
            }
            string? issue=sim.SendVisit(0,1,kind);
            Need(issue==null,kind+" · "+issue);
            int sent=sim.Day;
            double funds=n.Treasury;
            Need(sim.SendVisit(0,2,kind)!=null && sim.RespondVisit(2,0,sent,true)!=null,"Duplicate or wrong recipient.");
            var branch=Load(rules,sim.Save());
            foreach(var g in new[]{sim,branch})
            {
                var sender=g.State.Nations[kind==VisitKind.RequestAsylum?1:0];
                sender.Seat.Reserve=180;
                Need(g.RespondVisit(1,0,sent,true)!=null && sender.Treasury==funds,"Ignored reserve.");
                sender.Seat.Reserve=20;
                Need(g.RespondVisit(1,0,sent,true)==null && g.RespondVisit(1,0,sent,true)!=null &&
                     sender.Treasury==funds-StateVisitRules.Fee(kind),"Fee charged incorrectly.");
                var continued=Load(rules,g.Save());
                DayOfVisits(continued,StateVisitRules.Duration(kind)+1);
                var one=continued.State.Nations[0];var two=continued.State.Nations[1];
                Need(one.Seat.Office is {Outgoing:null,Record.Count:1} && one.Seat.Office.Record[0].Success &&
                     two.Seat.Office?.Record.Count==1 && continued.Attitude(1,0).Memory!.Changes.Count>0,"Mission did not conclude once · "+kind);
                if(kind==VisitKind.Development)Need(continued.State.Nations[2].Treasury==190,"Third-party grant lost.");
                if(kind==VisitKind.Trade)Need(two.Treasury==186,"Supplier lost the concession.");
                if(kind==VisitKind.RoyalMarriage)
                {
                    Need(continued.MarriageAffinity(one,two)==12 && continued.MarriageAffinity(two,one)==12 &&
                        continued.ForeignConsort(one,one.Leader!.Citizen)?.Id==two.Leader!.Citizen &&
                        continued.SeatOptions(0).Choices.All(o=>!o.Id.StartsWith("wed")||o.Problem!=null),
                        "Foreign marriage lost reciprocity or allowed a second spouse.");
                    var broken=Load(rules,continued.Save());
                    broken.State.Nations[1].Seat.Office!.Bonds!.Clear();
                    try{Load(rules,broken.Save());throw new InvalidOperationException("Unpaired spouse loaded.");}
                    catch(InvalidDataException){}
                    var bereaved=Load(rules,continued.Save());
                    bereaved.State.Citizens[two.Leader!.Citizen].Health=0;
                    DayOfVisits(bereaved);
                    Need(bereaved.State.Nations.Take(2).All(p=>p.Seat.Office!.Bonds!.Count==0),"Marriage survived death.");
                }
                if(kind is VisitKind.Asylum or VisitKind.RequestAsylum)
                {
                    int displaced=kind==VisitKind.Asylum?1:0;
                    var guest=continued.State.Nations[displaced];
                    Need(guest.Exile?.Host==1-displaced && continued.ProtectedCourt(guest,1-displaced) &&
                        !continued.LiveTreaties(0,1,TreatyKind.DefensiveAlliance).Any(),"Asylum gave an alliance or lost refuge.");
                    var restored=Load(rules,continued.Save());
                    var government=restored.State.Nations[displaced];
                    restored.ReviewExile(government,true);
                    Need(government.Exile==null && government.Seat.Office!.Asylum==null,"Restoration did not end refuge.");
                    var lapsed=Load(rules,continued.Save());
                    DayOfVisits(lapsed,24);
                    Need(lapsed.State.Nations[displaced].Exile==null && !lapsed.CourtPact(displaced,1-displaced),
                        "Expired protection still permitted evacuation.");
                }
                Need(continued.SendVisit(0,1,kind)!=null,"Cooldown ignored.");
                DayOfVisits(g,StateVisitRules.Duration(kind)+1);
                Need(g.Save()==continued.Save(),"Signed replay diverged · "+kind);
            }
            Need(sim.Save()==branch.Save(),"Offer replay diverged · "+kind);
        }
        var decline=Start();
        Need(decline.SendVisit(1,0,VisitKind.Culture)==null && decline.NationalBulletins().Any(b=>b.Route==BulletinRoute.Embassy && b.Target==1),
            "Missing invitation alert.");
        Need(decline.RespondVisit(0,1,1,false)==null && decline.State.Nations[1].Treasury==180,"Decline charged.");
        var changed=Start();
        Need(changed.SendVisit(0,1,VisitKind.Culture)==null && changed.AdoptCharter(0,Government.Monarchy)==null &&
            changed.State.Nations[0].Seat.Office is {Outgoing:null,Record.Count:1},"Reform left a stale invitation.");
        var lost=Start();Pact(lost,0,1,TreatyKind.ResearchPact);
        Need(lost.SendVisit(0,1,VisitKind.Academy)==null && lost.RespondVisit(1,0,1,true)==null,"Research invitation failed.");
        lost.State.Treaties.Values.Single().Ended=lost.Day;
        DayOfVisits(lost);
        Need(lost.State.Nations[0].Seat.Office!.Record.Single().Success==false,"Broken research pact still rewarded.");
        var exchange=Start(441);
        Pact(exchange,0,1,TreatyKind.ResearchPact);
        Need(exchange.SendVisit(0,1,VisitKind.CharterExchange)==null &&
             exchange.RespondVisit(1,0,exchange.Day,true)==null,"Unable to ratify a charter exchange.");
        DayOfVisits(exchange,2);
        var source=exchange.State.Nations[0];var recipient=exchange.State.Nations[1];
        Need(source.Seat.Office?.Accord?.Partner==1 && recipient.Seat.Office?.Accord?.Partner==0,"Not reciprocal.");
        var benefit=CharterAccord.Service(441);
        float normal=exchange.Policy(1).Adjustment(benefit);
        void ExchangeReview()
        {
            exchange.State.Tick+=(long)(exchange.Rules.SecondsPerDay*exchange.Rules.TickRate);
            source.Seat.Reviewed=recipient.Seat.Reviewed=exchange.Day;
            exchange.ExchangeDay(source);exchange.ExchangeDay(recipient);
        }
        source.MealCoverage=1;
        ExchangeReview();
        Need(source.Seat.Office!.Accord is {Reviews:1,Supplied:1} &&
             Math.Abs(exchange.Policy(1).Adjustment(benefit)-normal-PublicProgramme.Bonus(benefit))<.0001,"Missing partner benefit.");
        string atWork=exchange.Save();
        var transfer=Load(rules,atWork);
        Need(transfer.Policy(1).Adjustment(benefit)==exchange.Policy(1).Adjustment(benefit),"Exchange lost its effect on reload.");
        int signed=source.Seat.Office.Accord!.Signed;
        var joint=Load(rules,atWork);
        var author=joint.State.Nations[1];
        author.Seat.Statutes[42]=0;
        var hearing=joint.PublicHearings(1,42).Last();
        Need(hearing.Order is {Route:HearingRoute.Joint,Partner:0} && hearing.Block==null &&
            joint.OpenHearing(1,hearing.Order)==null,"Could not request joint report");
        string open=joint.Save();
        var interrupted=Load(rules,open);
        Need(interrupted.WithdrawExchange(0,1,signed)==null,"Cancellation fixture");
        interrupted.State.Tick+=(long)(rules.TickRate*rules.SecondsPerDay);
        interrupted.HearingDay(interrupted.State.Nations[1]);
        Need(interrupted.State.Nations[1].Seat.Hearing is {Route:HearingRoute.Withdrawn},"Cancelled partner delivered");
        for(int review=0;review<3;review++)
        {
            joint.State.Tick+=(long)(rules.TickRate*rules.SecondsPerDay);
            author.MealCoverage=1;
            joint.State.Nations[0].MealCoverage=review==1?.5f:1;
            joint.HearingDay(author);
        }
        Need(author.Seat.Hearing is {Route:HearingRoute.Repaired,Met:2},"Joint evidence disagreed");
        Console.WriteLine("Joint review scored both parties and withdrew with the exchange.");
        Need(transfer.WithdrawExchange(0,1,signed+1)!=null && transfer.WithdrawExchange(0,1,signed)==null &&
             transfer.State.Nations[1].Seat.Office!.Accord==null && transfer.Policy(1).Adjustment(benefit)==normal,"Withdrawal left a benefit.");
        var bad=Load(rules,atWork);bad.State.Nations[1].Seat.Office!.Accord=null;
        bool brokenExchange=false;
        try{Load(rules,bad.Save());}catch(InvalidDataException){brokenExchange=true;}
        Need(brokenExchange,"One-sided agreement accepted.");
        source.MealCoverage=.85f;ExchangeReview();
        Need(recipient.Seat.Office!.Accord is {Reviews:2,Received:1,Getting:false} &&
             exchange.Policy(1).Adjustment(benefit)==normal,"Missed delivery retained a benefit.");
        source.MealCoverage=1;
        for(int i=0;i<6;i++)ExchangeReview();
        Need(source.Seat.Office.Accord is {Reviews:8,Supplied:7},"Wrong exchange delivery count.");
        ExchangeReview();
        Need(source.Seat.Office.Accord==null && recipient.Seat.Office.Accord==null &&
             exchange.Policy(1).Adjustment(benefit)==normal,"Expired exchange retained a benefit.");
        Console.WriteLine("Charter exchange · delivery, suspension, expiry, withdrawal and reciprocal validation.");
        var cancelled=Start();
        Need(cancelled.SendVisit(0,1,VisitKind.Culture)==null && cancelled.RespondVisit(1,0,1,true)==null,"No first reception.");
        var office=cancelled.State.Nations[0].Seat.Office!;
        var prior=office.Outgoing!;
        foreach(var invalid in new[]{prior with {Envoy=prior.HostLeader},prior with {Host=55},prior with {Accepted=3},
            prior with {Kind=(VisitKind)99},prior with {Third=1},prior with {Sent=0}})
        {
            office.Outgoing=invalid;
            try{Load(rules,cancelled.Save());throw new InvalidOperationException("Loaded an invalid diplomatic appointment.");}
            catch(InvalidDataException){}
        }
        office.Outgoing=prior;
        foreach(string interruption in new[]{"war","accession","recall","reform"})
        {
            var copy=Load(rules,cancelled.Save());
            var sender=copy.State.Nations[0];var host=copy.State.Nations[1];
            if(interruption=="war")Need(copy.DeclareWar(1,0,"Border dispute")==null,"War did not start.");
            if(interruption=="accession")
            {
                var next=copy.Trials(host).First(c=>c.Id!=host.Leader!.Citizen);
                host.Leader=host.Leader! with {Citizen=next.Id,Sequence=2,Name=next.PersonalName};
            }
            if(interruption=="recall")Need(copy.RecallVisit(0,1,1)&&!copy.RecallVisit(0,1,1),"Recall replayed.");
            if(interruption=="reform")Need(copy.AdoptCharter(1,host.Profile!.Government==Government.Monarchy?
                Government.Parliamentary:Government.Monarchy)==null,"Host reform failed.");
            DayOfVisits(copy,4);
            Need(sender.Seat.Office is {Outgoing:null,Record:[{Success:false}]} &&
                 host.Seat.Office is {Record:[{Success:false}]} && sender.Treasury==176,"Interrupted mission paid out · "+interruption);
        }
        var expiry=Start();
        Need(expiry.SendVisit(0,1,VisitKind.Recognition)==null,"Recognition unavailable.");DayOfVisits(expiry,4);
        Need(expiry.RespondVisit(1,0,1,true)!=null && expiry.State.Nations[0].Treasury==180,"Expired mission was charged.");
        var ai=Start();ai.State.Nations[1].Computer=true;
        Need(ai.SendVisit(0,1,VisitKind.Recognition)==null,"AI invitation unavailable.");DayOfVisits(ai,2);
        Need(ai.State.Nations[0].Seat.Office!.Record.Single().Success,"AI did not respond.");
        var ceremony=Start(1);
        Need(ceremony.SendVisit(0,1,VisitKind.RoyalMarriage)==null && ceremony.RespondVisit(1,0,1,true)==null,"Royal invitation unavailable.");
        ceremony.State.Citizens[ceremony.State.Nations[0].Leader!.Citizen].Happiness=10;
        DayOfVisits(ceremony,4);
        Need(ceremony.State.Nations[0].Seat.Office!.Record.Single().Success==false,"A monarch could not withdraw consent.");
        var shelter=Start();
        var applicant=shelter.State.Nations[0];
        shelter.ReviewExile(applicant,false);
        applicant.SetTreasury(0);
        Need(shelter.SendVisit(0,1,VisitKind.RequestAsylum)==null,"An impoverished ruler could not seek refuge.");
        shelter.ReviewExile(applicant,true);
        Need(shelter.RespondVisit(1,0,1,true)!=null && shelter.State.Nations[1].Treasury==180,"A recovered seat collected an asylum fee.");
        Console.WriteLine("Fourteen bilateral missions, clean previews, AI, consent, funding, delivery, withdrawal of treaties, charter changes and paired saves.");
    }
}

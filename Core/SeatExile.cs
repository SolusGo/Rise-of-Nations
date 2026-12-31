using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
using H=Sovereign.Core.HistoricalEventKind;
namespace Sovereign.Core;
public sealed partial class Simulation
{
    private void ExileBoard(Nation n,SeatBoard b)=>new ExileOffice(this,n,b).Open();
    private void ExileDay(Nation n)=>new ExileOffice(this,n,null).Open();

    // Outlaw status, disputed lots and recognition are fictional political
    // accounts. They are never valid depots, cargo, treaty signatures or cash.
    private sealed partial class ExileOffice(Simulation sim,Nation n,SeatBoard? board)
    {
        SeatState S=>n.Seat;
        int V(string k,int d=0)=>S.Read(k,d);
        void Set(string k,int v)=>S.Set(k,v);
        void Add(string k,int d=1)=>S.Add(k,d);
        int Grade=>sim.CollectiveEra(n);
        int Id=>n.Id;
        int Day=>sim.Day;
        bool Review=>board==null;
        bool Busy=>V("days")>0;
        bool Last=>V("days")==1;
        bool Blocked=>V("risk")>0;
        Citizen? Member(string k)=>sim.CareVolunteer(n,V(k));
        Citizen? Local(int id)=>sim.Competitor(n,id);
        IEnumerable<Citizen> Pool()=>sim.Trials(n).Where(c=>sim.CareVolunteer(n,c.Id)!=null);
        IEnumerable<Building> Sites()=>sim.CommerceHosts(n);
        Building? Site=>sim.CollectiveSite(n,V("site"));
        Settlement? Town=>sim.CollectiveTown(n,V("town"));
        bool Partner(int other)=>sim.HasDiplomacy && (uint)other<sim.State.Nations.Count && sim.ValidParties(Id,other) &&
            sim.KnowsNation(Id,other) && sim.KnowsNation(other,Id) && !sim.MayFight(Id,other);
        bool Alliance(int other)=>Partner(other) && sim.LiveTreaties(Id,other,TreatyKind.DefensiveAlliance).Any();
        void Show(string title,string report,string goal,bool achieved,string crisis)
        {
            string era=Grade switch{0=>"Oral pledges",1=>"Written charters",2=>"Civic registries",3=>"National commissions",_=>"International oversight"};
            board!.Describe(title,$"{n.Leader?.Name??"Vacancy"} · {era} · Review window {V("days")} days\n{report}\nGoal · {goal}");
            board.Badge(goal,achieved);if(Blocked)board.Warn(crisis);
        }
        void Offer(string id,string label,string desc,int gold,string? block,int ai,Func<string> apply)=>
            board!.Offer(id,label,desc,gold,block,ai,apply);
        void Charter(string id,string name,string text,int cost)=>Offer(id,name,text,cost,V("charter")>0?"Already established.":null,88,()=>
        {Set("charter",1);return name+" approved.";});
        void Finish(bool success,string key,string detail)
        {
            Set("risk",success?0:1);Set("days",0);if(success){Add(key);Endorsement();}
            sim.Minute(n,success?"Agreement fulfilled":"Agreement interrupted",detail,success?2:-2);
        }
        void Reopen(string name,string desc)=>Offer("review",name,desc,0,!Busy && !Blocked?"Nothing to resolve.":null,Blocked?99:0,()=>
        {Set("risk",0);Set("days",0);return "Review closed. All existing assignments remain in place.";});
        public void Open()
        {
            int before=V("days");
            switch(S.Number)
            {
                case 476:Traders();break;case 477:Pardons();break;case 478:Family();break;
                case 479:Colony();break;case 480:Mercenaries();break;
                case 481:Claims();break;case 482:Bazaar();break;case 483:Relief();break;
                case 484:Nobility();break;case 485:Reform();break;
            }
            if(Review && before>0 && Busy)Add("days",-1);
            Restoration();
        }

        void Traders()
        {
            var trader=Member("trader");var stop=Site;
            if(Review)
            {
                if(V("trade")>0)Add("trade",-1);
                if(!Busy)return;
                if(trader==null || stop==null){Finish(false,"voyages","The negotiator or frontier destination was lost.");return;}
                if(trader.Position.DistanceTo(stop.Position)<=10 && sim.SameShore(trader.Position,stop.Position))
                {
                    int roll=sim.RandomInt(V("attempts")*971+trader.Id*111+stop.Id,100);
                    bool agreement=roll<V("chance");
                    Set("meeting",V("attempts"));Set("agreement",agreement?1:0);Set("reporter",trader.Id);Set("outpost",stop.Id);
                    if(agreement){Set("trade",V("distance")>=60?9:5);Set("last",stop.Id);}
                    Finish(agreement,"voyages",agreement?$"{trader.PersonalName} opened a frontier market at #{stop.Id}.":"The frontier meeting ended without agreement.");
                }
                else if(Last)Finish(false,"voyages","The expedition missed the trading window.");
                return;
            }
            var volunteer=Pool().FirstOrDefault(c=>sim.HealthAvailable(n,c));
            Show("Frontier exchange expeditions",$"Permits {V("permits")} · Envoy {trader?.PersonalName??"vacant"} · Destination #{V("site")} · Forecast {V("chance")}% · Trading days {V("trade")} · Successes {V("voyages")}\n"+
                "Send a willing envoy to an outlying workplace away from existing markets. Greater distances offer longer trade benefits but lower odds. No goods appear on arrival.",
                "Open three frontier markets",V("voyages")>=3,"The expedition failed. Review the loss before issuing a new permit.");
            Offer("expedition","Charter trading expeditions","Issue two commercial permits for overland expeditions.",4,V("permits")>0?"Use the outstanding permits.":null,82,()=>
            {Set("permits",2);return "Trading permits issued.";});
            if(volunteer!=null)
            {
                var markets=Sites().Where(x=>x.Kind==B.Marketplace).ToArray();
                foreach(var site in Sites().Where(x=>x.Kind!=B.Marketplace && x.Kind!=B.Road && x.Id!=V("last") &&
                    x.Position.DistanceTo(n.Capital)>=25 && x.Position.DistanceTo(volunteer.Position)>=18 &&
                    markets.All(m=>m.Position.DistanceTo(x.Position)>=18) && sim.SameShore(x.Position,volunteer.Position)).Take(5))
                {
                    int distance=(int)site.Position.DistanceTo(n.Capital);
                    int chance=Math.Min(95,(distance>=60?46:69)+Grade*3+V("brief")*15);
                    Offer("travel-"+site.Id,$"Visit {site.Kind} #{site.Id}",$"{volunteer.PersonalName} · {distance} m · {chance}% chance of a commercial agreement.",0,
                        Busy || Blocked || V("permits")==0 || V("trade")>0?"Need a free permit outside an active agreement.":null,75,()=>
                    {
                        if(!sim.HealthJourney(n,sim.BuildingEntrance(site),volunteer))return "No viable overland route.";
                        Set("trader",volunteer.Id);Set("site",site.Id);Set("distance",distance);Set("chance",chance);Set("brief",0);
                        Add("permits",-1);Add("attempts");Set("days",6+Grade);return "The expedition departed.";
                    });
                }
            }
            Offer("brief","Study local demand","Improve the next expedition’s success chance by fifteen points.",1,
                Busy || V("brief")>0 || V("permits")==0?"Need an open, unprepared permit.":null,81,()=>{Set("brief",1);return "Commercial outlook improved.";});
            Reopen("Review the expedition","Close the unsuccessful permit without redirecting the envoy.");
        }

        void Pardons()
        {
            int patron=V("partner")-1;
            var speaker=Member("speaker");
            if(Review)
            {
                if(V("wait")>0)Add("wait",-1);
                if(!Busy)return;
                if(!Alliance(patron) || speaker==null){Finish(false,"pardons","The alliance ended or the sponsor withdrew.");return;}
                if(Last)
                {
                    bool success=V("terms")>0 && S.Trust>=30;
                    if(success){sim.ChangeRelation(patron,Id,3,-2,"A negotiated pardon");Set("last",patron+1);}
                    Finish(success,"pardons",success?$"{sim.State.Nations[patron].Name} recognised a chapter’s civic return.":"The petition lacked a public pledge or domestic confidence.");
                }
                return;
            }
            var sponsor=Pool().FirstOrDefault();
            Show("The return of the chapters",$"Sponsor {speaker?.PersonalName??"vacant"} · Pledge {V("terms")}/1 · Pardoned chapters {V("pardons")} · Trust {S.Trust}\n"+
                "Rebuild displaced chapters by securing a defensive alliance, filing a civic petition and making a public pledge. Pardon applies only to the fictional chapter.",
                "Secure three chapter pardons",V("pardons")>=3,"A petition lost its sponsor. Clear the case and rebuild support.");
            Offer("petition","Appoint a pardon sponsor",$"Ask {sponsor?.PersonalName??"a volunteer"} to represent the displaced chapters.",3,
                sponsor==null || speaker!=null || Busy?"Need a vacancy and a sponsor.":null,89,()=>{Set("speaker",sponsor!.Id);return "A sponsor was appointed.";});
            foreach(var country in sim.State.Nations.Where(x=>x.Id!=Id && Partner(x.Id)).Take(5))
            {
                if(!Alliance(country.Id))
                    Offer("alliance-"+country.Id,"Invite "+country.Name,"Submit a sixteen-day defensive alliance through diplomacy. Acceptance is voluntary.",0,
                        Busy || speaker==null || Blocked || V("wait")>0?"Need a sponsor and an open invitation.":null,n.Computer?62:0,()=>
                    {var offer=sim.ProposeTreaty(Id,country.Id,TreatyKind.DefensiveAlliance);Set("wait",4);return offer.Problem??"Alliance proposed.";});
                else
                    Offer("file-"+country.Id,"Petition "+country.Name,"Present one chapter. Keep the alliance active through the public review.",0,
                        speaker==null || Busy || Blocked?"Need a sponsor and a clear register.":null,80,()=>
                    {Set("partner",country.Id+1);Set("terms",0);Set("days",4+Grade);return "Pardon petition filed.";});
            }
            Offer("pledge","Publish a civic pledge","Commit a chapter to public service and raise confidence by four.",1,
                !Busy || V("terms")>0?"File an unpledged petition first.":null,94,()=>
            {Set("terms",1);S.Trust=Math.Min(100,S.Trust+4);return "The chapter accepted the terms.";});
            Reopen("Withdraw the petition","Release the petition. Alliances are unaffected.");
        }

        void Family()
        {
            int a=V("elders",55),b=V("heirs",55),candidate=V("candidate");
            var heir=Local(candidate);var head=Local(n.Leader?.Citizen??0);
            if(Review)
            {
                if(V("charter")==0)return;
                if(candidate>0 && n.Leader?.Citizen==candidate)
                {
                    Add("successions");Set("candidate",0);Set("elders",60);Set("heirs",60);Set("risk",0);
                    sim.Minute(n,"Succession acknowledged",$"{heir?.PersonalName??"The designated successor"} took office.",4);return;
                }
                if(candidate>0 && (heir==null || n.Ministry.CrownHeir!=candidate))Set("risk",1);
                if(Math.Abs(a-b)>=45)Set("risk",1);
                return;
            }
            bool hereditary=sim.Policy(Id).Government.Succession is SuccessionMode.Hereditary or SuccessionMode.Appointment;
            Show("The family compact",$"House {head?.Family??"vacant"} · Recognised successor {heir?.PersonalName??"none"} · Elders {a} · Next generation {b} · Successions {V("successions")}\n"+
                "Name a real successor under the current charter. Close relatives reassure the elders. Outsiders strengthen reformers and may trigger the ordinary succession dispute. Only taking office completes succession.",
                "Oversee two acknowledged successions",V("successions")>=2,"The branches dispute the succession. Hold a family council.");
            Charter("compact","Ratify a family compact","Recognise two competing internal branches and an agreed succession register.",3);
            foreach(var option in Pool().Where(x=>x!=head && x!=heir).OrderByDescending(c=>c.Family==head?.Family).Take(4))
            {
                bool relative=option.Family==head?.Family || option.Parent==head?.Id;
                Offer("heir-"+option.Id,$"Designate {option.PersonalName}",relative?"A family appointment favours the elders.":"An outside appointment favours the next generation.",0,
                    V("charter")==0 || Blocked || !hereditary?"Need a clear hereditary or appointment charter.":null,candidate==0 && n.Ministry.CrownHeir==0?74:0,()=>
                {
                    if(sim.DesignateSuccessor(Id,option.Id) is {} issue)return issue;
                    Set("candidate",option.Id);Set("elders",Math.Clamp(a+(relative?12:-12),0,100));
                    Set("heirs",Math.Clamp(b+(relative?-12:12),0,100));return $"{option.PersonalName} was named successor.";
                });
            }
            foreach(bool elders in new[]{true,false})
                Offer(elders?"elders":"youth",elders?"Hear family elders":"Hear the next generation","Raise one branch by ten at a cost of five from the other.",0,
                    V("charter")==0 || Blocked?"Ratify or reconcile the compact first.":null,(elders?a:b)<40?66:0,()=>
                {Set("elders",Math.Clamp(a+(elders?10:-5),0,100));Set("heirs",Math.Clamp(b+(elders?-5:10),0,100));return "The branches heard a petition.";});
            Offer("council","Convene a family council","Restore balanced loyalty without removing an externally designated heir.",0,
                !Blocked && Math.Abs(a-b)<15?"No branch dispute.":null,98,()=>
            {
                Set("elders",55);Set("heirs",55);Set("risk",0);
                if(n.Ministry.CrownHeir!=candidate || heir==null)Set("candidate",0);
                return "Family loyalties reconciled.";
            });
        }
    }
}

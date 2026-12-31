using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void HealthFollowup(Balance rules)
    {
        static IEnumerable<Citizen> Residents(RuralTrial t)=>t.Sim.Trials(t.N).Where(c=>c.Id!=t.N.Leader?.Citizen&&CareReceiver(t.N,c));
        InstitutePair(rules,281,"tutor",g=>{
            g.Next();g.Act("enrol");g.Next(2);int earned=g.R("credits");
            var patient=Residents(g).First(c=>c.Id!=g.R("tutor")&&c.Id!=g.R("student"));patient.Health=60;
            g.Act("rounds");g.Need(patient.Health>=66&&g.R("credits")==earned+1,"Teaching round missed the patient.");
        });
        InstitutePair(rules,282,"register",g=>{
            var person=Residents(g).First();person.Health=55;g.Sim.HealthTestSite(B.School);
            g.Next();g.Act("specialist");g.Next();g.Act("refer");g.Next(2);
            float old=person.Health;g.Act("followup");g.Need(person.Health>old&&g.R("referrals")==1&&g.R("discharged")==0,"Follow-up issued another referral.");
        });
        InstitutePair(rules,283,"prevention",g=>{
            var person=Residents(g).First(c=>c.Home>0&&c.Id!=g.R("officer"));person.Hunger=20;
            g.Next();float stock=g.N.Amount(R.Food);g.Act("household");
            g.Need(g.R("visits")==3&&person.Hunger<20&&g.N.Amount(R.Food)<stock,"No household provision.");
        });
        InstitutePair(rules,284,"readiness",g=>{
            int lead=g.R("chief");Residents(g).First(c=>c.Id!=lead).Health=42;
            g.Next();g.Act("rescue");g.Next();g.Act("handover");
            g.Need(g.R("teams")==1&&g.R("chief")!=lead&&g.R("risk")==0,"Handover lost emergency readiness.");
        });
        InstitutePair(rules,285,"programme",g=>{
            var client=Residents(g).First();client.Health=65;
            var office=g.Sim.HealthTestSite(B.CivicOffice);var worker=Residents(g).First(c=>c.Workplace==office.Id);
            client.Position=worker.Position;g.Sim.HealthTestPositions();
            worker.Happiness=80;worker.Fatigue=0;worker.Health=100;worker.Hunger=0;
            g.Next();g.Act("admit");g.Next();float before=client.Health;g.Act("mentor");
            g.Need(client.Health==before+8&&worker.Fatigue==6&&g.R("returns")==0,"Mentoring incorrectly recorded work.");
        });
        InstitutePair(rules,286,"clinic",g=>{
            var outpost=g.Sim.HealthTestTown();g.Next();g.Act("travel-"+outpost.Id);var volunteer=g.Sim.State.Citizens[g.R("worker")];
            g.Next(g.R("days")-2);g.Act("waystation");
            g.Need(g.R("days")==4&&g.R("visitsLeft")==1&&volunteer.Moving&&g.R("visits")==0,"Travel extension replaced journey.");
        });
        InstitutePair(rules,287,"team",g=>{
            int first=g.R("lead"),kits=g.R("kits");g.Sim.State.Citizens[first].Fatigue=70;g.Next();g.Act("rotate");
            g.Need(g.R("lead")!=first&&g.R("kits")==kits&&g.R("transfers")==0,"Roster change spent kit.");
        });
        InstitutePair(rules,288,"welfare",g=>{
            var pen=g.Sim.HealthTestSite(B.Pasture);
            g.Sim.Food.Herds[pen.Id]=new(){Nation=0,Adults=3,Species=StockKind.Sheep,Pasture=.3f,Health=.7f};
            g.Next();float stock=g.N.Amount(R.Wood);g.Act("pasture");
            g.Need(g.N.Amount(R.Wood)==stock-2&&g.Sim.Food.Herds[pen.Id] is {Adults:3,Pasture:>.39f},"Pasture restoration failed.");
        });
        InstitutePair(rules,289,"circle",g=>{
            var client=Residents(g).First(c=>c.Id!=g.R("host"));client.Happiness=40;client.Fatigue=60;
            g.Next();g.Act("pair");g.Next();g.Need(client.Happiness==44&&g.R("met")==1,"No peer visit.");
            g.Sim.State.Citizens[g.R("buddy")].Position=g.N.Capital+new Point(55,0);g.Next();
            g.Need(g.R("met")==1&&g.R("meetings")==0,"Distant companion delivered another visit.");
        });
        InstitutePair(rules,290,"proposal",g=>{
            g.Next();g.Act("cover-1");g.Next();g.Act("district");
            var people=Residents(g).Where(c=>c.Id!=g.R("delegate")).ToArray();
            var local=people.First(c=>c.Home!=0);var other=people.First(c=>c!=local);
            local.Health=70;other.Home=0;other.Position=g.N.Capital+new Point(60,0);other.Health=45;g.Next();
            g.Need(g.R("localCare")==1&&local.Health>70&&other.Health==45,"Priority failed to favour a local claim.");
            g.Act("national");g.Next();g.Need(other.Health>45,"National priority did not resume.");
        });
        InstituteAges(rules,281,290);
    }
}

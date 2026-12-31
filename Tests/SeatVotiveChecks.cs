using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
using E=Sovereign.Core.NationEffect;

namespace Sovereign.Core;

internal static class SeatVotiveChecks
{
    public static void Run(Balance rules)=>Simulation.CheckVotive(rules);
}

public sealed partial class Simulation
{
    internal static void CheckVotive(Balance rules)
    {
        RuralTrial Calendar(int age=0)
        {
            var g=new RuralTrial(RuralStart(rules,13,age:age));
            var shrine=g.Sim.CourtShrine(g.N);
            g.Need(shrine!=null,"No district hall.");
            int i=0;
            foreach(var c in g.Sim.Trials(g.N))
            {
                c.Position=shrine!.Position;c.Happiness=66;c.Hunger=0;c.Health=90;c.Reserved=false;
                c.Belief=i++%2==0?Belief.HearthCircle:Belief.TideObservance;
            }
            g.N.Stock[(int)R.Food]=30;g.N.Ministry.Approval=70;
            return g;
        }
        RuralTrial Copy(RuralTrial g)=>new(Load(rules,g.Sim.Save()));
        static void Play(RuralTrial g,params string[] acts)
        {foreach(string id in acts){g.Act(id);g.Next();}}
        static void Until(RuralTrial g,string key,int extra=0)
        {
            int days=g.R(key)+extra-g.Sim.Day;g.Need(days is >=0 and <=12,"Invalid date for "+key);g.Next(days);
        }
        static void Reject(RuralTrial g,string act)
        {
            var ledger=g.S.Accounts.ToArray();var stock=(float[])g.N.Stock.Clone();int prior=g.S.Acted;
            g.Need(g.Sim.DecideSeat(0,act)!=null&&ledger.SequenceEqual(g.S.Accounts)&&stock.SequenceEqual(g.N.Stock)&&
                prior==g.S.Acted,"Blocked order mutated the court · "+act);
        }
        static void Same(RuralTrial g,RuralTrial copy)
        {
            g.Need(g.S.Accounts.SequenceEqual(copy.S.Accounts)&&g.S.Log.SequenceEqual(copy.S.Log)&&
                g.N.Treasury==copy.N.Treasury&&g.N.Stock.SequenceEqual(copy.N.Stock)&&
                g.Sim.State.Citizens.Values.Select(c=>(c.Id,c.Happiness,c.Wealth,c.Belief)).SequenceEqual(
                    copy.Sim.State.Citizens.Values.Select(c=>(c.Id,c.Happiness,c.Wealth,c.Belief))),"Restored commission diverged.");
        }
        static void Invalid(RuralTrial g)
        {
            bool failed=false;try{g.Validate();}catch(InvalidDataException){failed=true;}
            g.Need(failed,"Impossible register was accepted.");
        }

        int stage=0;
        foreach(int age in new[]{1,5,8,11,14})
        {
            var g=Calendar(age);int cost=6-stage;g.Act("pledgeTable");
            int first=g.R("vowHost"),second=g.R("vowGuest");
            g.Need(first!=second&&g.R("vowDay")==g.S.Founded+5&&g.R("vowEnd")==g.R("vowDay")+1+stage,"Vow did not carry its named deadline.");
            var saved=Copy(g);
            foreach(var branch in new[]{g,saved})
            {
                var host=branch.Sim.State.Citizens[first];var guest=branch.Sim.State.Citizens[second];
                var faith=guest.Belief;
                branch.Next();Reject(branch,"table");Until(branch,"vowDay");
                Reject(branch,"rite");guest.Belief=host.Belief;Reject(branch,"table");guest.Belief=faith;
                branch.N.Stock[(int)R.Food]=cost-1;Reject(branch,"table");branch.N.Stock[(int)R.Food]=cost;
                branch.Act("table");
                branch.Need(branch.N.Amount(R.Food)==0&&branch.R("obligations")==0&&branch.R("sharedVows")==1&&
                    branch.R("blessings")==1&&branch.R("devotion")==71&&host.Happiness==71&&guest.Happiness==71&&
                    host.Belief!=guest.Belief&&guest.Belief==faith,"Shared rite lost guests, changed beliefs or bypassed the offering.");
                branch.Next();float priorInfluence=branch.Sim.Policy(0).Adjustment(E.Influence);
                branch.Act("anoint");branch.Next();Reject(branch,"anoint");
                branch.Need(branch.R("blessings")==0&&branch.R("anointed")==branch.N.Leader!.Citizen&&
                    Math.Abs(branch.Sim.Policy(0).Adjustment(E.Influence)-priorInfluence-.08f)<.001f,"Consecration lost its blessing cost or influence.");
            }
            Same(g,saved);

            var sail=new RuralTrial(RuralStart(rules,12,age:age));var w=sail.Sim.State;
            var vessel=new Vessel{Id=w.NextId++,Nation=0,Kind=VesselKind.CoastalScout,Position=sail.N.Capital,Health=80};
            w.Vessels.Add(vessel.Id,vessel);
            sail.Act("sail");sail.Need(sail.R("return")==sail.Sim.Day+7-stage,"Survey duration ignored the Age.");
            Until(sail,"return");sail.Need(sail.R("surveys")==0,"A stationary vessel produced a chart.");
            sail.Act("sail");vessel.Position+=new Point(9,0);Until(sail,"return");
            sail.Need(sail.R("surveys")==1&&sail.R("charted")==0,"An ordinary survey became a staffed landfall.");
            stage++;
        }

        var lapse=Calendar();lapse.Act("pledgeFeast");int celebrant=lapse.R("vowHost");
        var attendee=lapse.Sim.State.Citizens[celebrant];attendee.Position+=new Point(70,0);
        Until(lapse,"vowDay");Reject(lapse,"rite");Until(lapse,"vowEnd",1);
        lapse.Need(lapse.R("brokenVows")==1&&lapse.R("obligations")==1&&attendee.Happiness==62,"Missed vow erased arrears.");
        lapse.Next(2);lapse.Warning();lapse.Act("vigil");lapse.Need(lapse.R("obligations")==0&&lapse.R("devotion")<35,"Vigil created devotion.");
        PlayAfter(lapse,"pilgrim");lapse.Warning(false);
        static void PlayAfter(RuralTrial g,string id){g.Next();g.Act(id);}
        var handover=Calendar();Play(handover,"pledgeFeast");
        handover.Need(handover.Sim.RetireLeader(0)==null,"Accession failed.");
        handover.Next();handover.Warning();int until=handover.R("vowEnd");Play(handover,"renew");
        handover.Need(handover.R("vowEnd")==until&&handover.R("vowTerm")==handover.N.Leader!.Sequence,
            "Renewal created a new deadline.");
        Reject(handover,"renew");handover.Act("releaseVow");
        var personal=Calendar();Play(personal,"pledgeFeast");Until(personal,"vowDay");Play(personal,"rite","anoint");
        personal.Need(personal.Sim.RetireLeader(0)==null,"Royal handover unavailable.");personal.Next();
        personal.Need(personal.R("anointedTerm")==0&&personal.R("coronations")==1,"Consecration transferred to a successor.");
        var old=Calendar();old.S.Set("obligations",1);old=Copy(old);old.Act("rite");
        old.Need(old.R("blessings")==1&&old.R("devotion")==60,"An older calendar needs a fictitious vow.");
        var invalid=Calendar();invalid.S.Set("vowKind",2);Invalid(invalid);

        // Use actual coastal berths and crew records. The fixture relocates
        // ships between daily samples to exercise the court without a sea AI.
        var profiles=rules.Nations.CampaignProfiles(3,42);
        profiles[0]=profiles[0] with{Government=Government.MaritimeKingdom,Traits=[]};
        var sea=new RuralTrial(New(rules,42,profiles,WorldSettings.Standard with {Geography=Geography.IslandRealms}));
        var game=sea.Sim;var state=game.State;
        sea.N.SetTreasury(500);sea.N.Stock[(int)R.Wood]=30;
        Point Shore(Point centre)=>Enumerable.Range(0,2500).Select(i=>centre+Point.Polar(i*2.399963f,27+MathF.Sqrt(i)*.5f))
            .First(p=>game.Terrain.Walkable(p)&&game.Berth(p)!=null);
        var home=game.AddBuilding(0,B.Shipyard,Shore(sea.N.Capital),1);
        var pier=game.AddBuilding(0,B.Dock,Shore(state.Nations[1].Capital),1);
        var town=new Settlement{Id=state.NextSettlementId++,Nation=0,Name="Distant Keys",Center=pier.Position,
            Residents=1,AnchorBuilding=pier.Id,Loyalty=50};
        state.Settlements.Add(town.Id,town);pier.Settlement=town.Id;
        var resident=game.AddCitizen(0,town.Center,30);resident.Home=pier.Id;
        var start=game.Berth(home.Position)!.Value;var bay=game.Berth(pier.Position)!.Value;
        var ship=new Vessel{Id=state.NextId++,Nation=0,Kind=VesselKind.CoastalScout,Position=start,HomePort=home.Id,
            Health=rules.Vessels[VesselKind.CoastalScout].Health};
        state.Vessels.Add(ship.Id,ship);
        var kin=game.Trials(sea.N).First(c=>c.Id!=sea.N.Leader!.Citizen);
        ship.Crew=Enumerable.Range(0,rules.Vessels[ship.Kind].Crew).Select(_=>{
            var sailor=game.AddCitizen(0,start,32);sailor.Embarked=ship.Id;sailor.Parent=kin.Id;return sailor.Id;
        }).ToArray();
        game.RefreshPeople();
        sea.Act("sail");ship.Position=bay;Until(sea,"return");
        sea.Need(sea.R("charted")==town.Id&&sea.R("charts")==1&&!game.SameShore(sea.N.Capital,town.Center),
            "Crewed expedition failed to establish a distinct overseas landfall.");
        Reject(sea,"patent");sea.Act("station");sea.Next(2);var paired=Copy(sea);
        foreach(var branch in new[]{sea,paired})
        {
            Until(branch,"watchEnd");
            branch.Need(branch.R("patentTown")==town.Id&&branch.R("escorts")==1,"Five days of cover lost the patent.");
            branch.N.Stock[(int)R.Wood]=2;Reject(branch,"patent");branch.N.Stock[(int)R.Wood]=5;
            float prior=branch.Sim.Policy(0).Adjustment(E.Trade);
            Play(branch,"patent");Reject(branch,"convoy");
            branch.Need(branch.N.Amount(R.Wood)==2&&branch.R("possessions")==1&&branch.R("warden")==ship.Crew[0]&&
                Math.Abs(branch.Sim.Policy(0).Adjustment(E.Trade)-prior-.09f)<.001f,"Patent did not identify the officer, territory or economic benefit.");
            var duty=branch.Sim.State.Vessels[ship.Id];branch.Next();duty.Position=start;Reject(branch,"convoy");
            duty.Position=bay;branch.Act("convoy");
            branch.Need(branch.N.Amount(R.Wood)==0&&branch.R("convoys")==1,"Convoy used no district materials.");
            Until(branch,"convoyBy",1);
            branch.Need(branch.R("protectorate")==0&&branch.R("lapses")==1&&
                branch.Sim.State.Settlements[town.Id].Nation==0&&Math.Abs(branch.Sim.Policy(0).Adjustment(E.Trade)-prior)<.001f,
                "Lapsed support changed ownership or kept its trade benefit.");
        }
        Same(sea,paired);
        sea.Act("sail");ship.Health=0;Until(sea,"return");sea.Warning();
        double before=sea.N.Treasury;float funds=kin.Wealth;
        sea.Act("relief");sea.Need(kin.Wealth==funds+8&&sea.N.Treasury==before-8&&sea.R("losses")==0,"Family relief did not balance.");
        var forged=new RuralTrial(RuralStart(rules,12));forged.S.Set("protectorate",1);Invalid(forged);

        foreach(int id in new[]{12,13})
        {
            var ai=id==13?Calendar():new RuralTrial(RuralStart(rules,12));ai.N.Computer=true;
            for(int i=0;i<26;i++){ai.Next();ai.Sim.RunDelegation(ai.N,ai.Sim.SeatOptions(0));ai.Validate();}
            ai.Need(ai.N.Treasury>=ai.S.Reserve&&(id==12?ai.R("charts")==3&&ai.R("surveys")==0:
                ai.R("obligations")==0&&ai.R("keptVows")>0&&ai.R("brokenVows")==0),"Delegation stalled or invented progress.");
        }
        Console.WriteLine("Votive courts · five Ages, two shores, crewed landfall, guarded charter, resupply, family relief, belief and attendance, succession, AI and replay.");
    }
}

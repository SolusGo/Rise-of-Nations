namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void PirateOffices(Nation n,SeatBoard b,Vessel[] ships)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        bool active=V("charter")>=Day;
        string PolicyName(int x)=>x switch{1=>"crew auction",2=>"harbour watch",_=>"open terms"};
        b.Describe(b.Title,b.Briefing+$"\nNext pledge · {PolicyName(V("charterPolicy"))}   ·   Unrest {V("discontent")}/12   ·   Harbour watch {V("watch")} days");
        if(V("discontent")>=7)b.Warn("Crew unrest costs 10% sailing speed. Hear grievances or honour the articles at port.");
        int next=(V("charterPolicy")+1)%3;
        b.Offer("pledge","Draft "+PolicyName(next),"Cycle next voyage terms. Auctions attract six more points of support. Breaking a pledge adds three unrest.",0,
            active?"Recall the current commission first.":null,!active&&ships.Length>0&&next==1?45:0,()=>{
                s.Set("charterPolicy",next);return "Drafted "+PolicyName(next)+" for the next expedition.";
            });
        b.Offer("grievance","Hear the crews","An open hearing removes four unrest. The treasury covers lost duty time.",3,
            V("discontent")==0?"No grievances.":null,V("discontent")>=5?96:12,()=>{
                s.Set("discontent",Math.Max(0,V("discontent")-4));return "The crews withdrew their formal complaint.";
            });
        foreach(var ship in ships)
        {
            var crew=LivingCrew(ship);
            var candidate=crew.Where(c=>c.Adult&&c.UnpaidServiceDays==0&&c.Happiness>=45&&c.Id!=V("captain"))
                .OrderByDescending(c=>c.ServiceDays).ThenByDescending(c=>c.Happiness).ThenBy(c=>c.Id).FirstOrDefault();
            int yes=candidate==null?0:crew.Count(c=>c.UnpaidServiceDays==0&&c.Happiness+candidate.Happiness/2+Math.Min(10,candidate.ServiceDays)>=75+V("discontent"));
            bool replace=active&&ship.Id==V("ship")&&!crew.Any(c=>c.Id==V("captain"));
            if(replace)b.Warn("The commissioned captain has left the ship. Elect a replacement for further prize divisions.");
            b.Offer("elect-"+ship.Id,"Elect a captain · #"+ship.Id,
                $"{candidate?.Name??"No candidate"} · {yes}/{crew.Length} in favour. A majority appoints a paid, serving sailor. The captain must be aboard for prize division.",0,
                active&&ship.Id!=V("ship")?"The charter names another ship.":candidate==null?"No eligible alternative.":yes*2<=crew.Length?"No crew majority.":null,
                replace?98:0,()=>{
                    s.Set("captain",candidate!.Id);s.Set("command",ship.Id);
                    s.Set("votes",yes);s.Set("voters",crew.Length);
                    return $"{candidate.Name} elected captain by {yes}/{crew.Length}.";
                });
        }
        if(V("deadline")==0)return;
        bool open=V("claimed")<V("prizes")&&Day<=V("deadline");
        var port=CollectiveSite(n,V("landing"));
        if(port!=null&&(!IsPort(port.Kind)||Berth(port.Position) is not Point water||NavalBlockade(n.Id,water)))port=null;
        var vessel=State.Vessels.GetValueOrDefault(V("prizeShip"));
        var party=vessel!=null&&vessel.Nation==n.Id&&vessel.Health>0&&port!=null&&Docked(vessel,port.Id)!=null?
            LivingCrew(vessel):Array.Empty<Citizen>();
        int slot=-1,count=0;
        if(port!=null&&open)
            for(int i=0;i<Nation.ResourceCount;i++)
            {
                int lots=V("ashore"+i)/100;
                if(lots==0)continue;
                var material=(Resource)i;
                float free=n.Amount(material);
                if(HasLocalInventories)free=Math.Min(free,LocalStock(port,material)-ReservedAt(port.Id,material));
                int ready=Math.Min(lots,(int)free);
                if(ready>count){slot=i;count=ready;}
            }
        var buyer=party.Length>0&&count>=party.Length?CareNeighbours(n,port!.Position,28).Where(c=>c.Wealth>=party.Length+2&&c.Happiness>=55)
            .OrderByDescending(c=>c.Wealth).ThenBy(c=>c.Id).FirstOrDefault():null;
        string materialName=slot<0?"dry goods":((Resource)slot).ToString();
        string? problem=!open?"This manifest has closed.":port==null?"Unload at a working home port and lift any blockade.":
            count<1?"Keep at least one delivered dry good available at the first port.":null;
        string Settle(int choice,int amount)
        {
            if(HasLocalInventories)port!.Inventory![slot]-=amount;
            n.Spend((Resource)slot,amount);
            s.Add("ashore"+slot,-amount*100);
            s.Set("claimed",V("prizes"));
            bool kept=V("promised")==0||V("promised")==choice;
            s.Set("discontent",Math.Clamp(V("discontent")+(kept?-3:3),0,12));
            return $"Spent {amount} {materialName}. "+(kept?"Terms honoured.":"Broken pledge · unrest +3.");
        }
        b.Offer("auction","Auction landed cargo",
            $"{buyer?.Name??"A local buyer"} must buy one {materialName} per prize sailor. Each receives one gold and 8 morale. Closes this manifest.",0,
            problem??(party.Length==0?"Dock the crewed prize at the first receiving port.":count<party.Length?"Need one delivered unit per sailor.":
            buyer==null?"Need a willing buyer with two gold left after purchase.":null),V("promised")==2?38:94,()=>{
                buyer!.Wealth-=party.Length;
                foreach(var c in party){c.Wealth++;c.Happiness=Math.Min(100,c.Happiness+8);}
                s.Add("sales",1);
                return $"{buyer.Name} paid {party.Length} prize sailors. "+Settle(1,party.Length);
            });
        int days=4+ScienceGrade(n);
        b.Offer("watch","Supply the harbour watch",$"Consume two delivered {materialName} for +6% sailing for {days} days. Closes the manifest.",0,
            problem??(count<2?"Need two landed goods of one kind.":V("watch")>0?"A watch is active.":null),V("promised")==1?26:90,()=>{
                s.Set("watch",days);return Settle(2,2);
            });
        if(open)b.Offer("writeoff","Close the account","Release the claim without consuming goods. Add two unrest.",0,null,
            Day==V("deadline")?52:0,()=>{
                s.Set("claimed",V("prizes"));s.Set("discontent",Math.Min(12,V("discontent")+2));
                return "Unsettled cargo written off. All holds and stores remain intact.";
            });
        int other=V("origin")-1;
        if(!HasDiplomacy||!ValidParties(n.Id,other)||!KnowsNation(n.Id,other))return;
        bool war=MayFight(n.Id,other);
        var kind=war?TreatyKind.WhitePeace:TreatyKind.FreightAccess;
        bool pending=RecentOffers.Any(o=>o.Status==OfferState.Pending&&o.Kind==kind&&SameParties(n.Id,other,o.Proposer,o.Receiver));
        b.Offer("parley","Parley · "+State.Nations[other].Name,war?
            "Propose white peace to the former owner. Their consent remains necessary.":
            "Ask the former owner for freight access. No cargo changes hands.",0,
            port==null?"Receive goods at an open home port first.":pending?"An offer awaits a reply.":
            !war&&CommercialPassage(other,n.Id)?"Access already granted.":V("heard")==V("prizes")?"Already petitioned for this prize.":null,
            war&&V("discontent")<6?0:61,()=>{
                var result=ProposeTreaty(n.Id,other,kind,12);
                if(result.Offer==null)return result.Problem??"Negotiation failed.";
                s.Set("heard",V("prizes"));s.Set("compact",other+1);s.Set("peaceDays",10);
                return $"Envoy sent to {State.Nations[other].Name}. A peaceful trade route within ten days settles crew grievances.";
            });
    }

    private void PirateDay(Nation n)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        if(V("watch")>0)s.Add("watch",-1);
        if(n.Computer&&V("charter")>=Day&&V("discontent")<7&&
            (V("deadline")==0||V("claimed")==V("prizes"))&&
            State.Vessels.TryGetValue(V("ship"),out var flag)&&flag.Nation==n.Id&&flag.TakePrizes&&
            LivingCrew(flag).Any(c=>c.Id==V("captain"))&&PirateOpportunity(n,flag) is {} sighting&&
            sighting.Position.DistanceTo(flag.Position)>5&&Water.Clear(flag.Position,sighting.Position)&&
            SetCourse(flag,sighting.Position))
            Minute(n,"Crew lookout",$"Ship #{flag.Id} set course for the last sighting of hostile trader #{sighting.Id}.",0);
        if(V("charter")==Day-1&&V("ship")>0&&V("commissionWins")==V("prizes"))
            s.Set("discontent",Math.Min(12,V("discontent")+2));
        if(V("deadline")>0&&Day>V("deadline")&&V("claimed")<V("prizes"))
        {
            s.Set("claimed",V("prizes"));s.Set("discontent",Math.Min(12,V("discontent")+3));
            Minute(n,"Overdue prize","The crews closed a late claim. Cargo stays in its current location.",-2);
        }
        if(V("peaceDays")<=0)return;
        s.Add("peaceDays",-1);
        int other=V("compact")-1;
        if(HasDiplomacy&&ValidParties(n.Id,other)&&!MayFight(n.Id,other)&&CommercialPassage(other,n.Id))
        {
            s.Set("peaceDays",0);s.Set("discontent",Math.Max(0,V("discontent")-4));
            Minute(n,"Safe passage","Peace and freight access secured. Four crew grievances resolved.",3);
        }
    }

    // A single daily sighting, not continuous tracking. Never replace a
    // player's orders, interrupt an operation or route around unseen land.
    private Vessel? PirateOpportunity(Nation n,Vessel ship)
    {
        if(!n.Computer||n.Administration.Paused||ship.Nation!=n.Id||ship.Kind!=VesselKind.Warship||
            ship.Health<Rules.Vessels[ship.Kind].Health*.55f||ship.Moving||ship.Patrolling||ship.AvoidPatrols||
            ship.SeaOrders!=null||ship.PauseSeaOrders||ship.SeaBlock!=null||ship.DefendingPort!=0||
            ship.Escort!=null||ship.Commerce!=null||ship.Repair!=null||ship.ReservedForPassage||
            ship.Passengers.Length>0||n.Raid?.Ship==ship.Id||ExpeditionShip(ship)||
            State.Wars.Values.Any(w=>w.Ended==null&&w.BlockadeShip==ship.Id))return null;
        var crew=LivingCrew(ship);
        if(crew.Length<Rules.Vessels[VesselKind.CargoShip].Crew+Math.Max(1,(Rules.Vessels[ship.Kind].Crew+1)/2)||
            crew.Count(c=>c.UnpaidServiceDays==0&&c.Happiness>=45)*2<=crew.Length)return null;
        Vessel? best=null;
        float range=40+4*ScienceGrade(n);
        foreach(var target in State.Vessels.Values)
        {
            if(target.Nation==n.Id||target.Kind!=VesselKind.CargoShip||target.Health<=0)continue;
            float distance=target.Position.DistanceTo(ship.Position);
            if(distance>range||VisibilityAt(n.Id,target.Position)!=Sight.Visible||!MayFight(n.Id,target.Nation)||
                target.Passengers.Length!=0||target.Hold.Sum()<1)continue;
            if(distance<range||best==null||target.Id<best.Id){best=target;range=distance;}
        }
        return best;
    }
}

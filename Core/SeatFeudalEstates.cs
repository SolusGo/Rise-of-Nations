using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class FeudalCourt
    {
        private int Reach=>32+era*8+(R("range")>0?32:0);
        private int Links(out int castles)
        {
            var live=new Building?[3];
            castles=0;
            for(int i=0;i<3;i++)
            {
                if(R("keep"+i)==0)continue;
                castles++;
                var site=Site("keep"+i);
                if(site!=null && Keep(site) && site.Health>=sim.MaxStructureHealth(site)*.6f && Lord("warden"+i)!=null)live[i]=site;
            }
            int links=0;
            // With at most three posts, any two live edges connect the network.
            for(int i=0;i<3;i++)
                for(int j=0;j<i;j++)
                    if(live[i] is {} a && live[j] is {} b && a.Position.DistanceTo(b.Position)<=Reach)links++;
            return Math.Min(2,links);
        }
        private bool HouseVote(Citizen baron,int proposal,int index)
        {
            if((R("seals")&(1<<index))>0)return true;
            int preference=proposal==1?(n.Tax<=.16f?9:-12):baron.Wealth>=5?10:-7;
            return baron.Happiness+preference+R("privilege")*3-baron.Hunger>=63;
        }
        private Treaty? TributeBond()=>sim.HasDiplomacy?World.Treaties.Values.FirstOrDefault(t=>t.Proposer==n.Id &&
            t.Kind is TreatyKind.Vassalage or TreatyKind.Tribute && t.Ended==null && t.Expires>Day):null;
        private bool Settled(Citizen c,Settlement t)=>c.Embarked==0 &&
            (sim.HomeTown(c.Home)==t.Id || c.Home==0 && InTown(c,t));
        private IEnumerable<Settlement> Marches()=>Towns().OrderBy(t=>t.Capital).ThenBy(t=>t.Loyalty).ThenBy(t=>t.Id).Take(3);

        private void ReviewEstates()
        {
            switch(s.Number)
            {
                case 129:
                {
                    int links=Links(out int castles);
                    if(R("drill")>0)
                    {
                        if(castles<2 || links!=castles-1 || R("signalA")!=R("warden0") || R("signalB")!=R("warden1"))
                        {
                            Set("drill",0);Move("dark",2);
                            Record("Signal interrupted","The command or beacon chain changed during practice.",-2);
                        }
                        else
                        {
                            Move("drill",-1);
                            if(R("drill")==0)
                            {
                                sim.AddExperience(Lord("warden0")!,1);sim.AddExperience(Lord("warden1")!,1);
                                Add("exchanges");Set("range",Math.Max(R("range"),5+era));Record("Signals relayed","Both commanders confirmed the exchange.",2);
                            }
                        }
                    }
                    Set("links",links);
                    if(castles>=2 && links==castles-1)
                    {
                        Add("lit");Move("dark",-2);
                        for(int i=0;i<3;i++)
                            if(Lord("warden"+i)?.Field is {} service && !service.Routed)
                                service.Resolve=Math.Min(100,service.Resolve+2);
                    }
                    else if(castles>0)Move("dark",1);
                    Move("range",-1,16);
                    break;
                }
                case 130 when R("baron0")>0:
                {
                    bool vacant=false;
                    for(int i=0;i<3;i++)if(Lord("baron"+i)==null)vacant=true;
                    if(vacant)
                    {
                        for(int i=0;i<3;i++)Set("baron"+i,0);
                        Set("charter",0);Set("seals",0);Move("defiance",3);
                        Record("Seat of a baron fell vacant","The old voting roll closed. Reconvene the moot.",-2);
                    }
                    else if(R("charter")==1 && n.Tax>.16f || R("charter")==2 && n.MissedPay is {Count:>0})
                    {
                        Move("defiance",3);MandateRelation(s,(int)PoliticalInterest.Property,-4);
                    }
                    else if(R("charter")!=0){Move("defiance",-1);Add("honoured");}
                    else if(Day-R("opened")>=4+era)Move("defiance",1);
                    break;
                }
                case 131:
                {
                    var bond=TributeBond();
                    if(bond!=null && bond.LastPaidDay>0 && bond.Arrears<.001f && R("lastReceipt")<bond.LastPaidDay)
                    {Set("lastReceipt",bond.LastPaidDay);Add("deliveries");}
                    Move("embassy",-1,10);
                    if(R("rate")==0)break;
                    var t=Town();
                    if(t==null){Set("rate",0);Set("land",0);Set("remission",0);Record("Tributary lost","The district is beyond the emperor’s reach.",-4);break;}
                    if((Day-R("since"))%3!=0)break;
                    if(R("remission")!=0)
                    {
                        Set("remission",0);Move("revolt",-3,15);MandateLoyalty(t,4);Add("waived");
                        Record("Tribute remitted",$"{t.Name} kept its timber this period.");break;
                    }
                    int due=R("rate");
                    bool delivered=sim.CanPayNearby(n.Id,new(){[Resource.Wood]=due},t.Center);
                    if(delivered)
                    {
                        sim.SpendNear(n.Id,Resource.Wood,due,t.Center);Add("deliveries");Add("timber",due);
                        Record("Tribute in kind",$"{t.Name} sent {due} wood to the imperial repair programme.");
                    }
                    Move("revolt",due+(delivered?0:3)-(R("embassy")>0?2:0),15);
                    MandateLoyalty(t,delivered?1-due:-4);
                    if(R("revolt")>=10)
                    {
                        Set("rate",0);Set("land",0);Set("remission",0);Record("Tributary withdrawal",$"{t.Name} has repudiated the timber compact.",-5);
                    }
                    break;
                }
                case 132 when R("lord")>0:
                {
                    if(Lord()==null && !Succeed())
                    {
                        Record("Estate reverted","No adult child inherited the farm. The crown wrote off the mortgage.",-5);
                        Set("loan",0);Set("acres",0);Set("holiday",0);Move("missed",4);break;
                    }
                    if(R("loan")==0)break;
                    if(R("holiday")>0){Move("holiday",-1,8);break;}
                    var owner=Lord()!;
                    int rent=Math.Min(R("acres"),R("loan"));
                    if(n.Production[(int)Resource.Food]>=rent && owner.Wealth>=rent+1)
                    {
                        owner.Wealth-=rent;n.Store(Resource.Gold,rent,float.PositiveInfinity);
                        Move("loan",-rent,24);Move("missed",-1);
                        if(R("loan")==0){Add("redeemed");Record("Mortgage discharged",$"{owner.PersonalName} holds the land free of debt.",4);}
                    }
                    else {Move("missed",1);owner.Happiness=Math.Max(0,owner.Happiness-1);}
                    break;
                }
                case 133 when R("lord")!=0:
                {
                    var pioneer=Lord();var t=Town();
                    if(t==null || pioneer==null)
                    {
                        Set("lord",0);Set("land",0);Set("tenure",0);Set("residence",0);
                        Record("Pioneer grant lapsed","The resident or the settlement is no longer eligible.",-2);
                        break;
                    }
                    if(!Settled(pioneer,t))
                    {
                        Set("residence",0);Move("absent",1,10);
                        if(R("absent")>=3)Set("tenure",0);
                        break;
                    }
                    Move("residence",1,20);Move("absent",-1,10);
                    if(R("tenure")>0)
                    {
                        if(t.Residents>R("residents"))
                        {
                            Add("settlers",t.Residents-R("residents"));Set("residents",t.Residents);
                            MandateLoyalty(t,4);pioneer.Happiness=Math.Min(100,pioneer.Happiness+3);
                            Record("Settlement growth",$"{t.Name} has reached {t.Residents} residents under {pioneer.PersonalName}.",2);
                        }
                        Move("tenure",-1);
                    }
                    break;
                }
                case 134 when R("posture")>0:
                {
                    int posts=0,met=0;
                    var seen=new HashSet<int>();
                    foreach(var t in Marches())
                    {
                        posts++;
                        var unit=SoldierNear(t.Center,serving:seen);
                        bool ready=unit!=null && seen.Add(unit.Id);
                        if(ready && R("supply")>met){met++;MandateLoyalty(t,1);}
                        else if(War() || R("posture")==2)MandateLoyalty(t,-2);
                    }
                    Set("districts",met);Set("posts",posts);
                    if(posts>0 && posts==met)
                    {
                        Move("discord",-2);Add("joint");
                        if(R("posture")==2 && War())Add("campaigns");
                    }
                    else Move("discord",R("posture")==2?3:1);
                    Move("supply",-Math.Max(1,met));
                    if(R("discord")>=9)Set("posture",0);
                    break;
                }
                case 135:
                {
                    if(R("term")==0)
                    {
                        if(Crisis())Move("rivalry",1);
                        break;
                    }
                    if(Lord()==null)
                    {
                        Set("term",0);Set("lord",0);Move("rivalry",5);Record("Emergency vacancy","The high lord left office before the diet reconvened.",-3);break;
                    }
                    if(Crisis()){Add("service");Move("rivalry",-1);}
                    else Move("rivalry",R("full")==1?2:1);
                    Move("term",-1,10);
                    if(R("term")==0)
                    {
                        if(R("rivalry")<5)Add("releases");
                        Set("lord",0);Set("full",0);Record("Emergency term ended","Command reverted to the confederation.",R("rivalry")<5?3:-4);
                    }
                    break;
                }
            }
        }
        private void Beacons()
        {
            int live=Links(out int castles);
            var wardens=Peers().Where(p=>p.Id!=R("warden0") && p.Id!=R("warden1") && p.Id!=R("warden2"));
            var next=wardens.MaxBy(c=>c.ServiceDays);
            int slot=0;
            while(slot<3 && R("keep"+slot)>0)slot++;
            Show("Castellans’ beacon chain",$"Posts {castles}/3 · live links {live} · reach {Reach} tiles · dark days {R("dark")} · successful relays {R("lit")}\nAppoint a castellan to a hall, gate or tower. Each working link adds 6% tower damage. A complete chain restores two resolve daily to serving commanders. Structures need 60% health.",
                "Fire on three towers",live==2 && R("lit")>=5,R("dark")>=5?"The beacon chain is failing. Repair the fortresses, replace commanders or extend signal range.":null);
            for(int i=0;i<3;i++)
            {
                int position=i;
                if(R("keep"+i)==0)continue;
                Offer("retire"+i,"Recall · "+(Lord("warden"+i)?.PersonalName??"vacant office"),$"Remove post #{R("keep"+i)} and the castellan. Clear three dark days.",0,
                    Site("keep"+i)==null || Lord("warden"+i)==null?14:0,
                    ()=>{Set("keep"+position,0);Set("warden"+position,0);Set("links",Links(out _));Move("dark",-3);});
            }
            if(slot<3)
                foreach(var site in sim.ReviewSites(n.Id).Where(x=>Keep(x) && x.Nation==n.Id && x.Complete && x.Health>0 &&
                    x.Id!=R("keep0") && x.Id!=R("keep1") && x.Id!=R("keep2") && (sim.SettlementOf(x) is not {} town || sim.Occupant(town)==null))
                    .OrderBy(x=>x.Position.DistanceTo(n.Capital)).ThenBy(x=>x.Id).Take(8))
                    Offer("castle-"+site.Id,"Appoint · "+site.Kind+" #"+site.Id,$"Place {next?.PersonalName??"a commander"} in charge of its beacon.",0,8,
                        ()=>{Set("keep"+slot,site.Id);Set("warden"+slot,next!.Id);Set("links",Links(out _));},next==null?"No new castellan available.":null);
            Offer("beacon","Light relay beacons","Increase signal reach by 32 tiles for eight days. Clear three dark days.",4,castles>=2 && live<castles-1?10:0,
                ()=>{Set("range",8);Move("dark",-3);Set("links",Links(out _));},R("range")>0?"Relays active.":null);
            Offer("truce","Agree a local watch","Clear six dark days in exchange for three legitimacy. Commanders keep their posts.",0,R("dark")>=5?12:0,
                ()=>{Move("dark",-6);Leg(-3);},R("dark")==0?"No disruption.":null);
            Offer("survey","Inspect the signal hills","Prepare extended range for three days without reducing disruption. Costs one trust.",0,0,
                ()=>{Set("range",3);Trust(-1);},R("range")>0?"Signals already extended.":null);
        }
        private void Barons()
        {
            var candidates=Peers().OrderByDescending(c=>c.Wealth).Take(3).ToArray();
            var barons=new[]{Lord("baron0"),Lord("baron1"),Lord("baron2")};
            bool assembled=barons.All(c=>c!=null);
            Show("Territorial seals",$"{string.Join(" · ",barons.Select(c=>c?.PersonalName??"Vacant"))}\nPrivileges {R("privilege")} · defiance {R("defiance")} · charter {R("charter")} · honoured days {R("honoured")}. Hunger and unhappiness weaken support. Keep tax at or below 16% under the tax charter. The prompt payment charter requires full payroll.{(assembled && R("charter")==0?$" Unresolved talks add one defiance a day from day {R("opened")+4+era}.":"")}",
                "The three seals",R("honoured")>=10 && R("defiance")==0,R("defiance")>=6?"The barons have repudiated the compact. Restore its terms or release the signatories.":null);
            Offer("moot","Convene a baronial moot",$"Summon the three wealthiest eligible representatives. Each day without a majority from day {Day+4+era} adds one defiance.",3,10,
                ()=>{for(int i=0;i<3;i++)Set("baron"+i,candidates[i].Id);Set("opened",Day);Set("seals",0);},assembled || candidates.Length<3?"Needs three available peers and a vacant moot.":null);
            for(int i=0;i<3;i++)
            {
                int bit=1<<i;
                if(barons[i]==null)continue;
                Offer("seal"+bit,"Concede · "+barons[i]!.PersonalName,"Guarantee this vote at the cost of a permanent privilege. Each privilege costs 1% influence.",0,5,
                    ()=>{Set("seals",R("seals")|bit);Move("privilege",1,10);},
                    (R("seals")&bit)>0 || R("privilege")>=10 || R("charter")!=0?"No concession available.":null);
            }
            foreach(int issue in new[]{1,2})
            {
                int yes=0;
                for(int i=0;i<3;i++)if(barons[i] is {} voter && HouseVote(voter,issue,i))yes++;
                Offer("compact"+issue,issue==1?"Tax ceiling charter":"Prompt payment charter",$"{yes} of three seals in favour. "+(issue==1?"Happiness +3.":"Trade +10%.")+" Breach adds three defiance per day.",0,
                    issue==1 && n.Tax<=.16f?12:issue==2 && n.MissedPay is not {Count:>0}?11:0,
                    ()=>{Set("charter",issue);Add("ratified");Set("seals",0);},!assembled || R("charter")!=0 || yes<2?"Requires a fresh majority.":null);
            }
            Offer("annul","Release the signatories","End the charter, clear defiance and surrender five legitimacy. Privileges remain.",0,R("defiance")>=6?14:0,
                ()=>{Set("charter",0);Set("defiance",0);Set("opened",Day);Leg(-5);},R("defiance")==0 && R("charter")==0?"No charter or defiance.":null);
        }
        private void Tributaries()
        {
            var bond=TributeBond();var land=Town()??Towns().OrderByDescending(t=>t.Loyalty).FirstOrDefault();
            Show("Tributary settlements",$"{land?.Name??"No district"} · timber assessment {R("rate")} · separatism {R("revolt")}/15 · deliveries {R("deliveries")}\n"+
                (bond!=null?$"{World.Nations[bond.Receiver].Name} · daily tribute {bond.Tribute:0.#} · arrears {bond.Arrears:0.#} · discontent {bond.Discontent:0}. ":"Diplomatic tribute agreements also count. ")+
                "Every third day, timber goes from nearby stocks into repairs. Excessive rates and missed shipments risk withdrawal.",
                "Tribute without revolt",R("deliveries")>=6 && R("revolt")<4,
                R("revolt")>=7 || bond?.IndependenceDay>0?"Tributaries seek independence. Lower obligations or offer autonomy.":null);
            Offer("embassy","Send the tributary embassy",$"Reduce separatism by five. Offset two pressure on each delivery for {6+era} days.",5,R("revolt")>=4?11:0,
                ()=>{Move("revolt",-5,15);Set("embassy",6+era);},R("embassy")>0?"Delegation active.":null);
            foreach(int rate in new[]{1,3})
                Offer("timber"+rate,rate==1?"Negotiate light tribute":"Demand full tribute",$"{rate} wood every third day. Successful deliveries fund {rate*4}% repairs while the compact remains active.",0,
                    rate==1 && R("rate")==0 && n.Amount(Resource.Wood)>=6?8:0,
                    ()=>{Set("land",land!.Id);Set("since",Day);Set("rate",rate);Set("timber",0);},
                    land==null || R("rate")==rate || R("revolt")>=7?"Requires a willing district and new terms.":null);
            Offer("independent","Recognise district autonomy","Cancel the timber compact. Clear all separatism at a cost of five legitimacy.",0,R("revolt")>=7?14:0,
                ()=>{Set("rate",0);Set("land",0);Set("remission",0);Set("revolt",0);Leg(-5);},R("rate")==0 && R("revolt")==0?"No tribute claim.":null);
            if(bond?.Kind==TreatyKind.Vassalage)
                Offer("autonomy","Restore national autonomy",$"Convert {World.Nations[bond.Receiver].Name} to a protectorate. End tribute and arrears while maintaining defence obligations.",0,
                    bond.IndependenceDay>0 || bond.Discontent>=60?16:0,()=>sim.GrantAutonomy(n.Id,bond.Id));
        }
    }
}

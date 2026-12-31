using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void OutlawBoard(Nation n,SeatBoard b)=>new Stewardship(this,n,b).Outlaws();
    private void OutlawDay(Nation n)=>new Stewardship(this,n,null).Outlaws();
    private sealed partial class Stewardship
    {
        void OutlawOffice(string name,string briefing,string award,bool earned,string warning)
        {
            string stage=!sim.HasAges?"Independent charters":era switch{0=>"Oral pledges",1=>"Witnessed compacts",2=>"Printed warrants",3=>"Public registers",_=>"Civic networks"};
            b!.Describe(name,$"{stage} · pressure {R("stress")}/12 · trust {s.Trust} · deadline {(R("due")>0?R("due").ToString():"none")}\n"+briefing);
            b.Badge(award,earned);
            if(Crisis)b.Warn(warning+" At six pressure or higher national influence falls by 8%.");
        }
        void ResetOffice(string id,string name,string note,Action? apply=null)
        {
            Choice(id,name,note+" Clear six pressure.",2,Crisis?20:0,()=>{Set("due",0);Risk(-6);apply?.Invoke();},
                !Crisis&&R("due")==0?"No unresolved case or pressure.":null);
        }
        public void Outlaws()
        {
            switch(s.Number)
            {
                case 466:Camps();break;case 467:Warrants();break;case 468:Crews();break;case 469:RecoveryRights();break;
                case 470:DisputedTrade();break;case 471:GuildOaths();break;case 472:Truces();break;case 473:InformalMarket();break;
                case 474:MaritimeBases();break;case 475:Arena();break;
            }
            CharterCases();
        }
        void Camps()
        {
            var region=Town();var speaker=Worker("speaker");
            int loyalty=R("loyalty");
            if(b==null)
            {
                if(R("camp")==0)return;
                if(speaker==null||!Meals)Move("loyalty",-6,100);
                if(R("due")==0)return;
                if(speaker!=null&&region!=null&&Meals&&sim.Occupant(region)==null)Add("quiet");
                if(!Due)return;
                bool met=loyalty>=50&&R("quiet")>=R("term")-1&&speaker!=null&&region!=null;
                if(met){Set("signingTown",region!.Id);MandateLoyalty(region,4);Thank(speaker,4);Move("loyalty",5,100);}
                else Move("loyalty",-12,100);
                Outcome(met,"Territorial compact","The district renewed its voluntary camp pact.","The district suspended its compact.","pacts");
                return;
            }
            var delegateCandidate=Willing().Where(c=>c!=speaker).MaxBy(c=>c.Happiness);
            OutlawOffice("Camp assembly",$"{region?.Name??"No district"} · speaker {speaker?.PersonalName??"vacant"} · loyalty {loyalty}/100 · peaceful days {R("quiet")}/{R("term")}\nA voluntary protection compact requires an unoccupied district, reliable meals, a consenting speaker and at least fifty loyalty. One poor day is forgiven.",
                "Trusted encampment",R("pacts")>=3&&loyalty>=65,"A district withdrew protection. Renegotiate camp leadership.");
            Choice("camp","Charter a camp","Appoint "+delegateCandidate?.PersonalName+" as the first speaker at 55 loyalty.",3,12,
                ()=>{Set("camp",1);Set("speaker",delegateCandidate!.Id);Set("loyalty",55);},R("camp")>0||delegateCandidate==null?"Requires an unchartered camp and willing speaker.":null);
            AgrarianTowns("district","Nominate this district for a voluntary protection agreement.",_=>{});
            Choice("compact","Sign a district compact",$"Commit two surplus food for a {5+era}-day term. Successful protection improves district loyalty.",0,
                loyalty>=50?13:0,()=>{Pay(Resource.Food,2);Set("term",5+era);Set("quiet",0);Set("due",Day+5+era);},
                speaker==null||region==null||sim.Occupant(region)!=null||R("due")>0||!Surplus(2)?"Select a free district, speaker and two food above reserve.":null);
            Choice("support","Share the camp provisions","Three surplus food raise loyalty by twelve.",0,loyalty<50?14:0,
                ()=>{Pay(Resource.Food,3);Move("loyalty",12,100);},speaker==null||loyalty>=95||!Surplus(3)?"Requires a speaker and surplus.":null);
            Choice("renew","Renegotiate leadership","Elect another speaker. Restore loyalty to 55 and clear six pressure.",2,speaker==null||Crisis?16:0,
                ()=>{Set("speaker",delegateCandidate!.Id);Set("loyalty",55);Risk(-6);},
                R("camp")==0||R("due")>0||delegateCandidate==null?"Requires a camp between terms and a willing successor.":null);
        }

        void Warrants()
        {
            var subject=Worker("subject");var witness=Worker("witness");var hall=Site("hall");
            if(b==null)
            {
                if(R("due")==0)return;
                if(subject!=null&&witness!=null&&hall!=null&&subject!=witness&&subject.Position.DistanceTo(hall.Position)<22+era&&
                    witness.Position.DistanceTo(subject.Position)<15+era)Add("sightings");
                if(Due)Outcome(false,"Writ expired","","The lawful invitation lapsed without a hearing.","returns");
                return;
            }
            var willing=Willing().Where(c=>c.Id!=R("previous")).OrderBy(c=>c.Id).Take(2).ToArray();
            OutlawOffice("Civil search writs",$"Wanted witness {subject?.PersonalName??"none"} · registrar {witness?.PersonalName??"none"} · venue #{R("hall")} · witnessed days {R("sightings")}/2\nA resident volunteers to be located for a fictional hearing. A separate registrar must corroborate their presence near the venue on two days. The invitation creates no movement order or detention.",
                "Open hearings",R("returns")>=3,"A hearing lapsed. Withdraw the writ.");
            Choice("writ","Accept a civil search writ",$"Locate {willing.FirstOrDefault()?.PersonalName} for a voluntary hearing within {6+era} days.",3,11,()=>{
                Set("subject",willing[0].Id);Set("witness",willing[1].Id);Set("hall",0);Set("sightings",0);Set("due",Day+6+era);
            },R("due")>0||willing.Length<2?"Needs two consenting residents and a free registrar.":null);
            foreach(var venue in Sites().Where(x=>x.Kind is B.TownHall or B.CivicOffice or B.MeetingHouse).Take(8))
                Choice("hearing"+venue.Id,"Register at "+venue.Kind+" #"+venue.Id,"Reset sightings and require two witnessed days at this venue.",0,
                    hall==null?11:0,()=>{Set("hall",venue.Id);Set("sightings",0);},R("due")==0||hall==venue?"Choose a new venue for an active writ.":null);
            Choice("return","Convene the hearing","Pay two treasury gold to the registrar and close the case with the witness’s consent.",2,15,()=>{
                witness!.Wealth+=2;Thank(subject);Set("previous",subject!.Id);
                Set("latestHall",hall!.Id);Set("registrar",witness.Id);
                Outcome(true,"Writ fulfilled",subject.PersonalName+" attended a civil hearing with "+witness.PersonalName+".","","returns");
            },R("due")==0||R("sightings")<2||hall==null||subject==null||witness==null||subject.Position.DistanceTo(hall.Position)>22+era||
                witness.Position.DistanceTo(subject.Position)>=15+era?
                "Requires two witnessed days, the registrar and a willing participant at the venue.":null);
            ResetOffice("withdraw","Withdraw the writ","Close the invitation without a fee to the registrar.");
        }

        void Crews()
        {
            var first=Worker("first");var second=Worker("second");
            int purse=R("purse");
            if(b==null)
            {
                if(R("due")==0)return;
                if(purse==0&&first!=null&&second!=null)
                {
                    float exports=n.Money.LastTrade?.Exports??0;
                    if(exports<2)
                        foreach(var sale in sim.State.Treaties.Values)
                            if(sale.Receiver==n.Id&&IsSupplyTreaty(sale.Kind)&&sale.LastDeliveryDay>R("started")&&sale.LastDeliveryDay>=Day-1)
                                exports=Math.Max(exports,sale.NetPrice);
                    if(exports>=2)Set("purse",2*Math.Min(6,(int)(exports/2)));
                }
                if(Due){Set("purse",0);Outcome(false,"League dispute","","Crew shares were not settled in time.","shares");}
                return;
            }
            var captains=Willing().Take(2).ToArray();
            OutlawOffice("Independent crews",$"Captains {first?.PersonalName??"vacant"} and {second?.PersonalName??"vacant"} · eligible shares {purse} gold · paid {R("paid")}\nUnderwrite an expedition. The first completed export day worth at least two gold permits a treasury-funded distribution, up to twelve gold. Divide proceeds equally or retain half for the nation.",
                "Both crews satisfied",R("shares")>=3&&R("equal")>=2,"Export receipts or shares were missing. Arbitrate the charter.");
            Choice("articles","Adopt the league articles","Elect two independent crew representatives.",3,first==null||second==null?12:0,
                ()=>{Set("first",captains[0].Id);Set("second",captains[1].Id);},
                R("due")>0||captains.Length<2||first!=null&&second!=null?"Needs two willing captains and a vacancy.":null);
            Choice("sail","Underwrite an expedition",$"Supply three surplus food and allow {8+era} days for actual export receipts and settlement.",0,
                n.Money.LastTrade?.Exports>0||sim.State.Treaties.Values.Any(t=>t.Receiver==n.Id&&t.Ended==null&&IsSupplyTreaty(t.Kind))?10:0,
                ()=>{Pay(Resource.Food,3);Set("purse",0);Set("started",Day);Set("due",Day+8+era);},
                first==null||second==null||R("due")>0||!Surplus(3)?"Requires captains, free articles and provisions.":null);
            foreach(bool equal in new[]{true,false})
            {
                int portion=equal?purse/2:purse/4;
                Choice(equal?"equal":"retain",equal?"Divide the full share":"Retain a public share",$"Pay {portion} gold to each captain. "+(equal?"Both gain confidence.":"Both lose two happiness."),2*portion,equal?14:10,
                    ()=>{
                        first!.Wealth+=portion;second!.Wealth+=portion;Thank(first,equal?4:-2);Thank(second,equal?4:-2);
                        if(equal)Add("equal");Add("paid",2*portion);Set("purse",0);
                        Outcome(true,"League shares","Each independent captain received "+portion+" gold.","","shares");
                    },first==null||second==null||portion==0?"Requires both captains and sufficient export receipts.":null);
            }
            ResetOffice("arbitrate","Arbitrate crew claims","Close the expedition without a distribution.",()=>Set("purse",0));
        }
    }
}

public sealed partial class NationPolicy
{
    internal static void OutlawEffects(SeatState s,Action<E,float> change)
    {
        int R(string key)=>s.Read(key);
        if(R("stress")>=6)change(E.Influence,-.08f);
        if(R("charterDays")>0 && s.Number is 466 or 467 or 468 or 469 or 470 or 472 or 474 or 475)
            change(s.Number switch{466=>E.Storage,468=>E.Hauling,469=>E.CivicBuilding,472=>E.Recovery,474=>E.Sailing,475=>E.Training,_=>E.Influence},.08f);
        switch(s.Number)
        {
            case 466:change(E.Happiness,Math.Min(4,R("pacts")));break;
            case 467:change(E.Scouting,.025f*Math.Min(4,R("returns")));break;
            case 468:change(E.Sailing,.025f*Math.Min(4,R("shares")));break;
            case 469:change(E.Repairs,.03f*Math.Min(4,R("claims")));break;
            case 470:change(E.Trade,.02f*Math.Min(5,R("settlements")));break;
            case 471:change(E.Influence,.01f*R("standing"));break;
            case 472:change(E.Recovery,.02f*Math.Min(5,R("truces")));break;
            case 473:change(E.Trade,.025f*Math.Min(4,R("sessions")));if(R("strain")>=5)change(E.Happiness,-3);break;
            case 474:change(E.Shipbuilding,.03f*Math.Min(4,R("convoys")));break;
            case 475:change(E.Happiness,Math.Min(4,R("bouts")));break;
        }
    }
}

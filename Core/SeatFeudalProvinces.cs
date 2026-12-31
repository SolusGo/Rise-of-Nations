using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class FeudalCourt
    {
        private void Mortgage()
        {
            var owner=Lord();var applicant=Peers().MaxBy(p=>p.Wealth);
            int acres=R("acres"),debt=R("loan"),farms=FarmCount();
            Show("Landed mortgage bank",$"{owner?.PersonalName??"No borrower"} · parcels {acres}/3 · agricultural sites {farms} · debt {debt} · missed instalments {R("missed")}\nOne gold per parcel is due from the owner after matching food output. One gold remains protected. The eldest eligible child inherits both land and debt. Each parcel adds 4% harvest.",
                "A freehold at last",R("redeemed")>=2 && acres>=2 && debt==0,
                R("missed")>=4?"The household risks foreclosure. Grant a holiday, refinance or write off the land.":null);
            Offer("mortgage","Finance a starter estate",$"Lend three of the six gold to {applicant?.PersonalName??"a landholder"}. The balance pays registration costs.",6,9,
                ()=>{Set("lord",applicant!.Id);applicant.Wealth+=3;Set("loan",3);Set("acres",1);},
                owner!=null || applicant==null?"One landholder at a time.":null);
            Offer("merge","Consolidate an agricultural holding","Borrow another four gold against a working agricultural site. Adds one parcel and increases the daily instalment.",6,debt==0?10:0,
                ()=>{owner!.Wealth+=4;Move("loan",4,24);Move("acres",1,3);},
                owner==null || farms<acres || acres>=3?"Needs a mortgaged landholder, a farm per existing parcel and room to expand.":null);
            Offer("holiday","Grant a planting holiday",$"Suspend rent for {3+era} days and clear five misses. Surrender two legitimacy.",0,R("missed")>=3?13:0,
                ()=>{Set("holiday",3+era);Move("missed",-5);Leg(-2);},owner==null || debt==0 || R("holiday")>0?"No eligible debt.":null);
            Offer("refinance","Refinance the household","Pay three gold to the household and clear three missed instalments. Principal remains due.",5,R("missed")>=2?12:0,
                ()=>{owner!.Wealth+=3;Move("missed",-3);},owner==null || debt==0?"No active borrower.":null);
            Offer("foreclose","Write off the estate","Cancel the loan and remove land benefits. Clear all missed payments and lose six trust.",0,R("missed")>=6 || owner==null && R("missed")>0?16:0,
                ()=>{Set("lord",0);Set("acres",0);Set("loan",0);Set("missed",0);Set("holiday",0);Trust(-6);},owner==null && R("missed")==0?"No outstanding estate.":null);
        }
        private void Pioneers()
        {
            var pioneer=Lord();var t=Town();int tenure=R("tenure");
            Show("Letters of settlement",$"{pioneer?.PersonalName??"No nominee"} · {t?.Name??"unassigned"} · residence {R("residence")} days · patent {tenure} days · growth {R("settlers")}\nConfirm a resident after two consecutive days. A working settler or a hamlet with five residents qualifies. New residents increase local loyalty and the settler’s happiness. Three absent days revoke development rights.",
                "A flourishing frontier",R("settlers")>=5 && R("titles")>=1,
                R("absent")>=3?"The settler no longer lives on the frontier. Return them home or cancel the grant.":null);
            foreach(var town in Towns().OrderBy(x=>x.Capital).ThenBy(x=>x.Residents))
            {
                var candidate=Peers().FirstOrDefault(p=>Settled(p,town)) ??
                    sim._people.Around(town.Center,24).FirstOrDefault(p=>CanServe(p,n.Id) && p.Id!=n.Leader?.Citizen && Settled(p,town));
                Offer("nominate-"+town.Id,"Nominate · "+town.Name,$"Record continuous residence for {candidate?.PersonalName??"a settler"}.",0,town.Capital?7:9,
                    ()=>{Set("land",town.Id);Set("lord",candidate!.Id);Set("residence",0);Set("absent",0);Set("residents",town.Residents);},
                    pioneer!=null || candidate==null?"Needs an uncommitted local settler.":null);
            }
            Offer("patent","Issue letters patent",$"Grant {6+era} days of development rights. Housebuilding +12% and regional standing +4. The nominee must remain resident.",5,12,
                ()=>{Add("titles");Set("grantedAt",R("settlers"));Set("tenure",6+era);Set("residents",t!.Residents);MandateRelation(s,(int)PoliticalInterest.Regional,4);},
                pioneer==null || t==null || !Settled(pioneer,t) || tenure>0 || R("residence")<2 || !Occupied(pioneer) && t.Residents<5?"Requires two days of residence and successful settlement.":null);
            Offer("homestead","Subsidise a homestead","Pay the nominated settler two gold and improve the settlement’s loyalty by three.",4,t?.Loyalty<50?10:0,
                ()=>{pioneer!.Wealth+=2;MandateLoyalty(t!,3);},t==null || pioneer==null?"No nominee.":null);
            Offer("rescind","Cancel a settlement grant","Revoke the title and release its territory. Lose two trust.",0,R("absent")>=3?15:0,
                ()=>{Set("lord",0);Set("land",0);Set("tenure",0);Set("residence",0);Set("absent",0);Trust(-2);},pioneer==null && R("absent")==0?"No outstanding grant.":null);
        }
        private void Provinces()
        {
            var towns=Marches().ToArray();
            int supply=R("supply"),discord=R("discord");
            Show("Council of margraves",$"{string.Join(" · ",towns.Select(t=>t.Name))}\nDefended {R("districts")}/{towns.Length} · convoy shares {supply} · discord {discord}/12 · joint days {R("joint")} · {(War()?"at war":"peace")}\nEach province needs a different paid soldier within {16+era*3} tiles. A convoy spends one share per participating town each day, minimum one.",
                "Shoulder to shoulder",R("joint")>=5 && R("districts")>=2,discord>=6?"Provincial commanders are withdrawing. Resupply or return to separate commands.":null);
            Offer("convoy","Fund a provincial convoy",$"Provide {6+era} shares and clear two discord. Maximum twelve shares.",6,supply<3?12:0,
                ()=>{Move("supply",6+era);Move("discord",-2);},supply>=12?"Convoy fully funded.":null);
            foreach(int mode in new[]{1,2})
                Offer("front"+mode,mode==1?"Run joint exercises":"Order a common defence",
                    mode==1?"Training +4% per participating province. Failed coordination adds one discord.":"Fortification +6% per province. Order defence priorities where local governors permit. Unprotected towns lose two loyalty and failure adds three discord.",0,
                    supply>0 && discord<5 && War()==(mode==2)?9:0,()=>{
                        Set("posture",mode);
                        if(mode==2)foreach(var t in towns)sim.SetLocalPriority(n.Id,t.Id,LocalPriority.Defence);
                    },towns.Length==0 || mode==R("posture") || discord>=9?"Requires a new posture, participating districts and manageable discord.":null);
            Offer("separate","Restore separate commands","Stand down and clear eight discord at a cost of four legitimacy. Governors retain local priorities.",0,discord>=5?15:0,
                ()=>{Set("posture",0);Set("districts",0);Move("discord",-8);Leg(-4);},R("posture")==0 && discord==0?"No common obligations.":null);
        }
        private void Diet()
        {
            var delegates=Peers().Take(5).ToList();
            bool emergency=Crisis();
            int votes=delegates.Count(p=>p.Happiness+s.Trust+R("canvass")*5+(emergency?22:0)-p.Hunger>=110);
            var nominee=delegates.MaxBy(p=>p.ServiceDays+p.Happiness);
            int term=R("term"),rivalry=R("rivalry");
            Show("Emergency diet",$"{Lord()?.PersonalName??"No high lord"} · term {term} days · rivalry {rivalry}/12 · {(emergency?"emergency":"ordinary conditions")}\nCandidate {nominee?.PersonalName??"none"} · {votes}/{delegates.Count} delegates in favour. War, hunger, lost government or unpaid wages justify a mandate. Retaining command in peacetime feeds rivalry.",
                "Power returned freely",R("releases")>=2 && R("service")>=3 && term==0,
                rivalry>=6?"The vassals contest the emergency command. Return powers or arbitrate the dispute.":null);
            Offer("diet","Call an emergency diet",$"Canvass {2+era} delegates’ points for the next vote. Clear two rivalry.",4,emergency && votes*2<=delegates.Count || R("canvass")==0?9:0,
                ()=>{Move("canvass",2+era,6);Move("rivalry",-2);},R("canvass")>=6?"Every delegate has been heard.":null);
            foreach(int power in new[]{1,2})
                Offer("elect"+power,power==1?"Elect a relief steward":"Elect a wartime high lord",
                    power==1?"Four days of +10% food production and recovery.":"Six days of +12% training and fortification at a cost of 6% trade. Rivalry rises twice as fast after the emergency.",0,
                    emergency && War()==(power==2)?12:0,
                    ()=>{Set("lord",nominee!.Id);Set("term",power==1?4:6);Set("extended",0);Set("full",power-1);Set("canvass",0);Set("start",Day);Record("Diet result",$"{nominee.PersonalName} elected by {votes} of {delegates.Count}.");},
                    term>0 || !emergency || nominee==null || votes*2<=delegates.Count?"Requires a current emergency, a majority and a vacant office.":null);
            Offer("disband","Return powers to the diet","End the term early. Clear six rivalry. Returning after the emergency earns recognition.",0,!emergency || rivalry>=6?15:0,
                ()=>{if(!emergency && Day>R("start"))Add("releases");Set("lord",0);Set("term",0);Set("full",0);Move("rivalry",-6);},term==0?"No serving high lord.":null);
            Offer("arbitration","Arbitrate claims","Clear seven rivalry at a cost of four legitimacy.",0,rivalry>=5?14:0,
                ()=>{Move("rivalry",-7);Leg(-4);},rivalry==0?"No rival claims.":null);
        }
    }
}

public sealed partial class NationPolicy
{
    internal static void FeudalEffects(SeatState s,Action<E,float> change)
    {
        int R(string key)=>s.Read(key);
        switch(s.Number)
        {
            case 121:
                if(R("default")>=6)change(E.Training,-.10f);
                else if(R("lord0")>0 || R("lord1")>0)change(E.Training,.02f*Math.Min(5,R("levies")));
                break;
            case 122:
                if(R("strain")>=6){change(E.Happiness,-3);break;}
                if((R("duty")&1)!=0)change(E.Food,.08f);
                if((R("duty")&2)!=0)change(E.Quarrying,.08f);
                if((R("duty")&4)!=0)change(E.Fortification,.08f);
                break;
            case 123:
                if(R("contract")>0)change(R("contract")==1?E.Training:E.Construction,.09f);
                if(R("breach")>=4)change(E.Influence,-.08f);
                break;
            case 124:
                if(R("powers")==1)change(E.Housebuilding,.12f);
                if(R("powers")==2)change(E.Fortification,.15f);
                break;
            case 125:
                if(R("lord")>0)change(E.Harvest,-.04f);
                if(R("retainer")>0)change(E.Infantry,.12f);
                break;
            case 126:
                if(R("refusal")<6)change(E.Harvest,R("load")*.04f);
                break;
            case 127:
                change(E.Trade,(R("lease")>0?R("scope")*.06f:0)-R("default")*.01f);break;
            case 128:
                if(R("deed")==1)change(E.Recovery,.14f);
                if(R("deed")==2)change(E.Housebuilding,.14f);
                if(R("deed")==3){change(E.Recovery,.06f);change(E.Housebuilding,.06f);}
                if(Math.Max(R("chapter"),R("commons"))>=6)change(E.Happiness,-3);
                break;
            case 129:change(E.TowerDamage,R("links")*.06f);break;
            case 130:
                change(E.Influence,-R("privilege")*.01f);
                if(R("defiance")<6)
                {
                    if(R("charter")==1)change(E.Happiness,3);
                    if(R("charter")==2)change(E.Trade,.1f);
                }
                break;
            case 131:
                if(R("timber")>0)change(E.Repairs,.04f*R("rate"));break;
            case 132:
                if(R("missed")<4)change(E.Harvest,.04f*R("acres"));break;
            case 133:
                if(R("tenure")>0)change(E.Housebuilding,.12f);break;
            case 134:
                if(R("posture")>0)change(R("posture")==1?E.Training:E.Fortification,(R("posture")==1?.04f:.06f)*R("districts"));
                break;
            case 135 when R("term")>0:
                if(R("full")==1){change(E.Training,.12f);change(E.Fortification,.12f);change(E.Trade,-.06f);}
                else {change(E.Food,.10f);change(E.Recovery,.10f);}
                break;
        }
    }
}

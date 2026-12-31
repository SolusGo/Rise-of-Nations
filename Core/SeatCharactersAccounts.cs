using B=Sovereign.Core.BuildingKind;
using K=Sovereign.Core.LeadershipSkill;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class Stewardship
    {
        void TradeHouse(Citizen actor)
        {
            var apprentice=Worker("apprentice");var shop=Site("shop");
            bool sales=n.Money.LastMarketIncome>0||n.Money.LastTrade is {Exports:>0} or {DomesticRevenue:>0};
            if(b==null)
            {
                if(!Booked)return;
                if(shop!=null&&apprentice!=null&&sales)Add("receipts");
                if(R("receipts")>=2)
                {
                    Thank(apprentice);Set("family",apprentice!.Id);Milestone("ventures",K.Economics,"Completed two days of trade under the house charter.");
                }
                else if(Due)Setback("Sales failed to sustain the family enterprise.");
                return;
            }
            var apprenticeChoice=Willing().Where(c=>c.Id!=actor.Id).OrderByDescending(c=>c.Parent==actor.Id).FirstOrDefault();
            Memoir("The family trading house",$"Personal wealth {actor.Wealth:0.##} · apprentice {apprentice?.PersonalName??"none"} · trading days {R("receipts")}/2 · ventures {R("ventures")}\nInvest one personal gold directly in an apprentice. To succeed, the market needs two days of actual domestic sales or exports. Children receive first consideration.",
                "Complete three market ventures",Episodes>=3);
            BeginLife("charter","Register a trading house","Open the family register. National and personal accounts remain separate.");
            foreach(var market in Sites().Where(x=>x.Kind==B.Marketplace).Take(8))
                Choice("invest"+market.Id,"Invest at market #"+market.Id,$"Pay one personal gold to {apprenticeChoice?.PersonalName} for a {7+era}-day sales period.",0,
                    sales?12:0,()=>{
                        actor.Wealth-=1;apprenticeChoice!.Wealth+=1;Set("apprentice",apprenticeChoice.Id);Set("shop",market.Id);
                        Set("receipts",0);Set("due",Day+7+era);
                    },!Chapter||apprenticeChoice==null||actor.Wealth<2?"Requires a willing apprentice and a personal gold reserve.":null);
            Choice("notice","Advertise market days","Spend two timber on notices. Improve trade by a further 6% during this sales period.",0,11,
                ()=>{Pay(Resource.Wood,2,shop);Set("posted",R("due"));},!Booked||shop==null||R("posted")==R("due")||!Has(Resource.Wood,2,shop)?"Requires an active venture and two timber.":null);
            var heir=Worker("family");
            b!.Offer("inherit","Name the apprentice successor","Give the last successful apprentice priority at the next appointment.",0,
                !Chapter||heir==null||heir.Id==actor.Id||n.Ministry.CrownHeir==heir.Id||sim.Policy(n.Id).Government.Succession!=SuccessionMode.Appointment?
                    "Requires a successful former apprentice and appointment rules.":null,0,()=>sim.DesignateSuccessor(n.Id,heir!.Id)??"The apprentice joined the line of succession.");
        }

        void WarMemoir()
        {
            if(b==null)
            {
                if(!Booked)return;
                if(Meals&&n.MissedPay is not {Count:>0})Add("study");
                if(Due)Setback("The staff did not finish its lessons.");
                return;
            }
            Memoir("Campaign memoirs",$"Engagement #{R("battle")} · study days {R("study")}/3 · active doctrine {R("focus")}\nStudy a completed national engagement. Available lessons depend on the recorded campaign. Keep food and payroll current for three days. A new doctrine replaces the active one.",
                "Distil lessons from three campaigns",Episodes>=3);
            BeginLife("staff","Convene a general staff","Preserve authentic national campaign records for study.");
            var history=sim.State.History;int shown=0;
            for(int i=history.Count-1;i>=Math.Max(0,history.Count-512)&&shown<8;i--)
            {
                var entry=history[i];
                if(entry.Kind!=HistoricalEventKind.Battle||entry.Subject<=R("lastBattle")||
                    !sim.State.Battles.TryGetValue(entry.Subject,out var battle)||battle.EndedDay!=entry.Day)continue;
                var side=battle.First.Nation==n.Id?battle.First:battle.Second.Nation==n.Id?battle.Second:null;
                if(side==null||b!.Choices.Any(x=>x.Id=="study"+battle.Id))continue;
                shown++;
                Choice("study"+battle.Id,"Review "+battle.Name,$"Day {entry.Day} · {side.Shots} shots · {side.MilitaryLosses} losses. Older campaigns close once this lesson is published.",0,R("personalState")==1?12+shown:12,()=>{
                    Set("battle",battle.Id);Set("study",0);Set("shots",side.Shots>0?1:0);Set("loss",side.MilitaryLosses>0||side.Routs>0?1:0);Set("due",Day+7+era);
                },!Chapter?"Finish the previous study first.":null);
            }
            foreach(int mode in new[]{1,2,3})
                Choice("lesson"+mode,mode==1?"1 · Formation training":mode==2?"2 · Ranged drill":"3 · Convalescence",
                    "Make this the current doctrine, granting a 9% national benefit.",1,11+mode,()=>{
                        Set("lastBattle",R("battle"));Set("focus",mode);Milestone("doctrines",K.Strategy,"Published a campaign doctrine.");
                    },!Booked||R("study")<3||mode==2&&R("shots")==0||mode==3&&R("loss")==0?"Requires three study days. Ranged drill needs recorded shots, recovery needs losses or routs.":null);
        }

        void Mediation()
        {
            int target=R("partner")-1;
            if(b==null)
            {
                if(!Booked)return;
                if((uint)target>=sim.State.Nations.Count||sim.State.Nations[target].AbsorbedBy!=null||
                    sim.State.Wars.Values.Any(w=>w.Declarer==n.Id&&w.Since>=R("start")))
                {Setback("A declaration of war or loss of the other party ended the conference.");return;}
                bool stable=!sim.HasDiplomacy||!sim.MayFight(n.Id,target);
                if(stable&&R("terms")==1)Add("peace");else Set("peace",0);
                if(R("peace")>=3)
                {
                    if(sim.HasDiplomacy)sim.ChangeRelation(target,n.Id,4,-6,"Mediated a commercial dispute");
                    Set("previous",target+1);Milestone("settlements",K.Diplomacy,"Settled a cross-border trading dispute without declaring war.");
                }
                else if(Due)Setback("A settlement needs three peaceful days after the offer.");
                return;
            }
            Memoir("Chamber of mediation",$"Counterpart #{target} · terms filed {R("terms")} · peaceful days {R("peace")}/3\nOffer redress on a commercial dispute. Active wars still require a real peace agreement. Initiating a war ends the mission. Without diplomatic campaigns, a peaceful exchange serves as the settlement.",
                "Settle three disputes without declaring war",Episodes>=3);
            BeginLife("mission","Found a mediation mission","Invite a known foreign nation into commercial talks.");
            foreach(var other in sim.State.Nations.Where(x=>x.Id!=n.Id&&x.AbsorbedBy==null&&sim.KnowsNation(n.Id,x.Id)).Take(12))
            {
                bool dispute=!sim.HasDiplomacy||sim.Attitude(other.Id,n.Id).Grievance>0||sim.MayFight(n.Id,other.Id);
                Choice("talk"+other.Id,"Commercial talks with "+other.Name,$"Allow {8+era} days for a peaceful resolution.",0,12,()=>{
                    Set("partner",other.Id+1);Set("terms",0);Set("peace",0);Set("start",Day);Set("due",Day+8+era);
                },!Chapter||!dispute||R("previous")==other.Id+1&&sim.State.Nations.Count>2?"Requires an unresolved dispute. Alternate partners when available.":null);
            }
            Choice("redress","Offer commercial redress","Transfer three treasury gold to the other party. A peace agreement is still needed if at war.",3,14,()=>{
                sim.State.Nations[target].Store(Resource.Gold,3,float.PositiveInfinity);Set("terms",1);
            },!Booked||R("terms")>0||(uint)target>=sim.State.Nations.Count||sim.State.Nations[target].AbsorbedBy!=null||
                n.Treasury<s.Reserve+3?"Requires a counterpart and an intact domestic reserve.":null);
        }

        void RiskTable()
        {
            if(b==null)
            {
                if(!Booked)return;
                int bid=R("bid");
                int roll=sim.RandomInt(R("owner")*17+Day*523+R("attempts")*19,100);
                bool win=roll<(bid==1?70:35);
                Set("lastRoll",roll+1);Set("rest",Day+2);
                if(win){Move("tokens",bid==1?2:5,10);Milestone("rounds",K.Foresight,"The fictional token draw succeeded.");}
                else Setback("The token draw failed. Take a break and review the result.");
                return;
            }
            Memoir("The festival token table",$"Tokens {R("tokens")}/10 · last roll {R("lastRoll")}/100 · next entry day {R("rest")}\nOnly fictional nonconvertible festival tokens are at risk. No loans, transfers or monetary prizes. A two-day break follows each draw. Review any loss before returning.",
                "Win three token rounds",Episodes>=3);
            BeginLife("table","Commission the festival table","Receive five free festival tokens.",()=>Set("tokens",5));
            foreach(int bid in new[]{1,2})
                Choice("draw"+bid,bid==1?"One token":"Two tokens",bid==1?"70% chance of two tokens back.":"35% chance of five tokens back.",0,bid==1?10:0,()=>{
                    Add("tokens",-bid);Set("bid",bid);Set("due",Day+1);Add("attempts");
                },!Chapter||R("tokens")<bid||Day<R("rest")?"Observe the break and use existing tokens only.":null);
            Choice("break","Take a longer break","Restore five free tokens after a three-day break. No treasury cost.",0,14,
                ()=>{Set("tokens",5);Set("rest",Math.Max(Day+3,R("rest")));},!Chapter||R("tokens")>2?"For players with two tokens or fewer between rounds.":null);
        }
    }
}

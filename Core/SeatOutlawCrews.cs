using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class Stewardship
    {
        void MaritimeBases()
        {
            var port=Site("port");
            var destination=Site("destination");
            Vessel? Ship(int id)=>sim.State.Vessels.TryGetValue(id,out var vessel)&&vessel.Nation==n.Id&&vessel.Health>0&&
                sim.LivingCrew(vessel).Length>=sim.Rules.Vessels[vessel.Kind].Crew?vessel:null;
            var one=Ship(R("one"));var two=Ship(R("two"));
            bool present(Vessel? ship,Building? dock)=>ship!=null&&dock!=null&&ship.Position.DistanceTo(dock.Position)<=18;
            if(b==null)
            {
                if(R("due")==0)return;
                bool available=one!=null&&two!=null&&port!=null&&destination!=null;
                if(available)
                {
                    if(present(one,destination))Set("first",Day);
                    if(present(two,destination))Set("second",Day);
                    if(R("first")>0&&R("second")>0)
                    {
                        foreach(var c in sim.LivingCrew(one!).Concat(sim.LivingCrew(two!)))Thank(c,4);
                        Set("port",destination!.Id);Set("destination",0);
                        Set("sharedPort",destination.Id);Set("shipA",one!.Id);Set("shipB",two!.Id);
                        Outcome(true,"Port gathering","Both crews reached the shared harbour. Their base vote transferred to that port.","","convoys");return;
                    }
                }
                if(!available||Due)Outcome(false,"Missing crews","","The crews failed to muster at their second base.","convoys");
                return;
            }
            OutlawOffice("Syndicate harbours",$"Base #{R("port")} · rendezvous #{R("destination")} · crews #{R("one")} and #{R("two")} · arrivals {R("first")} / {R("second")}\nCommission two separately crewed ships within eighteen metres of the same base. Sail both to the nominated port through Fleet. Neither orders nor cargo are replaced. Each arrival is counted at dawn.",
                "Network of harbours",R("convoys")>=3,"A crew, base or rendezvous was lost. Reconvene the syndicate.");
            Choice("flags","Adopt syndicate colours","Authorise shared bases under independent captains.",4,12,
                ()=>Set("flags",1),R("flags")>0?"The crew charter already exists.":null);
            var docks=Sites().Where(x=>IsPort(x.Kind)).Take(12).ToArray();
            foreach(var site in docks)
            {
                Choice("home"+site.Id,"Base at port #"+site.Id,"Vote to use this harbour for the next expedition.",0,port==null?12:0,
                    ()=>{Set("port",site.Id);Set("destination",0);},R("flags")==0||R("due")>0||site==port?"Need a charter and different uncommitted harbour.":null);
                Choice("next"+site.Id,"Meet at port #"+site.Id,"Nominate a second base at least forty metres away.",0,destination==null?11:0,
                    ()=>Set("destination",site.Id),R("due")>0||port==null||site==destination||site.Position.DistanceTo(port.Position)<40?
                        "Select a home harbour and a new distant port.":null);
            }
            var ready=port==null?[]:sim.State.Vessels.Values.Where(v=>present(v,port)&&Ship(v.Id)!=null).Take(2).ToArray();
            Choice("call","Call both crews",$"Provision the first two crewed ships with four surplus food. Reach the second base within {9+era} days.",0,14,()=>{
                Pay(Resource.Food,4);Set("one",ready[0].Id);Set("two",ready[1].Id);Set("first",0);Set("second",0);Set("due",Day+9+era);
            },R("due")>0||port==null||destination==null||ready.Length<2||!Surplus(4)?"Requires two bases, two ready crews and four surplus provisions.":null);
            Choice("slipway","Fund a base committee","Commit four timber and raise local Commerce support by three.",1,0,
                ()=>{Pay(Resource.Wood,4);MandateRelation(s,1,3);},R("flags")==0||!Has(Resource.Wood,4)?"Needs a crew charter and timber.":null);
            ResetOffice("return","Reconvene the syndicate","Cancel the assembly without altering fleet orders.");
        }

        void Arena()
        {
            var challenger=Worker("challenger");var holder=Worker("holder");
            bool Fit(Citizen? c)=>c!=null&&c.Health>=80;
            int Strength(Citizen? c)=>c==null?0:4+sim.RandomInt(c.Id*17+79,6)+(int)c.Health/25+(int)c.Happiness/20;
            if(b==null)
            {
                Move("fatigue",-1,10);
                if(R("due")==0)return;
                if(!Fit(challenger)||!Fit(holder)||Due)
                    Outcome(false,"Exhibition cancelled","","The contestants withdrew or their booking expired.","bouts");
                return;
            }
            var nominees=Willing().Where(Fit).OrderByDescending(c=>c.Id==R("title")).ThenByDescending(Strength).Take(2).ToArray();
            int audience=Willing().Count(c=>c!=challenger&&c!=holder&&c.Position.DistanceTo(n.Capital)<26);
            OutlawOffice("Regulated exhibition ring",$"Champion #{R("title")} · {holder?.PersonalName??"vacant"} {Strength(holder)+R("practice0")} vs {challenger?.PersonalName??"vacant"} {Strength(challenger)+R("practice1")} · fatigue {R("fatigue")}/10 · audience {audience}\nConsenting adults at eighty health or higher compete on points. Each practice adds two points and two fatigue. Rest before competing at high fatigue. Exhibition results never cause physical damage.",
                "Championship rivalry",R("defences")>=2&&R("rivalry")>=3,"A booking was cancelled. Review the regulations.");
            Choice("rules","Publish exhibition rules","Adopt points-only competition, voluntary entry and fitness checks.",3,11,
                ()=>Set("rules",1),R("rules")>0?"The arena code is already in force.":null);
            Choice("book","Book a title exhibition",$"Invite {nominees.FirstOrDefault()?.PersonalName} and {nominees.LastOrDefault()?.PersonalName} for {7+era} days.",1,10,
                ()=>{Set("holder",nominees[0].Id);Set("challenger",nominees[1].Id);Set("practice0",0);Set("practice1",0);Set("due",Day+7+era);},
                R("rules")==0||R("due")>0||R("tuition")>0||nominees.Length<2||R("fatigue")>3?"Requires published rules, completed coaching and two fit, rested competitors.":null);
            foreach(int i in new[]{0,1})
                Choice("practice"+i,"Practice · "+(i==0?holder:challenger)?.PersonalName,"One surplus food gives two practice points and adds two fatigue.",0,
                    R("practice"+i)==0?11:0,()=>{Pay(Resource.Food,1);Move("practice"+i,2,6);Move("fatigue",2,10);},
                    R("due")==0||R("practice"+i)>=6||R("fatigue")>=7||!Surplus(1)?"A fit pair, food and practice space are required.":null);
            Choice("judge","Judge on points","Score fitness and practice plus up to three judging points. Draws favour the incumbent. Pay the winner two gold.",2,
                R("practice0")+R("practice1")>=4||Day>=R("due")-2?15:0,()=>{
                    int first=Strength(holder)+R("practice0")+sim.RandomInt(Day+holder!.Id,4);
                    int second=Strength(challenger)+R("practice1")+sim.RandomInt(Day+challenger!.Id,4);
                    var winner=first>=second?holder:challenger;
                    if(R("title")==winner.Id)Add("defences");
                    int low=Math.Min(holder.Id,challenger.Id),high=Math.Max(holder.Id,challenger.Id);
                    if(low==R("low")&&high==R("high"))Add("rivalry");else Set("rivalry",1);
                    Set("low",low);Set("high",high);Set("title",winner.Id);Set("fatigue",6);
                    Thank(winner);winner.Wealth+=2;
                    Outcome(true,"Exhibition points",winner.PersonalName+" holds the title after a "+first+" to "+second+" decision.","","bouts");
                },R("due")==0||audience==0||!Fit(holder)||!Fit(challenger)||R("fatigue")>4?"Requires both fit contestants, manageable fatigue and spectators.":null);
            ResetOffice("review","Review exhibition safety","Allow both contestants to withdraw.");
        }
    }
}

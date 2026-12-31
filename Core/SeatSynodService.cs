namespace Sovereign.Core;

// One voluntary undertaking at a time. Keep its original references through
// succession, changes in the shortlist and reload. Live consent is checked
// at review, never derived from a saved snapshot of a citizen's disposition.
internal static class SeatSynodService
{
    internal static void Validate(SeatState seat)
    {
        int d=seat.Read("riteDays"),a=seat.Read("riteA"),b=seat.Read("riteB");
        bool valid=d==0?a==0 && b==0:seat.Number switch
        {
            136=>d<=6 && a is >=1 and <=3 && b==0,
            137=>d<=2 && a>0 && b is >=1 and <=12,
            138 or 150=>d<=3 && a>0 && b>0,
            139 or 146 or 147 or 152 or 153 or 160 or 165=>d<=2 && a>0 && b>0 && a!=b,
            141 or 151=>d<=2 && a>0 && b>0,
            143 or 157=>d<=3 && a>0 && b>0 && a!=b,
            164=>d<=5 && a>0 && b>0 && a!=b,
            158=>d==1 && a>0 && b>0 && a!=b,
            140=>d<=5 && a is 1 or 2 && b==0,
            142=>d<=3 && a is 1 or 2 && b>0,
            144=>d<=2 && a is >=1 and <=3 && b is >=1 and <=3 && a!=b,
            145=>d<=7 && a>0 && b==0,
            148=>d<=5 && a>0,
            149=>d<=3 && a is >=1 and <=3 && b is >=1 and <=3 && a!=b,
            154=>d<=6 && a is >=1 and <=3,
            155=>d<=2 && a is >=1 and <=15 && b>0,
            156=>d<=7 && a is 1 or 2 && b>0,
            159=>d<=3 && a>0 && b>0,
            161=>d==1 && a<=1000000 && b<=1000000,
            162=>d<=5 && a>0 && b>0,
            163=>d<=6 && a is >=18 and <=30 && b>0,
            _=>false
        };
        if(!valid || d<0 || a<0 || b<0 || seat.Read("riteWins")<0 || seat.Read("riteStamp")<0 ||
            seat.Read("patient")<0 || seat.Read("armistice")<0)
            throw new InvalidDataException($"Invalid service register #{seat.Number}.");
    }

    internal static void Close(SeatState s)
    {
        s.Set("riteDays",0);s.Set("riteA",0);s.Set("riteB",0);
    }
}

public sealed partial class Simulation
{
    private static void ServiceOffer(SeatState s,SeatBoard board,string id,string name,string help,int price,int priority,
        bool eligible,string requirement,int days,int a,int b=0,Action? begin=null)
    {
        int active=s.Read("riteDays");
        string state=active>0?$"{active} daily reviews left":eligible?"ready":"requirements pending";
        board.Describe(board.Title,board.Briefing+$"\n{name} · {state} · completed {s.Read("riteWins")}");
        board.Offer(id,name,active>0?s.Log.LastOrDefault(x=>x.Subject==name)?.Text??help:help,price,active>0?"Already in progress.":eligible?null:requirement,priority,()=>
        {
            begin?.Invoke();
            s.Set("riteDays",days);s.Set("riteA",a);s.Set("riteB",b);
            return help;
        });
        if(active>0)board.Offer("stand-down","End the undertaking","Release participants immediately. Expenses and materials already committed are not returned.",0,null,0,()=>
        {
            SeatSynodService.Close(s);return name+" ended at the council’s request.";
        });
    }

    private static void ServiceMood(Citizen c,int gain)=>c.Happiness=Math.Clamp(c.Happiness+gain,0,100);
    private void ServiceResult(Nation n,string subject,string detail,bool finished,int trust=0)
    {
        SeatSynodService.Close(n.Seat);
        if(finished)n.Seat.Add("riteWins",1);
        Minute(n,subject,detail,trust);
    }

    private bool SynodPeace(Nation n,int id) => HasDiplomacy && State.Wars.TryGetValue(id,out var w) &&
        w.Ended!=null && ValidParties(n.Id,w.Declarer) && ValidParties(n.Id,w.Defender) &&
        KnowsNation(n.Id,w.Declarer) && KnowsNation(n.Id,w.Defender) && !MayFight(w.Declarer,w.Defender) &&
        !MayFight(n.Id,w.Declarer) && !MayFight(n.Id,w.Defender);
    private bool SynodCareRange(Nation n,Citizen c,int site,int era) => SynodHost(n,site) is {} clinic &&
        c.AgentMission==0 && c.Embarked==0 && c.Position.DistanceTo(clinic.Position)<=16+era*3 &&
        SameShore(clinic.Position,c.Position);

    private void SynodServiceBoard(Nation n,SeatBoard board,Citizen[] willing,int era)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        int days=V("days");
        bool Fresh(int stamp)=>stamp>0 && V("riteStamp")!=stamp;
        void Stamp(int value)=>s.Set("riteStamp",value);
        switch(s.Number)
        {
            case 136:
                ServiceOffer(s,board,"scrutiny","Submit to daily scrutiny","Meet the current reading every remaining day. Gain eight extra spiritual authority or lose seven on the first lapse.",1,86,
                    days>=2 && V("mandate")>0,"Needs a reading with two days remaining.",days,V("mandate"));
                break;
            case 137:
                var reader=willing.FirstOrDefault(c=>c.Id!=n.Leader?.Citizen);
                ServiceOffer(s,board,"recite","Commission a public recital",$"{reader?.PersonalName} reads the newest volume under protection for two days. Completion extends conservation by {3+era} days and eases decay.",2,85,
                    reader!=null && V("copies")>0 && days>=2 && Fresh(V("cursor")),"Rebind at least two days ahead, then invite a reader for a new copy.",2,reader?.Id??0,V("copies"),()=>Stamp(V("cursor")));
                break;
            case 138:
                var patient=Competitor(n,V("patient"));
                int clinic=patient==null?0:Enumerable.Range(0,V("hosts")).Select(i=>V("host"+i)).FirstOrDefault(site=>SynodCareRange(n,patient,site,era));
                ServiceOffer(s,board,"aftercare","Arrange bedside care",$"Spend one kit now. {patient?.PersonalName} recovers up to {3+era} health per day for three days within reach of hospice #{clinic}.",1,
                    patient?.Health<80?95:72,clinic>0 && patient?.Health<100 && V("kits")>0,"Treat a wound first. Keep the patient in range and supply another kit.",3,patient?.Id??0,clinic,()=>{s.Add("kits",-1);s.Set("patient",0);});
                break;
            case 139:
                var apprentice=willing.FirstOrDefault(c=>c.Id!=V("abbot"));
                ServiceOffer(s,board,"novitiate","Teach a second gardener",$"Commit two surplus days. Keep {apprentice?.PersonalName} and the abbot cultivating for two days. A successful apprenticeship earns {2+era} service days.",2,V("service")<3?88:0,
                    apprentice!=null && V("abbot")>0 && V("discipline")==1 && V("stores")>=2,"Requires the gardens, two volunteers and two surplus days.",2,V("abbot"),apprentice?.Id??0,()=>s.Add("stores",-2));
                break;
            case 140:
                ServiceOffer(s,board,"second-sign","Prepare for the other danger","Keep a second contingency until the review. Gain three trust and record an additional danger averted only if the uncovered risk occurs. An unused contingency costs one trust.",3,
                    V("hedge")==1?n.Ministry.Approval<55?89:0:n.MealCoverage<.95f?89:0,
                    days>0 && V("hedge")!=0,"Choose a primary contingency first.",days,3-V("hedge"));
                break;
            case 141:
                var station=SynodHost(n,V("station"));
                var guide=station==null?null:willing.FirstOrDefault(c=>c.Position.DistanceTo(station.Position)<=20+era*3);
                ServiceOffer(s,board,"farewell","Escort departing pilgrims",$"{guide?.PersonalName} offers two days of hospitality near the guesthouse. Clear one strain, or two with an operating destination.",2,87,
                    guide!=null && V("division")>0 && V("pilgrims")>0 && Fresh(V("quarter")),"Hold a gathering and invite a nearby volunteer before resting.",2,V("station"),guide?.Id??0,()=>Stamp(V("quarter")));
                break;
            case 142:
                var moderator=willing.MinBy(c=>c.Happiness);
                ServiceOffer(s,board,"minority","Seat the minority report",$"Keep {moderator?.PersonalName} and the current reform for three days, with no new proposal. Remove three division and restore {3+era} happiness to the moderator.",2,91,
                    moderator!=null && V("rule")>0 && V("division")>0 && V("proposal")==0 && Fresh(V("reforms")),"Needs a disputed reform and a willing moderator. Once per reform.",3,V("rule"),moderator?.Id??0,()=>Stamp(V("reforms")));
                break;
            case 143:
                var witness=willing.FirstOrDefault(c=>c.Id!=V("nominee") && c.Id!=n.Leader?.Citizen);
                ServiceOffer(s,board,"attest","Entrust the seal",$"{witness?.PersonalName} attends the confirmed heir for three days. Gain {3+era} authority for continuity, twice that for an actual recognised accession during the vigil.",2,87,
                    V("confirmed")==1 && V("nominee")>0 && witness!=null && Fresh(V("witnessed")),"Seal a nomination and secure a distinct witness.",3,V("nominee"),witness?.Id??0,()=>Stamp(V("witnessed")));
                break;
            case 144:
                int[] shares=[V("shrine0"),V("shrine1"),V("shrine2")];
                int source=Array.IndexOf(shares,shares.Max()),target=Array.IndexOf(shares,shares.Min());
                string[] names=["Hearth","Tide","Lantern"];
                ServiceOffer(s,board,"tithe","Negotiate a shared tithe",$"After two days, shift one grant from {names[source]} to {names[target]} if their gap persists. Keep political authority.",1,shares.Max()-shares.Min()>1?80:0,
                    shares[source]>shares[target],"Unequal endowments required.",2,source+1,target+1);
                break;
            case 145:
                var hall=SitesForTemple(n);
                ServiceOffer(s,board,"shelter-crew","Shelter the work crew",$"Use two local wood for shade at the capital hall. Working days build no new strain for {3+era} days. Closing the rota or losing the hall ends the shelter.",2,86,
                    hall!=null && V("rota")>0 && V("division")<6 && CanPayNearby(n.Id,new(){[Resource.Wood]=2},n.Capital),
                    "Requires the active rota, rested crew, hall and two local wood.",3+era,hall?.Id??0,begin:()=>SpendNear(n.Id,Resource.Wood,2,n.Capital));
                break;
            case 146:
                int first=V("elector0"),second=V("elector1");
                ServiceOffer(s,board,"disputation","Hold an open disputation","Two senior electors debate for two days before any ballot. If both stay, improve the common terms by ten without spending authority and end one deadlock.",2,V("division")>0?99:0,
                    V("electors")>=2 && V("elected")==0 && V("accord")<=20 && SynodVolunteer(n,first)!=null && SynodVolunteer(n,second)!=null,
                    "Requires two willing electors and room to negotiate.",2,first,second);
                break;
            case 147:
                ServiceOffer(s,board,"translation","Commission a common text","Retain both volunteers and the invitation through the final exchange. Each partner gains two additional trust. Withdrawal ends publication immediately.",3,93,
                    days>0 && V("envoy")>0 && V("guest")>0,"Start a consenting international mission.",days,V("envoy"),V("guest"));
                break;
            case 148:
                var companion=willing.FirstOrDefault(c=>c.Id!=V("novice"));
                ServiceOffer(s,board,"companion","Invite a companion",$"{companion?.PersonalName} shares the remaining observance. Both may withdraw. A kept pledge gives the companion {4+era} happiness and the community two trust.",1,89,
                    days>0 && companion!=null,"Begin an observance and find a second volunteer.",days,companion?.Id??0,V("kept"));
                break;
            case 149:
                int chair=V("chair");
                int next=Enumerable.Range(0,V("orders")).Where(i=>i+1!=chair && SynodVolunteer(n,V("prior"+i))!=null)
                    .OrderBy(i=>V("duties"+i)).Select(i=>i+1).FirstOrDefault();
                string[] orders=["none","Gardeners","Readers","Healers"];
                ServiceOffer(s,board,"exchange","Exchange priors",$"Keep the current chair for three days. Then the {orders[next]} take the chair by consent, gain {2+era} duty days and ease three division.",2,
                    V("run")>=2?84:0,chair>0 && next>0 && days==0,"Requires two orders outside joint service.",3,chair,next);
                break;
            case 150:
                int war=V("armistice");
                ServiceOffer(s,board,"guarantee","Monitor an armistice","Spend one standing. Stay neutral while both former belligerents keep peace for three days. Regain two standing and improve both nations’ trust in the mediator.",2,95,
                    V("standing")>0 && SynodVolunteer(n,V("observer"))!=null && SynodPeace(n,war) && Fresh(war),"Broker peace between known parties and retain a neutral observer.",3,
                    war,V("observer"),()=>{Stamp(war);s.Add("standing",-1);});
                break;
        }
    }
}

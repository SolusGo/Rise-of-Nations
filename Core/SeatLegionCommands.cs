using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class MilitaryCouncil
    {
        private void Archers()
        {
            var archer=Member(R("marksman"));
            int school=R("school"),practice=R("practice");
            Show("Brotherhood range",$"School {school}/3 · {archer?.PersonalName??"No archer"} · practice {practice}/5 · score {R("score")}/100 · qualifications {R("qualified")}\nA trial needs a rested archer on hold near the capital, 45 happiness and three arrows. Rank, training and fatigue affect scores. Inactivity adds strain after five days.",
                "Longbow laureate",R("distance")==2 && R("score")>=80,"The range has lost its audience. Reopen coaching or hold a trial.");
            Offer("school","Accredit an archery school","Add one professional instructor and six points per level to trial scores. Starts a new trial period.",5,school==0?12:archer!=null?5:0,
                ()=>{Move("school",1,3);Set("lastTrial",Day);},school>=3?"Staff complete.":null);
            foreach(var c in Sample().Where(c=>c.Unit==UnitKind.Archer && Quiet(c)).Take(6))
                Offer("enter-"+c.Id,"Enter · "+c.PersonalName,"Choose this competitor. Changing archers loses accumulated practice.",0,archer==null?10:0,
                    ()=>{Set("marksman",c.Id);Set("practice",0);},school==0 || archer?.Id==c.Id?"Open a school and choose another archer.":null);
            Offer("coach","Fund individual coaching",$"Add {1+era/2} practice up to five. Clear four strain. Coaching consumes one arrow and adds two fatigue.",2,practice<3?9:0,
                ()=>{Move("practice",1+era/2,5);Move("strain",-4);archer!.ShotsUsed++;archer.Fatigue=Math.Min(100,archer.Fatigue+2);},
                archer==null || !Quiet(archer) || Arrows(archer)<4 || practice>=5?"Requires a qualifying archer, practice space and four arrows.":null);
            foreach(int distance in new[]{1,2})
            {
                int score=archer==null?0:Math.Clamp(46+school*6+practice*7+era*2+(int)sim.Rank(archer)*5-(int)archer.Fatigue/3-10*(distance-1),0,100);
                int threshold=distance==1?60:75;
                Offer("trial"+distance,distance==1?"Run the short trial":"Run the long trial",$"Score {score}/{threshold} required. Spend three arrows and gain {distance*2} experience on passing. Clear five strain.",1,
                    score>=threshold?7+distance:0,()=>{
                        archer!.ShotsUsed+=3;archer.Fatigue=Math.Min(100,archer.Fatigue+4);Set("score",score);Set("distance",distance);
                        Set("lastTrial",Day);Set("practice",0);Move("strain",-5);
                        if(score>=threshold){Add("qualified");sim.AddExperience(archer,2*distance);}else Trust(-2);
                    },archer==null || !Quiet(archer) || Arrows(archer)<3 || archer.Fatigue>=65?"Enter a rested and supplied archer.":null);
            }
            Offer("festival","Hold a civilian exhibition","Restart the competition calendar and clear six strain without awarding military experience.",3,R("strain")>=6?14:0,
                ()=>{Set("lastTrial",Day);Move("strain",-6);},R("strain")==0?"No loss of interest.":null);
        }
        private void Frontier()
        {
            int sector=R("sector");
            Show("Border relief schedule",$"{Compass[sector]} sector · {Force()?.Name??"no company"} · days on station {R("days")} · reliefs {R("reliefs")} · scouts {R("watch")} days\nPlace a majority of a veteran company 24 or more tiles from the capital in the chosen sector. Three service days or a seasoned member qualifies. Relieve after two days. Fatigue rises after four.",
                "The line holds",R("reliefs")>=3 && R("strain")<=2,"The frontier is uncovered or exhausted. Stand down or send relief.");
            foreach(int i in new[]{1,2,3,4})
            {
                bool covered=Companies().Any(c=>Seasoned(c) && OnWatch(c,i));
                Offer("sector"+i,"Mark the "+Compass[i]+" frontier","Allow two days for deployment. Choose an existing company separately. Orders remain unchanged.",0,
                    sector==0 && covered?(Threatened(i)?15:10):0,()=>{Set("sector",i);Set("watch",R("survey")>0?4:2);Set("days",0);Set("corps",0);},
                    sector==i || R("days")>0?"Stand down before changing an active sector.":null);
            }
            foreach(var company in Companies().Where(Seasoned).Take(10))
                Offer("post-"+company.Id,"Post · "+company.Name,"Assign oversight to this experienced company. Move it using ordinary orders.",0,
                    OnWatch(company,sector)?10:0,()=>Set("corps",company.Id),sector==0 || Force()!=null?"Choose an unstaffed sector.":null);
            var relief=sector>0?Companies().FirstOrDefault(c=>c.Id!=R("corps") && Seasoned(c) && OnWatch(c,sector)):null;
            bool urgent=Threatened(sector)&&R("survey")>0;
            Offer("rotation","Relieve the border company",$"Transfer duty to {relief?.Name??"another veteran company"} already in position. Clear {5+era} strain and restore trust.",4,14,
                ()=>{Set("corps",relief!.Id);Set("days",0);Add("reliefs");Move("strain",-5-era);Trust(3);},
                relief==null || R("days")<(urgent?1:2)?$"Needs {(urgent?1:2)} duty days and a relief company in position.":null);
            Offer("withdraw","Suspend the border watch","Remove the sector obligation and six strain. Lose four legitimacy.",0,R("strain")>=6?12:0,
                ()=>{Set("sector",0);Set("corps",0);Set("days",0);Move("strain",-6);Leg(-4);},sector==0?"No active watch.":null);
        }
        private int Zone(Settlement? t)
        {
            if(t==null)return 0;
            int walls=0;bool gate=false,tower=false,barracks=false;
            foreach(var b in sim.ReviewSites(n.Id))
            {
                if(b.Nation!=n.Id || !sim.SiteOpen(b) || b.Health<sim.MaxStructureHealth(b)*.65f ||
                    b.Position.DistanceTo(t.Center)>20+era*3)continue;
                if(b.Kind==B.Wall)walls++;
                else if(b.Kind==B.Gate)gate=true;
                else if(b.Kind==B.Watchtower)tower=true;
                else if(b.Kind==B.Barracks && sim.SiteOperational(b))barracks=true;
                if(walls>=2 && gate && tower && barracks)break;
            }
            bool defended=sim._people.Around(t.Center,16).Any(c=>Ready(c) && c.Position.DistanceTo(t.Center)<=16);
            return (walls>=2?1:0)+(gate?1:0)+(tower?1:0)+(barracks?1:0)+(defended?1:0);
        }
        private void Fortress()
        {
            Show("Integrated defence zone",$"{Town()?.Name??"No zone"} · readiness {R("readiness")}/5 · inspection cover {R("engineers")} days · integrated days {R("ready")}\nOne point each for two walls, a gate, a tower and staffed barracks within {20+3*era} tiles at 65% health, plus a supplied defender within 16. Four points certify the zone.",
                "Defence in depth",R("ready")>=8 && R("readiness")==5,"The defensive zone is fragmented. Repair structures or request an inspection.");
            foreach(var t in sim.VotingTowns(n))
                Offer("zone-"+t.Id,"Designate · "+t.Name,"Replace the existing zone and reassess today’s fortifications.",0,Town()==null?7:0,
                    ()=>{Set("district",t.Id);Set("readiness",Zone(t));},t.Id==R("district")?"Already selected.":null);
            Offer("inspect","Commission a wall inspection",$"Allow {4+era} repair days without loss of confidence. Clear six strain.",4,R("strain")>=5?12:0,
                ()=>{Set("engineers",4+era);Move("strain",-6);},R("engineers")>0?"Inspection ongoing.":null);
            foreach(int mode in new[]{1,2})
                Offer("zonePlan"+mode,mode==1?"Interlock towers":"Prioritise repairs",mode==1?"Tower damage +3% per readiness, repairs −5%.":"Repairs +3% per readiness, training −4%.",0,
                    mode==1 && R("readiness")>=4 || mode==2 && R("readiness")<4?8:0,()=>Set("focus",mode),R("focus")==mode || Town()==null?"Choose a zone and a new priority.":null);
        }
        private void Vows()
        {
            Show("Book of company vows",$"{Force()?.Name??"No chapter company"} · charter {R("chapter")} days · vow {R("vow")} · service {R("progress")}/3 · honours {R("honours")}\nA supplied majority must fulfil the vow on three days. Each success trains up to twelve participants. A missed duty day adds two strain.",
                "A company of honour",R("honours")>=4,"The company faces censure. Seek absolution or fulfil the vow.");
            Offer("chapter","Train a chapter",$"Open a company chapter for {6+era} days. The next oath can be sworn at any time during this term.",5,R("chapter")==0?9:0,
                ()=>Set("chapter",6+era),R("chapter")>0?"Chapter open.":null);
            foreach(var c in Companies().Take(8))
                Offer("bind-"+c.Id,"Invite · "+c.Name,"Select this company by consent of a supplied majority. Existing field orders continue.",0,Force()==null?9:0,
                    ()=>Set("corps",c.Id),R("vow")>0 || !Majority(c,_=>true) || c.Id==R("corps")?"Needs a willing unbound company.":null);
            foreach(int duty in new[]{1,2,3})
            {
                string dutyText=duty==1?"Defend within 22 tiles of the capital.":duty==2?"Keep wear under 40, hunger below 10 and two days of field rations where used.":"Operate at least 30 tiles from the capital.";
                Offer("vow"+duty,duty==1?"Oath of the hearth":duty==2?"Oath of stewardship":"Oath of the road",dutyText+" Six-day deadline.",2,
                    duty==2 && (R("duties")&2)==0 && R("duties")>0 && Majority(Force(),c=>c.EquipmentWear<40&&c.Hunger<10&&
                        (!sim.HasLocalInventories||sim.FieldDays(c)>=2))?12:duty==1 && SuppliedAt(Force(),n.Capital,22)?11:duty==3 && Majority(Force(),c=>c.Position.DistanceTo(n.Capital)>=30)?10:6,
                    ()=>{Set("vow",duty);Set("progress",0);Set("deadline",Day+6);},Force()==null || R("chapter")==0 || R("vow")>0?"An open chapter and unbound company are required.":null);
            }
            Offer("absolve","Release the company oath","End the vow, surrender three legitimacy and clear seven strain.",0,R("strain")>=6?15:0,
                ()=>{Set("vow",0);Set("progress",0);Move("strain",-7);Leg(-3);},R("vow")==0 && R("strain")==0?"No outstanding obligation.":null);
        }
        private void Mercenaries()
        {
            var patron=Person("client");var unit=Force();
            int price=R("price");
            var applicant=sim.Trials(n).Where(Patron).MaxBy(c=>c.Wealth);
            Show("Mercenary bonds",$"{patron?.PersonalName??"No patron"} · {unit?.Name??"no company"} · fee {price} · guard days {R("served")}/{R("target")} · days left {R("term")} · paid {R("fees")}\nKeep a supplied majority within {15+era} tiles of the patron. The fee comes from actual personal wealth with one gold protected. A patron who enlists or leaves ends the bargain.",
                "Reliable retainers",R("contracts")>=3,"Unpaid or missed service has damaged the company’s reputation. Settle claims.");
            Offer("broker","Open contract negotiations",$"Invite {applicant?.PersonalName??"a private patron"}. The regular two-day rate is two gold. A longer contract pays four.",R("licence")==1?1:4,
                unit!=null && applicant?.Wealth>=3 && (patron==null||!Patron(patron)||patron.Wealth<price+1&&applicant!=patron)?7:0,
                ()=>{Set("client",applicant!.Id);Set("price",2);Set("target",2);Set("premium",0);Set("licence",0);},R("term")>0 || applicant==null?"Finish active duty and find a willing patron.":null);
            foreach(var company in Companies().Take(8))
                Offer("detail-"+company.Id,"Offer · "+company.Name,"Select an available guard company with a supplied majority.",0,unit==null?8:0,
                    ()=>{Set("corps",company.Id);if(R("premium")>0){Set("price",2);Set("target",2);Set("premium",0);}},
                    R("term")>0 || company==unit || !Majority(company,_=>true)?"Requires an available, willing majority.":null);
            Offer("bargain","Negotiate a longer commission","Ask for four gold for four guard days. Needs a patron with five gold.",0,patron?.Wealth>=5?9:0,
                ()=>{Set("price",4);Set("target",4);},patron==null || !Patron(patron) || price>=4 || patron.Wealth<5 || R("term")>0?"Terms unavailable.":null);
            Offer("sign","Sign the guard contract","Take duty immediately. Allow two extra days for deployment. Default incurs six strain.",0,patron!=null && SuppliedAt(unit,patron.Position,15+era)?8:0,
                ()=>{Set("term",R("target")+2);Set("served",0);},R("term")>0 || unit==null || patron==null || !Patron(patron) || patron.Wealth<price+1 || !Majority(unit,_=>true)?"Requires a funded patron and available company.":
                R("premium")>0&&(!Seasoned(unit)||Member(unit.Commander) is not {} lead||!Ready(lead))?"Restore senior command or return to standard terms.":null);
            Offer("settle","Settle mercenary claims","Restore standing by clearing six strain.",3,14,()=>Move("strain",-6),R("strain")==0?"No dispute.":null);
        }
        private void Guard()
        {
            var ward=Person("ward");
            Show("Household protection detail",$"Ward {ward?.PersonalName??"none"} · guard {Force()?.Name??"none"} · days left {R("detail")} · elite drill {R("elite")}/5 · covered days {R("coverage")}\nMaintain a supplied majority around the ward. At five drill the serving commander gains one experience per day within 18 tiles. Missing two days loses four drill.",
                "Never out of sight",R("coverage")>=10 && R("elite")==5,"The ward is exposed. Widen the screen or reassign the guard.");
            foreach(int id in new[]{n.Leader?.Citizen??0,n.Ministry.Deputy}.Distinct())
                if(World.Citizens.TryGetValue(id,out var dignitary) && CanServe(dignitary,n.Id))
                    Offer("ward-"+id,"Protect · "+dignitary.PersonalName,"Change the protected figure. Training resets for a new appointment.",0,
                        ward==null || ward.Id!=n.Leader?.Citizen && ward.Id!=n.Ministry.Deputy?10:0,
                        ()=>{Set("ward",id);Set("elite",0);},id==ward?.Id?"Already protected.":null);
            foreach(var company in Companies().Take(8))
                Offer("guard-"+company.Id,"Select · "+company.Name,"Require a willing majority other than the protected figure. Drill resets.",0,
                    Force()==null?9:0,()=>{Set("corps",company.Id);Set("elite",0);},R("corps")==company.Id || !Majority(company,c=>c.Id!=ward?.Id)?"No eligible change.":null);
            Offer("detail","Open a household guard detail",$"Fund {8+era} days of coverage. Select a household member and company before the first review.",5,ward!=null && Force()!=null?8:0,
                ()=>{Set("detail",8+era);Set("screen",1);Set("decorated",0);},R("detail")>0?"Detail active.":null);
            Offer("screen","Change escort spacing",R("screen")==1?"Wide screen · 18 tiles, one drill daily.":"Close detail · eight tiles, two drill daily.",0,R("strain")>0 && R("screen")==1?10:0,
                ()=>Set("screen",R("screen")==1?2:1),R("detail")==0?"No detail.":null);
            Offer("replace","Replace household officers","End the detail and clear seven strain at a cost of four legitimacy.",0,R("strain")>=6?14:0,
                ()=>{Set("corps",0);Set("detail",0);Set("elite",0);Move("strain",-7);Leg(-4);},R("strain")==0?"No lapse.":null);
        }
    }
}

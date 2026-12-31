namespace Sovereign.Core;

public sealed partial class Simulation
{
    private bool FaithFallback(Nation n,Building site) => site.Nation==n.Id &&
        site.Kind is BuildingKind.TownHall or BuildingKind.MeetingHouse or BuildingKind.School &&
        InstitutionSite(n,site.Id)!=null && site.Health>=MaxStructureHealth(site)*.75f &&
        !State.Weather.Values.Any(x=>x.Site==site.Id && x.WarnedDay<=Day && x.Ends>Day);

    private void FaithServiceBoard(Nation n,SeatBoard board,Func<List<Citizen>> residents,int era)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        IEnumerable<Citizen> Willing()=>residents().Where(SynodWilling);
        bool Fresh(int stamp)=>stamp>0 && stamp!=V("riteStamp");
        void Stamp(int value)=>s.Set("riteStamp",value);
        switch(s.Number)
        {
            case 151:
                var donor=Willing().Where(c=>c.Wealth>=12 && c.Id!=V("sponsor")).MaxBy(c=>c.Wealth);
                ServiceOffer(s,board,"guild","Endow a masons’ guild",$"{donor?.PersonalName} offers two personal gold after two days of funded stonework. Earn two fund and {2+era} extra work, doubled if the commission has passed to a successor.",2,
                    V("fund")<=4?15:0,donor!=null && V("fund")>=2 && V("stone")>=2 && V("work")+2+era<36 && InstitutionSite(n,V("site"))!=null,
                    "Requires a second patron with twelve gold and two funded stones at the unfinished works.",2,V("site"),donor?.Id??0);
                break;
            case 152:
                var student=Willing().FirstOrDefault(c=>c.Id!=V("guide"));
                ServiceOffer(s,board,"apologue","Pass on a teaching",$"Spend one insight. Keep {student?.PersonalName} and the last guide available for two days outside retreat. Each gains {3+era} happiness. Study wins scholarly support, service builds trust.",1,
                    V("insights")==1?13:0,V("end")==0 && V("insights")>0 && V("tradition")!=0 && student!=null && SynodVolunteer(n,V("guide"))!=null,
                    "Needs a school, spare insight, willing guide and pupil outside retreat.",2,V("guide"),student?.Id??0,()=>s.Add("insights",-1));
                break;
            case 153:
                ServiceOffer(s,board,"joint-circuit","Take both seats on circuit","Spend two days of joint assent hearing constituents. Both members must stay and retain 120 combined happiness. Gain four support from each distinct interest and remove a division.",2,15,
                    V("accord")>0 && V("term")>2 && Fresh(V("joint")),"Needs a new compact with three or more sitting days left.",2,V("senior"),V("delegate"),()=>Stamp(V("joint")));
                break;
            case 154:
                ServiceOffer(s,board,"falsify","Submit a public test","Spend two authority to publish the test in advance. A verified claim restores five authority. A failed claim still loses trust but incurs only one new doubt.",1,
                    V("claim")==2 || n.MealCoverage<.98f?10:0,V("due")>Day && V("due")<=Day+6 && V("claim")>0 && s.Legitimacy>=2 && Fresh(V("due")),
                    "Requires a current forecast and two authority.",V("due")-Day,V("claim"),V("verified"),()=>{Stamp(V("due"));s.Legitimacy-=2;});
                break;
            case 155:
                int mask=V("invited");
                ServiceOffer(s,board,"round-table","Visit each signatory","Keep the same representatives available for two days after a mixed accord, with no new session. Each gains three happiness. Resolve a walkout and earn one trust per community.",2,13,
                    V("meeting")==0 && (mask&(mask-1))!=0 && V("consent")==mask && Fresh(V("sealedCouncil")),
                    "First ratify a new agreement between multiple communities.",2,mask,V("sealedCouncil"),()=>Stamp(V("sealedCouncil")));
                break;
            case 156:
                var beneficiary=residents().MinBy(c=>c.Wealth);
                ServiceOffer(s,board,"bond","Back the oath with a bond",$"Set aside four treasury gold for {beneficiary?.PersonalName}, the poorest candidate. On fulfilment they receive the bond. Breach or release spends the bond on administration instead.",4,
                    beneficiary?.Wealth<8?13:0,V("oath")!=0 && V("renewal")>Day && V("renewal")<=Day+7 && beneficiary!=null && Fresh(V("renewal")),
                    "Requires a current oath, a resident and an unpledged bond.",V("renewal")-Day,V("oath"),beneficiary?.Id??0,()=>Stamp(V("renewal")));
                break;
            case 157:
                var safe=V("vault")>0?ReviewSites(n.Id).FirstOrDefault(x=>x.Id!=V("vault") && FaithFallback(n,x)):null;
                ServiceOffer(s,board,"evacuation","Agree emergency custody",$"Reserve site #{safe?.Id} for three days. If the original site is lost or the collection endangered, transfer immediately while the refuge remains safe. An uneventful watch supplies two guard days.",3,
                    V("guard")<=2?14:0,safe!=null && V("atRisk")==0 && InstitutionSite(n,V("vault"))!=null,
                    "Needs an active vault and a second healthy, unthreatened hall, school or meeting house.",3,V("vault"),safe?.Id??0);
                break;
            case 158:
                var helper=Willing().Where(c=>c.Id!=V("cook")).MinBy(c=>c.Hunger);
                int hungry=residents().Count(c=>c.Hunger>2 && c.Id!=V("cook") && c!=helper);
                ServiceOffer(s,board,"second-table","Open a second table",$"{helper?.PersonalName} offers one extra serving tomorrow after the cook serves a different guest. Each serving must clear the local reserve check.",1,
                    hungry>=2?15:0,V("shift")>0 && V("cook")>0 && helper!=null && hungry>=2,
                    "Schedule a cook and find a second volunteer and two hungry guests.",1,V("cook"),helper?.Id??0);
                break;
            case 159:
                var stop=MissionStop(n,V("lastTown"));
                var liaison=stop==null?null:Willing().FirstOrDefault(c=>c.Id!=n.Leader?.Citizen && c.Position.DistanceTo(stop.Center)<=30);
                ServiceOffer(s,board,"liaison","Leave a local liaison",$"Spend one pack. {liaison?.PersonalName} stays in touch near {stop?.Name} for three days, even during the next journey. Earn {3+era} town loyalty.",2,
                    stop?.Loyalty<95?13:0,liaison!=null && V("packs")>0 && Fresh(V("visits")),
                    "Complete a new visit and retain a pack and a willing local resident.",3,V("lastTown"),liaison?.Id??0,()=>{Stamp(V("visits"));s.Add("packs",-1);});
                break;
            case 160:
                var critic=Willing().Where(c=>c.Id!=V("figure")).MinBy(c=>c.Happiness);
                int rating=(n.Ministry.Current?.Standing??0)+n.Ministry.Approval;
                ServiceOffer(s,board,"audience","Face an open audience",$"Stake five support. Keep {critic?.PersonalName} and the same leader for two days. Combined standing and approval of 105 or more earns {10+era} support and relieves fatigue. A poor showing costs two trust.",2,
                    rating>=105 && V("fatigue")>0?15:0,critic!=null && V("figure")>0 && V("figure")==n.Leader?.Citizen && V("following")>=5 && V("crisis")==0,
                    "Needs a leader with five support and an independent listener.",2,V("figure"),critic?.Id??0,()=>s.Add("following",-5));
                break;
            case 161:
                ServiceOffer(s,board,"outpost","Detach a neighbourhood kit","Send one kit to an outpost before tomorrow’s test. A genuine emergency receives two extra relief days and avoids panic even if central stores fall short. A false alarm wastes the kit.",1,
                    V("kits")!=2 && n.MealCoverage<.9f?18:0,V("kits")>0 && V("deadline")==Day+1 && Fresh(V("deadline")),
                    "Requires a kit and a prediction due tomorrow.",1,V("drills"),V("falseAlarms"),()=>{Stamp(V("deadline"));s.Add("kits",-1);});
                break;
            case 162:
                var astronomer=Willing().FirstOrDefault();
                ServiceOffer(s,board,"vigil","Keep a night vigil",$"{astronomer?.PersonalName} observes until the booked date. Gain two days of seasonal morale and recover one chart. The festival still needs its own gathering.",2,
                    V("charts")<2?14:0,V("festival")>Day && V("festival")<=Day+5 && astronomer!=null && Fresh(V("festival")),
                    "Book a future alignment and invite a willing observer.",V("festival")-Day,V("festival"),astronomer?.Id??0,()=>Stamp(V("festival")));
                break;
            case 163:
                int radius=V("reserve");
                var watcher=radius>0?Willing().FirstOrDefault(c=>c.Position.DistanceTo(n.Capital)<=radius):null;
                ServiceOffer(s,board,"count","Conduct a seasonal count",$"{watcher?.PersonalName} watches the sanctuary until the season turns. A complete count earns two trust, or four with visible wildlife. Lifting protection ends the count.",2,
                    V("harm")==0?10:0,watcher!=null && V("stewardship")!=0 && Fresh(Day+DaysToNextSeason),
                    "Needs a tended sanctuary and volunteer within it. One census per season.",DaysToNextSeason,radius,watcher?.Id??0,()=>Stamp(Day+DaysToNextSeason));
                break;
            case 164:
                var keeper=SynodVolunteer(n,V("caretaker"));
                ServiceOffer(s,board,"genealogy","Enter the family chronicle",$"{keeper?.PersonalName} compiles family evidence over {5-era} daily {(era==4?"review":"reviews")}. The first 32 records honour the attendant in national history. A family connection adds trust.",3,13,
                    V("observances")>0 && keeper!=null && Fresh(V("record")),
                    "Appoint a willing attendant for a memorial and complete a visit.",5-era,V("record"),V("caretaker"),()=>Stamp(V("record")));
                break;
            case 165:
                ServiceOffer(s,board,"outreach","Sponsor a joint outreach","Commit one extra fund. Keep the co-chairs together for two service days. A clinic treats an injured civilian. A library wins scholarly support. Both reduce disputes.",2,
                    V("fund")>=5?12:0,V("institution")!=0 && V("fund")>=3 && V("a")!=0 && V("b")!=0,
                    "Needs an active shared institution with three funded days.",2,V("a"),V("b"),()=>s.Add("fund",-1));
                break;
        }
    }
}

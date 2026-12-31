namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void ReviewResidentialTiers(Nation n)
    {
        var s=n.Seat;
        int stored=s.Read("towers"),kept=0;
        for(int i=0;i<stored;i++)
        {
            int id=s.Read("tier"+i);
            // Older saves recorded only a total. Never assign a historic tier
            // to a guessed house or discard it on the first dawn after load.
            if(id>0 && (!State.Buildings.TryGetValue(id,out var site) || site.Health<=0 || site.Nation!=n.Id ||
                site.Kind!=BuildingKind.House || SettlementOf(site)?.Capital!=true))continue;
            if(i!=kept)s.Set("tier"+kept,id);
            kept++;
        }
        if(kept==stored)return;
        for(int i=kept;i<stored;i++)s.Accounts.Remove("tier"+i);
        s.Set("towers",kept);
        Minute(n,"Housing register",$"{stored-kept} residential tiers were lost. Replacement projects are available.");
        Policy(n.Id).UpdateLegislation(s);
    }

    private void Metropolis(Nation n,SeatBoard b)
    {
        var s=n.Seat;
        int towers=s.Read("towers"),works=s.Read("works"),college=s.Read("college"),pressure=s.Read("pressure");
        int beds=2+CurrentAge(n.Id)/4;
        var house=ReviewSites(n.Id).Where(h=>h.Nation==n.Id && h.Kind==BuildingKind.House && h.Health>0 &&
            h.Complete && h.Design is not {Paused:true} and not {Protected:true} && h.Improvement==null &&
            SettlementOf(h) is {Capital:true} city && Occupant(city)==null).MinBy(h=>Capacity(h));
        int visiting=0;
        foreach(var t in State.Settlements.Values)if(t.OccupyingNation==n.Id && t.Nation!=n.Id)visiting++;
        b.Describe("The vertical capital",$"One permanent founding right. Occupied towns remain under military administration ({visiting}). Ports and field works remain available.\n" +
            $"Residential tiers {towers}/5   ·   Transit lines {works}/5   ·   Colleges {college}/4   ·   Pressure {pressure}\n" +
            "Each tier adds one pressure per day. Transit removes one. Pressure reduces happiness by up to ten points.\n"+
            $"House register · {string.Join(", ",Enumerable.Range(0,towers).Select(i=>s.Read("tier"+i)>0?"#"+s.Read("tier"+i):"historic tier"))}   ·   Public lectures {s.Read("lectures")}");
        b.Offer("build","Build another storey",$"Add {beds} beds to the smallest open capital house {(house==null?"":"#"+house.Id)}. Gain 4% housebuilding until the house is lost.",10+towers*3,
            house==null?"Complete an unprotected house in a free capital and finish other work.":towers>=5?"Maximum density reached.":null,towers<=works?8:1,()=>{
                house!.HousingCapacity=(house.HousingCapacity??Rules.Buildings[house.Kind].Housing)+beds;
                s.Set("tier"+towers,house.Id);
                s.Add("towers",1);
                return $"House {house.Id} extended by {beds} beds.";
            });
        b.Offer("transit","Lay a transit line","Remove one pressure per day and improve long-distance trade by 4%.",12+works*2,
            works>=5?"Network complete.":null,towers>works?12:3,()=>{s.Add("works",1);return "Transit opened.";});
        b.Offer("campus","Charter a specialist college","Convert one serviced block into research space. +3% research and 2 pressure.",15,
            college>=works || college>=4?"Needs an unused transit line and fewer than four colleges.":null,6,
            ()=>{s.Add("college",1);s.Set("pressure",Math.Min(30,pressure+2));return "Specialist training opened.";});
        b.Offer("street","Declare a pedestrian day","Relieve up to six pressure. Forego other development today.",0,
            pressure<=0?"No congestion.":null,pressure>4 || pressure>=3 && towers>=5?15:0,()=>{s.Set("pressure",Math.Max(0,pressure-6));return "Streets cleared.";});
        if(college>0)
        {
            var tutor=Trials(n).Where(c=>c.Id!=s.Read("lastTutor") && ScienceWilling(c))
                .OrderByDescending(c=>c.Experience).ThenBy(c=>c.Id).FirstOrDefault();
            b.Offer("lecture","Hold a public lecture",$"Pay {tutor?.PersonalName??"an adult lecturer"} three gold at a working college. Gain four trust and four experience. Add two pressure. Alternate lecturers.",3,
                tutor==null || pressure>4 || works<college || house==null?"Needs an available lecturer, housing, transit and at most four pressure.":
                s.Read("lectureDay")>0 && Day-s.Read("lectureDay")<4?"Allow four days between lectures.":null,
                s.Read("lectures")<4 && towers>=3?10:0,()=>{
                    tutor!.Wealth+=Policy(n.Id).ActionGold("lecture",3);AddExperience(tutor,4);
                    s.Set("lastTutor",tutor.Id);s.Set("lectureDay",Day);s.Add("lectures",1);
                    s.Trust=Math.Min(100,s.Trust+4);s.Add("pressure",2);
                    return $"{tutor.PersonalName} gave a lecture at the capital. Two pressure added.";
                });
        }
        if(pressure>=6)b.Warn("Gridlock. Suspend works for a pedestrian day or expand transit.");
        b.Badge("A city above the clouds",towers==5 && college>=3 && pressure<3);
    }

    private void Restaurant(Nation n,SeatBoard b)=>new DiningRoom(this,n,b).Present();
}

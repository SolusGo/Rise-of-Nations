using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void FantasyBoard(Nation n,SeatBoard b)=>FantasyOrders(n,b);
    private void FantasyDay(Nation n)=>FantasyOrders(n,null);
    private void FantasyOrders(Nation n,SeatBoard? b)
    {
        if(n.Seat.Number is 596 or 602)new TransitOffice(this,n,b).FantasyJourney();
        else new Stewardship(this,n,b).Legends();
    }
    private sealed partial class TransitOffice
    {
        public void FantasyJourney()
        {
            if(s.Number==602){SkyRetreat();if(b!=null)ExpeditionDecisions();return;}
            string[] titles=["No quest","Bell of the Vale","The Fallen Sundial","Footprints in Glass","The Quiet Orchard"];
            if(b==null)
            {
                TravelDay("quests","The adventurers returned a field account of "+titles[R("story")]+".","The expedition failed to reach its destination.",place=>{
                    if(!SecureMeals)return null;
                    if(R("rest")<R("difficulty"))return null;
                    Set("stories",R("stories")|1<<(R("story")-1));Add("renown",R("difficulty"));
                    Report("Guild expedition",Person("carrier")!.PersonalName+" and "+Person("rider")!.PersonalName+" completed "+titles[R("story")]+".",2);
                    return true;
                });return;
            }
            CampBoard("Quest register",$"{titles[R("story")]} · party {Person("carrier")?.PersonalName??"open"} and {Person("rider")?.PersonalName??"open"} · renown {R("renown")}\nSelect an expedition generated from a destination, season and past quests. Two willing residents must reach the objective and complete the stated number of days on location.",
                "Legends of four journeys",R("stories")==15,"quest","Open the guild quest register");
            foreach(var place in Sites().Where(x=>x.Kind is B.House or B.School or B.Farm or B.MeetingHouse or B.University or B.CivicOffice).Take(12))
            {
                int story=1+sim.RandomInt(place.Id*1357+n.Id*31+SeasonCode*47+R("quests")*101,4);
                int difficulty=1+Math.Min(2,(int)place.Position.DistanceTo(n.Capital)/30);
                Stage(place,$"{titles[story]} · {difficulty} days on site.",place.Id==R("camp")?"Choose a different quest site.":null,2+difficulty,
                    7,pair:true,priority:(R("stories")&1<<(story-1))==0?13:9,depart:()=>{Set("bivouac",0);Set("story",story);Set("difficulty",difficulty);});
            }
            ExpeditionDecisions();
            Choice("honour","Endow a guild fellowship","Exchange four renown for four Scholarship standing.",0,R("renown")>=4?14:0,
                ()=>{Add("renown",-4);MandateRelation(s,2,4);},R("renown")<4?"Requires four renown.":null);
        }
        void SkyRetreat()
        {
            if(b==null)
            {
                if(R("stores")>0)
                {
                    if(Site("camp")==null)Set("stores",0);else Add("stores",-1);
                    if(R("stores")==0){Risk(6);Report("Retreat closed","The elevated retreat lost its supplies.",-2);}
                }
                TravelDay("deliveries","A supply party reached the elevated retreat.","The ascent failed before the scheduled delivery.",site=>{
                    Set("stores",Math.Min(18,R("stores")+R("load")+2*R("sledge")));Set("height",(int)sim.Terrain.Height(site.Position));
                    return true;
                });return;
            }
            CampBoard("High retreats",$"Elevation {R("height")} · provisions {R("stores")} days · deliveries {R("deliveries")}\nEstablish a retreat at elevation nine or above. A higher ascent costs one more ration. Every day consumes stores, so repeat the journey before the retreat closes. A partly depleted retreat may renew supply.",
                "Above the clouds",R("deliveries")>=3&&R("height")>=12,"retreat","Charter a mountain retreat");
            foreach(var site in Sites().Where(x=>x.Kind is B.School or B.House or B.MeetingHouse or B.University).Take(12))
            {
                int elevation=(int)sim.Terrain.Height(site.Position);
                Stage(site,$"Elevation {elevation}. Bring {5+era} days of supplies.",elevation<9||R("stores")>10||R("stores")>0&&site.Id!=R("camp")?
                    "Requires an elevated destination and space. Renew supplies at the current retreat.":null,elevation>=13?4:3,6,
                    depart:()=>{Set("sledge",0);Set("load",5+era);});
            }
            Choice("close","Withdraw the retreat","Remove its research benefit and write off the remaining stores.",0,0,
                ()=>Set("stores",0),Active||R("stores")==0?"No active retreat or a party is still travelling.":null);
        }
    }

    private sealed partial class Stewardship
    {
        void Legend(string title,string status,string badge,bool earned,string fault)
        {
            string age=sim.HasAges?era switch{0=>"Oral legends",1=>"Guild chronicles",2=>"Public almanacs",3=>"Living archives",_=>"Star chronicles"}:"National legends";
            b!.Describe(title,$"{age} · {SeasonNow} · pressure {R("stress")}/12 · deadline {(Booked?R("due").ToString():"none")}\n"+status);
            b.Badge(badge,earned);
            if(Crisis)b.Warn(fault+" At six pressure influence falls by 8%.");
        }
        public void Legends()
        {
            switch(s.Number)
            {
                case 597:Alchemy();break;case 598:Guardians();break;case 599:StoneHalls();break;case 600:AncientGroves();break;
                case 601:Warband();break;case 603:Echoes();break;case 604:Wizards();break;case 605:Giants();break;
                case 606:Fairies();break;case 607:ArcaneLaw();break;case 608:Enchantment();break;case 609:Heroes();break;case 610:Bargains();break;
            }
            if(b!=null)
            {
                FantasyChoices();
            }
        }
        void Alchemy()
        {
            int rune=R("rune");
            if(b==null)
            {
                if(Booked&&Due)Outcome(false,"Lost inscription","","The rune faded before the transformation.","discoveries");return;
            }
            string[] runes=["none","Rainstone","Sunthread","Thornsilver"];
            Legend("Alchemical codex",$"Inscribed rune {runes[rune]} · folio mask {R("book")} · glimmer {R("light")}/12\nSpend one stone to uncover a fictional rune. Discover which symbolic offering resonates with it. Codified discoveries create glimmer for the lodge. An incompatible offering spends the material and fades the inscription.",
                "Complete codex",R("book")==7,"Restore the faded folio.");
            Choice("lodge","Open a lodge folio","Cycle to the next missing rune. Existing discoveries remain available.",3,12,()=>{
                int next=Enumerable.Range(1,3).First(i=>(R("book")&1<<(i-1))==0);
                Pay(Resource.Stone,1);Set("rune",next);Set("due",Day+5+era+R("gloss")*2);Set("gloss",0);
            },Booked||R("book")==7||!Has(Resource.Stone,1)?"Requires one stone and a missing transformation.":null);
            Resource[] offering=[Resource.Wood,Resource.Wood,Resource.Stone,Resource.Iron];
            foreach(int i in new[]{1,2,3})
            {
                var item=offering[i];
                Choice("offer"+i,"Offer "+item,(i==1?"The rain seeks a branch.":i==2?"The sun seeks a peak.":"The thorn seeks an ore.")+" Uses one "+item+".",0,
                    rune==i?14:0,()=>{
                        Pay(item,1);
                        if(rune==i){Set("book",R("book")|1<<(i-1));Move("light",4);}
                        Outcome(rune==i,"Rune experiment",runes[rune]+" entered the codex.","The symbols did not resonate.","discoveries");
                    },!Booked||!Has(item,1)?"Supply a material to an open inscription.":null);
            }
            Choice("glow","Illuminate a public hall","Spend four glimmer to give three residents four happiness each.",0,9,
                ()=>{Move("light",-4);foreach(var p in Willing().Take(3))Thank(p,4);},R("light")<4?"Requires four glimmer.":null);
            ResetOffice("reset","Restore the folio","Release the current inscription.");
        }

        void Guardians()
        {
            var district=Town();
            string[] dragons=["Unassigned","Meral of the Slate Rain","Oshen of the Amber Fields","Ylven of the Violet Tide"];
            int guardian=R("dragon");
            if(b==null)
            {
                if(R("ward")>0){if(district==null){Set("ward",0);Risk(6);}else Add("ward",-1);}
                if(!Booked)return;
                if(Due)Outcome(false,"Guardian departed","","The court did not settle its territorial offering.","pacts");return;
            }
            Resource item=guardian==1?Resource.Stone:guardian==2?Resource.Wood:Resource.Food;
            Legend("Guardian dragon court",$"{dragons[guardian]} · {district?.Name??"No district"} · tribute {R("tribute")} {item} · ward days {R("ward")}\nEach guardian favours a resource. Bargain for a reduced tribute at the cost of a shorter territorial ward. Ward agreements improve district loyalty and national fortification.",
                "Three guardians",R("dragons")==7,"Reopen the dragon court.");
            Choice("audience","Seek a guardian audience",$"A guardian will hear this petition for {6+era} days.",4,12,()=>{
                Set("dragon",R("pacts")%3+1);Set("tribute",5);Set("town",0);Set("due",Day+6+era);
            },Booked||R("ward")>0?"Existing territorial agreement or petition.":null);
            foreach(var region in sim.VotingTowns(n).Take(8))
                Choice("land"+region.Id,"Petition for "+region.Name,"Choose this district for a protective ward.",0,13,
                    ()=>Set("town",region.Id),!Booked||district!=null?"Open a petition first.":null);
            Choice("reduce","Negotiate a lesser ward","Cut tribute to three and shorten the ward by three days.",0,0,()=>Set("tribute",3),
                !Booked||R("tribute")<5?"No unsettled full tribute.":null);
            Choice("tribute","Conclude the pact","Pay the agreed resources and improve district loyalty by five.",0,15,()=>{
                Pay(item,R("tribute"));MandateLoyalty(district!,5);Set("oath",0);Set("ward",(R("tribute")==5?8:5)+era);
                Set("dragons",R("dragons")|1<<(guardian-1));
                Outcome(true,"Territorial pact",dragons[guardian]+" accepted the ward.","","pacts");
            },!Booked||district==null||!Has(item,R("tribute"))||item==Resource.Food&&!Surplus(R("tribute"))?"Requires an eligible district and the agreed tribute.":null);
            ResetOffice("reset","Reopen the dragon court","Close the unfinished pact.");
        }
    }
}

public sealed partial class NationPolicy
{
    internal static void FantasyEffects(SeatState s,Action<E,float> change)
    {
        int R(string key)=>s.Read(key);
        if(R("stress")>=6)change(E.Influence,-.08f);
        if(R("delay")>=6)change(E.Hauling,-.08f);
        switch(s.Number)
        {
            case 596:change(E.Scouting,.02f*Math.Min(5,R("quests")));break;
            case 597:change(E.Research,.04f*Math.Min(3,R("discoveries")));break;
            case 598:if(R("ward")>0)change(E.Fortification,.13f);break;
            case 599:change(E.Industry,.03f*Math.Min(4,R("masterworks")));break;
            case 600:change(E.Influence,.04f*Math.Min(3,R("compacts")));break;
            case 601:change(E.Training,.025f*Math.Min(4,R("victories")));break;
            case 602:if(R("stores")>0)change(E.Research,.14f);break;
            case 603:if(R("memory")>0)change(E.Happiness,4);break;
            case 604:change(E.Research,.04f*Math.Min(3,R("disciplines")));break;
            case 605:change(E.Construction,.04f*Math.Min(3,R("monuments")));break;
            case 606:if(R("favour")>0)change(E.Harvest,.12f);break;
            case 607:if(R("permit")>0)change(R("statute")==1?E.Recovery:E.Hauling,.1f);break;
            case 608:change(E.Foraging,.01f*R("bonding"));break;
            case 609:change(E.Recovery,.02f*Math.Min(5,R("deeds")));break;
            case 610:if(R("due")>0)change(R("pact")==1?E.Construction:E.Research,.2f);break;
        }
    }
}

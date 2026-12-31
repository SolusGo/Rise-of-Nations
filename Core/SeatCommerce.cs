using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private int CommerceGrade(Nation n)=>CurrentAge(n.Id) switch {>=14=>4,>=11=>3,>=8=>2,>=5=>1,_=>0};
    private void CommerceReport(Nation n,SeatBoard board,string name,string report,string goal,bool earned,string? risk=null)
    {
        string stage=CommerceGrade(n) switch {0=>"Local workshops",1=>"Trading houses",2=>"Printed catalogues",3=>"Industrial markets",_=>"Digital markets"};
        board.Describe(name,$"{n.Leader?.Name??"Vacancy"} · {stage}\n{report}\nGoal · {goal}");
        board.Badge(goal,earned);
        if(risk!=null)board.Warn(risk);
    }

    private static bool CommerceVolunteer(Citizen c)=>c.Unit==null && c.AgentMission==0 && c.Migration==null && c.Happiness>=48 && c.Hunger<35 && !c.Reserved;
    private Citizen? CommerceWorker(Nation n,int id)=>Competitor(n,id) is {} c && CommerceVolunteer(c)?c:null;
    private IEnumerable<Building> CommerceHosts(Nation n)=>ReviewSites(n.Id).Where(site=>InstitutionalHost(n,site));
    private static readonly string[] CommerceTitles=["The Salt Road","A Bell for Autumn","Garden by the Gate","The Quiet Harbour","Seven Lanterns","The Reed Boat"];
    private string CommerceTitle(Nation n,int edition)=>CommerceTitles[(n.Id+edition)%CommerceTitles.Length]+" · "+(edition+1);

    // Institutional retail transfers purchasing power from the willing buyer.
    // A grant, a sale and a dividend never create a second gold payment.
    private static void CommerceSale(Nation n,Citizen buyer)
    {
        buyer.Wealth-=1;
        n.Store(R.Gold,1,float.PositiveInfinity);
        buyer.Happiness=Math.Min(100,buyer.Happiness+3);
    }
    private (string? Problem,Func<bool> Debit) CommerceStock(Nation n,R material,int quantity)
    {
        var hall=SitesForTemple(n);
        Point point=hall==null?n.Capital:BuildingEntrance(hall);
        float amount=hall==null?0:HasLocalInventories?AvailableNearby(n.Id,material,point):n.Amount(material);
        return (amount<quantity?$"Deliver {quantity} {material} to the seat of government.":null,
            ()=>SpendNear(n.Id,material,quantity,point)>=quantity-.001f);
    }

    private void CommerceBoard(Nation n,SeatBoard b)
    {
        var s=n.Seat;
        int grade=CommerceGrade(n);
        var people=Trials(n).Where(CommerceVolunteer).ToArray();
        if(s.Number>=209){CommerceProjects(n,b,people,grade);CommerceAccounts(n,b,people,grade);return;}
        int V(string k)=>s.Read(k);
        void Set(string k,int value)=>s.Set(k,value);
        void Add(string k,int value=1)=>s.Add(k,value);
        int days=V("days"),risk=V("risk");
        switch(s.Number)
        {
            case 203:
            {
                int play=V("play"),puzzles=V("puzzles");
                int reach=24+grade*4;
                bool Family(Citizen c)=>c.Household>0 && _people.Around(c.Position,reach).Any(k=>k.Nation==n.Id && k.Health>0 &&
                    !k.Adult && k.Household==c.Household && k.Position.DistanceTo(c.Position)<=reach);
                var families=people.Where(Family).ToArray();
                var buyer=people.Where(c=>c.Wealth>=3 && c.Id!=V("lastBuyer") &&
                        (play>0 && families.Contains(c) || puzzles>0))
                    .OrderByDescending(c=>families.Contains(c)).ThenByDescending(c=>c.Wealth).FirstOrDefault();
                bool toy=buyer!=null && play>0 && families.Contains(buyer);
                bool seasonal=toy?CurrentSeason is Season.Spring or Season.Summer:CurrentSeason is Season.Autumn or Season.Winter;
                var lumber=CommerceStock(n,R.Wood,2);
                CommerceReport(n,b,"The seasonal catalogue",$"Season {CurrentSeason} · Families with children nearby {families.Length} · Play sets {play}/8 · Puzzles {puzzles}/8 · Sales {V("sales")} · Shelf age {risk}/8\n"+
                    $"Play sets suit households with children within {reach} m in spring and summer. Puzzles suit every household in colder months. Seasonal sales build loyalty. Unsold stock ages.",
                    "Sell four sets including a child’s play set and a puzzle",V("sales")>=4 && V("toys")>0 && V("sales")>V("toys"),
                    risk>=6?"Old stock is crowding out the next collection. Donate it to local households.":null);
                foreach(bool child in new[]{true,false})
                    b.Offer(child?"collection":"puzzle",child?"Carve a play collection":"Carve a puzzle collection",$"Use two local wood to make {2+grade/2} sets.",3,
                        (child?play:puzzles)>4?"Full shelves.":risk>=6?"Clear older stock.":lumber.Problem,
                        child?families.Length>0 && play==0?74:0:puzzles==0?68:0,()=>
                        {if(!lumber.Debit())return "Wood delivery interrupted.";Add(child?"play":"puzzles",2+grade/2);Add("collections");return "New collection on display.";});
                b.Offer("sell","Offer a set at the market",$"{buyer?.PersonalName??"An interested buyer"} pays one gold for a {(toy?"play set":"puzzle")}. Leave two gold for living expenses.",0,
                    buyer==null?"Need a suitable household with three gold.":null,86,()=>
                    {
                        CommerceSale(n,buyer!);Add(toy?"play":"puzzles",-1);Add("sales");if(toy)Add("toys");
                        Set("risk",0);Set("lastBuyer",buyer!.Id);
                        if(seasonal){buyer.Happiness=Math.Min(100,buyer.Happiness+3);s.Trust=Math.Min(100,s.Trust+1);}
                        return $"{buyer.PersonalName} bought a {(toy?"play set":"puzzle")}.";
                    });
                b.Offer("donate","Donate surplus stock","Release one set per willing local household and clear shelf age. No gold changes hands.",0,
                    play+puzzles==0 || people.Length==0?"Requires unsold sets and a willing household.":null,risk>=5?96:0,()=>
                    {
                        int units=0;
                        foreach(var recipient in people.DistinctBy(HouseholdAccount))
                        {
                            if(V("play")+V("puzzles")==0)break;
                            Add(V("play")>0?"play":"puzzles",-1);recipient.Happiness=Math.Min(100,recipient.Happiness+4);units++;
                        }
                        Set("risk",0);return $"Donated {units} sets.";
                    });
                break;
            }
            case 204:
            {
                int editions=V("books"),links=V("links");
                var author=CommerceWorker(n,V("author"));
                var writer=people.Where(c=>c.Id!=V("lastAuthor")).MaxBy(c=>c.Happiness-c.Fatigue);
                var next=CommerceHosts(n).Where(t=>t.Kind is B.MeetingHouse or B.School or B.University or B.PrintingHouse)
                    .FirstOrDefault(t=>Enumerable.Range(0,links).All(i=>V("library"+i)!=t.Id));
                var paper=CommerceStock(n,R.Wood,1);
                CommerceReport(n,b,"The education imprint",$"Author {author?.PersonalName??"none"} · {CommerceTitle(n,editions)} · Draft {V("draft")}/3 · Books published {editions} · Schools and reading rooms {links}/4\n"+
                    "Willing authors contribute a page at each review. Distribute completed editions through staffed reading rooms for research benefits.",
                    "Publish three original books across two reading rooms",editions>=3 && links>=2,risk>0?"An author withdrew. Release the unfinished manuscript.":null);
                b.Offer("manuscript","Commission an original book",$"Pay {writer?.PersonalName??"an author"} for {CommerceTitle(n,editions)}. Alternate writers for successive books.",3,
                    V("author")!=0?"Complete the current commission.":writer==null?"No available writer.":null,75,()=>
                    {writer!.Wealth+=Policy(n.Id).ActionGold("manuscript",3);Set("author",writer.Id);Set("draft",0);Add("commissions");return $"{writer.PersonalName} began an original manuscript.";});
                b.Offer("publish","Publish the completed book","One local wood funds the edition. Reading rooms boost research for six days.",1,
                    V("draft")<3 || author==null || risk>0?"A finished manuscript with an available author is needed.":paper.Problem,90,()=>
                    {
                        if(!paper.Debit())return "Paper supplies interrupted.";
                        Set("days",6+grade);Set("draft",0);Set("lastAuthor",V("author"));Set("author",0);Add("books");
                        return $"{author!.PersonalName} published {CommerceTitle(n,editions)}.";
                    });
                b.Offer("rooms","Open an educational distribution point",$"Enrol {next?.Kind.ToString()??"a staffed school or meeting house"} and distribute current editions.",2,
                    links>=4 || next==null?"No unused, staffed reading room.":null,83,()=>
                {Set("library"+links,next!.Id);Add("links");return $"New reading room at {next.Kind} #{next.Id}.";});
                b.Offer("release","Release unfinished work","Return the rights and clear the dispute. The author keeps the commission.",0,V("author")==0?"No commission.":null,risk>0?98:0,()=>
                {Set("draft",0);Set("author",0);Set("risk",0);return "Publication rights returned to the author.";});
                break;
            }
            case 205:
            {
                var farm=CommerceHosts(n).Where(t=>t.Kind==B.Farm && Enumerable.Range(0,3).All(i=>V("farm"+i)!=t.Id))
                    .Select(t=>(Site:t,Grower:_people.Around(t.Position,16).FirstOrDefault(c=>c.Workplace==t.Id && c.Nation==n.Id && c.Adult && c.Health>0 && CommerceVolunteer(c))))
                    .FirstOrDefault(x=>x.Grower!=null && Enumerable.Range(0,3).All(i=>V("manager"+i)!=x.Grower.Id));
                int vacant=Array.FindIndex(new[]{V("farm0"),V("farm1"),V("farm2")},x=>x==0);
                string roll=string.Join(" · ",Enumerable.Range(0,3).Where(i=>V("farm"+i)>0)
                    .Select(i=>$"{Competitor(n,V("manager"+i))?.PersonalName??"absent"} #{V("farm"+i)} {V("work"+i)}/3 shifts, {V("term"+i)} days left"));
                CommerceReport(n,b,"Grower contracts",$"Negotiators {V("office")} · Fulfilled {V("fulfilled")} · Failed {risk}/3 · {roll}\n"+
                    "Each independent grower must remain willing and assigned to a productive farm. Three productive reviews complete the contract. No harvest changes hands.",
                    "Fulfil five cultivation contracts",V("fulfilled")>=5,risk>=2?"Growers have suspended talks over failed contracts. Reopen negotiations.":null);
                b.Offer("office","Open a grower exchange","Invite up to three independent farms to negotiate contracts.",1,V("office")>0?"Open already.":null,71,()=>
                {Set("office",1);return "Cultivation exchange opened.";});
                b.Offer("cultivate","Negotiate a cultivation contract",$"Pay {farm.Grower?.PersonalName??"a willing grower"} an advance for three productive shifts over {6+grade} days.",3,
                    V("office")==0?"Open the exchange.":vacant<0?"Three active contracts.":risk>=2?"Settle grower complaints.":farm.Grower==null?"Need a staffed farm and an available grower.":null,79,()=>
                    {
                        Set("farm"+vacant,farm.Site.Id);Set("manager"+vacant,farm.Grower!.Id);Set("term"+vacant,6+grade);
                        Set("work"+vacant,0);farm.Grower.Wealth+=Policy(n.Id).ActionGold("cultivate",3);
                        return $"Grower {farm.Grower.PersonalName} signed at farm #{farm.Site.Id}.";
                    });
                b.Offer("extension","Extend cultivation deadlines","Add up to two days to all running contracts without replacing managers.",2,
                    !Enumerable.Range(0,3).Any(i=>V("term"+i) is >0 and <6)?"No short contract.":null,Enumerable.Range(0,3).Any(i=>V("term"+i)==1)?92:0,()=>
                {for(int i=0;i<3;i++)if(V("term"+i)>0)Set("term"+i,Math.Min(10,V("term"+i)+2));return "Growers received extra time.";});
                b.Offer("review","Reopen negotiations","Restore confidence and concede three political authority.",0,risk==0?"No failed contracts.":null,risk>=2?96:0,()=>
                {Set("risk",0);s.Legitimacy=Math.Max(0,s.Legitimacy-3);return "Negotiations resumed.";});
                break;
            }
            case 206:
            {
                var care=CommerceHosts(n).FirstOrDefault(t=>t.Kind is B.Clinic or B.Hospital);
                var patient=people.Where(c=>c.Health<96 && (care==null || c.Position.DistanceTo(care.Position)<32 && SameShore(c.Position,care.Position))).MinBy(c=>c.Health);
                CommerceReport(n,b,"Care access commission",$"Evidence {V("evidence")}/6 · Quality {V("quality")}/6 · Care vouchers {V("care")}/12 · Patients {V("patients")} · {care?.Kind.ToString()??"Outreach only"}\n"+
                    "Research and independent review are separate. Vouchers serve willing residents. Staffed clinics improve recovery. Expired approval suspends care.",
                    "Treat four volunteers with approved care",V("patients")>=4,V("care")>0 && V("quality")==0?"Quality review has expired. Request an independent audit.":null);
                b.Offer("study","Fund a health services study",$"Gain {2+grade/2} evidence for better coverage.",3,V("evidence")==6?"Evidence register full.":null,V("evidence")<2?83:0,()=>
                {Set("evidence",Math.Min(6,V("evidence")+2+grade/2));return "An access study was published.";});
                b.Offer("quality","Commission a quality audit","Approve care for six reviews. Audit before releasing vouchers.",4,V("quality")>=5?"Review current.":null,V("quality")<2?95:0,()=>
                {Set("quality",6);Add("audits");return "A six-day care standard was approved.";});
                b.Offer("access","Extend care access","Spend two evidence on three care vouchers. Quality reviews must remain current.",2,
                    V("quality")==0 || V("evidence")<2 || V("care")>9?"Need current review, evidence and capacity.":null,V("care")==0?86:0,()=>
                {Add("care",3);Add("evidence",-2);return "Three additional care appointments funded.";});
                b.Offer("treat","Offer a voluntary appointment",$"Provide one voucher to {patient?.PersonalName??"a patient"}. Recover {(care==null?5:10)+grade} health.",0,
                    V("quality")==0 || V("care")==0?"Need a valid voucher.":patient==null?"No willing injured resident in the service area.":null,90,()=>
                {patient!.Health=Math.Min(100,patient.Health+(care==null?5:10)+grade);Add("care",-1);Add("patients");return $"{patient.PersonalName} attended a care appointment.";});
                break;
            }
            case 207:
            {
                var maker=people.FirstOrDefault(c=>(int)c.Culture+1!=V("culture"));
                int stock=V("stock");
                var buyer=people.Where(c=>c.Wealth>=3 && c.Id!=V("last") && c.Id!=V("maker")).OrderByDescending(c=>(int)c.Culture+1==V("culture")).FirstOrDefault();
                bool local=buyer!=null && (int)buyer.Culture+1==V("culture");
                CommerceReport(n,b,"House of colours",$"Brand {(V("culture")==0?"unregistered":((Culture)(V("culture")-1)).ToString())} · Packs {stock}/8 · Sales {V("sales")} · Cultural matches {V("matches")} · Complaints {risk}/4\n"+
                    $"The founder’s community influences demand. Source wood packaging or textile pouches. A cultural match grants {2+grade} extra happiness. Repeated mismatches require consultation.",
                    "Earn four local endorsements",V("matches")>=4,risk>=3?"Customers want a consultation. Hear local preferences before selling.":null);
                b.Offer("brand","Commission a community brand",$"Ask {maker?.PersonalName??"an available artisan"} to design the brand. Sell existing stock before changing direction.",4,
                    maker==null?"No new community sponsor.":stock>0?"Sell existing stock.":null,V("culture")==0?79:0,()=>
                {Set("maker",maker!.Id);Set("culture",(int)maker.Culture+1);return $"{maker.PersonalName} founded the {maker.Culture} collection.";});
                foreach(bool cloth in new[]{false,true})
                {
                    var source=CommerceStock(n,cloth?R.Textiles:R.Wood,cloth?1:2);
                    b.Offer(cloth?"pouches":"boxes",cloth?"Source textile pouches":"Source carved boxes",cloth?"One textile yields four packs.":"Two wood yield two packs.",1,
                        V("culture")==0 || stock>4?"Register a brand with room for packs.":source.Problem,stock==0?cloth?83:74:0,()=>
                    {if(!source.Debit())return "Local inputs unavailable.";Add("stock",cloth?4:2);return "A local batch was packed.";});
                }
                b.Offer("retail","Open the counter",$"{buyer?.PersonalName??"A consumer"} pays one gold. A cultural match earns an endorsement.",0,
                    stock==0 || buyer==null?"No stock or willing buyer.":risk>=3?"Consult customers.":null,84,()=>
                {
                    CommerceSale(n,buyer!);Set("last",buyer!.Id);Add("stock",-1);Add("sales");
                    if(local){Add("matches");buyer.Happiness=Math.Min(100,buyer.Happiness+2+grade);}
                    else Add("risk");
                    return local?"The buyer endorsed the collection.":"The buyer requested a redesign.";
                });
                b.Offer("consult","Consult local customers","Adjust the collection to the leading consumer community and settle complaints.",2,
                    risk==0 || buyer==null?"No unresolved feedback.":null,risk>=2?94:0,()=>{Set("culture",(int)buyer!.Culture+1);Set("risk",0);return "Consumer feedback adopted.";});
                break;
            }
            case 208:
            {
                int relays=V("relays"),members=V("members"),radius=20+8*grade;
                var next=CommerceHosts(n).Where(c=>c.Kind is B.TownHall or B.Watchtower or B.University or B.ComputingCentre)
                    .FirstOrDefault(t=>Enumerable.Range(0,relays).All(i=>V("relay"+i)!=t.Id));
                var clients=people.Where(c=>c.Wealth>=3 &&
                    Enumerable.Range(0,members).All(i=>V("member"+i)!=c.Id)).ToArray();
                var client=clients.Where(c=>CommerceSignal(n,c,radius)).MaxBy(c=>c.Wealth);
                var resident=clients.Where(c=>CoveredAddress(n,c,c.Home,radius)).MaxBy(c=>c.Wealth);
                int fixedLines=Enumerable.Range(0,members).Count(i=>V("address"+i)>0);
                CommerceReport(n,b,"The public exchange",$"Relays {relays}/4 · Range {radius} m · Subscriptions {members}/6 ({fixedLines} fixed) · Access days {V("served")} · Interruptions {risk}/6\n"+
                    "A voluntary five-day subscription costs one gold. Access requires a working relay on the same shore. A day of full service clears one complaint. Service credits extend subscriptions. "+
                    $"Reliable days {V("reliableDays")}/3 · Serve at least two subscribers without interruptions or outstanding complaints to recover up to five trust, capped at 55.",
                    "Deliver twenty subscriber days",V("served")>=20,risk>=3?"Network access interrupted. Extend coverage or offer service credits.":null);
                b.Offer("relay","Install a communication relay",$"Connect {next?.Kind.ToString()??"a tower, university or computing centre"} to the local network.",4,
                    relays==4 || next==null?"No available relay host.":null,76,()=>{Set("relay"+relays,next!.Id);Add("relays");return $"Relay installed at {next.Kind} #{next.Id}.";});
                // The customer pays for the line at a particular home.
                // Losing the dwelling or moving ends coverage, even when
                // another house is connected to that same relay.
                b.Offer("landline","Connect a household",$"Wire home #{resident?.Home??0} for {resident?.PersonalName??"a willing resident"}. One gold buys five days of access at this address, including while at work. Moving or losing the house interrupts service.",0,
                    members==6 || resident==null?"Need a free line and a resident with three gold in a covered home.":null,
                    risk>=3?0:82,()=>
                    {
                        CommerceSale(n,resident!);
                        Set("member"+members,resident!.Id);Set("address"+members,resident.Home);
                        Set("term"+members,5);Add("members");
                        return $"{resident.PersonalName} paid one gold for a line at home #{resident.Home}.";
                    });
                b.Offer("subscribe","Offer an access subscription",$"Connect {client?.PersonalName??"a willing customer"} for five days. The customer keeps at least two gold.",0,
                    members==6 || client==null?"Need coverage and an eligible customer.":null,risk>=3 || members>=2 && fixedLines<members?0:78,()=>
                {CommerceSale(n,client!);Set("member"+members,client!.Id);Set("term"+members,5);Add("members");return $"{client.PersonalName} subscribed.";});
                // A subscriber can fund an extension directly. The town
                // gains no cash and gives up two days of future renewals.
                b.Offer("repair","Fund repairs with a new subscription",$"Use {client?.PersonalName??"a resident"}’s one-gold fee to clear complaints and extend existing subscriptions by two days, up to seven. The new customer gets five days.",0,
                    risk==0?"No interruptions.":members==6 || client==null?"Needs a vacant line and a covered customer.":null,
                    risk>=2?95:0,()=>
                    {
                        client!.Wealth-=1;
                        for(int i=0;i<members;i++)Set("term"+i,Math.Min(7,V("term"+i)+2));
                        Set("risk",0);Set("member"+members,client.Id);Set("term"+members,5);Add("members");
                        return $"{client.PersonalName} subscribed. The fee paid for service credits.";
                    });
                b.Offer("credit","Offer service credits","Extend active subscriptions up to seven days and clear complaints.",1,risk==0?"No interruptions.":null,risk>=3?96:0,()=>
                {for(int i=0;i<members;i++)Set("term"+i,Math.Min(7,V("term"+i)+2));Set("risk",0);return "Credits issued.";});
                break;
            }
        }
        CommerceAccounts(n,b,people,grade);
    }

    private bool CoveredAddress(Nation n,Citizen c,int address,int radius)=>
        address>0 && c.Home==address && State.Buildings.TryGetValue(address,out var home) &&
        home.Nation==n.Id && home.Complete && home.Health>0 && Capacity(home)>0 &&
        SiteOpen(home) && RelayCovers(n,home.Position,radius);

    private bool CommerceSignal(Nation n,Citizen c,int range)
    {
        var s=n.Seat;
        if(s.Read("relayDays")>0 && c.Id==s.Read("remote"))range+=12+CommerceGrade(n)*3;
        return RelayCovers(n,c.Position,range);
    }

    private bool RelayCovers(Nation n,Point position,int range)
    {
        var s=n.Seat;
        for(int i=0;i<s.Read("relays");i++)
            if(CollectiveSite(n,s.Read("relay"+i)) is {} relay && relay.Position.DistanceTo(position)<=range &&
                SameShore(relay.Position,position))return true;
        return false;
    }
}

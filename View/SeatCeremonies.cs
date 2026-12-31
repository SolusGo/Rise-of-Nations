using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private Simulation? _observedGovernment;
    private int _lastForeignDay;
    private readonly Dictionary<int,(int Citizen,int Sequence,int Day)> _reportedTerms=[];
    private void PollForeignTerms(SeatLeadership settings)
    {
        if(!ReferenceEquals(_observedGovernment,Sim))
        {
            _reportedTerms.Clear();_lastForeignDay=0;_observedGovernment=Sim;
        }
        if(_lastForeignDay==Sim.Day)return;
        _lastForeignDay=Sim.Day;
        int messages=0;
        foreach(var other in Sim.State.Nations)
        {
            if(other.Id==0||other.AbsorbedBy!=null||other.Leader is not {} office||!Sim.KnowsNation(0,other.Id))continue;
            var identity=(office.Citizen,office.Sequence,office.SinceDay);
            bool changed=_reportedTerms.TryGetValue(other.Id,out var prior)&&prior!=identity;
            _reportedTerms[other.Id]=identity;
            if(!changed||settings.Presentation==AccessionDisplay.Silent)continue;
            bool hostile=Sim.MayFight(0,other.Id);
            bool allied=!hostile&&Sim.HasDiplomacy&&Sim.WarPacts(0,other.Id).Any(p=>p is TreatyKind.Federation or TreatyKind.DefensiveAlliance);
            if(!(hostile?settings.RivalDispatches:allied?settings.AllyDispatches:settings.ForeignDispatches))continue;
            if(++messages<=2)_hud?.Log($"{other.Name}   ·   {Sim.Policy(other.Id).Government.LeaderTitle} {office.Name} took office.");
        }
        if(messages>2)_hud?.Log($"{messages-2} further leadership changes among known nations.");
    }

    private static string CeremonyMark(GovernmentRule rule)=>rule.Group switch
    {
        GovernmentGroup.Food=>"Food",GovernmentGroup.Industry=>"Iron",
        GovernmentGroup.Military or GovernmentGroup.Competitive=>"shield",
        GovernmentGroup.Science or GovernmentGroup.Faith=>"book",
        GovernmentGroup.Business=>"Gold",GovernmentGroup.Frontier or GovernmentGroup.Maritime=>"compass",
        GovernmentGroup.Civic or GovernmentGroup.Arts=>"scroll",_=>"crown"
    };

    private void Procession(Node parent,GovernmentRule rule,int nation,SeatTerm term,bool motion)
    {
        var badge=rule.CatalogueNumber is >=1 and <=765?SeatEmblems.Texture(rule.CatalogueNumber):Heraldry.Icon(CeremonyMark(rule),42);
        var seal=NationFlags.Add(parent,new(39,39),badge);
        var cloth=NationFlags.Add(parent,new(74,43),_view.Nations.Flag(nation));
        seal.TooltipText=rule.Name;
        if(!motion||ClothFlags.ReducedMotion)return;
        // Containers arrange children on the first frame. Begin the reveal
        // after layout so their initial transform does not override the tween.
        cloth.Modulate=new Color(1,1,1,0);
        seal.Modulate=new Color(1,1,1,0);
        Callable.From(()=>
        {
            if(!GodotObject.IsInstanceValid(cloth)||!cloth.IsInsideTree())return;
            cloth.Scale=new(.01f,1);
            cloth.Modulate=Colors.White;
            cloth.CreateTween().SetTrans(Tween.TransitionType.Sine).TweenProperty(cloth,"scale:x",1f,.56);
            seal.PivotOffset=seal.Size/2;
            seal.Scale=new(.6f,.6f);
            var appear=seal.CreateTween().SetParallel();
            appear.TweenProperty(seal,"modulate:a",1f,.36).SetDelay(.18);
            appear.TweenProperty(seal,"scale",Vector2.One,.45).SetDelay(.18);
        }).CallDeferred();
    }

    private static (string Call,string Vow) InauguralWords(GovernmentRule rule,SeatTerm term)
    {
        string family=term.Family;
        return rule.CatalogueNumber switch
        {
            1=>("The household oath",$"I receive the seal for House {family}. Its lands and its promises pass together."),
            2=>("Before the electors","Each voice has been counted. Each pledged office shall be heard before the diet."),
            9=>("Before the archivists","Enter my name today. Leave the space for my deeds blank until they are witnessed."),
            18=>("The regional banners","Each banner carries a name. I will pay the household before I ask its volunteer to march."),
            19=>("The keys of return","Let each family read its deed beside the door it may now open."),
            20=>("The protector’s commission","Send a witness from the district. I will hear their account before I renew this commission."),
            21=>("The watch and the hospice","My oath binds me to those who stand the watch and those who tend the wounded."),
            22=>("At the division of the land","Read every holding aloud. Let the youngest claimant speak before the eldest receives the seal."),
            23=>("The faculty address","A chair is a promise to teach. Let a discovery bear the name of the scholar who made it."),
            24=>("The first reception","I will meet my hosts where they live and leave them provisions for the morning."),
            25=>("The roll of disputed lands","If we claim a town, we shall hear its people. When we relinquish it, strike the claim from the roll."),
            26=>("At the six benches","Let the workshops, the markets and the households see where their delegates sit."),
            27=>("The household witnesses","Place the public and private guarantees side by side. Let two households witness our accord."),
            28=>("The assembly bell","Ring the bell where the people can gather. Count every person who reaches the square."),
            29=>("The civic ledger","A day of service is owed to a neighbour. Write down who received it."),
            30=>("The public return","Publish the turnout beside the count. What a vote binds, a vote may release."),
            31=>("The member compact","Read the treasury receipts before the grants fall due. Carry every unpaid coin forward."),
            32=>("Before the bench","The law that binds the treasury binds me. I shall answer the claimant in open court."),
            33=>("The municipal league","Name the two towns, mark the route and agree who will lay the road."),
            35=>("The senator’s lot","Today my name came out of the bowl. When my term ends, I shall yield the floor."),
            36=>("The executive oath","I shall account for every levy I sign and every measure I return."),
            37=>("The two signatures","Let the premier speak for the work at home and let our neighbours hear us together."),
            38=>("The district return","Give the observer a place beside the counters, especially where my majority is thin."),
            39=>("The citizens’ budget","Publish the winning proposal with the public cost and the names of those who contributed."),
            40=>("The return of proxy votes","Every delegated voice belongs to someone who may ask for it back."),
            41=>("The last objection","I shall wait for the last objection to be answered before I call this agreement unanimous."),
            42=>("The three seats","The witness shall speak freely. The panel must reach its own conclusion."),
            43=>("From the local council","The motion came from a town. I will bring its answer home."),
            44=>("Before both houses","Read the bill before the people and the territories. Let each house certify its own assent."),
            45=>("Under the articles","I accept the articles in force. I shall seek two votes in three to change them."),
            46=>("The woodland boundary","Mark the limit on the timber ledger. Set aside the wages of those who keep the boundary."),
            47=>("The social promise","At the close of the day, count who has eaten, who has a bed and who has been paid."),
            48=>("At the works gate","Let the people who work here elect their voice and inspect the dividend together."),
            49=>("The articles aboard ship","Read the shares to every hand. Set the surgeon’s cost against the purse before we divide it."),
            50=>("The frontier charter","When the settlement earns its seat, make room for its delegate in this chamber."),
            51=>("The network return","Every district must have time to send its count. Publish any break in the link."),
            52=>("The petition book","I will bring the signatures before the chamber and give the sponsors a hearing."),
            53=>("The travelling assembly","We begin in this town. The next shall receive us on its own ground."),
            54=>("The right of recall","Those who elected me may call me back. Receiving relief costs no one a signature."),
            55=>("Before the partner caucuses","Enter the promises to each side separately. When we meet again, read both lists."),
            34=>("House of confidence","I ask the chamber to judge this ministry by the promises we keep."),
            56=>("Delivery of the unfinished docket","Show me the oldest petition first. Every claimant shall know the last day to be heard."),
            57=>("Exchange of command maps","Let the field director mark the route and the quartermaster say how we shall supply it."),
            58=>("Reading of the wing rolls","I shall hear the inspector and the ranking commander separately before taking their oaths."),
            59=>("Transfer of the executive seal","Return my predecessor’s warrants. Let the office name the deputy who can sign in my absence."),
            60=>("Opening of the caucus books","Record the minority’s amendment alongside the programme that carries the floor."),
            61=>("Reading of the sunset clause","Read the cause and the date of review aloud. When the danger passes I will return these powers."),
            62=>("Muster of wardens and examiners","Each patrol shall answer to an examiner who did not lead it."),
            63=>("Opening of the provincial dispatches","Preserve each governor’s answer beside the order that travelled from the capital."),
            64=>("Presentation of the national targets","Measure the completed work in public. Give the examiner leave to report a shortfall."),
            65=>("Counting of the six seals","Read out every delegation before the first vote. Let each sponsor account for the result."),
            66=>("Inspection of the share register","Let the record show who owns a voice here, and who must answer for our accounts."),
            67=>("Charge of the founding delegates","A bureau shall keep its mandate only while its civilian delegate can serve."),
            68=>("Passage of the command baton","Name the next branch before the witness. Read the date when the chair must pass."),
            69=>("Opening of the warrants ledger","Place the commission’s findings before the public with the order that authorised the watch."),
            70=>("Division of provincial authority","Record which towns govern their own affairs and which rely on a neighbour."),
            71=>("Reading of the territorial guarantee","The ward must have a voice when its protection ends. Name the local successor."),
            72=>("Presentation of the code of procedure","Let the clerk count the sealed cases before any exception is signed."),
            73=>("Seating of the opposition","I invite the caucus chair to enter the agreed measure in the legislative record."),
            74=>("Reading of the distribution schedule","Count the goods that reached the store and the reserve that remains for tomorrow."),
            75=>("Opening of the order paper","Publish each extra sitting alongside the name of the reader who will review it."),
            76=>("Receipt of the provincial accounts","Show the province’s receipts separately from the sums paid under guarantee."),
            77=>("Opening of the observers’ gallery","The challenger may ask for the witnessed count to be read into the record."),
            78=>("Reading of the public pledge","State the target and the day it falls due. The inspector shall report how long it held."),
            79=>("Roll call of the reserve","Read out the names due for leave before calling the next group to train."),
            80=>("Surrender of the first civil key","Each power shall pass to an officer able to carry it. The final charter belongs to the assembly."),
            81=>("Presentation of the wage book","I will put every profession’s arrears before the next negotiation."),
            82=>("Opening of the surplus ballot","Every contributor shall see the shares reserved for investment and for households."),
            83=>("Publication of the production schedule","The first anniversary shall compare deliveries with the target we announce today."),
            84=>("Reading of the mixed charter","Record each tenant’s share beside the public holding that sustains the lease."),
            85=>("Exchange of supply pledges","Name the union that delivered and the depot that covered a missing load."),
            86=>("Reception of the workplace delegates","Ask the host town which priorities it can carry out with its own workers."),
            87=>("Division of the common fields","Read each family’s allotment before we divide the harvest."),
            88=>("Call for public tenders","Let the enterprises compete and show which services their profits support."),
            89=>("Delivery of the electoral programme","Bring the endorser to this chamber when the welfare vote is called."),
            90=>("Unsealing of the common stores","The first household shall name its successor before drawing the next share."),
            91=>("Inspection of the workshop tools","Read the maintenance account with the production tally."),
            92=>("Posting of the public queue","Every grant shall leave a record of the stock issued and the household served."),
            93=>("Recognition of completed labour","Enter a service credit only when the public work is complete."),
            94=>("Conference of regional planners","Each commission shall report what arrived before we request another shift."),
            95=>("Presentation of the citizens’ proposals","I shall hear the seconder before submitting the amended target to a vote."),
            96=>("Signing of the freight agreement","Both warehouses shall have a witness when the route opens."),
            97=>("Proclamation of the housing guarantee","A promise of shelter is fulfilled when a family has a home."),
            98=>("Opening of the public clinic","The patient and the volunteer shall each have a place in the service record."),
            99=>("Release of the common tools","The workshops shall keep a working reserve when access opens to all."),
            100=>("Reading of voluntary commitments","I will ask each donor to confirm what the household can still spare."),
            101=>("Seating of the two families","Let the speakers share a meal before either claims precedence."),
            102=>("Witnessing of the common boundary","Two families shall keep watch where one disputed line divides them."),
            103=>("Lighting of the winter hearth","Count those still outside before the first fuel is shared."),
            104=>("Opening of the water gates","Name the grower and the field before the channel is opened."),
            105=>("Exchange of service oaths","Each household shall hear the date when its promise of service falls due."),
            106=>("Passing of the elder’s notes","The apprentice shall give an account of the lessons received."),
            107=>("Recognition of the household stewards","Let those who maintain each home speak before responsibility passes."),
            108=>("Presentation of the champion’s standard","Read both contestants’ names and the result before the standard changes hands."),
            109=>("Return of the game wardens","Hear the count of the living herd before we set the next quota."),
            110=>("Marking of the fallow grounds","Name the keeper of the resting ground before gathering begins elsewhere."),
            111=>("Launch of the river circuit","Keep the return voyage in the record until the boats come home."),
            112=>("Recital of inherited duties","We shall name the keeper of the record and the person who inherits the obligation."),
            113=>("Gathering at the protected grove","Leave room for the next gathering when we choose the land that may be worked."),
            114=>("Welcome of the guest household","The host and guest shall both be heard before our towns enter kinship."),
            115=>("Reading of the seasonal calendar","Match the speaker to the season and judge the programme at its close."),
            116=>("Call to the distant households","Count the families able to arrive before speaking in their name."),
            117=>("Transfer of the pass keys","Count the provisions in the shelter before the escort departs."),
            118=>("Relief of the coastal watch","Confirm both lookouts before sending the next crew to sea."),
            119=>("Recitation before the new witness","Let the listener speak the account back while its first teller can still answer."),
            120=>("Welcome of the gift bearer","Remember who received the gift and who can release the obligation to return it."),
            _ when OfficeBook.For(rule.CatalogueNumber) is {} book=>(book.Ceremony,book.Vow),
            >=191 and <=240=>("Opening the books","I accept the charge of this board. Record our obligations beside our ambitions."),
            >=241 and <=280=>("An open lectern","Let the next question be heard, however inconvenient its answer."),
            357=>("Before the supporters","We owe our colours to the stands, and our next season to the players still learning."),
            363=>("The first route","Leave a foothold for the beginner and a question for the strongest climber."),
            381=>("The team announcement","Call the roster. We prepare together and answer together when the season closes."),
            >=351 and <=400=>("A new season","Every place on this team is earned in practice and tested in public."),
            518=>("Gathering on deck","Read the articles before we sail. The crew shall hear the terms and know its share."),
            >=516 and <=535=>("The harbour signal","At sea our word must travel farther than our flags can be seen."),
            >=551 and <=565=>("Declaration of authority","This office carries the unfinished work of the assembly that gave it life."),
            >=596 and <=625=>("The keeper’s procession","Carry the old light forward. Keep a lantern lit for those still on the road."),
            >=656 and <=695=>("A new chapter",$"This page bears my name, {term.Name}. Let our next act be worth remembering."),
            _ when term.Register?.Ballot!=null=>("A public mandate",$"I accept the count and bring {term.Pledge} before the people."),
            _=>("The oath of service",$"I take responsibility for {term.Pledge}. Let this office answer to those it serves.")
        };
    }

    private void TermPanel(Control parent,Nation n,SeatTerm term,bool ceremony,bool compact,bool historic)
    {
        var t=term.Register;
        var rule=t==null?null:_rules.Nations.Governments[t.Charter];
        var box=Ui.Column(Ui.PanelCard(parent),5);
        box.Name="AccessionRecord";
        void Line(string text,Color? colour=null,int size=14)=>SeatLine(box,text,colour,size);
        if(ceremony&&rule!=null)
        {
            var (call,vow)=InauguralWords(rule,term);
            Line(call,Ui.Gold,17);
            Line("“"+vow+"”",Ui.Paper,16);
        }
        if(!compact && term.Outcomes is {} ledger)
        {
            Line($"Record since {new CampaignDate(ledger.Since)}   ·   {ledger.Days} daily reports",Ui.Gold);
            if(ledger.Days>0)
                Line($"Days with shortfalls   ·   Pay or upkeep {ledger.ShortPay}   ·   Local meals {ledger.ShortLocal}   ·   Field rations {ledger.ShortField}",Ui.Paper);
            Line($"Laws passed {ledger.Laws}   ·   Reforms {ledger.Reforms}   ·   Repeals {ledger.Repeals}",Ui.Paper);
            Line($"Public programmes   ·   {ledger.Kept} delivered   ·   {ledger.Broken} failed",Ui.Paper);
            if(ledger.AgreementsKept>0 || ledger.AgreementsBroken>0 || ledger.AgreementsRepaired>0)
                Line($"Coalition agreements   ·   {ledger.AgreementsKept} kept   ·   {ledger.AgreementsBroken} broken   ·   {ledger.AgreementsRepaired} repaired",Ui.Paper);
            if(ledger.Hearings>0)
                Line($"Hearings   ·   {ledger.Upheld}/{ledger.Hearings} successful   ·   {ledger.Joint} joint   ·   {ledger.Inherited} inherited",Ui.Paper);
        }
        if(!compact)
        {
            if(n.Seat.Careers is {} careers)
                foreach(var attempt in careers.Where(c=>c.Term==term.Term && c.Owner==term.Citizen))
                    Line($"Day {attempt.End}   ·   #{attempt.Charter:D3}   ·   {attempt.Reason}",attempt.Won?Ui.Green:Ui.Muted);
            if(n.Seat.Divisions is {} votes)
                foreach(var vote in votes.Where(v=>v.Term==term.Term && v.Citizen==term.Citizen).TakeLast(3).Reverse())
                    Line($"Day {vote.Day}   ·   {SeatLaw.Book[vote.Bill].Name}   ·   {vote.Outcome}   ·   {vote.Support}% support",Ui.Muted,14);
        }
        if(t==null)
        {
            Line("This term predates the detailed accession record.",Ui.Muted);return;
        }
        string served=t.FormerOffice.Length==0?"":$"   ·   Previous office {t.FormerOffice}";
        string end=t.ExpectedEnd==0?"No fixed end":new CampaignDate(t.ExpectedEnd).ToString();
        Line($"{rule!.Name}   ·   Term {term.Term}   ·   Scheduled end   {end}{served}",Ui.Paper);
        Line($"On entry   ·   Approval {t.EntryApproval}%   ·   Authority {t.Authority}   ·   Trust {t.Trust}   ·   Treasury {t.OpeningGold:0.##}",Ui.Gold);
        if(t.Ballot is {} ballot)
        {
            string districts=ballot.Districts>0?$"   ·   Districts {ballot.Seats}/{ballot.Districts}":"";
            string rival=ballot.Rival>0?$"   ·   Popular margin {ballot.Margin:+0;-0;0} against {ballot.RivalName}":"";
            Line($"{ballot.Method}   ·   {ballot.Votes}/{ballot.Voters} votes{districts}{rival}");
            if(t.Endorsement.Length>0)Line("Majority support from "+t.Endorsement,Ui.Green);
        }
        if(t.Handover is {} handover)
        {
            if(handover.Commitments.Length>0)Line("At the transfer   ·   "+handover.Commitments,Ui.Paper);
            if(!compact)HandoverPanel(box,handover,rule!.CatalogueNumber,ceremony);
        }
        if(compact)return;
        Line($"{term.Interest}   ·   {t.Background}   ·   {term.Service} service days at accession",Ui.Muted);
        if(t.PredecessorTerm is {} number)
        {
            var predecessor=n.Ministry.History.LastOrDefault(h=>h.Term==number&&h.Citizen==t.PriorLeader&&h.End<=term.Day);
            Line("Previous mandate   ·   "+(predecessor?.Name??$"Citizen #{t.PriorLeader}"),Ui.Muted);
        }
        if(t.SuccessorName!=null)Line($"Succeeded by {t.SuccessorName}   ·   {term.Departure}",Ui.Muted);
        if(t.ExitApproval is {} approval&&t.ClosingGold is {} close)
        {
            Line($"On departure   ·   Approval {approval}% ({approval-t.EntryApproval:+0;-0;0})   ·   Treasury {close:0.##} ({close-t.OpeningGold:+0.##;-0.##;0})",Ui.Gold);
            if(t.Legacy!=null)Line(t.Legacy);
        }
        if(historic)
        {
            Line($"Term pledge   ·   {term.Pledge}   ·   {term.Successes} successes   ·   {term.Failures} setbacks");
            Line($"Domestic standing {term.Standing}   ·   Foreign standing {term.ForeignStanding}   ·   {t.ServiceAtExit} service days on departure",Ui.Muted);
        }
        else if(ceremony&&rule?.CatalogueNumber==n.Seat.Number)
        {
            var board=Sim.SeatOptions(n.Id);
            Line("First business   ·   "+board.Title,Ui.Gold,16);
            Line(board.Crisis??board.Briefing,board.Crisis==null?Ui.Paper:Ui.Red);
        }
        else if(ceremony)Line("The charter has changed since this accession. The original mandate remains on record.",Ui.Muted);
    }

    private void PastAccession(Nation n,SeatTerm term)
    {
        var body=CampaignPanel(term.Ceremony,444,273);
        var banner=Ui.Row(body,9);
        if(term.Register is {} entry)
        {
            var rule=_rules.Nations.Governments[entry.Charter];
            Procession(banner,rule,n.Id,term,true);
            _audio?.Accession(rule.Group,n.Ministry.Mute?0:n.Ministry.CeremonyVolume);
        }
        OfficePortrait(banner,term.Citizen,66,term.Register?.Portrait,term.Register?.Accent);
        var column=Ui.Column(banner,4);column.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        SeatLine(column,$"{term.Title}   ·   {term.Name}",Ui.Gold,20);
        SeatLine(column,$"{new CampaignDate(term.Day)} — {new CampaignDate(term.End)}   ·   {term.End-term.Day} days in office");
        var scroller=new ScrollContainer {HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled,SizeFlagsVertical=Control.SizeFlags.ExpandFill};
        body.AddChild(scroller);
        var history=Ui.Column(scroller,6);history.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        SeatLine(history,term.Reason);
        SeatLine(history,$"Age {term.Age} at accession   ·   {term.Occupation}   ·   {term.Personality}",Ui.Muted);
        TermPanel(history,n,term,true,false,true);
        var controls=Ui.Row(body,7);
        MenuButton(controls,"Leadership gallery",()=>MinistryPage(3));
        MenuButton(controls,"Biography",()=>ShowBiography(term.Citizen));
        Ui.Space(controls);
        MenuButton(controls,"Return to campaign",CloseOverlay);
    }

    private void TenureRecords(Control parent,SeatLeadership ministry)
    {
        if(ministry.History.Count==0)return;
        var terms=ministry.History.Where(t=>t.End>=t.Day).ToArray();
        if(terms.Length==0)return;
        var rows=Ui.Column(Ui.PanelCard(parent),4);
        SeatLine(rows,"Records among retained terms",Ui.Gold,16);
        void Record(string title,SeatTerm? winner,Func<SeatTerm,string> format)
        {
            if(winner!=null)SeatLine(rows,title+"   ·   "+winner.Name+"   ·   "+format(winner),Ui.Paper,14);
        }
        Record("Longest term",terms.MaxBy(t=>t.End-t.Day),t=>$"{t.End-t.Day} days");
        Record("Shortest term",terms.MinBy(t=>t.End-t.Day),t=>$"{t.End-t.Day} days");
        var measured=terms.Where(t=>t.Register?.ExitApproval!=null).ToArray();
        Record("Highest departure approval",measured.MaxBy(t=>t.Register!.ExitApproval),t=>$"{t.Register!.ExitApproval}%");
        Record("Greatest treasury change",measured.MaxBy(t=>t.Register!.ClosingGold-t.Register.OpeningGold),t=>
            $"{t.Register!.ClosingGold-t.Register.OpeningGold:+0.##;-0.##;0} gold");
        var reports=terms.Where(t=>t.Outcomes!=null).ToArray();
        Record("Most coalition agreements kept",reports.Where(t=>t.Outcomes!.AgreementsKept>0).MaxBy(t=>t.Outcomes!.AgreementsKept),
            t=>$"{t.Outcomes!.AgreementsKept} kept, {t.Outcomes.AgreementsBroken} broken");
        Record("Most programmes delivered",reports.Where(t=>t.Outcomes!.Kept>0).MaxBy(t=>t.Outcomes!.Kept),
            t=>$"{t.Outcomes!.Kept} delivered, {t.Outcomes.Broken} failed");
        Record("Most days without a pay shortfall",reports.Where(t=>t.Outcomes!.Days>0)
            .MaxBy(t=>t.Outcomes!.Days-t.Outcomes.ShortPay),
            t=>$"{t.Outcomes!.Days-t.Outcomes.ShortPay} of {t.Outcomes.Days} recorded days");
        var elected=measured.Where(t=>t.Register?.Ballot is {Rival:>0}).ToArray();
        Record("Closest popular count",elected.MinBy(t=>Math.Abs(t.Register!.Ballot!.Margin)),t=>$"{Math.Abs(t.Register!.Ballot!.Margin)} vote margin");
        Record("Most endorsing groups",elected.MaxBy(t=>t.Register!.Ballot!.Endorsements),t=>$"{t.Register!.Ballot!.Endorsements} groups");
    }
}

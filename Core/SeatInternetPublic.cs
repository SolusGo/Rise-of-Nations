namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class Stewardship
    {
        // A response belongs to the last completed project. The next open
        // undertaking takes over the register. No permanent list of residents.
        private void CommunityResponse()
        {
            if(Day>R("replyDue") || Crisis || Booked && s.Number!=709)return;
            void Respond(string id,string label,string terms,int price,int score,Action deliver,string? block=null)
            {
                Choice(id,label,terms+$" Open through day {R("replyDue")}.",price,score,()=>{
                    Set("replyDue",0);deliver();Add("responses");
                },block);
            }
            void Reward(Citizen c,string id,int fee)=>c.Wealth+=sim.Policy(n.Id).ActionGold(id,fee);
            void Trust(int amount)=>s.Trust=Math.Clamp(s.Trust+amount,0,100);
            switch(s.Number)
            {
                case 696:
                    Respond("annotate","Print the source alongside the joke","Spend one timber and one authority to gain four trust. The event stays used.",0,s.Trust<60?11:0,
                        ()=>{Pay(Resource.Wood,1);s.Legitimacy--;Trust(4);Set("citation",R("published"));},
                        !Has(Resource.Wood,1) || s.Legitimacy<1?"Need one local timber and one authority.":null);
                    break;
                case 697:
                    int side=R("priority")-1;
                    Respond("minority","Publish the minority report","Return one point of support from the winning side in exchange for three from the losing side.",1,10,
                        ()=>{MandateRelation(s,side,-1);MandateRelation(s,1-side,3);});
                    break;
                case 698:
                    var author=Worker("creator");
                    Respond("reprint","Commission a second edition","Pay the creator two gold to reprint the last issue. Gain four loyal readers and two fatigue. The deadline stays unchanged.",2,
                        R("fatigue")<2?9:0,()=>{Reward(author!,"reprint",2);Move("loyalty",4,100);Move("fatigue",2,6);},
                        author==null || R("fatigue")>4?"Rest the creator before commissioning a reprint.":null);
                    break;
                case 699:
                    var director=Worker("director");
                    Respond("showing","Book a local screening",$"Give the director one gold and up to four experience based on the last {R("viewers")} viewers. Spend two timber on the venue.",1,9,()=>{
                        Pay(Resource.Wood,2);Reward(director!,"showing",1);sim.AddExperience(director!,Math.Min(4,R("viewers")/15));
                    },director==null || !Has(Resource.Wood,2)?"Need the original director and two timber.":null);
                    break;
                case 700:
                    var writer=Worker("author");
                    Respond("signing","Hold a signing at the convention hall","Pay the author two gold for six happiness and give the hall’s district three loyalty.",2,9,()=>{
                        Reward(writer!,"signing",2);Thank(writer,6);
                        if(sim.SettlementOf(Site("hall")!) is {} town)MandateLoyalty(town,3);
                    },writer==null || Site("hall")==null?"The hall must remain open and the author available.":null);
                    break;
                case 701:
                    var seller=Worker("seller");
                    Respond("guarantee","Offer a private seller guarantee","The last seller funds an independent inspection with one personal gold. Gain six rating and retain at least three personal gold.",0,0,()=>{
                        seller!.Wealth--;n.SetTreasury(n.Treasury+1);Move("rating",6,100);
                    },seller==null || seller.Wealth<4 || Site("market")==null?"Need the seller with four personal gold and the original venue.":null);
                    break;
                case 702:
                    var site=Site("last");
                    Respond("reply","Invite the reviewed site to respond",$"Preserve the {R("stars")}-star rating. A public reply improves district loyalty by {6-R("stars")}.",2,R("stars")<3?12:0,()=>{
                        MandateLoyalty(sim.SettlementOf(site!)!,6-R("stars"));Set("replySite",site!.Id);
                    },site==null || sim.SettlementOf(site)==null?"The reviewed workplace must still serve a district.":null);
                    break;
                case 703:
                    var editor=Worker("editor");
                    Respond("proofs","Deposit the reviewer’s proofs","Pay one gold to the editor and add four experience. Award two support from Scholarship without creating a new page.",1,11,()=>{
                        Reward(editor!,"proofs",1);sim.AddExperience(editor!,4);MandateRelation(s,(int)PoliticalInterest.Scholarship,2);
                    },editor==null?"Invite the independent editor back.":null);
                    break;
                case 704:
                    var host=Worker("host");
                    Respond("questions","Stay for audience questions","The host gains twelve fatigue to answer the remaining questions. Exchange audience reach for three trust.",0,0,()=>{
                        Move("reach",-2,1000000);host!.Fatigue+=12;Trust(3);
                    },host==null || host.Fatigue>70 || R("reach")<2?"Need a rested host and two audience reach.":null);
                    break;
                case 705:
                    var district=Town();
                    Respond("post","Establish a return post","Pay two timber and two gold to serve the same district. Gain four local loyalty but lose one authority.",2,district?.Loyalty<60?12:0,()=>{
                        Pay(Resource.Wood,2);MandateLoyalty(district!,4);s.Legitimacy--;
                    },district==null || !Has(Resource.Wood,2) || s.Legitimacy<1?"Need the linked district, two timber and one authority.":null);
                    break;
                case 706:
                    var runner=Worker(R("winner")==R("first")?"second":"first");
                    Respond("runner-up","Offer a runner-up lesson","Pay the finalist one gold for three experience and five happiness. The competition result stands.",1,8,()=>{
                        Reward(runner!,"runner-up",1);Thank(runner,5);sim.AddExperience(runner!,3);
                    },runner==null || Site("cafe")==null?"The finalist and café must remain available.":null);
                    break;
                case 707:
                    var artist=Worker("artist");
                    Respond("print","Order an artist’s print","Use one timber to commission a public copy. Pay two gold to the artist and improve the standing of the exhibition by three.",2,7,()=>{
                        Pay(Resource.Wood,1);Reward(artist!,"print",2);MandateRelation(s,2,3);
                    },artist==null || !Has(Resource.Wood,1)?"Need the artist and one timber.":null);
                    break;
                case 708:
                    var respondent=Worker("reader");var claimant=Worker("author");
                    Respond("mediate","Offer a joint settlement","Give up two authority to restore six happiness to each party. Leave the original decision in force.",0,6,()=>{
                        s.Legitimacy-=2;Thank(respondent,6);Thank(claimant,6);Risk(-2);
                    },s.Legitimacy<2 || claimant==null || respondent==null?"Both parties and two authority are required.":null);
                    break;
                case 709:
                    var subscriber=Worker("member");
                    Respond("rebate","Return the last subscription","Reimburse the member one treasury gold. Improve their happiness by five. The next renewal still needs a fresh service.",1,subscriber?.Happiness<60?13:0,()=>{
                        subscriber!.Wealth++;Thank(subscriber,5);Set("rebated",R("renewals"));
                    },subscriber==null || !Booked?"The paid member must remain enrolled.":null);
                    break;
                case 710:
                    var face=Worker("last");
                    Respond("disclosure","Present a public account","Pay one gold to the representative for an open audit. Gain three trust. The sponsor must still be open.",1,9,()=>{
                        Reward(face!,"disclosure",1);Trust(3);Set("audited",R("host"));
                    },face==null || Site("host")==null?"Contact the representative and sponsor.":null);
                    break;
                case 711:
                    var winner=sim.MandateTown(n,R("winner"));
                    Respond("cup","Tour the winning district","Award the district four loyalty and three points of support to its victorious discipline. The contest stays closed.",3,10,()=>{
                        MandateLoyalty(winner!,4);MandateRelation(s,R("event")-1,3);
                    },winner==null?"The winning district has left the league.":null);
                    break;
                case 712:
                    Respond("airtime","Give a new voice airtime","Trade four reach for three points of support from the least popular of the three represented interests.",0,7,()=>{
                        Add("reach",-4);MandateRelation(s,Enumerable.Range(0,3).MinBy(i=>s.Relations[i]),3);
                    },R("reach")<4?"Need four reach.":null);
                    break;
                case 713:
                    var reviewer=Worker("reviewer");
                    Respond("release-notes","Publish the review notes","Spend one timber and pay one gold to the reviewer to prepare instructions. Add four experience and two public trust.",1,8,()=>{
                        Pay(Resource.Wood,1);Reward(reviewer!,"release-notes",1);sim.AddExperience(reviewer!,4);Trust(2);
                    },!Has(Resource.Wood,1) || reviewer==null?"Need the independent reviewer and one timber.":null);
                    break;
                case 714:
                    var graduate=Worker("last");
                    Respond("bursary","Give the graduate a bursary","Pay the graduate two treasury gold and add three experience to the resident. The certificate is issued only once.",2,9,()=>{
                        Reward(graduate!,"bursary",2);sim.AddExperience(graduate!,3);
                    },graduate==null?"The latest graduate must still be present.":null);
                    break;
                case 715:
                    var moderator=Worker("moderator");
                    Respond("confidence","Ratify the elected moderator","Give three additional support to the elected channel and pay the moderator two gold. Spend two authority.",2,10,()=>{
                        Reward(moderator!,"confidence",2);MandateRelation(s,R("channel")-1,3);s.Legitimacy-=2;
                    },moderator==null || s.Legitimacy<2?"Need the serving moderator and two authority.":null);
                    break;
            }
        }
    }
}

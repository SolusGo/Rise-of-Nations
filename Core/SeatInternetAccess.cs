using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class Stewardship
    {
        void SellerNetwork()
        {
            var market=Site("market");var seller=Worker("seller");
            if(b==null)
            {
                if(Booked&&(Due||market==null||seller==null))
                {Move("rating",-12,100);LostChannel("A listing expired or its seller withdrew.");}
                return;
            }
            CommunityBoard("Regional seller exchange",$"Market #{R("market")} · seller {seller?.PersonalName??"none"} · confidence {R("rating")}/100 · completed sales {R("sales")}\nConnect market residents with a buyer seeking a design commission. One gold passes directly from the buyer to the seller. Verified listings build trust. A lapsed listing costs twelve confidence.",
                "Trusted exchange",R("sales")>=3&&R("rating")>=70,"market","Open the marketplace",()=>Set("rating",50));
            foreach(var place in Sites().Where(x=>x.Kind==B.Marketplace).Take(8))
            {
                var vendor=Willing().FirstOrDefault(c=>c.Position.DistanceTo(place.Position)<=25&&c.Id!=R("last"));
                Choice("list"+place.Id,"List at market #"+place.Id,$"Invite {vendor?.PersonalName??"a local seller"} to offer a local design for {6+era} days.",0,10,()=>{
                    Set("seller",vendor!.Id);Set("market",place.Id);Set("verified",0);Set("due",Day+6+era);
                },!AvailableChannel||vendor==null?"Requires a local seller other than the last vendor.":null);
            }
            Choice("verify","Verify the listing","Spend one administrative gold to check the offer. Gain ten confidence on sale instead of two.",1,15,
                ()=>Set("verified",1),!Booked||R("verified")>0?"Requires an unverified listing.":null);
            if(!Booked||seller==null||market==null)return;
            foreach(var buyer in Willing().Where(c=>c!=seller&&c.Wealth>=3).OrderByDescending(c=>c.Position.DistanceTo(market.Position)).Take(8))
            {
                bool distant=buyer.Position.DistanceTo(market.Position)>25;
                Choice("sale"+buyer.Id,"Commission for "+buyer.PersonalName,distant?"A distant buyer adds four more confidence.":"A local buyer spends one gold on a design.",0,distant?14:12,()=>{
                    buyer.Wealth-=1;seller.Wealth+=1;Thank(buyer);Set("last",seller.Id);
                    Move("rating",(R("verified")>0?10:2)+(distant?4:0),100);
                    CompleteChannel("sales",seller.PersonalName+" supplied a design to "+buyer.PersonalName+".");
                },R("verified")==0&&R("rating")<40?"Verify the listing while confidence is low.":null);
            }
        }
        void PublicReviews()
        {
            var place=Site("site");
            if(b==null)
            {
                if(Booked&&(Due||place==null))LostChannel("The reviewed service was withdrawn or the survey expired.");
                return;
            }
            CommunityBoard("Citizen review service",$"Site #{R("site")} · independent reviews {R("votes")}/2 · latest score {R("stars")}/5\nInvite two different residents. Scores reflect their happiness, actual building condition and meal coverage. Publish even when criticism is uncomfortable. Excellent services earn local loyalty.",
                "Independent reviews",R("reports")>=3,"reviews","Establish the review service");
            foreach(var site in Sites().Where(x=>x.Kind is B.TownHall or B.Marketplace or B.School or B.MeetingHouse or B.CivicOffice).Take(10))
                Choice("assess"+site.Id,"Assess "+site.Kind+" #"+site.Id,"Invite two reviewers with no workplace conflict.",0,10,()=>{
                    Set("site",site.Id);Set("votes",0);Set("first",0);Set("score",0);Set("due",Day+6+era);
                },!AvailableChannel||site.Id==R("last")?"Alternate services and finish the previous survey.":null);
            if(!Booked||place==null)return;
            foreach(var reviewer in Willing().Where(c=>c.Id!=R("first")&&c.Workplace!=place.Id).Take(8))
            {
                int stars=Math.Clamp((int)(reviewer.Happiness/35+place.Health/sim.MaxStructureHealth(place)*2)+(Meals?1:0),1,5);
                Choice("ask"+reviewer.Id,"Invite "+reviewer.PersonalName,"Record this resident’s independent review.",0,12,()=>{
                    if(R("votes")==0)Set("first",reviewer.Id);Add("votes");Add("score",stars);
                },R("votes")>=2?"Two opinions have been filed.":null);
            }
            Choice("report","Publish the average","Four stars or more grant four loyalty. Fewer than three cost four loyalty.",0,14,()=>{
                Set("stars",R("score")/2);Set("last",place.Id);
                if(sim.SettlementOf(place) is {} town)MandateLoyalty(town,R("stars")>=4?4:R("stars")<3?-4:0);
                CompleteChannel("reports",place.Kind+" received "+R("stars")+" stars.");
            },R("votes")!=2?"Invite two reviewers.":null);
        }

        void WikiEditors()
        {
            var writer=Worker("writer");var editor=Worker("editor");
            if(b==null)
            {
                if(!Booked)return;
                if(writer!=null&&Meals)Add("draft",1+era);
                if(Due)LostChannel("An unverified article expired.");
                return;
            }
            CommunityBoard("Collaborative knowledge archive",$"Writer {writer?.PersonalName??"none"} · editor {editor?.PersonalName??"none"} · draft {R("draft")}/{2*(1+era)} · articles {R("pages")}\nCommission a resident to document an actual national record. A second person checks the source after two writing days. A published article may never be resubmitted.",
                "Verified archive",R("pages")>=4,"archive","Charter an editorial archive");
            var author=Willing().FirstOrDefault();var log=sim.State.History;int shown=0;
            for(int i=log.Count-1;i>=Math.Max(0,log.Count-256)&&shown<8;i--)
            {
                var entry=log[i];int id=i+1;
                if(entry.Nation!=n.Id||id<=R("last")||entry.Kind is not (HistoricalEventKind.Office or HistoricalEventKind.SettlementFounded or HistoricalEventKind.Technology or HistoricalEventKind.StructureCompleted or HistoricalEventKind.Community))continue;
                shown++;
                Choice("entry"+id,"Write about "+entry.Name,entry.Kind+" · day "+entry.Day+". Publishing closes older sources.",0,10,()=>{
                    Set("writer",author!.Id);Set("editor",0);Set("draft",0);Set("source",id);Set("due",Day+7+era);
                },!AvailableChannel||author==null?"Needs an available writer.":null);
            }
            foreach(var person in Willing().Where(c=>c!=writer).Take(6))
                Choice("edit"+person.Id,"Appoint "+person.PersonalName,"Conduct an independent source review.",0,12,
                    ()=>Set("editor",person.Id),!Booked||writer==null||editor!=null||R("draft")<2*(1+era)?"Requires a complete draft and a separate reviewer.":null);
            Choice("publish","Approve the checked article","Thank both contributors and catalogue the verified source.",1,15,()=>{
                Thank(editor);Thank(writer);Set("last",R("source"));CompleteChannel("pages","The archive accepted a checked article.");
            },!Booked||editor==null||writer==null||writer==editor||R("source")>log.Count?"Requires a verified source and both contributors.":null);
        }

        void LiveEvent()
        {
            if(b==null)
            {
                if(!Due)return;
                var host=Worker("host");var guest=Worker("guest");
                int attendance=Willing().Take(24).Count(c=>c!=host&&c.Happiness>=50)+(guest==null?0:2)+R("questions")+era;
                Set("audience",attendance);
                if(host!=null&&Meals&&attendance>=R("need"))
                {
                    Thank(host,5);Thank(guest);Add("reach",attendance);CompleteChannel("broadcasts","The audience contributed to a live programme.");
                }
                else LostChannel("The planned programme missed its audience or lost its host.");
                return;
            }
            var person=Willing().MaxBy(c=>c.Happiness);
            CommunityBoard("Live public programmes",$"Host {Worker("host")?.PersonalName??"none"} · questions {R("questions")}/2 · target {R("need")} · latest audience {R("audience")}\nA scheduled event goes live automatically. Audience points come from willing residents with at least fifty happiness, questions, media reach and the guest. A guest adds two points.",
                "An engaged audience",R("broadcasts")>=3&&R("reach")>=18,"stream","Open a live programme studio");
            foreach(int days in new[]{3,5})
                Choice("slot"+days,days==3?"Small programme":"Public showcase",$"Go live in {days} days for at least {days+era} points.",0,days==3?13:10,()=>{
                    Set("host",person!.Id);Set("guest",0);Set("need",days+era);Set("questions",0);Set("due",Day+days);
                },!AvailableChannel||person==null?"Needs a free host and studio.":null);
            var second=Willing().FirstOrDefault(c=>c.Id!=R("host"));
            Choice("guest","Invite "+second?.PersonalName,"A second public speaker contributes two audience points.",1,14,
                ()=>Set("guest",second!.Id),!Booked||second==null||Worker("guest")!=null?"Invite one guest before the live event.":null);
            Choice("ask","Collect questions","Add an audience question to the programme.",0,12,()=>Add("questions"),
                !Booked||R("questions")>=2||second==null?"Collect up to two questions before the event.":null);
        }
        IEnumerable<Settlement> Outposts()=>sim.VotingTowns(n).Where(x=>!x.Capital&&x.Residents>0&&x.Center.DistanceTo(n.Capital)>=20).Take(12);
        void RemoteGroups()
        {
            var town=Town();
            if(b==null)
            {
                if(!Booked)return;
                if(town==null||town.Residents==0){LostChannel("The district lost its local community.");return;}
                if(R("circle")>0&&Meals&&(town.CapitalAccess||R("courier")>0))Add("connected");
                if(Due)
                {
                    if(R("connected")>=3)
                    {
                        MandateLoyalty(town,5);MandateRelation(s,R("circle")-1,3);Set("last",R("circle"));
                        CompleteChannel("links",town.Name+" completed a regional exchange.");
                    }
                    else LostChannel("The regional exchange lost its connection.");
                }
                return;
            }
            CommunityBoard("Remote interest circles",$"District {town?.Name??"none"} · connected days {R("connected")}/3 · meetings {R("links")}\nChoose a populated outpost at least twenty metres from home. Link a local interest circle for three days through capital access or a dedicated courier. Rotate circles after each successful exchange.",
                "Far-reaching community",R("links")>=3,"network","Create a remote community network");
            foreach(var district in Outposts())
                Choice("link"+district.Id,"Connect "+district.Name,$"Arrange a {6+era}-day exchange with {district.Residents} residents.",0,12,()=>{
                    Set("town",district.Id);Set("circle",0);Set("connected",0);Set("courier",0);Set("due",Day+6+era);
                },!AvailableChannel?"Requires an open network.":null);
            foreach(int group in new[]{1,2,3})
                Choice("circle"+group,"Link "+(PoliticalInterest)(group-1),"Select the day-to-day interest of this exchange.",0,14,
                    ()=>Set("circle",group),!Booked||R("circle")>0||R("last")==group?"Choose a new subject once per exchange.":null);
            Choice("courier","Fund a dedicated courier","Spend one surplus food to support the link even without capital access.",1,town?.CapitalAccess==false?13:0,
                ()=>{Pay(Resource.Food,1);Set("courier",1);},!Booked||R("courier")>0||!Surplus(1)?"Needs an exchange and surplus food.":null);
        }
    }
}

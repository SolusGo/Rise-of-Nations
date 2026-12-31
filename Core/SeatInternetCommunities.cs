using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class Stewardship
    {
        void SharedCafe()
        {
            var host=Site("cafe");
            if(b==null)
            {
                if(!Booked)return;
                if(host==null||Due){LostChannel("The gaming meet ended without a result.");return;}
                if(Meals&&Worker("first")!=null&&Worker("second")!=null)Add("practice");
                return;
            }
            var pair=Willing().OrderBy(c=>c.Id==R("winner")).Take(2).ToArray();
            CommunityBoard("Shared access cafés",$"Café #{R("cafe")} · {Worker("first")?.PersonalName??"open"} v {Worker("second")?.PersonalName??"open"} · practice {R("practice")}/2 · winner {Worker("winner")?.PersonalName??"none"}\nEquip a public room, then run a two-player puzzle meet. Public access supplies one bonus point per day. Individual happiness and a seeded form roll decide the winner.",
                "Café champions",R("matches")>=3,"cafe","Open a café federation");
            foreach(var site in Sites().Where(x=>x.Kind is B.School or B.Marketplace or B.MeetingHouse).Take(8))
                Choice("fit"+site.Id,"Equip "+site.Kind+" #"+site.Id,"Spend three timber on shared equipment.",0,11,
                    ()=>{Pay(Resource.Wood,3,site);Set("cafe",site.Id);},!AvailableChannel||host!=null||!Has(Resource.Wood,3,site)?"Needs an unequipped federation and timber.":null);
            Choice("meet","Schedule a puzzle meet","Invite two willing participants. The previous winner yields a place to newcomers.",0,13,()=>{
                Set("first",pair[0].Id);Set("second",pair[1].Id);Set("practice",0);Set("due",Day+6+era);
            },!AvailableChannel||host==null||pair.Length<2?"Requires an equipped room and two volunteers.":null);
            Choice("play","Resolve the puzzle final","Award the winner six happiness and the other finalist two.",0,15,()=>{
                var a=Worker("first")!;var z=Worker("second")!;
                int Score(Citizen c)=>(int)c.Happiness/10+sim.RandomInt(c.Id*17+Day*29,10)+R("practice");
                int first=Score(a),second=Score(z);var winner=first>=second?a:z;
                Set("winner",winner.Id);Thank(winner,6);Thank(winner==a?z:a,2);
                CompleteChannel("matches",$"{winner.PersonalName} won the final. Score {first} to {second}.");
            },!Booked||host==null||Worker("first")==null||Worker("second")==null||R("practice")<2?"Requires two practice days and both contestants.":null);
        }
        void ArtCommissions()
        {
            var artist=Worker("artist");
            if(b==null)
            {
                if(!Booked)return;
                if(artist!=null&&Meals)Add("work",1+era);
                if(Due)LostChannel("The commission missed its exhibition date.");
                return;
            }
            var nominee=Willing().Where(c=>c.Id!=R("last")).MaxBy(c=>c.Happiness);
            string[] work=["None","Harbour at First Light","Orchard in Winter","The Last Lantern"];
            CommunityBoard("Community art commissions",$"Work {work[R("piece")]} · artist {artist?.PersonalName??"none"} · progress {R("work")}/{3*(1+era)}\nChoose an original subject. Pay a different willing artist for each commission. After three work days choose a public or scholarly exhibition.",
                "Triptych",R("shown")==7,"canvas","Open the artists’ register");
            foreach(int id in new[]{1,2,3})
                Choice("piece"+id,work[id],"Pay "+nominee?.PersonalName+" two gold and provide one timber.",2,(R("shown")&1<<(id-1))==0?12:9,()=>{
                    Pay(Resource.Wood,1);nominee!.Wealth+=2;Set("artist",nominee.Id);Set("work",0);Set("piece",id);Set("due",Day+6+era);
                },!AvailableChannel||nominee==null||!Has(Resource.Wood,1)?"Needs a new artist, timber and a free exhibition.":null);
            foreach(int mode in new[]{1,2})
                Choice("show"+mode,mode==1?"Public exhibition":"Scholarly exhibition",mode==1?"Give four residents three happiness.":"Gain five Scholarship support.",0,13,()=>{
                    if(mode==1){foreach(var person in Willing().Take(4))Thank(person);}
                    else MandateRelation(s,2,5);
                    Set("shown",R("shown")|1<<(R("piece")-1));Set("last",artist!.Id);
                    CompleteChannel("exhibitions",artist.PersonalName+" unveiled "+work[R("piece")]+".");
                },!Booked||artist==null||R("work")<3*(1+era)?"Requires a completed commission and its artist.":null);
        }
        void ModeratorPanel()
        {
            var author=Worker("author");var reader=Worker("reader");
            if(b==null)
            {
                if(Booked&&(Due||author==null||reader==null))LostChannel("The hearing closed before both sides received a decision.");
                return;
            }
            var pair=Willing().Take(2).ToArray();
            CommunityBoard("Community standards panel",$"Author {author?.PersonalName??"vacant"} · reader {reader?.PersonalName??"vacant"} · rule {R("rule")} · statements {R("heard")}/3\nReview a dispute over repeated notices or missing attribution. Hear both sides and apply the published remedy. A ruling outside the rule loses trust.",
                "Both standards upheld",R("resolved")==3,"rules","Publish community standards");
            foreach(int rule in new[]{1,2})
                Choice("case"+rule,rule==1?"1 · Repeated notice":"2 · Missing attribution",
                    rule==1?"The remedy is to merge the notices.":"The remedy is to restore attribution.",0,(R("resolved")&rule)==0?13:10,()=>{
                        Set("author",pair[0].Id);Set("reader",pair[1].Id);Set("rule",rule);Set("heard",0);Set("due",Day+6+era);
                    },!AvailableChannel||pair.Length<2?"Requires two willing parties.":null);
            foreach(int side in new[]{1,2})
            {
                Choice("hear"+side,side==1?"Hear the author":"Hear the reader","Record one public statement.",0,14,
                    ()=>Set("heard",R("heard")|side),!Booked||(R("heard")&side)!=0?"A statement is already recorded or no hearing is active.":null);
                Choice("rule"+side,side==1?"Merge notices":"Restore attribution","Publish this remedy and the parties’ statements.",0,side==R("rule")?16:0,()=>{
                    if(side!=R("rule")){LostChannel("The ruling contradicted published standards.");return;}
                    Set("resolved",R("resolved")|side);Thank(author);Thank(reader);CompleteChannel("rulings","The panel applied its published standard.");
                },!Booked||R("heard")!=3||author==null||reader==null?"Hear both parties first.":null);
            }
        }
        void MemberBenefits()
        {
            var member=Worker("member");
            bool Accepts(Citizen c)=>c.Happiness>=50&&c.Wealth>=4;
            if(b==null)
            {
                if(!Booked)return;
                if(member==null||!Accepts(member))
                {Set("due",0);Report("Voluntary withdrawal","The membership ended without a charge.");return;}
                if(!Due)return;
                if(R("ready")==0||!Surplus(1)){LostChannel("No benefit was available. The member paid nothing.");return;}
                Pay(Resource.Food,1);member.Wealth-=1;n.Store(Resource.Gold,1,float.PositiveInfinity);Thank(member,6);
                Add("periods");CompleteChannel("renewals",member.PersonalName+" renewed and received the community benefit.");
                if(R("periods")<3&&Accepts(member)){Set("ready",0);Set("due",Day+4+era);}
                return;
            }
            CommunityBoard("Voluntary membership service",$"Member {member?.PersonalName??"none"} · renewals {R("periods")}/3 · benefit ready {R("ready")}\nInvite a willing resident with at least four gold and fifty happiness. Each cycle exchanges one personal gold for one surplus food and six happiness. A member may withdraw without charge. Consent lapses after three renewals.",
                "Three renewals",R("renewals")>=3,"club","Establish voluntary memberships");
            foreach(var person in Willing().Where(Accepts).Take(8))
                Choice("join"+person.Id,"Accept "+person.PersonalName,"Enrol for at most three benefit cycles.",0,10,()=>{
                    Set("member",person.Id);Set("periods",0);Set("ready",0);Set("due",Day+4+era);
                },!AvailableChannel?"Requires an open place.":null);
            Choice("prepare","Arrange the benefit","Check the food reserve now. Payment and delivery occur together at renewal.",0,13,
                ()=>Set("ready",1),!Booked||R("ready")>0||!Surplus(1)?"Needs an enrolled member and surplus food.":null);
            Choice("leave","End membership","Cancel future benefits immediately without a fee.",0,0,
                ()=>{Set("due",0);Set("member",0);Set("ready",0);},!Booked?"No active subscription.":null);
        }
        void Ambassadors()
        {
            var face=Worker("face");var host=Site("host");
            if(b==null)
            {
                if(!Booked)return;
                if(face==null||host==null){LostChannel("The partnership lost its host or representative.");return;}
                if(Meals&&face.Happiness>=50)Add("days");
                if(!Due)return;
                if(R("days")<3||R("disclosed")==0){LostChannel("An unsupported or undisclosed sponsorship lost confidence.");return;}
                Set("last",face.Id);Thank(face,4);
                if(sim.SettlementOf(host) is {} town)MandateLoyalty(town,3);
                CompleteChannel("campaigns",face.PersonalName+" completed a public partnership with "+host.Kind+".");return;
            }
            CommunityBoard("Public ambassadors",$"Representative {face?.PersonalName??"vacant"} · host #{R("host")} · partnership days {R("days")}/3 · disclosure {R("disclosed")}\nNominate a respected resident to represent a school, civic office or town hall. Disclose the arrangement and maintain three days of support. Rotate after each campaign.",
                "Public partnerships",R("campaigns")>=3,"bureau","Open the ambassador bureau");
            foreach(var person in Willing().Where(c=>c.Id!=R("last")).OrderByDescending(c=>c.Happiness+c.ServiceDays).Take(5))
                Choice("face"+person.Id,"Invite "+person.PersonalName,"Nominate a prominent resident for the next campaign.",0,face==null||face.Id==R("last")?12:0,
                    ()=>Set("face",person.Id),!AvailableChannel||face==person?"Choose a new representative between campaigns.":null);
            foreach(var site in Sites().Where(x=>x.Kind is B.School or B.TownHall or B.CivicOffice).Take(8))
                Choice("host"+site.Id,"Represent "+site.Kind+" #"+site.Id,"Start the public partnership.",1,14,()=>{
                    Set("host",site.Id);Set("days",0);Set("disclosed",0);Set("due",Day+5+era);
                },!AvailableChannel||face==null||face.Id==R("last")?"Needs a fresh nomination.":null);
            Choice("disclose","Publish the partnership","Disclose the institution and the named representative.",0,16,()=>Set("disclosed",1),
                !Booked||R("disclosed")>0?"No unpublished partnership.":null);
        }
    }
}

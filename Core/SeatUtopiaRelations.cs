namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class UtopiaOffice
    {
        bool Contact(int other)=>sim.HasDiplomacy && (uint)other<sim.State.Nations.Count && other!=Id && sim.ValidParties(Id,other) &&
            sim.KnowsNation(Id,other) && sim.KnowsNation(other,Id);
        bool Partner(int other)=>Contact(other) && !sim.MayFight(Id,other);
        int Other=>V("partner")-1;
        void Invite(Nation country,TreatyKind kind)
        {
            Offer("invite-"+country.Id,$"Invite {country.Name} · {kind}","Request a sixteen-day agreement through ordinary diplomacy. The other government may decline.",0,
                !Ready || V("wait")>0?"Need an open office and a free diplomatic invitation.":null,n.Computer?55:0,()=>
            {
                var proposal=sim.ProposeTreaty(Id,country.Id,kind);
                if(proposal.Problem!=null)return proposal.Problem;
                Set("wait",4);return "The diplomatic proposal was sent.";
            });
        }
        void Mediation()
        {
            if(Review)
            {
                if(V("wait")>0)Add("wait",-1);
                if(!Busy)return;
                int partner=Other;
                if(!Contact(partner) || Volunteer("mediator")==null){Finish(false,"accords","Contact or the mediator was lost.");return;}
                if(Partner(partner) && sim.LiveTreaties(Id,partner,TreatyKind.NonAggression).Any(x=>x.Id==V("agreement")))Add("observed");
                else {Finish(false,"accords","The peace undertaking was broken.");return;}
                if(Last)
                {
                    sim.ChangeRelation(partner,Id,4,-5,"Completed peaceful mediation");
                    sim.ChangeRelation(Id,partner,3,-5,"Completed peaceful mediation");
                    Set("last",V("agreement"));Set("benefit",4+Grade);
                    Finish(true,"accords",$"{sim.State.Nations[partner].Name} and the federation observed the accord for four days.");
                }
                return;
            }
            var mediator=Pool().MaxBy(x=>x.Happiness);
            Show("Dispute mediation service",$"Negotiator {Volunteer("mediator")?.PersonalName??"vacant"} · Agreement #{V("agreement")} · Days observed {V("observed")}/4 · Accords {V("accords")}\n"+
                "Invite a ceasefire where legal. Ratify a non-aggression pact and observe it for four days to reduce bilateral grievances. Training slows during mediation.",
                "Mediate three accords",V("accords")>=3,"Negotiations failed. Restore contact and secure a fresh non-aggression pact.");
            Charter("mediation","Establish a peace office","Use ordinary diplomatic consent to settle disputes without force.",3);
            foreach(var country in sim.State.Nations.Where(x=>Contact(x.Id)).Take(6))
            {
                int other=country.Id;
                if(sim.MayFight(Id,other)){Invite(country,TreatyKind.WhitePeace);continue;}
                var pact=sim.LiveTreaties(Id,other,TreatyKind.NonAggression).FirstOrDefault();
                if(pact==null){Invite(country,TreatyKind.NonAggression);continue;}
                Offer("observe-"+other,"Observe the pact with "+country.Name,$"{mediator?.PersonalName} will witness compliance for four days.",0,
                    !Ready || mediator==null || pact.Id<=V("last")?"Need a willing mediator and a new treaty.":null,75,()=>
                {Set("partner",other+1);Set("mediator",mediator!.Id);Set("agreement",pact.Id);Set("days",4);Set("observed",0);return "Joint observation began.";});
            }
            Offer("replace","Transfer mediation duties","Appoint another available mediator.",1,
                !Busy || mediator==null || mediator.Id==V("mediator")?"Need another willing mediator during an accord.":null,0,()=>
            {Set("mediator",mediator!.Id);return "A new witness was appointed.";});
            Reset("Recall mediation delegates");
        }

        void Knowledge()
        {
            if(Review)
            {
                if(V("wait")>0)Add("wait",-1);
                if(!Busy)return;
                int partner=Other;
                var writer=Volunteer("writer");
                if(!Partner(partner) || writer==null || !sim.LiveTreaties(Id,partner,TreatyKind.ResearchPact).Any() || sim.TradeRestricted(Id,partner))
                {Finish(false,"papers","The co-author or research agreement was lost.");return;}
                if(!Last)return;
                var ally=sim.State.Nations[partner];
                sim.ExchangeScienceIdea(ally,ResearchField.Scholarship,"Open research proceedings");
                sim.ExchangeScienceIdea(n,ResearchField.Scholarship,"Open research proceedings");
                Teach(writer,5+Grade);
                sim.ChangeRelation(partner,Id,V("translate")>0?5:2,-1,"Open research proceedings");
                if(V("translate")==0){Cheer(writer,-3);S.Trust=Math.Max(0,S.Trust-3);}
                Set("benefit",4+Grade);Finish(true,"papers",$"{writer.PersonalName} and {ally.Name} published a joint paper.");
                return;
            }
            var author=Pool().MaxBy(x=>x.CareerStudy?.Work??x.Age);
            Show("Open proceedings",$"Completed studies {n.Research.Completed.Count} · Published papers {V("papers")} · Editor {Volunteer("writer")?.PersonalName??"vacant"} · Translation {V("translate")}/1\n"+
                "Share each completed discovery once through a research pact. Publication supports research and diplomatic trust. Without translation the author loses three happiness and the government three trust.",
                "Publish four papers",V("papers")>=4,"The editorial partnership broke down. Review the issue and seek an active research pact.");
            Charter("exchange","Fund a knowledge office","Invite research partners to an openly accessible scholarly journal.",4);
            foreach(var country in sim.State.Nations.Where(x=>Partner(x.Id)).Take(6))
            {
                if(!sim.LiveTreaties(Id,country.Id,TreatyKind.ResearchPact).Any()){Invite(country,TreatyKind.ResearchPact);continue;}
                Offer("publish-"+country.Id,"Co-publish with "+country.Name,$"{author?.PersonalName} · Three days of editorial work.",0,
                    !Ready || author==null || n.Research.Completed.Count<=V("papers") || sim.TradeRestricted(Id,country.Id)?
                    "Need an unpublished discovery and unrestricted exchange.":null,76,()=>
                {Set("partner",country.Id+1);Set("writer",author!.Id);Set("translate",0);Set("days",3);return "Editorial work began.";});
            }
            Offer("translate","Translate for local readers","Avoid cultural exclusion and gain additional diplomatic goodwill.",2,
                !Busy || V("translate")>0?"Need an untranslated paper.":null,82,()=>{Set("translate",1);return "Translation prepared.";});
            Reset("Withdraw a joint paper");
        }

        void Friendship()
        {
            bool Open(int p)=>Partner(p) && (sim.LiveTreaties(Id,p,TreatyKind.NonAggression).Any() ||
                sim.LiveTreaties(Id,p,TreatyKind.ResearchPact).Any() || sim.LiveTreaties(Id,p,TreatyKind.DefensiveAlliance).Any());
            Citizen? Guest(int p,int id)=>Open(p) && sim.CareVolunteer(sim.State.Nations[p],id) is {} guest && sim.CanSeeCitizen(Id,guest)?guest:null;
            if(Review)
            {
                if(V("wait")>0)Add("wait",-1);
                int current=0;
                for(int i=0;i<4;i++)
                {
                    if(V("term"+i)==0)continue;
                    if(Volunteer("host"+i)==null || Guest(V("nation"+i)-1,V("friend"+i))==null)Set("term"+i,0);
                    else {Add("term"+i,-1);if(V("term"+i)>0)current++;}
                }
                Set("active",current);
                if(!Busy)return;
                var a=Volunteer("delegate");var z=Guest(Other,V("guest"));
                if(a==null || z==null){Finish(false,"links","An exchange lost consent, visibility or diplomatic protection.");return;}
                if(Last)
                {
                    int slot=Enumerable.Range(0,4).MinBy(i=>V("term"+i));
                    Set("nation"+slot,Other+1);Set("friend"+slot,z.Id);Set("host"+slot,a.Id);Set("term"+slot,10+Grade);Add("active");
                    Cheer(a,4);Cheer(z,4);sim.ChangeRelation(Other,Id,3,-1,"A citizen friendship exchange");
                    Finish(true,"links",$"{a.PersonalName} and {z.PersonalName} completed an exchange.");
                }
                return;
            }
            bool Free(int id)=>Enumerable.Range(0,4).All(i=>V("term"+i)==0 || (V("host"+i)!=id && V("friend"+i)!=id));
            var host=Pool().FirstOrDefault(c=>Free(c.Id));
            var names=Enumerable.Range(0,4).Where(i=>V("term"+i)>0).Select(i=>$"{Volunteer("host"+i)?.PersonalName??"vacant"} ↔ "+
                $"{Guest(V("nation"+i)-1,V("friend"+i))?.PersonalName??"out of contact"} · {V("term"+i)} days");
            Show("Citizen friendship network",$"Live links {V("active")}/4 · Exchanges {V("links")}\n"+string.Join("\n",names)+
                "\nWith a friendly treaty, pair willing residents across borders for two days. Each visible connection supports influence and improves relations. Loss of visibility ends the connection.",
                "Maintain three simultaneous friendships",V("active")>=3,"Exchange interrupted. Re-establish contact before making another match.");
            Charter("friendship","Open a friendship office","Link visible civilian volunteers from consenting treaty partners.",3);
            foreach(var partner in sim.State.Nations.Where(x=>Partner(x.Id)).Take(5))
            {
                if(!Open(partner.Id)){Invite(partner,TreatyKind.NonAggression);continue;}
                foreach(var guest in sim.Trials(partner).Where(c=>Free(c.Id) && Guest(partner.Id,c.Id)!=null).Take(2))
                    Offer("pair-"+guest.Id,$"{host?.PersonalName??"Vacancy"} ↔ {guest.PersonalName}",$"{partner.Name} · Two-day exchange. Lasts {10+Grade} days.",1,
                        !Ready || host==null || V("active")>=4?"Need available partners and an empty slot.":null,77,()=>
                    {Set("delegate",host!.Id);Set("partner",partner.Id+1);Set("guest",guest.Id);Set("days",2);return "Correspondence began.";});
            }
            Offer("renew","Renew the oldest link","Give the oldest active friendship four extra days, up to fourteen.",1,
                V("active")==0 || !Ready || !Enumerable.Range(0,4).Any(i=>V("term"+i) is >0 and <=10)?"Need a link with ten days or less.":null,45,()=>
            {int i=Enumerable.Range(0,4).Where(i=>V("term"+i)>0).MinBy(i=>V("term"+i));Add("term"+i,4);return "Correspondence renewed.";});
            Reset("Close the new exchange");
        }
    }
}

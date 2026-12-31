namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class CulturalOffice
    {
        void RememberPublicWork()
        {
            (int a,int b,int c)=S.Number switch
            {
                413=>(V("district"),V("facade"),V("theme",(int)n.Profile!.Architecture)),
                414=>(V("artist"),V("statues"),V("source")),
                415=>(V("strings"),V("winds"),V("rhythm")),
                417=>(V("host"),V("last"),V("attendance")),418=>(V("artist"),V("role")+1,V("coach")),
                419=>(V("site"),V("conserved"),0),
                420=>(V("signature0"),V("signature1"),V("last")),
                421=>(V("plant"),V("target"),V("product")),
                422=>(V("artist"),V("last"),V("learner")),
                425=>(V("writer"),V("partner"),V("published")),
                _=>(0,0,0)
            };
            Set("artistA",a);Set("artistB",b);Set("artistC",c);
        }
    }
    private sealed partial class CulturalWork
    {
        bool CulturalPact(int id)=>Partner(id) && sim.LiveTreaties(n.Id,id,TreatyKind.ResearchPact).Any();
        bool LocalHeadline(int key)=>key>0 && key<=sim.State.History.Count && sim.State.History[key-1].Nation==n.Id;
        bool SuitableFacade(int town,int site,int design)=>Town(town)!=null && Site(site) is {} x && x.Settlement==town &&
            x.Design?.Protected!=true && x.Improvement==null && x.Architecture==(ArchitectureTheme)design && x.Health>=.9f*sim.MaxStructureHealth(x);
        bool LocalLearner(int id,Settlement town)=>sim.State.Citizens.TryGetValue(id,out var person) && person.Nation==n.Id &&
            person.Health>0 && sim.AtHomeIn(person,town) && person.Position.DistanceTo(town.Center)<=23+4*Grade;
        internal void Entertainment()
        {
            if(board==null){ReviewEntertainment(FinalReview());return;}
            int x=V("artistA"),y=V("artistB"),z=V("artistC");
            bool available=Citizen(x)!=null;
            switch(S.Number)
            {
                case 413:
                    Propose("tour","Arrange an architecture walk","Retain the last redesigned façade at 90% integrity without further works or landmark protection. Two days of walks earn Property support.",1,87,
                        SuitableFacade(x,y,z),"Complete a district design with one intact, accessible façade.",2,x,y,V("districts"),z);
                    break;
                case 414:
                    var assistant=People().FirstOrDefault(c=>c.Id!=x);
                    Propose("study","Teach stone finishing",$"Commit one stone for {assistant?.PersonalName}. Over two days, the original sculptor teaches finishing techniques. A historical source adds one experience.",1,86,
                        available && assistant!=null && Nearby(Resource.Stone,1),"Unveil a sculpture with an available instructor, assistant and stone.",
                        2,x,assistant?.Id??0,y,z,()=>Spend(Resource.Stone,1));
                    break;
                case 415:
                    Propose("rest","Protect rehearsal time","Schedule two quiet days with the same three sections. A new booking interrupts the break. Reduce each performer’s fatigue by twelve.",1,90,
                        available && Citizen(y)!=null && Citizen(z)!=null && V("days")==0,"Complete a concert with all three musicians and a clear schedule.",
                        2,x,y,V("concerts"),z,incompatible:["piece-0","piece-1","piece-2","piece-3"]);
                    break;
                case 416:
                    var critic=People().FirstOrDefault(c=>c.Id!=V("comic"));
                    Propose("reply","Invite an audience reply","The comic and one independent reader revisit the actual headline over two days. Ease three tension and restore public trust. Keep the stage free.",1,88,
                        V("pressure")>0 && V("risk")==0 && Citizen(V("comic"))!=null && LocalHeadline(V("used")) && critic!=null && V("days")==0,
                        "Finish a pointed show with its headline, a listener and a free stage.",2,V("comic"),critic?.Id??0,V("shows"),V("used"),incompatible:["headline-*"]);
                    break;
                case 417:
                    Propose("hostfee","Thank the neighbourhood host","Keep the festival host in the organising district for two days. Transfer two gold from the fee to the host. Attendance sets the district loyalty bonus.",2,88,
                        available && Town(y)!=null,"Complete a local festival and retain the host.",2,x,y,V("festivals"),z);
                    break;
                case 418:
                    Propose("residual","Offer a second engagement","Retain the last successful performer for a two-day workshop. Pay the performer two gold and award extra experience for unaided casting.",2,87,
                        available,"Successfully cast a willing performer.",2,x,y,V("roles"),z,incompatible:["sign-*"]);
                    break;
                case 419:
                    var guide=People().FirstOrDefault();
                    Propose("openhouse","Host a conservation visit","Retain the latest protected building at full integrity and its guide for two days. A visit earns regional support and an entry in local history.",2,88,
                        Site(x)?.Design?.Protected==true && guide!=null,"Complete a conservation grant and retain the protected property and a guide.",2,x,guide?.Id??0,y);
                    break;
                case 420:
                    Propose("seal","Weatherproof the mural","Commit a timber to protect the work. Keep the first two signatories in the neighbourhood for two days. The pair gains morale and the district gains loyalty.",1,87,
                        available && Citizen(y)!=null && Town(z)!=null && Nearby(Resource.Wood,1),
                        "Complete a mural and retain two signers and local timber.",2,x,y,V("murals"),z,()=>Spend(Resource.Wood,1));
                    break;
                case 421:
                    Propose("renew","Verify the supply promise",$"Maintain at least {y} {(Resource)z} at the advertised plant for two days. Success restores two trade days. A shortage ends the campaign early.",1,88,
                        V("lift")>=3 && V("days")==0 && Site(x) is {} plant && sim.SiteOperational(plant) && y>0 && z<Nation.ResourceCount && n.Production[z]>=y,
                        "Substantiate a campaign and retain production and three days of coverage.",2,x,y,V("campaigns"),z,incompatible:["pitch-*"]);
                    break;
                case 422:
                    Propose("puppets","Leave a teaching kit","Use a timber to prepare puppets for the first learner. Keep the performer at the outpost for two days. The pupil gains morale and the school earns regional support.",1,88,
                        available && Town(y) is {} host && LocalLearner(z,host) && Nearby(Resource.Wood,1),"Reach an outlying pupil with the puppeteer and retain one timber.",
                        2,x,y,V("visits"),z,()=>Spend(Resource.Wood,1),incompatible:["visit-*"]);
                    break;
                case 423:
                    Propose("rights","Share the authors’ fee","Pay one gold each to the three chapter writers after a two-day reading with their original sources. Keep the story circle free.",3,92,
                        V("days")==0 && V("chapters")==3 && V("bound")==V("volumes") &&
                        Enumerable.Range(0,3).All(i=>Citizen(V("writer"+i))!=null && LocalHeadline(V("story"+i))),
                        "Publish with three contributors, three verified chapters and no later manuscript.",
                        2,V("writer0"),V("writer1"),V("volumes"),V("writer2"),incompatible:["story"]);
                    break;
                case 424:
                    var inspector=People().FirstOrDefault();
                    Propose("drain","Close the entrance for maintenance","For two days, serve only the existing queue, at its agreed fare. Keep the rides and inspector available. Remove three wear after the review.",1,90,
                        V("queue")>0 && V("wear")>0 && V("risk")==0 && V("rides")>0 && Site(V("host"))!=null && inspector!=null,
                        "Serve the first visitors and retain a working venue with a queue.",2,V("host"),inspector?.Id??0,V("visitors"),V("rides"),
                        incompatible:["build","service","fare","close"]);
                    break;
                case 425:
                    Propose("royalty","Settle the overseas royalty","Maintain the publishing pact and original writer for two days. Two gold from this fee go to the author. The publisher builds trust abroad without charging a foreign treasury.",2,90,
                        available && CulturalPact(y-1),"Complete a translation under a continuing research pact and retain the author.",
                        2,x,y,V("exports"),z);
                    break;
            }
        }
        void ReviewEntertainment(bool last)
        {
            switch(S.Number)
            {
                case 413:
                    if(!SuitableFacade(A,B,C))End(false,"The façade was altered, damaged or protected.");
                    else if(last){Support(PoliticalInterest.Property,4);End(true,"District walks earned property owners’ support.",1);}
                    break;
                case 414:
                    if(Citizen(A) is not {} mentor || Citizen(B) is not {} apprentice || C>0 && !LocalHeadline(C))
                        End(false,"The class lost a participant or its source.");
                    else if(last){Exert(mentor,6);apprentice.Experience=Math.Min(100,apprentice.Experience+(C==0?2:3));End(true,"The assistant completed a carving study.",1);}
                    break;
                case 415:
                    if(V("days")>0 || Citizen(A) is not {} first || Citizen(B) is not {} second || Citizen(C) is not {} third)
                        End(false,"Another booking or withdrawal interrupted recovery.");
                    else if(last){Exert(first,-12);Exert(second,-12);Exert(third,-12);End(true,"The three sections are rested.",2);}
                    break;
                case 416:
                    if(Citizen(A)==null || Citizen(B) is not {} critic || !LocalHeadline(C) || V("days")!=0 || V("used")!=C)
                        End(false,"New material displaced the listener response.");
                    else if(last){Set("pressure",Math.Max(0,V("pressure")-3));Cheer(critic,4);End(true,"Listeners answered the earlier satire.",2);}
                    break;
                case 417:
                    if(Citizen(A) is not {} host || Town(B) is not {} area || !sim.AtHomeIn(host,area))
                        End(false,"The festival host left the district.");
                    else if(last){host.Wealth+=2;MandateLoyalty(area,1+C/5);End(true,$"The host was paid for welcoming {C} visits.");}
                    break;
                case 418:
                    if(Citizen(A) is not {} performer || V("artist")==A)
                        End(false,"The artist withdrew or accepted another audition.");
                    else if(last)
                    {
                        performer.Wealth+=2;performer.Experience=Math.Min(100,performer.Experience+(C==0?3:1));
                        End(true,"The performer received two gold for the second engagement.",1);
                    }
                    break;
                case 419:
                    if(Site(A) is not {} building || building.Design?.Protected!=true || building.Health<sim.MaxStructureHealth(building)-.01f || Citizen(B)==null)
                        End(false,"The property or guide was unavailable or the building needs repairs.");
                    else if(last)
                    {
                        Support(PoliticalInterest.Regional,4);Publish("Conservation visit",$"The {building.Kind} was opened to visitors.",building.Position,A);
                        End(true,"The preserved property gained local backing.");
                    }
                    break;
                case 420:
                    if(Town(C) is not {} town || Citizen(A) is not {} a || Citizen(B) is not {} b || !sim.AtHomeIn(a,town) || !sim.AtHomeIn(b,town))
                        End(false,"The original signatories no longer represent the neighbourhood.");
                    else if(last){Cheer(a,3);Cheer(b,3);MandateLoyalty(town,2);End(true,"The mural was protected by two residents.");}
                    break;
                case 421:
                    if(V("days")!=0 || Site(A) is not {} factory || !sim.SiteOperational(factory) || n.Production[C]<B)
                    {Set("lift",0);End(false,"The promised supply lapsed or a new campaign displaced the old one.",-2);}
                    else if(last){Set("lift",Math.Min(8,V("lift")+2));End(true,"The agency verified two more productive days.");}
                    break;
                case 422:
                    if(Town(B) is not {} district || Citizen(A) is not {} traveller || traveller.Position.DistanceTo(district.Center)>12 ||
                        !sim.SameShore(traveller.Position,district.Center) || !LocalLearner(C,district))
                        End(false,"The lesson ended before the handover.");
                    else if(last){Cheer(sim.State.Citizens[C],5);Support(PoliticalInterest.Regional,3);End(true,"A local pupil received the teaching kit.");}
                    break;
                case 423:
                    if(V("days")!=0 || Citizen(A) is not {} author || Citizen(B) is not {} writer || Citizen(C) is not {} editor ||
                        !Enumerable.Range(0,3).All(i=>LocalHeadline(V("story"+i))))
                        End(false,"The reading lost a contributor or an original source.");
                    else if(last){author.Wealth++;writer.Wealth++;editor.Wealth++;End(true,"All three contributors were paid once.",1);}
                    break;
                case 424:
                    if(V("host")!=A || V("rides")!=C || Site(A) is not {} site || !sim.SiteOperational(site) || Citizen(B)==null)
                        End(false,"The park changed during inspection.");
                    else if(last)
                    {
                        Set("wear",Math.Max(0,V("wear")-3));if(V("wear")<8 && V("queue")<8)Set("risk",0);
                        End(true,"Maintenance ended. New visitors may queue again.");
                    }
                    break;
                case 425:
                    if(!CulturalPact(B-1) || Citizen(A) is not {} creator)End(false,"The pact ended or the author withdrew. No royalty was issued.");
                    else if(last){creator.Wealth+=2;sim.ChangeRelation(B-1,n.Id,2,0,"Royalty settled");End(true,$"Edition {C} earned its writer two gold.",1);}
                    break;
            }
        }
    }
}

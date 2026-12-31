namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class ArtsCouncil
    {
        // Preserve the contributors and location even when a new commission opens.
        void Remember()
        {
            (int a,int z,int c)=s.Number switch
            {
                401=>(R("last"),R("region"),R("style")),402=>(R("actor"),R("crew"),R("piece")),
                403=>(R("curator"),R("hall"),R("active")),404=>(R("student"),R("tutor"),R("tradition")),
                405=>(R("writer"),R("player"),R("review")),406=>(R("author"),R("piece"),R("school")),
                407=>(R("returnLead"),R("to"),0),408=>(R("role0"),R("role1"),R("stage")),410=>(R("dancer0"),R("region"),R("form")),
                411=>(R("artist"),R("editor"),R("director")),412=>(R("photographer"),(R("plates")-1)%6+1,0),
                _=>(0,0,0)
            };
            Set("castA",a);Set("castB",z);Set("castC",c);
        }
    }
    private sealed partial class CulturalWork
    {
        bool PrimarySource(string slot)
        {
            long key=V(slot+"Hi")*10000L+V(slot+"Lo");
            return key>0 && key<=sim.State.History.Count && sim.State.History[(int)key-1].Nation==n.Id;
        }
        IEnumerable<Citizen> Audience(Point at,int reach)=>sim.CareNeighbours(n,at,reach).Where(x=>x.Happiness>=40);
        void SettleArt(bool ok,string why)
        {
            Set("strain",Math.Clamp(V("strain")+(ok?-1:2),0,12));End(ok,why,ok?1:-1);
        }
        internal void Arts()
        {
            if(board==null){ReviewArts(FinalReview());return;}
            int x=V("castA"),y=V("castB"),z=V("castC");
            bool first=Citizen(x)!=null,pair=first && Citizen(y)!=null && x!=y;
            switch(S.Number)
            {
                case 401:
                    var town=Town(y);
                    var model=town==null?null:People().FirstOrDefault(c=>c.Id!=x && c.Position.DistanceTo(town.Center)<28+Grade*4 && (c.LastClothedDay==0 || Day-c.LastClothedDay>=5));
                    Propose("alter","Fit a district sample",$"Spend one textile and two days on {model?.PersonalName}. Keep the client nearby and the adopted style in favour to extend clothing coverage.",1,14,
                        model!=null && Nearby(Resource.Textiles,1) && V("preference"+y%4)==z,"Need a local client, one textile and an adopted style.",
                        2,model?.Id??0,y,V("collections"),z,()=>Spend(Resource.Textiles,1));
                    break;
                case 402:
                    Propose("matinee","Host a cast discussion","Keep both contributors available for two days. A free screening brings up to twelve local spectators four happiness and costs the crew six fatigue.",2,15,
                        pair,"Release a film and retain both cast and crew.",2,x,y,V("films"),z);
                    break;
                case 403:
                    Propose("docent","Train a museum guide","The last curator spends two days explaining the original case at its gallery. Require reliable meals and a verified domestic record for Scholarship support.",2,13,
                        first && Site(y)!=null && PrimarySource("case"+z) && n.MealCoverage>=.95f,
                        "Complete an exhibition with its venue, record, curator and meals intact.",2,x,y,V("shows"),z);
                    break;
                case 404:
                    Propose("duet","Exchange teaching roles","Let a recital student lead two days of practice with the original teacher. Keep both below 65 fatigue to earn student experience and tutor confidence.",1,14,
                        pair,"Complete a recital with both participants available.",2,x,y,V("recitals"),z);
                    break;
                case 405:
                    var understudy=People().FirstOrDefault(c=>c.Id!=x && c.Id!=y);
                    Propose("standin","Coach an understudy",$"Keep {understudy?.PersonalName} alongside the lead player for two days. A successful performance review increases the understudy’s experience gain.",2,14,
                        pair && understudy!=null && z>=12,"Stage a well-received play and find a third participant.",2,y,understudy?.Id??0,V("plays"),z);
                    break;
                case 406:
                    Propose("annotate","Publish a teaching copy","Consume one timber to prepare an annotated edition over two days with the original writer. Pay the writer two gold from the fee and earn Scholarship support.",2,16,
                        first && Nearby(Resource.Wood,1),"Retain a published author and one local timber.",2,x,y,V("books"),z,()=>Spend(Resource.Wood,1));
                    break;
                case 407:
                    var stage=Site(y);
                    bool nearby=stage!=null && Citizen(x) is {} performer && performer.Position.DistanceTo(sim.BuildingEntrance(stage))<10;
                    Propose("residence","Extend a touring stop","Spend one prop on a two-day residency. Keep the last performer within ten metres of the original venue to gain three reputation.",1,18,
                        V("due")==0 && nearby && V("props")>0,"Retain a prop and the travelling performer at a completed stop.",
                        2,x,y,V("stops"),commit:()=>S.Add("props",-1),incompatible:["visit*"]);
                    break;
                case 408:
                    Propose("salvage","Recover the opera scenery","Two original cast members dismantle the scenery over two days. A chamber set saves one timber on the next staging, a grand set two. Both take ten fatigue.",1,15,
                        pair && V("scenery")==0,"Complete an opera and retain the two principal performers.",2,x,y,V("operas"),z);
                    break;
                case 409:
                    Propose("exchange","Exchange studio techniques","After a joint exhibition, retain both studios and their artists for two days with reliable meals. Transfer up to four progress from the quicker workshop to the slower one.",1,15,
                        x==V("artist0") && y==V("artist1") && pair && n.MealCoverage>=.95f,
                        "Complete a joint movement and retain its studios.",2,x,y,V("joint"));
                    break;
                case 410:
                    Propose("danceclass","Teach the regional form","Keep the lead dancer available for two days. A local class with two other residents improves loyalty. A visiting tradition earns additional goodwill.",1,14,
                        first && Town(y)!=null,"Stage a dance and retain its region and lead performer.",2,x,y,V("dances"),z);
                    break;
                case 411:
                    Propose("credits","Prepare a production study","Retain the illustrator, editor and director for two days. Each spends four fatigue annotating the finished work for local artists. Improves Industry support.",2,14,
                        pair && Citizen(z)!=null,"Release a short and retain the three creators.",2,x,y,V("shorts"),z);
                    break;
                case 412:
                    var archivist=People().FirstOrDefault(c=>c.Id!=x);
                    Propose("proof","Check the caption",$"Have {archivist?.PersonalName} verify the last plate against its historical record over two days. Restore one unused exposure without duplicating the picture.",1,14,
                        first && archivist!=null && y>0 && PrimarySource("photo"+(y-1)) && V("frames")<3+Grade,
                        "Retain the photograph, its maker and an independent reader with spare plate capacity.",2,x,archivist?.Id??0,V("plates"),y);
                    break;
            }
        }
        void ReviewArts(bool last)
        {
            if(Citizen(A) is not {} principal){SettleArt(false,"A participant withdrew. Arrange a fresh commission.");return;}
            switch(S.Number)
            {
                case 401:
                    if(Town(B) is not {} place || principal.Position.DistanceTo(place.Center)>=28+Grade*4 || V("town"+B%4)!=B ||
                        V("preference"+B%4)!=C || principal.LastClothedDay!=0 && Day-principal.LastClothedDay<5)
                        SettleArt(false,"The fitting lost its client or the preference changed.");
                    else if(last){principal.LastClothedDay=Day;Cheer(principal,4);SettleArt(true,"A new client adopted the regional design.");}
                    break;
                case 402:
                    if(Citizen(B) is not {} crew)SettleArt(false,"The cast could no longer present the film.");
                    else if(last)
                    {
                        var crowd=Audience(n.Capital,28+Grade*4).Where(c=>c.Id!=A&&c.Id!=B).Take(12).ToArray();
                        foreach(var guest in crowd)Cheer(guest,4);Exert(crew,6);Exert(principal,6);
                        SettleArt(crowd.Length>0,$"{crowd.Length} spectators attended the free screening.");
                    }
                    break;
                case 403:
                    if(Site(B)==null || !PrimarySource("case"+C) || n.MealCoverage<.95f)SettleArt(false,"Museum access or historical evidence was lost.");
                    else if(last){Support(PoliticalInterest.Scholarship,4);principal.Experience=Math.Min(100,principal.Experience+1);SettleArt(true,"The guide can explain the original case.");}
                    break;
                case 404:
                    if(Citizen(B) is not {} teacher || Math.Max(teacher.Fatigue,principal.Fatigue)>=65)SettleArt(false,"The teaching pair needed rest.");
                    else if(last){principal.Experience=Math.Min(100,principal.Experience+2);Cheer(teacher,5);SettleArt(true,"The recital student led two sessions.");}
                    break;
                case 405:
                    if(Citizen(B) is not {} pupil)SettleArt(false,"The understudy was unavailable.");
                    else if(last){pupil.Experience=Math.Min(100,pupil.Experience+Math.Clamp(C/6,2,5));Exert(principal,8);SettleArt(true,"The understudy learned from the last production.");}
                    break;
                case 406:
                    if(last)
                    {
                        principal.Wealth+=2;Support(PoliticalInterest.Scholarship,3);Publish("Teaching edition","Prepared by "+principal.PersonalName,n.Capital,A);
                        SettleArt(true,"The writer earned two gold from the teaching edition.");
                    }
                    break;
                case 407:
                    if(Site(B) is not {} stage || principal.Position.DistanceTo(sim.BuildingEntrance(stage))>=10 || V("due")>0)
                        SettleArt(false,"The tour moved on before the extension ended.");
                    else if(last){S.Add("reputation",3);SettleArt(true,"The extended engagement earned three reputation.");}
                    break;
                case 408:
                    if(Citizen(B) is not {} cast || Math.Max(cast.Fatigue,principal.Fatigue)>=70)SettleArt(false,"Set recovery lacked a rested crew.");
                    else if(last){Exert(cast,10);Exert(principal,10);Set("scenery",C);SettleArt(true,$"Saved {C} timber for the next stage.");}
                    break;
                case 409:
                    if(V("artist0")!=A || V("artist1")!=B || Citizen(B)==null || n.MealCoverage<.95f)
                        SettleArt(false,"A studio closed or meal provision failed.");
                    else if(last)
                    {
                        int delta=Math.Clamp((V("work0")-V("work1"))/2,-4,4);
                        S.Add("work0",-delta);S.Add("work1",delta);Support(PoliticalInterest.Labour,2);
                        SettleArt(true,$"Artists redistributed {Math.Abs(delta)} progress and gained Labour support.");
                    }
                    break;
                case 410:
                    if(Town(B) is not {} town || Audience(town.Center,26+Grade*4).Count(c=>c.Id!=A)<2)SettleArt(false,"Too few residents joined the class.");
                    else if(last){MandateLoyalty(town,C==1+B%3?2:4);Cheer(principal,3);SettleArt(true,"Residents learned the regional form.");}
                    break;
                case 411:
                    if(Citizen(B) is not {} editor || Citizen(C) is not {} director)SettleArt(false,"The production team dispersed.");
                    else if(last){Exert(principal,4);Exert(editor,4);Exert(director,4);Support(PoliticalInterest.Industry,3+Grade);SettleArt(true,"The production study reached local artists.");}
                    break;
                case 412:
                    if(Citizen(B)==null || V("plates")!=V("encoreSource") || !PrimarySource("photo"+(C-1)) || V("frames")>=3+Grade)
                        SettleArt(false,"The album, source, or plate capacity changed.");
                    else if(last){S.Add("frames",1);SettleArt(true,"The source was verified and a spare plate recovered.");}
                    break;
            }
        }
    }
}

namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void ExecutiveRecord(Nation n,string title,string detail,int person=0,int trust=0)
    {
        Minute(n,title,detail,trust);
        int id=person==0?n.Leader?.Citizen??0:person;
        if(State.Citizens.GetValueOrDefault(id) is {} actor&&actor.Nation==n.Id)
            Record(HistoricalEventKind.Organisation,n.Id,id,actor.PersonalName,actor.Position,title+" · "+detail);
    }

    // Routine requests remain aggregated. A separate file survives its queue
    // slot when a claimant asks for a remedy or an unfinished site needs review.
    private const int MaxRegistryFiles=5;
    private Citizen? RegistryPetitioner(Nation n,int id)=>Competitor(n,id) is {} c&&
        c.Migration==null&&(c.Hunger>=20||c.ShortMeals>0||c.Home==0||c.UnpaidServiceDays>0)?c:null;
    private Building? RegistryPermit(Nation n,int id)=>State.Buildings.GetValueOrDefault(id) is {} site&&
        site.Nation==n.Id&&!site.Complete&&site.Health>0?site:null;
    private static void ClearRegistryFile(SeatState s,int slot)
    {
        s.Accounts.Remove("person"+slot);s.Accounts.Remove("parcel"+slot);s.Accounts.Remove("due"+slot);s.Accounts.Remove("adjourned"+slot);
    }
    private static int RegistryOpen(SeatState s)
    {
        int count=0;
        for(int i=0;i<MaxRegistryFiles;i++)if(s.Read("due"+i)>0)count++;
        return count;
    }
    private (int Offices,int Permits) RegistryFilesDay(Nation n)
    {
        var s=n.Seat;
        int stage=MandateEra(n),free=-1,open=0;
        bool Filed(int id,string prefix)
        {
            for(int k=0;k<MaxRegistryFiles;k++)if(s.Read(prefix+k)==id)return true;
            return s.Read("last"+prefix)==id&&s.Read("again"+prefix)>Day;
        }
        for(int i=0;i<MaxRegistryFiles;i++)
        {
            int due=s.Read("due"+i);
            if(due!=0)
            {
                int person=s.Read("person"+i),parcel=s.Read("parcel"+i);
                if(person>0?RegistryPetitioner(n,person)==null:RegistryPermit(n,parcel)==null)
                {
                    ClearRegistryFile(s,i);s.Add("withdrawn",1);
                }
                else if(Day>=due)
                {
                    if(person>0&&State.Citizens.GetValueOrDefault(person) is {} claimant)
                        claimant.Happiness=Math.Max(0,claimant.Happiness-4);
                    else s.Set("permits",Math.Min(60,s.Read("permits")+2));
                    ClearRegistryFile(s,i);s.Add("overdue",1);
                    string prefix=person!=0?"person":"parcel";
                    s.Set("last"+prefix,person+parcel);s.Set("again"+prefix,Day+5);
                    ExecutiveRecord(n,"Registry appeal expired",person!=0?"A claimant lost four happiness.":"Two repeat inspections entered the permit queue.",person,-2);
                }
            }
            if(s.Read("due"+i)!=0)open++;
            else if(free<0)free=i;
        }
        bool intake=free>=0&&open<1+stage&&Day>=s.Read("nextFile");
        int resident=0,building=0;
        void Resident()
        {
            foreach(var candidate in Trials(n))
                if(candidate.Id!=n.Leader?.Citizen&&RegistryPetitioner(n,candidate.Id)!=null&&!Filed(candidate.Id,"person"))
                {resident=candidate.Id;break;}
        }
        bool relief=s.Read("reliefFirst")!=0;
        if(intake&&relief)Resident();
        int desks=1,permits=1,offices=s.Read("offices");
        // One pass counts routine work, offices and the first live appeal.
        // Once all caps are met no other site can change today's docket.
        foreach(var site in ReviewSites(n.Id))
        {
            if(site.Nation!=n.Id||site.Health<=0)continue;
            if(site.Complete)
            {
                if(desks<offices&&site.Kind==BuildingKind.CivicOffice&&SiteOperational(site))desks++;
            }
            else
            {
                permits=Math.Min(5,permits+1);
                if(intake&&building==0&&resident==0&&!Filed(site.Id,"parcel"))building=site.Id;
            }
            if(desks>=offices&&permits==5&&(!intake||resident!=0||building!=0))break;
        }
        offices=Math.Min(desks,offices);
        if(intake&&!relief&&building==0)Resident();
        if(resident==0&&building==0)return (offices,permits);
        s.Set("person"+free,resident);s.Set("parcel"+free,building);s.Set("due"+free,Day+3+offices);
        s.Set("nextFile",Day+2);s.Add("files",1);
        return (offices,permits);
    }
    private string RegistryFilesBoard(Nation n,SeatBoard b,int offices)
    {
        var s=n.Seat;
        int stage=MandateEra(n);
        string desk=stage switch{0=>"Oral petitions",1=>"Sealed scrolls",2=>"Printed duplicates",3=>"Regional counters",_=>"Linked archives"};
        var lines=new List<string>{$"{desk} · up to {stage+1} open appeals · resolved {s.Read("heard")} · overdue {s.Read("overdue")}"};
        for(int i=0;i<MaxRegistryFiles;i++)
        {
            int slot=i,due=s.Read("due"+i);
            if(due<=0)continue;
            var claimant=RegistryPetitioner(n,s.Read("person"+i));
            var site=RegistryPermit(n,s.Read("parcel"+i));
            if(claimant==null&&site==null)continue;
            bool relief=claimant!=null;
            string name=claimant?.PersonalName??Rules.Buildings[site!.Kind].Name+" #"+site.Id;
            string cause=claimant==null?"site inspection":claimant.Hunger>=20||claimant.ShortMeals>0?"food insecurity":claimant.Home==0?"housing":"arrears";
            bool held=s.Read("adjourned"+i)>0;
            lines.Add($"{name} · {cause} · last hearing day {due-1}"+(held?" · extended":""));
            if(!held&&due>Day)
            {
                string refId=(relief?"stay-family-":"stay-site-")+(claimant?.Id??site!.Id);
                b.Offer(refId,"Request more evidence · "+name,
                    "Extend this appeal by two days once. A clerk leaves the ordinary queue for two reviews, costing two cases each day. No ruling or payment is made.",
                    0,offices==0?"Open a staffed registry first.":s.Read("clerkDays")>0?"A clerk is already gathering evidence.":null,
                    due==Day+1&&n.Treasury<3?17:0,()=>{
                        s.Set("adjourned"+slot,1);s.Set("due"+slot,due+2);s.Set("clerkDays",2);
                        ExecutiveRecord(n,"Evidence requested",name+" · last hearing day "+(due+1)+".",claimant?.Id??0);
                        return "The clerk has left the routine docket for two reviews.";
                    });
            }
            int charge=relief?3:offices>0?1:3;
            string key=(relief?"appeal-":"survey-")+(claimant?.Id??site!.Id);
            string terms=relief?"Transfer the posted fee to the claimant and restore six happiness. The grant leaves any underlying hardship in the ordinary queue.":
                $"Clear up to {2+stage} permits and gain 5% construction for two days. The project still needs workers and materials.";
            b.Offer(key,"Hear file · "+name,terms+" Missing the deadline costs two trust.",charge,null,due-Day<=1?19:offices>0?8:4,()=>{
                if(claimant!=null)
                {
                    claimant.Wealth+=Policy(n.Id).ActionGold(key,charge);
                    claimant.Happiness=Math.Min(100,claimant.Happiness+6);
                }
                else
                {
                    int done=Math.Min(2+stage,s.Read("permits"));s.Add("permits",-done);s.Add("processed",done);s.Set("inspectionDays",2);
                }
                ClearRegistryFile(s,slot);s.Add("heard",1);
                string prefix=relief?"person":"parcel";
                s.Set("last"+prefix,claimant?.Id??site!.Id);s.Set("again"+prefix,Day+6);
                ExecutiveRecord(n,"Imperial docket",name+" · "+cause+" heard.",claimant?.Id??0,1);
                return name+" received a ruling.";
            });
        }
        return string.Join("\n",lines);
    }

    private int CourierDays(Nation n,Settlement town,int posts)
    {
        int reach=MandateEra(n) switch{0=>18,1=>26,2=>35,3=>55,_=>85};
        return Math.Max(1,1+(int)(n.Capital.DistanceTo(town.Center)/reach)+(town.CapitalAccess?0:2)-posts);
    }
    private void CourierReceiptDay(Nation n)
    {
        var s=n.Seat;
        int due=s.Read("receiptDay");
        if(due<=0)return;
        var town=MandateTown(n,s.Read("receiptTown"));
        if(town!=null&&Day<due)return;
        if(town==null)
            ExecutiveRecord(n,"Missing dispatch","A return courier lost access to the district.",trust:-2);
        else if(town.Priority==(LocalPriority)s.Read("receiptPolicy")&&town.Loyalty>=45)
        {
            s.Add("receipts",1);s.Legitimacy=Math.Min(100,s.Legitimacy+3);
            ExecutiveRecord(n,"Countersigned order",town.Name+" confirmed the instruction. Authority +3.",trust:2);
        }
        else
        {
            MandateLoyalty(town,-3);
            ExecutiveRecord(n,"Returned unsigned",town.Name+" rejected the seal. District loyalty −3.",trust:-1);
        }
        s.Set("receiptDay",0);
    }
    private void CourierReceiptBoard(Nation n,SeatBoard b)
    {
        var s=n.Seat;int due=s.Read("receiptDay");
        var town=MandateTown(n,s.Read("signedTown"));
        int delay=town==null?1:CourierDays(n,town,s.Read("posts"));
        b.Offer("receipt","Request a countersignature",
            $"Send a second courier to {town?.Name??"the last destination"}. Return time {delay} days. Retain the local priority and 45 loyalty to gain three authority and two trust. Rejection costs three loyalty and one trust.",
            2,due>0?$"A receipt is due day {due}.":town==null?"Deliver an order before requesting confirmation.":null,
            town?.Loyalty>=45?6:0,()=>{
                s.Set("receiptDay",Day+delay);s.Set("receiptTown",town!.Id);s.Set("receiptPolicy",s.Read("signedPolicy"));
                s.Set("signedTown",0);
                return "The order awaits confirmation from "+town.Name+".";
            });
    }
}

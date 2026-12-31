using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private static readonly Color[] EntryColours=[
        new("#65bfaf"),new("#e2ac59"),new("#a4bced"),new("#e68070"),
        new("#bca2de"),new("#e7d598"),new("#87be73"),new("#99b5c1")];

    private static void HandoverPanel(VBoxContainer parent,OfficeHandover entry,int number,bool ceremony)
    {
        var box=Ui.Column(parent,4);
        box.Name="Handover";
        box.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        string title=number switch
        {
            >=18 and <=25=>"Royal council on accession",
            34=>"House at investiture",
            49=>"Council under the articles",
            >=26 and <=55=>"Opening assembly",
            >=56 and <=80=>"Executive commitments",
            >=81 and <=100=>"Collective obligations",
            >=101 and <=120=>"Household commitments",
            >=121 and <=135=>"Grants and service on accession",
            >=136 and <=165=>"Communities and commitments",
            >=166 and <=190=>"Command on accession",
            >=191 and <=240=>"Contracts on accession",
            >=241 and <=290=>"Institutional commitments",
            >=291 and <=350=>"Production and transport",
            >=351 and <=400=>"Team at appointment",
            >=401 and <=465=>"Patrons and commissions",
            >=466 and <=515=>"Obligations at the gathering",
            >=516 and <=565=>"Mandate on accession",
            >=566 and <=625=>"Covenants and duties",
            >=626 and <=655=>"Projects inherited",
            >=656 and <=695=>"The opening chapter",
            >=696 and <=765=>"Community on accession",
            _=>"Government on entry"
        };
        string ally=entry.Coalition<0?"No coalition":InterestName((PoliticalInterest)entry.Coalition)+
            (entry.CoalitionEnd>0?" agreement through day "+entry.CoalitionEnd:" agreement");
        SeatLine(box,$"{title}   ·   {entry.Laws} laws   ·   {ally}",Ui.Gold,15);
        if(entry.Adults==0)
        {
            SeatLine(box,"No adult census had been recorded at the handover.",Ui.Muted,14);
            return;
        }
        var bar=Ui.Row(box,0);
        bar.Name="EntryCensus";
        bar.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        bar.CustomMinimumSize=new Vector2(0,13);
        var legend=new List<string>();
        for(int i=0;i<8;i++)
        {
            int count=entry.Interests.Count(i);
            if(count<=0)continue;
            string label=InterestName((PoliticalInterest)i)+" "+count;
            legend.Add(label);
            var bloc=new ColorRect
            {
                Name="Caucus"+i,Color=EntryColours[i],SizeFlagsHorizontal=Control.SizeFlags.ExpandFill,
                SizeFlagsStretchRatio=count,TooltipText=$"{label} of {entry.Adults} adults  ·  {(double)count/entry.Adults:P1}"
            };
            bar.AddChild(bloc);
        }
        SeatLine(box,$"{entry.Adults} adults by interest   ·   "+string.Join("   ·   ",legend),Ui.Paper,14);
        SeatLine(box,"The census records residents by interest. Election tallies are recorded separately.",Ui.Muted,13);
        if(ceremony&&!ClothFlags.ReducedMotion)
        {
            bar.Modulate=new Color(1,1,1,0);
            bar.CreateTween().TweenProperty(bar,"modulate:a",1f,.38).SetDelay(.2);
        }
    }

    private static void VerifyHandoverPanel()
    {
        var host=new VBoxContainer();
        try
        {
            var record=new OfficeHandover(3,0,40,20,new(10,2,1,0,0,0,0,7),"");
            HandoverPanel(host,record,34,false);
            if(host.FindChild("EntryCensus",true,false) is not HBoxContainer row||
                row.GetChildCount()!=4||row.GetChildren().Cast<Control>().Sum(x=>x.SizeFlagsStretchRatio)!=20||
                !host.FindChildren("*","Label",true,false).OfType<Label>().Any(x=>x.Text.Contains("20 adults by interest")))
                throw new InvalidOperationException("The accession census does not match the archived breakdown.");
        }
        finally{host.Free();}
    }
}

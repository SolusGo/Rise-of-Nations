using Skill=Sovereign.Core.LeadershipSkill;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class Stewardship
    {
        private void ChapterReview(Citizen leader)
        {
            if(!Chapter || Episodes<=R("commentary") || s.Read("owner")!=leader.Id)return;
            void Closing(string id,string name,string note,int cost,int ai,Action apply,string? reason=null)
            {
                Choice(id,name,note,cost,ai,()=>{Set("commentary",Episodes);apply();},reason);
            }
            void Learn(Skill skill,int gain)
            {
                if(n.Ministry.Current is {} term)
                    term.Skills[(int)skill]=Math.Min(100,term.Skills[(int)skill]+gain);
            }
            switch(s.Number)
            {
                case 669:
                    Closing("split-times","File the split times","Publish the record in exchange for a two-point Foresight lesson and one pressure. The next deadline remains shorter.",1,7,()=>{
                        Learn(Skill.Foresight,2);Risk(1);Set("publishedBest",R("best"));
                    },R("best")==0?"Record a time.":null);
                    break;
                case 670:
                    Closing("dialogue","Convene a dialogue","After choosing care and duty at least once each, exchange two authority for two points of support from Labour and Commerce.",0,11,()=>{
                        s.Legitimacy-=2;MandateRelation(s,0,2);MandateRelation(s,1,2);
                    },R("care")==0 || R("duty")==0 || s.Legitimacy<2?"Requires a mixed record and two authority.":null);
                    break;
                case 671:
                    var fellow=Worker("assistant");
                    Closing("byline","Share the byline",$"Give {fellow?.PersonalName??"the assistant"} three gold and four research experience. The paper stays in its original field.",3,8,()=>{
                        fellow!.Wealth+=sim.Policy(n.Id).ActionGold("byline",3);fellow.Experience=Math.Min(100,fellow.Experience+4);
                        Set("author",fellow.Id);Move("rivalry",-2,6);
                    },fellow==null?"The assistant must still be willing.":null);
                    break;
                case 672:
                    Closing("field-guide","Compile a field guide","Give up a day of fieldwork. Restore up to ten fatigue and record the mapped regions for the capital. Gain three support from scholars.",2,9,()=>{
                        leader.Fatigue=Math.Max(0,leader.Fatigue-10);Set("guide",R("charted"));MandateRelation(s,(int)PoliticalInterest.Scholarship,3);
                    },R("charted")==0?"Map a new landscape.":null);
                    break;
                case 673:
                    var heir=Worker("family");
                    Closing("dividend","Transfer a private dividend",$"Give {heir?.PersonalName??"the family apprentice"} two gold from the leader’s own purse. Preserve a personal reserve of two. The treasury is untouched.",0,leader.Wealth>=8?9:0,()=>{
                        leader.Wealth-=2;heir!.Wealth+=2;Thank(heir,6);Add("dividends",2);
                    },heir==null || heir==leader || leader.Wealth<4?"Need a serving apprentice and four personal gold.":null);
                    break;
                case 674:
                    Closing("veterans","Hear the veterans","Submit the doctrine to public criticism. Sacrifice one authority to relieve three pressure and gain three Command. Keep the recorded battle locked.",1,R("stress")>2?14:4,()=>{
                        s.Legitimacy--;Risk(-3);Learn(Skill.Command,3);Set("reviewedBattle",R("lastBattle"));
                    },R("focus")==0 || s.Legitimacy==0?"Record a doctrine and maintain authority.":null);
                    break;
                case 675:
                    int peer=R("previous")-1;
                    Closing("embassy","Send a returning delegation","Commit two more gold to the reconciled nation. Increase mutual trust where diplomacy is enabled. No new dispute credit.",2,7,()=>{
                        var recipient=sim.State.Nations[peer];recipient.SetTreasury(recipient.Treasury+sim.Policy(n.Id).ActionGold("embassy",2));
                        if(sim.HasDiplomacy){sim.ChangeRelation(peer,n.Id,3,-1,"A returning delegation");sim.ChangeRelation(n.Id,peer,2,-1,"A welcome abroad");}
                        Set("visited",peer+1);
                    },(uint)peer>=sim.State.Nations.Count || peer==n.Id || sim.State.Nations[peer].AbsorbedBy!=null || sim.HasDiplomacy && sim.MayFight(n.Id,peer)?
                        "The signatories must still be independent and at peace.":null);
                    break;
                case 676:
                    Closing("stand-down","Close the table for a week","Turn down further rounds for seven days to clear all pressure. Keep the existing token limit. No money changes hands.",0,0,()=>{
                        Set("rest",Day+7);Risk(-12);Set("breakUntil",Day+7);
                    });
                    break;
                case 677:
                    Closing("collection-tour","Open the collection to visitors","Exhibit all three origins together. Restore four trust and record a public catalogue. No additional exhibit is credited.",3,8,()=>{
                        Set("catalogue",R("variety"));s.Trust=Math.Min(100,s.Trust+4);
                    },R("variety")!=7?"Combine trade, craft and discovery.":null);
                    break;
                case 678:
                    var certified=Site("last");
                    Closing("warranty","Publish a site warranty",$"Spend two quality points to recognise the builders of site #{R("last")}. Improve Labour support by four. Does not repair damage.",0,6,()=>{
                        Add("quality",-2);MandateRelation(s,0,4);Set("warranted",certified!.Id);
                    },certified==null || R("quality")<2?"A surviving certified site and two quality are required.":null);
                    break;
                case 679:
                    Closing("reply","Offer the subjects a reply","Give Commerce a right of reply for four support at the expense of two personal standing.",1,s.Relations[1]<0?14:0,()=>{
                        MandateRelation(s,1,4);n.Ministry.Current!.Standing-=2;Set("answered",R("played"));
                    },n.Ministry.Current is not {Standing:>=2}?"Requires two personal standing.":null);
                    break;
                case 680:
                    var anchor=Site("anchor");
                    Closing("plaque","Dedicate a public courtyard",$"Pay two gold to mark site #{R("anchor")} for the school of architecture. Gain four Creativity. Lose two authority.",2,9,()=>{
                        Set("dedicated",anchor!.Id);Learn(Skill.Creativity,4);s.Legitimacy-=2;
                    },anchor==null || s.Legitimacy<2?"Complete a landmark and preserve its centre.":null);
                    break;
                case 681:
                    Closing("descent","Plan a guided descent","Fund a supervised descent after an ascent. Clear three strain and up to eight fatigue without increasing the grade.",2,R("strain")>=4?14:0,()=>{
                        Move("strain",-3,8);leader.Fatigue=Math.Max(0,leader.Fatigue-8);Set("returnedGrade",R("grade"));
                    },R("strain")==0?"Available while the leader is still recovering.":null);
                    break;
            }
        }
    }
}

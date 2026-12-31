namespace Sovereign.View;

public sealed partial class Game
{
    private static (string Approach,string Tradeoff,string Check)? RealmStrategy(int id)=>id switch
    {
        18=>("Muster inhabited regions or fund the capital. Pledge one share to a named volunteer at a staffed district barracks.",
            "Each muster costs every participating region three loyalty. Assessments take wealth from a named resident.",
            "Keep the barracks and volunteer available. After succession, countersign before recruiting. Release a failed pledge to resume service."),
        19=>("Repurchase an estate and place a displaced or low-wealth household there to ease distress.",
            "Selling a vacant estate returns twelve gold and builds trust, but gives up its housebuilding bonus.",
            "Register a deed with local timber. An unhoused applicant needs a spare bed within reach. Reopen applications if they leave."),
        20=>("Commission a protector for the least loyal dependency. Aim for at least 50 loyalty at inspection.",
            "A local witness can back the inspection. A garrison offers a second route but must stay within the stated radius.",
            "Concede rights to the least loyal settlement before review. Recall a failed protector to reopen appointments."),
        21=>("Choose Shield for infantry at tax of 20% or less. Choose Hospice for recovery when you need higher taxes.",
            "Ordinary duty needs two local wood or food. Complete witnessed watch and hospice service to combine both orders at 6% each.",
            "Check the prior and chapter before the duty falls due. Seek absolution after a breach, then swear a new vow."),
        22=>("Endow fiefs for storage. Concentrate the estate for authority or divide it between eligible heirs.",
            "Concentration creates junior claims. Paid rent comes from the named owners. Each needs two gold left after settlement.",
            "Settle cadet claims before they reach three. A junior heir receives three gold and the principal retains the holding."),
        23=>("Compare the predicted score with the pass mark. Each tutoring session adds eight points to one exam.",
            "Spend a diploma on a chair, defend a thesis, or appoint an editor just before completing a discovery.",
            "Cancel a failed publication through academic review. A new ruler loses unused tuition and diplomas."),
        24=>("Visit the least loyal district. Wait three days between appearances to limit the ruler’s strain.",
            "A reception requires the ruler, a local host, guests and provisions together in the district. A deputy can cover ordinary appearances.",
            "Cancel an exhausting tour to clear strain at the cost of one enthusiasm. Expect crowds to fade after four idle days."),
        25=>("Prepare a writ before registering an occupied settlement. Keep a magistrate available for its petition.",
            "Each title adds two strain. Losing control suspends its influence. Give it up to help relations with the owner.",
            "Hear the petition within five days. Hire clerks for strain or withdraw a disputed title for four authority."),
        26=>("Seat the housing ward early when residents lack homes. Two seats in each ward balance the six-seat chamber.",
            "Each seat improves its district’s work by 4%. Four seats for one ward trigger a representation dispute.",
            "After a successful hearing, a ward behind by two seats can take a seat from the largest delegation while the benefit lasts."),
        27=>("Pair public and private guarantees. Two households can co-sign for four extra trust and four happiness each at ratification.",
            "A moratorium clears the imbalance but discards unratified guarantees and temporarily blocks new ones.",
            "Invite a partner with an unused non-aggression pact. Keep the pact live and the charter balanced for four days."),
        28=>("Check attendance in the capital or choose a district square. Only those near the meeting count. Workers keep their orders.",
            "Quorum opens a vote. Housing and watch motions still need more than half the adults present.",
            "Buy a two-day extension once per sitting. Adjourn for one trust if a majority is still out of reach."),
        29=>("Budget one daily service credit per four civilian adults, up to the current limit. Spend before the ledger reaches 50.",
            "Ten days fund a clinic, six fund a repair team and three pay for a care visit. Two days and local food deliver a meal.",
            "At 45 days, check damaged buildings. A direct repair needs four service days and two timber near the site."),
        _=>null
    };
}

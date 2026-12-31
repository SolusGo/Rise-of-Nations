namespace Sovereign.View;

public sealed partial class Game
{
    private static (string Approach,string Tradeoff,string Check)? ExecutiveStrategy(int id)=>id switch
    {
        56=>("Open an office to process three more cases a day. Switch priority between permits and relief.",
            "A clerk can extend one appeal by two days. This costs two routine hearings per review for two reviews.",
            "Twelve outstanding routine cases overwhelm the staff. Keep both queues and all appeals clear for three days after processing twenty cases."),
        57=>("Commission the directors. Build loyalty in both commands before asking them to ratify a joint plan.",
            "Field exercises upset the supply staff. Rebuilding supply lines upsets the field command.",
            "A truce can bring the two ratings back together. A director below 30 loyalty risks a boycott."),
        58=>("Open the oath register and identify the largest independent command.",
            "Stipends buy allegiance but increase rival power. An inspection reduces power and costs five allegiance.",
            "Watch for a challenge at 75 power with allegiance below 50. Settle if training is disrupted."),
        59=>("Centralise the seal and use personal directives when major construction is under way.",
            "Concentrating power leaves business waiting during an absence. Training a deputy provides limited cover.",
            "At six days of delay, reopen the civil service or devolve warrants to clear the obstruction."),
        60=>("Convene the three-day congress. Check which delegates can attach proposals before settling on a programme.",
            "Calling an early sitting costs authority. A minority hearing reduces dissent but shortens the platform.",
            "At seven dissent the minority threatens to leave. Negotiate joint terms while the sitting remains open."),
        61=>("Prepare contingency plans and choose a mandate that addresses current hardship.",
            "An unmatched declaration creates extra strain. Each renewal adds three strain and costs five authority.",
            "Check whether hardship has ended before returning powers. A successful handover can earn authority."),
        62=>("Recruit an officer for public protection. Assign oversight as complaints begin to accumulate.",
            "Each inspector clears up to two complaints a day but leaves fewer officers on patrol.",
            "Watch staff workload separately from complaints. Rotating shifts suspends duty for a review."),
        63=>("Compare the delivery time to each settlement before dispatching a food or works order.",
            "A relay post shortens future trips. Fresh mounts speed up the current order at a local loyalty cost.",
            "Check the destination and arrival day. Recalling a courier releases the route without a refund."),
        64=>("Select a development plan. Commission an expert to review the mandate when a suitable specialist is available.",
            "Compulsory targets build dissent. A symposium reduces it and prevents new dissent for two days.",
            "Eight dissent blocks the next plan. Hear complaints between mandates or suspend targets early."),
        65=>("Move votes to the offices you want to strengthen before holding an executive session.",
            "The president must keep a vote. Recalling delegated votes increases rivalry.",
            "Check the allocation before each five-day programme. Mediation costs three authority and removes five rivalry."),
        66=>("Charter an operating site and form a workers’ trust before inviting a buyer.",
            "A forced transfer costs trust and authority and adds six opposition. A strike starts at eight.",
            "Settle the bid within two days. Check that the trustee is serving and opposition is at most four."),
        _=>null
    };
}

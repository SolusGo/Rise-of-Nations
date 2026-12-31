namespace Sovereign.View;

public sealed partial class Game
{
    private static (string Approach,string Tradeoff,string Check)? LocalStrategy(int id)=>id switch
    {
        46=>("Hold hearings until more than half the adults favour protection. Prepay the last five days of the eight-day pledge.",
            "The harvest gain cuts timber production. Compensate one working forester while the protection budget lasts.",
            "Start a woodland survey with three funded days left. Keep wood output under its ceiling or publish the failed audit."),
        47=>("Check effective wage tax before signing. The workers’ pact allows 14%, minimum guarantees allow 21%.",
            "A safeguard absorbs one breach or houses an applicant. Only real delivery counts toward the achievement.",
            "House everyone, pay wages and maintain at least 95% meal coverage. Check other levies after cutting national tax."),
        48=>("Open a works register. Pick a staffed enterprise with at least three participating employees to secure two seats.",
            "Paid meeting time widens turnout for four gold. Reassigning the delegate can cost every seat and its 3% industry bonus.",
            "Relieve a tired delegate with a colleague at the same site. The handover preserves the dividend limit and election date."),
        49=>("Endow the purse before asking a crewed warship to vote. Compare all hands with prize crew only.",
            "The ship’s surgeon spends two coins per treatment from the prize purse. Check what remains before the next capture.",
            "Capture a laden ship during the commission. Unload cargo separately. Review an empty voyage before seeking a new vote."),
        50=>("Charter a regional district with at least five residents. Higher settlement tiers add seats and speed up road building.",
            "Spend a spare grant on roads or reward a worker in the district. A homestead gives loyalty and leaves the seat count unchanged.",
            "Plan two spare beds per grant. Employ at least two residents plus one per promised grant for the loyalty reward."),
        51=>("Connect relays and consult a bloc with a majority already in favour. Each working link shortens the wait by one day.",
            "Every fourth day each relay costs one gold. Prepay to protect an active vote. Lost physical coverage can still sink it.",
            "Maintain the original link count through the return. Restore capacity with civic offices, printing houses or computing centres."),
        52=>("Choose a petition with a strong supporting caucus. Gather signatures from at least one third of eligible adults.",
            "Gathering costs three gold each time and replaces the count. Ratification still needs legislative funds and support.",
            "A supporting volunteer can carry the book for two more days after a hearing. Leave time and money for the legislative vote."),
        53=>("Rotate town meetings to earn two accord per change of host. Open the floor to a new local speaker within two days.",
            "Resolutions trade accord for national support. Sending delegates home after a rotation instead rewards both towns.",
            "Allow two days for travel. If a delay threatens accord, hire couriers for three gold to gain three days of grace."),
        54=>("Hear named dissenters early. Each counts as heard for this term only. Improve housing and meals to stem new signatures.",
            "A meal may ease dissent without taking away a signature. A binding election goes ahead even after relief.",
            "Check the count after day two of the term. A strict majority forces an election tomorrow even without a referral."),
        55=>("Pair the largest caucus with another represented group. Give each a concession before the six-day agreement expires.",
            "Each concession adds six support on one side and costs three on the other. A balance outside ±2 triggers a walkout.",
            "A mediator from a third interest can reset an imbalance of two. Give each side a concession before review."),
        _=>null
    };
}

namespace Sovereign.View;

public sealed partial class Game
{
    private static (string Approach,string Tradeoff,string Check)? CivicStrategy(int id) => id switch
    {
        30 => (
            "Choose homes when adults lack housing. A large share of officers favours recruiting a guard.",
            "The winning project gains 15% housebuilding or training. The other loses 5%. You have two days to campaign.",
            "Reach 50% turnout to adopt or 60% to repeal. Outreach raises turnout. A debate adds eight support points."),
        569 => (
            "Pair a mentor and student just before a technology finishes. Keep both available until the discovery is recorded.",
            "Research rises 15% while industry falls 7%. Repeating a discovery earns study credits but leaves your tally unchanged.",
            "If the technology is running late, spend 1 gold for a single four-day extension. Pick a different student next time."),
        615 => (
            "Pick a wish the resident can fulfil soon. Try Belonging when you can afford a gathering or Invention near a breakthrough.",
            "Trade falls 5% during a wish. Gain 13% housebuilding, food or research, or three happiness for Belonging.",
            "For Harvest, use breakfast to get hunger below 15. Food output must also cover consumption and reach at least one unit."),
        669 => (
            "Alternate completed trials. Start Full tables at 95% meal coverage or Food output when you produce one food a day.",
            "One missed day resets the streak. Each success shortens the next window by a day until only three days remain.",
            "Hold the target three days straight. For Treasury growth, keep at least 3 gold above the opening balance rounded up."),
        674 => (
            "Study lower-numbered battles first. Publishing a lesson closes that battle and every lower number.",
            "A new 9% bonus replaces the old one. Train after any battle, pursue archery after shots or recovery after losses or a rout.",
            "Maintain 95% meal coverage and clear missed pay for three study days. Allow 1 gold and time to publish before the deadline."),
        680 => (
            "Choose a style and centre before starting either build. Two new road segments near a town hall work for Linked streets.",
            "Allow two separate inspection days. Existing buildings cannot fill a slot, and losing the centre ends the commission.",
            "Keep both works within 28 m of the centre. Leave the first standing until the second inspection."),
        685 => (
            "Teach a civilian near the leader, then bring a graduate into the cabinet, a governorship or national leadership.",
            "Only the latest four graduates are tracked. A return class costs 2 gold and adds eight fatigue without filling an office.",
            "Keep the pupil in range for three of five days. Schedule extra lessons once for two more days if attendance falls behind."),
        708 => (
            "Hear the author and reader in either order. Apply both published standards across separate cases.",
            "A wrong ruling costs three trust and adds six pressure. A joint settlement costs two authority and leaves the ruling in force.",
            "Merge repeated notices. Restore attribution for missing credit. After an error, review community concerns to reopen."),
        714 => (
            "Pair the senior tutor with a different learner each course. Keep meal coverage at 95% or higher for three teaching days.",
            "Each submission uses one timber. A bursary gives the graduate 2 gold and three extra experience without another certificate.",
            "Submit the work, then certify while both people remain available and the learner’s happiness is above 50."),
        728 => (
            "Choose a cook showing a recipe missing from the book. Rotate cooks and invite a guest from another household.",
            "Serving spends one meal and protects two meals per resident in reserve. A return meal helps the guest but adds no recipe.",
            "Keep both people near the hall and serve from a reachable pantry within three days. Check the book for three distinct recipes."),
        734 => (
            "Rotate volunteers across Balance, Endurance and Mobility. Choose someone nearby with fatigue at 50 or below.",
            "Each visit adds six fatigue. The later recovery class costs 1 gold and one benefit day for four trust and two experience.",
            "Keep fatigue at 60 or less for both visits, then rest back to the starting level. Extend once for two more days."),
        _ => null
    };
}

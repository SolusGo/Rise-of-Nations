namespace Sovereign.View;

public sealed partial class Game
{
    // The designer and the in-campaign guide share this static advice.
    // The live board rechecks volunteer, supply and destination eligibility.
    private static (string Approach,string Tradeoff,string Check)? TravelStrategy(int id)=>id switch
    {
        501=>(
            "Choose a school or house at least 14 m from the capital. Stay three days per report. Three reports earn the honour.",
            "Winter departures cost four food. Heating burns three fuel per day, including travel. Three timber adds up to nine fuel.",
            "Keep meal coverage at 95% or higher. In winter, save six fuel for two more days of observations before the next trip."),
        502=>(
            "Choose short crossings to keep water for trade. The honour needs four crossings and at least one marketplace visit.",
            "Summer burns two water a day. Three timber adds two capacity. A refill costs one gold and a separate decision.",
            "Reach a marketplace with three water to share for local loyalty. If you arrive short, refill before the window closes."),
        503=>(
            "Survey nearby sites first. Each new site must lie more than five metres beyond the recorded frontier.",
            "Switching priorities shifts the national bonus between harvest and construction. Choose before the trip to steer local policy.",
            "Keep two timber at the surveyed site to mark the boundary. Support follows the priority you chose for that trip."),
        504=>(
            "Move a clinic for a 12% recovery bonus or an archive for 12% research. Choose the next service while the old one runs.",
            "Packing ends service immediately. Spend one gold and two service days to ease fatigue at a clinic or teach at an archive.",
            "Wait for a new season and pick another host. If the old host is lost, regroup before dispatching the office."),
        505=>(
            "Pair a consenting steward with a separate delegate. A farm lease improves food supply and a warehouse lease adds storage.",
            "Giving up access early costs one gold for the steward. It builds regional support and temporarily boosts housebuilding by 8%.",
            "Keep the steward at 45 happiness through both negotiation days. If happiness falls below 40 during the lease, access ends."),
        506=>(
            "Rotate two riders between pastures in different seasons. Each of the first four assemblies adds 2.5% to troop marching speed.",
            "With Husbandry, each assembly costs ten grazing points. Two surplus food restores up to twenty at the previous pasture.",
            "Check for two adult horses, at least 60% herd health and 30% pasture condition when using Husbandry."),
        507=>(
            "Free the sovereign for two days at a new court. Pick a 12% bonus to civic construction or territorial influence before leaving.",
            "Moving ends the current session. Hearing a local petition spends two court days and one gold for two legitimacy.",
            "Check the ruler’s task queue before travel. If succession ends the session, regroup and send the new ruler."),
        508=>(
            "Put a destination to at least three delegates. A majority authorises two representatives to make the journey.",
            "Adjourning costs two trust. A lapsed mandate costs two trust and adds six delay, enough to block the next departure.",
            "Dispatch both representatives before expiry. Publish the minutes after arrival for extra regional support if anyone dissented."),
        509=>(
            "Secure a home pasture, then negotiate a second pen. With Husbandry, an adult animal moves only after the herder arrives.",
            "Each agreement takes two spare food. Dispatch costs another two. Recalling the herder leaves an active stock drive in motion.",
            "Match species and leave space at the receiving pen with at least 35% grazing. In Classic allow two days for inspection."),
        510=>(
            "Check the eligible buyer count before departure. Buyers must keep one gold, so a lower price can attract more customers.",
            "Each trip uses two timber. The buyer pays the merchant directly. A one-gold sale leaves no opportunity for a rebate.",
            "Find a different customer less than 18 m from the stall. On a sale of at least two gold, consider a rebate to improve morale."),
        511=>(
            "Choose a house or Town Hall with a spare bed and a new pupil nearby. Two teaching days can earn a 2.5% research bonus.",
            "The tutor needs a surplus meal at the host. Leaving a lesson copy costs two timber and trains both participants.",
            "Keep a bed open through the lesson. Leave the copy while the original pupil is still within 18 m."),
        512=>(
            "Complete three repair contracts. Switch between settlements at least once to qualify for the Intercity guild honour.",
            "Each repair takes two local timber. The guarantee costs two more and only helps if the building still needs repairs.",
            "Pick a damaged building with no improvement underway. Keep timber nearby for the artisan’s second day on site."),
        513=>(
            "Pair an unhoused adult with a guide. An unreserved bed must still be free when the applicant arrives.",
            "Dispatch costs three food. Separation beyond 18 m or meal coverage below 95% costs 15 cohesion per day.",
            "Keep cohesion at 40 or more. Share two surplus food to restore 20 cohesion before the party falls below the threshold."),
        514=>(
            "Rotate docks each season. With the food system, find an open fishery above a third of capacity and register a new landing.",
            "Mend nets once for two timber to gain a day of foraging. With two or more days left, rest the camp to trade them for research.",
            "In Classic, wait for positive food production outside winter and allow two days on site. Losing supply closes the camp."),
        515=>(
            "Plan three distinct cultural stops with at least 14 m between consecutive sites. The same pilgrim must reach all three.",
            "Spend five food for all three visits. A fresh order ends the trip. An extra ration extends only the first leg.",
            "Redraw a broken route before departure. Keep all three sites open and two timber at the last stop to publish the itinerary."),
        596=>(
            "Pick quest titles you have yet to finish. All four earn the honour. Both adventurers must stay for the listed days.",
            "Farther quests can earn more renown but need up to five food and three days on site. Four renown funds a fellowship.",
            "Keep the pair within 12 m on the same shore. Share two spare food once to extend the deadline by two days and ease fatigue."),
        602=>(
            "Look for elevation 12. It meets the height goal for the third delivery and saves one food compared with elevation 13.",
            "A courier below 60 fatigue can build a sledge for three timber. It adds ten fatigue and delivers two extra days of supplies.",
            "Resupply the same retreat at ten days of stores or less to keep the 14% research bonus. If it runs out, regroup."),
        _=>null
    };
}

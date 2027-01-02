# The Seat of Power · 0.18.20

[Play SOVEREIGN](../../Play%20SOVEREIGN.cmd) · [Player guide](Playing.md) · [Release checks](Testing.md#01820-windows-release)

0.18.20 limits [production deliveries](Playing.md#deliveries-to-production-buildings) to materials the building uses. The Storage panel shows each limit. Idle workers and dedicated haulers can replenish inputs and collect finished goods.

0.18.19 reduces [worker spacing](Playing.md#worker-spacing) and applies the same clearance when finding a way through a barracks queue.

0.18.18 adds [military uniforms](Playing.md#military-uniforms) for all eight land roles, with 16 periods, 14 government families and 765 insignia patterns. Existing soldiers appear in the new uniforms on load.

0.18.17 adds [storage priorities and warehouse haulers](Playing.md#storage-priority). Workers follow the selected priority and resource filters in both inventory modes. Physical stock limits and redistribution require Local inventories.

0.18.16 adds [Forest lo-fi and playlist controls](Playing.md#sound-and-scenery). Choose from nine new instrumentals and nine earlier pieces. Your choices follow you between campaigns.

0.18.15 aligns [night lights with the building models](Playing.md#sound-and-scenery) and expands the campaign soundtrack to nine pieces. Use **Next track** in the sound settings to skip a piece.

0.18.14 fills all four slots on the [103 built-in nations](../NationPresets.md). Each preset keeps its original choices and gains two complementary traits.

0.18.13 adds [Tree Farms and finite timber](Playing.md#forests-and-tree-farms). New maps have denser woodland, irregular lakes and steep ridges with lower passes. Existing campaigns keep their original terrain.

0.18.12 adds [flag backgrounds, free worker rally points and scout packs](Playing.md#flags-workers-and-scouts). The new controls work in existing campaigns, and the nation designer keeps the chosen flag background with the imported image.

0.18.11 remembers [new campaign settings](Playing.md#new-campaign-settings) across launches. Players can shuffle rivals, pin building designs from the map and filter the queue to find unstaffed projects.

0.18.10 adds [campaign controls](Playing.md#campaign-controls), searchable national stock, group commands for unfinished construction, road spacing and watchtower replacement. [Group upgrades](Playing.md#building-upgrades) and Auto work remain available. The latest [Windows performance measurements](Performance.md#0188-windows-release) cover 0.18.8. The [implementation directive](Directive.md) tracks individual acceptance criteria. The remaining economic, presentation and timing work is recorded here for follow-up patches. Earlier installations and preview campaigns stay separate.

## G0 baseline

The checkout on main and origin/main at 2317043 (0.14.1) contains extensive later working changes through 0.15.6. Preserve these files, including untracked code. Before this expansion the active version had 144 selectable governments, 576 signature and 8 shared traits, two choices and save schema 30. The government rules already supplied leadership selection, ballots, per-household representation, living citizens, local government, regional independence, government in exile, confidence challenges and ten council policies. The expansion extends those systems. Core, View and the console checks share the C# sources.

Build with Godot 4.4.1 .NET, .NET 8 and the existing Windows Desktop export preset. Preserve ExportRelease tiering and the release loop JIT settings. See [PACING.md](../../PACING.md) for the 0.15.6 baseline. The 20-nation copied campaign (4,525 inhabitants, 960 ticks) had a 76.72 ms median day change and 107.24 ms worst day change. The separate 5,000-soldier trial ran 320 ticks with 300 selected. Headless measurements do not certify displayed frame times or physical input latency.

## Development invariants

* Government IDs and national trait IDs in earlier saves keep their meanings. Catalogue numbers 001–765 identify the requested roster independently of the old enum ordering.
* Schema 31 persists polls, actions, terms, cabinet, events, charters and bills. Open copies of older campaigns only. Do not take an upgraded save back to an earlier executable.
* A government registration, a brief, a policy, a trait set and a functioning institutional decision loop have separate acceptance tests. A successful opening decision cannot certify balance, complete evolution or the entire feature.
* Never infer coverage from a class name or create content to inflate the counts. In particular the contents of Directive.md are design requirements and do not count as implemented work.
* Protect the active game. Run headless checks with disposable profiles outside the live user data directory. Clear generated profiles, staged copies and export logs after testing. Keep the latest development package and the player's original data.

## Verified development coverage

Use the [company checks](CompanyChecks.md) for 191–192 and the [trade checks](TradeChecks.md) for 193–194. Test the crew and jury in [Architects' Guild](Architects.md), the market circuit in [Car Brand](CarBrand.md), a winter launch in [Clothing Store](ClothingStore.md) and two-house inland ventures in [Merchant Republic](MerchantRepublic.md). The [register index](OfficeIndex.md) covers 191–765. For earlier groups, see [the implementation map](Mechanics.md), [the control guide](Tasks.md) and [how to play](Playing.md). See the [Software Cooperative](SoftwareCooperative.md) for a tested route to the three-programme award.

**Still open** — Recheck accelerated day changes and battle frame spikes. Check physical input, scaled layouts, keyboard travel and ceremony audio. Review individual designs, [unresolved campaign scenarios](Acceptance.md), the [shuffled-world payroll cases](CampaignAudit.csv) and [food access on the second business map](BusinessRecovery01723.csv). All 40 personal victories have fresh campaign examples. The [remaining design reviews](Acceptance.md) include how often players can reach specialist decisions.

## Measured delivery

| Delivery | Count | Evidence and limits |
| --- | ---: | --- |
| Catalogue | 765 / 765 | 35 categories, original saved enum mappings retained |
| Briefs and mechanic directions | 765 / 765 | Initial design directions from the directive |
| Playable opening mechanics | 765 / 765 | Individual action boards, names, requirements and effects |
| Working government reviews | 765 / 765 | Including [575 new office reviews](OfficeIndex.md). Each covers the choices, register, objective, traits, ceremony, advice and trials. Depth and unresolved cases differ by government |
| Full 30-point designs accepted | 0 / 765 | All families have additional scenarios. Final balance and graphical checks remain open |
| Eight exclusive traits | 765 / 765 | 6,120 / 6,120 distinct signatures, 3,560 added since 0.16.1 |
| Extra shared traits | 200 / 200 | 208 with the eight existing choices, 6,328 total selectable traits |
| Registered synergies | 300 / 300 | Four slots, all 53,550 native four-signature selections, 21,420 recommended completions and 300 playable shared challenges. Test strategy and stacking over long campaigns |
| Government AI | 765 rule sets, 0 fully certified | 12-day and one-year audits, six annual starts per government, eight conditional decisions and military crisis tests. Wage and recovery gaps remain |
| Government UI | 765 action and preview bindings, 0 final graphical approvals | 748 register inspections for 018–765, 765 distinct emblems and matching medals, 765 guides and 6,328 trait choices. Check high DPI, navigation and readability on screen |
| Founding saves | 765 / 765 | 663 generated worlds including Age starts |
| Opening functional and save checks | 765 / 765 | [4,129 founding choices](OpeningBranches01723.csv), 1,054 executed and restored, 3,075 rejected with unchanged state |
| Starting Age availability | 12,240 / 12,240 | Founding decisions at all 16 Ages. Restored boards matched on text, options, availability, fees, choice order and priorities. Continuous progression remains separate |
| Fully complete governments | 0 / 765 | Full identity, presentation, AI, progression and balance remain open |
| Personalities | 150 / 150 | Skill, preference and responsibility combinations |
| Leadership | 25 portfolios, 4 voting methods, 765 distinct accession titles | [Term records](TermAccounts01715.csv) count payroll, meals, legislation, programmes, coalition outcomes and hearings. Animated staging and audio still need review |
| Laws and constitutional reforms | 100 / 100 each | 200 enactments and repeals. All 100 ordinary laws accept optional player pledges. Six other sponsor types, three priorities per charter and 35 category programmes |
| Political events | 500 / 500 registered | 400 petitions and 100 law challenges, 1,000 controlled responses. Shared branches need more narrative depth |
| Building plans | 765 | 39 modular wing silhouettes on 21 dedicated host types and the Town Hall. No freestanding building models |
| Institutional achievements | 765 objectives | Persistent honours. Full normal-play unlock paths unverified |
| Optional victories | 40 personal, 3 dynastic and 23 charter paths | [All 40 personal victories](Testing.md#personal-goals-and-long-campaigns) demonstrated in fresh campaigns. Other victory tracks and long-term balance need more coverage |
| Simulation suite | 144 / 144 | [Release checks](Testing.md#01723-campaign-results) include 115 Seat commands, 29 wider checks and [4,590 starts](CampaignSurvey01723.csv). There are additional [character](FieldGoals01722.csv), [recovery](PayrollFollowUp01723.csv) and [decision](DecisionCoverage01723.csv) tests |
| Runtime | [Windows 0.18.5](../../Play%20SOVEREIGN%200.18.5.cmd) uses the regular campaign profile and [shares saved nations](Testing.md#0174-shared-nation-library) | Installed beside 0.18.4. [Windows graphics checks](Performance.md#0185-windows-release) used muted output and synthetic input. Sound hardware and physical input remain unmeasured |
| Performance | [Windows replays](Performance.md#01723-windows-replays) | All 1×, 2× and 4× states matched. [Population comparisons](Scale01723.csv) and [repeat battles](BattleRepeat01723.csv) show timing variability. Longer day changes, physical input and display remain open |
| Compatibility | Schema 31 retained | [Upgrade checks](Testing.md#01723-campaign-results) covered 144 legacy governments, 584 traits, all 765 preview charters, 1,530 preview traits and four paid orders. Six earlier source versions also passed [active effect checks](Compatibility.md) on 0.17.15 |

## 0.18.5 Windows release

[Play 0.18.5](../../Play%20SOVEREIGN%200.18.5.cmd) with your regular campaign library. The [development launcher](../../Play%20SOVEREIGN%200.18.5%20Dev.cmd) uses a separate profile. See the [release checks](Testing.md#0185-windows-release) and [graphics results](Performance.md#0185-windows-release).

## 0.18.4 Windows release

[Play 0.18.4](../../Play%20SOVEREIGN%200.18.4.cmd) with the standard campaign library. The [development launcher](../../Play%20SOVEREIGN%200.18.4%20Dev.cmd) keeps separate campaigns and settings. See the [release checks](Testing.md#0184-windows-release) and [graphics results](Performance.md#0184-windows-release).

## 0.18.3 Windows release

[Play 0.18.3](../../Play%20SOVEREIGN%200.18.3.cmd) using the standard campaign library. The [preview](../../Play%20SOVEREIGN%200.18.3%20Dev.cmd) keeps its own campaigns and settings. The [release checks](Testing.md#0183-windows-release) cover indoor shifts, research plans, 0.18.2 upgrades and shared nations.

## 0.18.2 Windows release

[Play 0.18.2](../../Play%20SOVEREIGN%200.18.2.cmd) or [open the separate preview](../../Play%20SOVEREIGN%200.18.2%20Dev.cmd). The [Windows measurements](Performance.md) cover 4× campaigns and 5,000-soldier battles. The 636 ms stall did not recur in the final preview. At 4×, the 95th percentile for frame time still exceeded the 20 ms target.

## 0.18.1 Windows release

[Play 0.18.1](../../Play%20SOVEREIGN%200.18.1.cmd) or [open the separate Windows preview](../../Play%20SOVEREIGN%200.18.1%20Dev.cmd). The previous [0.18.0 launcher](../../Play%20SOVEREIGN%200.18.0.cmd) remains available.

The [new annual audit](CampaignAudit0181.csv) recorded decisions by all 765 governments and zero missed paydays. The [four-year follow-up](PayrollFollowUp0181.csv) kept the original 160 governments, all of which met payroll on every day tested. The [20-year local-store trials](BusinessRecovery0181.csv) closed the two national food gaps at #199. [Household contributions and individual meal deficits](FiscalAI.md#matched-campaign-results) still warrant attention.

The [live Windows comparison](Performance.md#live-windows-results) covered 18 runs. Preview J finished both 4× campaigns and both 5,000-soldier 4× battles at 3.992–3.998× without discarding clock time. Across the two campaigns, median day completion fell from 170–173 ms on G to 147–155 ms. At 4× the battles averaged 39.9–52.5 FPS and input P95 was 18.8–48.3 ms. Two campaign inputs still took over 200 ms. In the 1× battle the second frame took 136.6 ms and input P95 rose from 25.4 to 28.4 ms. All six packaged replays matched their reference states. All 765 transfers and annual audit records passed.

## 0.17.23 campaign evidence

All [100 governments from the previous follow-up](DecisionCoverage01723.csv) demonstrated three decision types with different recorded effects under prepared conditions. The [individual effects](DecisionEffects01723.csv) include fees, treasury movement, trust, legitimacy and account changes. Players can choose **Why blocked?** on the decision list for a summary of missing requirements.

On the two [48-day maps](DecisionAccess01723.csv), 19 of those governments used three or more identifiers on at least one map. These were ordinary starts at Age 8 with a test player selecting legal decisions. Some governments need specialist buildings, particular terrain, eligible people, neighbours or a crisis. The [72-day comparison](SmallCoasts01723.csv) showed 14 of the 18 maritime governments completing ports on smaller connected islands, up from zero. Three obtained a vessel. No port was completed by this group in the huge connected-island test.

The [opening branch tests](OpeningBranches01723.csv) and [six annual starts per government](CampaignSurvey01723.csv) reproduced the 0.17.22 totals. The [shuffled audit](CampaignAudit.csv) still recorded 43 missed paydays in 21 countries. In the [four-year follow-up](PayrollFollowUp01723.csv), those worlds last missed wages on day 43 of 96.

Returning residents now help only after regular delivery options are exhausted. In two [20-year business campaigns](BusinessRecovery01723.csv), all wages were paid. Civilian meal deficits fell from 66 to 34 person-days and military deficits from 51 to 45. On seed 17263, #199 still fell below 98% on days 371 and 372. The [two incidents](MealShortfalls01723.csv) affected 16 and eight people, down from 26 and 15. The full [test results](Testing.md#01723-campaign-results) include the discarded earlier delivery rule.

## 0.17.22 campaign evidence

All 765 governments could make a founding decision at every starting Age. In separate copies of a standard start, the [founding check](OpeningBranches01722.csv) tried 4,129 offers. It verified 3,075 blocked choices without a change of state. Each of the 1,054 executed choices had a receipt and a working reload. The test counted 1,048 distinct institutional outcomes across the 765 governments. It excludes the fee and the log when distinguishing effects. 153 governments had at least two different outcomes immediately available. Costs, timings, targets and later choices need individual review.

The [shuffled audit](CampaignAudit.csv) recorded 6,665 decisions. All 765 governments acted. On day seven #011 paid three gold to appoint a medic and #070 spent two on provincial consultation. The latter kept the capital. Of 58 offices with crises, 27 later cleared at least one. Twenty-one countries had 43 days with missed pay. No country fell below 98% meal coverage.

The [six-start survey](CampaignSurvey01722.csv) found no missed paydays in 4,590 starts and no national meal coverage below 98%. In the eight [follow-up worlds](PayrollFollowUp01722.csv) where the separate audit found missed pay, total missed paydays over four years fell from 1,049 to 156. The last was on day 43 of 96. The two [twenty-year runs](BusinessRecovery01722.csv) went from 112 missed paydays to zero. The new [meal log](MealShortfalls01722.csv) shows two days below 98% for #199. See [household costs](FiscalAI.md) for how the country and household results differ.

The [twelve-day trials](DecisionPaths01722.csv) recorded 6,834 legal actions. Every government acted and 591 used at least three distinct command IDs. Different targets can produce different IDs. The [six field goals](FieldGoals01722.csv) all had successful runs. The field sample retained 90 days under 98% meal coverage, including difficult starts.

The [additional 224 starts](DecisionFollowUp01722.csv) raised the number of governments observed using at least three different IDs to 665. The 100 below that threshold all offer at least three choices at founding, including disabled choices. The depth of their usable decisions needs individual review. This tally does not certify design uniqueness.

The [Windows release](../../Play%20SOVEREIGN%200.17.22%20Dev.cmd) is separate from the stable installation. All 144 release checks passed. The [timing comparison](Performance.md#01722-input-and-simulation) used the same two logical processors and identical checkpoints. All final states matched. The 2× results improved on both maps, the 4× campaign recorded a longer worst scene gap and the 1× battle warrants further work. The campaign still delayed nine inputs over 33 ms at each speed.

## 0.17.21 campaign evidence

The [installed preview](../../Play%20SOVEREIGN%200.17.21%20Dev.cmd) adds the accelerated battle change to 0.17.20. The Windows export passed its [interface, input, campaign and upgrade checks](Testing.md#01721-presentation-checks). The two previews use the same simulation code. The final simulation suite passed all 143 commands, including 12,240 opening decisions and checks of the restored boards.

All 40 personal objectives now have a recorded win in a fresh campaign. The [last six](FieldGoals01720.csv) were the Genius, Conqueror, Hero, General, Rival and Survivor. Across 298 attempts there were 171 wins, 12 losses and 115 still open. The test starts were selected for those routes.

The [annual survey](CampaignSurvey01720.csv) recorded 42,512 decisions, six missed paydays and no national meal shortfalls. Misses fell from 291. A smaller proportion of affected starts later cleared a crisis, 63.8% compared with 67.6%. The [long business campaigns](BusinessRecovery01720.csv) still recorded 112 unpaid days in 16 of 40 countries.

The [matched 1× campaign runs](HeadlessReplay01720.csv) had 204 scene gaps over 33 ms, down from 544. Both builds still had 18 delayed inputs. At 4× the [accelerated battle update](PlayerSpeeds01721.csv) brought the longest sampled gap down from 300 ms to about 75 ms. Shorter gaps became more frequent. These measurements exclude the physical device and display.

## 0.17.19 campaign evidence

* The [annual survey](CampaignSurvey01719.csv) recorded 291 missed paydays in 146 of 4,590 starts, down from 2,234 in 838 starts. National meals stayed at or above 98% in the survey. There were 39,081 decisions and 1,722 starts with honours. In [160 matched openings](OpeningMarkets01719.csv), early trade eliminated 218 missed paydays, with 45 fewer residents at the end of year one.
* The [business campaigns](BusinessRecovery01719.csv) repaid 5,335 gold on two maps. The same 112 country-days still saw unpaid wages as in 0.17.18. The [timber correction](FiscalAI.md#first-markets-and-timber-in-01719) restored housing on 17208. The four-year tests passed on all 120 starts.
* [Guided orders](CharacterOrders01719.csv) and [follow-up decisions](CharacterFollowUp01719.csv) produced 156 wins in 280 attempts. The 1,396 reloads preserved career records. The Genius, Conqueror, Hero, General, Rival and Survivor require further proof. The [guide](Playing.md#personal-career-orders) explains what can be reviewed before confirmation.
* The [final build](Testing.md#01719-campaign-results) passed 143 simulation checks, the Windows headless smoke, both migration sources, paid order carryover and shared-library checks. The [timing comparison](Performance.md#01719-windows-preview) separates simulation work from the Windows scene and input tests.

## 0.17.18 campaign evidence

* The [20-year account comparison](FiscalAI.md#payroll-and-first-markets-in-01718) recorded 112 missed paydays, down from 113. Soldier-days with a deficit fell from 43 to 41 and civilian-days from six to two. The two worlds ended with 57 fewer residents combined.
* The [new market order](Playing.md#opening-a-first-market) preserved all 160 opening outcomes. All four [explorer journeys through three landscapes](CharacterMarkets01718.csv) led to a personal victory. Across both previews, 20 of 40 personal goals have at least one ordinary campaign win.
* The [vote preview](Playing.md#reviewing-a-vote) explains the effect of a replacement before a vote. The last 16 decisions and 12 completed personal challenges persist across leadership changes. The [trait adviser](Playing.md#changing-government) fills open slots while keeping the player’s choices.
* The [annual memory samples](AnnualMemory01718.csv) and the long campaign test cover growth and release. [Pacing checks](Performance.md#01718-windows-preview) compare identical simulation end states and separate Windows campaign and battle input replays.

## 0.17.17 campaign evidence

* On 17263 the [Electronics Manufacturer](FactoryAndGuards01717.csv) paid every wage over 20 years. On day 340 it finished with 61.33 gold, compared with 29.13 unpaid in the previous build. The temporary rate returned to 12%. On 17232 there were still three early misses.
* On the original day 327 checkpoint the six returning guards at #207 ate on day 332. Across both [business maps](PayrollAndMeals01717.csv), missed paydays fell from 133 to 113, soldier-days with a deficit from 56 to 43 and national meal coverage below 98% from one day to none. There were six civilian deficit days, up from two. The [remaining pay and food gaps](BusinessRecovery01717.csv) include two new late shortfalls at #191.
* The [character survey](CharacterGoals01717.csv) covers all 40 personal tracks across three starting settings and two maps. The public priority choices produced 93 victories across 17 different offices in 240 starts. Thirteen offices won in every setting. [Ordering a market](CharacterMarkets01717.csv) in the 160 Timeless and Age 14 repeats eliminated missed payroll in those openings. Eleven additional attempts succeeded, including first wins for #673 and #677.
* The [20-nation run](Diplomacy01717.csv) on 17263 recorded five wars and one battle without assigned orders. The [founding and campaign checks](Testing.md#01717-campaign-results) passed. Performance and final graphical review are still open.

## 0.17.16 campaign evidence

* On the [original Age 1 map](DairyRounds01716.csv) first pickup moved from day 188 to day 117. Production improved from one to six batches in twelve years and missed paydays fell from 45 to 41. There were no days below the meal target. Two of the six batches were [made at the pasture](MilkRoute01716.csv). Output remains below 0.17.14.
* Across [40 business campaigns](BusinessRecovery01716.csv), missed paydays fell from 160 to 133. The [Architects’ Guild](GuildPay01716.csv) on 17263 missed five paydays instead of 52. Electronics Manufacturer went from zero to 22 and #209 from two to zero. [Six guards of the Cosmetics Company](MealShortfalls01716.csv) went short on day 332. The count of country-days below 98% coverage fell from two to one.
* The [world survey](CampaignSurvey01716.csv) repeated the previous totals of 4,573 active starts, 37,110 decisions, 2,234 missed paydays and zero meal gaps in year one. This leaves 17 quiet starts, 838 with missed pay and 134 with a crisis and no observed clearance.
* The [twenty-government scenario](Diplomacy01716.csv) ran for twelve Timeless years. An unassisted war over an iron mine lasted from day 70 to 74. No battle was recorded. The separate eight-year Age 14 world saw no war. In the zero-gold trial all three five-founder nations with local stores reached four fed levies by day 37.
* [Verification](Testing.md#01716-campaign-results) includes upgrades from the stable 0.15.6 build and the 0.17.15 preview, four existing company commitments, shared nation designs and a headless Windows export. Physical input, displayed frame pacing, graphical quality and sound remain unverified in this build.

## 0.17.15 campaign evidence

* [Two 20-year business worlds](BusinessRecovery01715.csv) had 160 missed paydays across 19,200 country-days, down from 206. All 46 fewer interruptions came from the [Architects’ Guild on 17263](GuildPay01715.csv). It opened markets four and five on days 420 and 442 and paid everyone for the final 36 days. The 111 early interruptions and [two days of soldier shortages](MealShortfalls01715.csv) across the two worlds remain.
* In [six dairy trials](DairyTrial01715.csv), the Age 1 cooperative used one cart and eleven rebookings. It missed 45 paydays, down from 59. Its first collection slipped from day 151 to 188.
* [Term histories](TermAccounts01715.csv) matched 68 observed wage interruptions across 18,360 country-days. The Parliamentary Republic recorded one agreement kept, one broken and one repaired. [Six starts per government](CampaignSurvey01715.csv) produced 4,573 active starts, 37,110 decisions and 2,234 missed paydays, unchanged from 0.17.14.
* [Windows and regression checks](Testing.md#01715-campaign-results) passed. The earlier stalled save also recovered. Six generated campaigns each ran for 24 days on the original build and 24 more days on this preview. Graphical checks, physical input and timing still require separate verification.

## 0.17.14 campaign evidence

* Open a term to inspect the leader’s record since the first reported day. In the [Timeless term survey](TermAccounts01714.csv), every government reported 24 days. The records counted all 68 short paydays. [Political tests](Testing.md#01714-campaign-results) covered 765 signature programmes, 300 tradition challenges and 100 law appeals.
* In [two twenty-year business worlds](BusinessRecovery01714.csv), countries missed 206 paydays, down from 221. The Supermarket Chain went from 70 missed paydays to zero, but the Architects’ Guild on 17263 rose from four to 98. A fourth market remained unfinished at the end of the [Guild replay](GuildPay01714.csv). Meal gaps below 98% fell from seven to [two](MealShortfalls01714.csv), both affecting troops.
* The [six dairy starts](DairyTrial01714.csv) all collected milk in eight years. From Age 1 the first routed collection came on day 151. Short paydays in that run rose from 37 to 59. Review repeat bookings before the first delivery and their timber cost.
* The [annual survey](CampaignSurvey01714.csv) recorded 4,573 active starts out of 4,590, 37,110 decisions, 2,234 short paydays and no national meal gaps below 98%. The separate [audit](CampaignAudit.csv) observed no wars.
* [The Windows preview](../../Play%20SOVEREIGN%200.17.14%20Dev.cmd) passed headless checks. The [0.17.13 timing report](Performance.md#01713-windows-preview) remains the latest timing evidence.

## 0.17.13 campaign evidence

Open **Market income below payroll** in the top left to review the gold gap and trader vacancies in Treasury. **Locate market** leads to the recommended site. The [Windows checks](Testing.md#01713-campaign-results) cover the household and payroll notices. [Food and payroll](FiscalAI.md#food-and-payroll-in-01713) describes the automated household pickup, staffed emergency harvests and extra market.

* In [two twenty-year worlds](BusinessRecovery01713.csv), country-days below 98% meal coverage fell from 31 to seven. Short paydays fell from 285 to 221 in total, rising from 101 to 162 on map 17232 and falling from 184 to 59 on 17263. Honours fell from 36 to 34. National reserves remained above 490 units during [all seven short days](MealShortfalls01713.csv).
* Across [4,590 starts](CampaignSurvey01713.csv), 4,573 took a decision. The extended [Timeless survey](TimelessFourYears01713.csv) found 119 countries whose first missed payday came after year one. Five remained short after four years. They all paid at the end of [year eight](TimelessEightYears01713.csv), after 61 more short paydays.
* The [dairy extension](DairyFollowUp01713.csv) confirmed delivery on day 79 from Age 8 and day 98 from Age 11. Age 1 still lacked a collection after eight years. The previous Age 11 delivery was 17 days earlier.
* All 765 governments passed their opening, save and review checks. The [annual audit](CampaignAudit.csv) produced no wars. Opening coverage and long-run balance are tracked separately.

## 0.17.12 campaign evidence

The [Windows verification](Testing.md#01712-campaign-results) includes the emergency delivery and location controls. A player can open Nutrition from the top-left warning and distinguish a household problem from a shortage of carried provisions.

* [Two 20-year campaigns](BusinessRecovery01712.csv) reduced days under 98% meal coverage from 99 to 31 across 19,200 country-days. All remaining [observed deficits](MealShortfalls01712.csv) affected housed civilians. #193 and #194 both cleared the threshold throughout both runs. Missed paydays rose from 281 to 285. Principal was fully repaid by year 20.
* The [six-start survey](CampaignSurvey01712.csv) held at 4,573 active starts, 37,108 decisions and 333 later clearances across 467 starts with a crisis. The [Timeless follow-up](PayrollFollowUp01712.csv) reproduced 147 missed paydays. #491 stopped missing pay after day 77 through day 192. Four of six [dairy trials](DairyTrial01712.csv) earned an honour, up from two.
* Both the 765-government transfer test and all 12,240 founding Age checks passed. The 70-year campaign reached Age 16 and recorded no wars. The alliance trial still needed a prepared conflict. No player save was opened.

## 0.17.11 campaign evidence

Read [the 0.17.11 verification results](Testing.md#01711-campaign-results) for the matched controls, limits and reproduction commands. The Windows preview passed the headless smoke. Release trials include the death and replacement of a character leader, a defensive alliance through three battles and a handover of paid orders from 0.17.10.

* The [six-start survey](CampaignSurvey01711.csv) recorded 37,108 decisions with 4,573 active starts. Across the [765 Timeless openings](TimelessRoster01711.csv) there were 68 missed paydays, down from 88. All 12 governments short on day 24 had a full payday by day 30 in the [four-year follow-up](PayrollFollowUp01711.csv). Interruptions recurred.
* The [35-category trial](TimelessPlatforms01711.csv) found 113 kept promises, up from 93, with five working institutions. #241 went from no starts to three kept promises. [120 business starts](TimelessBusiness01711.csv) missed 11 paydays, down from 90, with one fewer honour.
* Across the [two twenty-year campaigns](BusinessRecovery01711.csv), pay shortfalls fell from 390 to 281 while the number of country-days below 98% meal coverage rose from 50 to 99. Principal was fully repaid in both. Use [17232](BusinessControl01711.csv) and [17263](BusinessRecovery01710.csv) for the previous release controls. The [six dairy trials](DairyTrial01711.csv) all installed stalls. Three completed a routed collection and two earned an honour.

## 0.17.10 campaign evidence

Governments made decisions in 4,570 of [4,590 starts](CampaignSurvey01710.csv) and earned an honour in 1,626. There were 2,255 short paydays, down from 4,514 on 0.17.8. These starts include 765 Timeless campaigns. The other five settings start in Ages 1, 5, 8, 11 and 14.

The [one-year survey](TimelessRoster01710.csv) matched 765 governments by map and number. Timeless short paydays fell from 2,161 to 88. Of the 765, 604 improved, 160 were unchanged and one worsened. Veterinary Council missed one payday. Both Vocational College and Virtual Nation paid in full. No day fell below 98% meals. Honours rose from 261 to 318. Fourteen governments ended short.

Over four years, [35 representatives](TimelessPlatforms01710.csv) missed 105 paydays instead of 533, kept 93 promises instead of 74 and had three meal gaps instead of four. On this run 34 started a programme. Examination State, Newspaper Syndicate and Meme Republic kept three, one and five respectively. Research Collective earned an honour and took 94 decisions but started no programme.

In [six Timeless company worlds](TimelessBusiness01710.csv) 71 of 120 businesses improved payroll and six worsened. Short paydays fell from 415 to 90 and honours rose from 84 to 88. All six Car Brand starts won Fleet supplier, up from three. They still missed 21 paydays. The Guild missed three and Clothing Store and Merchant Republic missed none. The separate six-setting trial recorded 115 short paydays and eight meal gaps.

The [verification record](Testing.md#01710-campaign-results) includes legal hearings and remedies, diplomatic withdrawals, new recommendations, tick-level observations, the older roster and paid order transfers. The [performance record](Performance.md) separates the simulation, headless scene timings and the unmeasured display.

## 0.17.9 campaign evidence

A computer government in Timeless now protects one sponsorship cycle of pay for its first two years. In the [42-world rerun](TimelessRoster0179.csv), missed paydays fell from 2,347 to 2,161. 170 governments improved and 41 worsened. Honours rose from 256 to 261. No day fell below 98% meals.

In [six four-year business worlds](TimelessBusiness0179.csv), short paydays fell from 643 to 415. The Guild went from 48 to four. Population and honours declined slightly. Of [35 representatives with local stores](TimelessPlatforms0179.csv), 32 started programmes in both versions, but promises kept fell from 105 to 74. Meal gaps fell from six to four. Other starting Ages keep their existing rules.

## 0.17.8 campaign evidence

The [payday controls](FiscalAI.md) add an adjustable protected reserve and optional resident loans. In three matched [twelve-year worlds](BusinessAccounts0178.csv), the 20 businesses missed 441 paydays, down from 709. Days under 98% meals fell from 30 to 23. Eleven of 60 starts missed more paydays. Residents still held 950 gold of principal at year twelve. The Clothing Store completed every collection in the sample and the Guild missed five paydays across the three worlds.

In [39 worlds](PlatformRoster0178.csv), 761 governments acted and 166 started promises, drawn from all 35 categories. There were 70 missed paydays in year one. The [35 representatives](PlatformCampaigns0178.csv) kept 151 of 165 promises across four years. Neither trial recorded a meal gap. Neither proves payroll stability across Ages.

The [six-start survey](CampaignSurvey0178.csv) recorded 4,570 active starts, 36,028 decisions and no meal gaps. Of 506 starts with a crisis, 360 had a later clear day. Compared with the older survey, missed paydays rose from 4,229 to 4,514. The [70-year campaign](Testing.md#extended-campaign-checks) reached Age 16 for both governments and a dynastic victory. All annual reloads matched.

All eight countries in the [16-year mixed campaign](MixedCampaigns0178.csv) earned honours. The Restaurant met both conditions at nine dawns without player orders. [Player campaigns](Testing.md#player-recovery-and-succession) also verified real injury at V4, recovery by rest and clinic, and The Immortal’s founder-only protection before and after succession.

## 0.17.7 campaign evidence

The [new platforms](Programmes.md) cover every category. Across 35 representatives in two ordinary four-year campaigns, every country started a programme. Countries fulfilled 152 of 167 promises. Four failed and 11 were pending. The programme checks also covered 2,295 leader proposals and 1,065 funded trait challenges under controlled conditions.

Under ordinary budgets, [166 of 765 governments](PlatformRoster0177.csv) began a programme in their first year across 39 worlds, with participants from every category. They kept 98 promises and missed six. Another 65 awaited review. All annual reloads matched.

In [three twelve-year business campaigns](Testing.md#economic-results-in-0177), missed paydays increased from 605 to 709 and days below 98% meals from 11 to 30. The Clothing Store on 17263 cut its missed paydays from 29 to one. On 17201 and 17232 it missed more. In the separate 16-year mixed world on 17232, seven of eight nations earned honours. The Restaurant never held five stars and three active kitchens together.

## Earlier campaign evidence through 0.17.6

The [six-start survey](Testing.md#campaign-survey-and-recovery) covered 252 worlds and 4,590 country starts. Delegates acted in 4,570 starts, with 36,322 decisions. Of 505 starts with a crisis, 358 later had a clear day. There were 4,229 missed paydays across 1,378 starts, including 2,130 days in Timeless. In 0.17.3, 4,230 paydays fell short, including 2,128 in Timeless. No first-year meal coverage fell below 98%. Six governments had at least one quiet start. The [survey](CampaignSurvey.csv) gives seeds to reproduce quiet, unresolved and underpaid starts.

In [six four-year worlds](Testing.md#business-payroll-and-early-trade), the Guild accepted 39 commissions, refused two, earned six honours and missed four paydays. On the six Timeless maps it also missed four paydays. One world is shared. Car Brand delivered 67 civilian and 17 army vehicles with three honours. Clothing Store sold 202 garments with five honours. Merchant Republic delivered 128 bundles with six honours after both Age 1 sponsors financed hall stands. See [the ledgers](CompanyCampaigns.csv).

In [three twelve-year comparisons](Testing.md#business-payroll-and-early-trade), Guild shortfalls fell from 57 to 10, Clothing Store from 192 to 120 and all twenty businesses combined from 1,671 to 605. Days under 98% meals fell from 19 to 11. Each Merchant Republic backed both caucuses by day 72. No shop used mending under delegation. [Software Cooperative](SoftwareCooperative.md) finished at three risk on one map. [Multinational Corporation](MultinationalCorporation.md) distributed 186 and 48 gold per world. Two of six [Dairy Cooperatives](Testing.md#milk-rounds-under-delegation) earned an honour after four years.

For 191–765, see the [working reviews](OfficeIndex.md). The four-day comparison for all 765 governments and the eight-day comparison for 018–765 applied identical advice directly and through delegation. All 710 transfers for 056–765 kept the outgoing ruler’s record and the inherited obligations through a reload. See [the results](Testing.md#windows-build-and-roster-checks).

The 39 short campaigns with 120 gold per nation gave 3,870 actions over twelve days. 761 governments acted, 601 repeatedly. There were 426 later terms and 61 observations of crisis. A four-year follow-up with 266, 001, 659 and 765 reached 194 residents with 123 decisions and 16 later terms.

The [ordinary-budget audit](CampaignAudit.csv) used 39 worlds with two reloads each. In one game year 762 governments made 6,124 decisions. Of those, 629 acted repeatedly. Of 81 with a crisis warning, 47 subsequently had at least one clear day. There were 180 short-pay days across 74 countries, including 158 days across the 300 countries starting at Ages 1–5. No active national institution or war was recorded by day 24. [Conditional and crisis trials](Crises.md) cover eight governments, alliance obligations, defeat, loss of the ruler, relief and constitutional transition.

In the [district campaigns](CampaignSurvey.csv) for 018–055, all 228 country starts took decisions, with 2,243 actions and 278 missed paydays. Every six-day reload matched. In the six 004–017 campaigns, 78 of 84 starts acted and wages fell short on 101 days.

The four-country twelve-year sample reached 627 living residents. All four had active institutional rooms for more than 80 days. The club and One City earned charter victories. Crowned Monarchy ended with 2,717.09 gold and three staffed markets after finishing with 1.75 gold and no market in the original run. The [two-seed comparison](Payroll.md) recorded 12 missed-pay days across 3,456 nation-days.

All 14 countries in the [four-year follow-up](Testing.md#campaign-survey-and-recovery) matched the independent first-year observations. Their last missed payment was on day 55. Four still had no staffed market at the end of day 96.

An [84-year run](Testing.md#windows-build-and-roster-checks) reached Age 16 in both courts. Bram Reed won the dynastic award on day 2,013. There were 1,041 living residents at the last checkpoint, day 2,016. Crowned Monarchy reached term six and Feudal Empire term five. All 84 annual reloads passed. Of 82 earlier checkpoint pairs, zero old states or save strings survived collection. Live managed memory grew from 26.44 MB in year one to 48.38 MB at year 84. After releasing the campaign it measured 21.36 MB with no surviving tracked references. This excludes engine, native and graphics allocations. The separate transfer matrix carried military orders, research, a minister and projects through all 765 changes.

The comparison of post-opening choice labels flagged 32 governments in 58 pairs. The [travel](TravelComparison.md), [community](CommunityComparison.md) and [civic](CivicComparison.md) reviews trace common and different rules. They identify shared movement and eligibility rules as well as apparent similarities caused by names. Player trials and campaign-level analysis are still needed to establish strategic variety. No row is marked fully accepted.

The [16-year mixed campaigns](Testing.md#mixed-campaigns-in-0176) earned 23 of 24 honours under full delegation, down from 24 in 0.17.5. On 17232 the two player staffing orders restored the missing honour. The fully delegated campaigns recorded 543 shortfalls and 18 meal gaps, compared with 652 and 16 before.

## Weighted estimate

**The working estimate is still 99%.** The [section 43 weights](Directive.md) measure implementation coverage. They give 0.6 points to the remaining performance work and 0.4 to other outstanding work. The 100-government decision test closes one verification gap. Formal acceptance still requires individual review, economic follow-up, on-screen navigation, ceremony audio, physical input and steadier live frame timing. No government has final approval against all 30 requirements. This estimate cannot predict the time needed for those checks.

| Area | Earned / possible | Basis and remaining work |
| --- | ---: | --- |
| Government mechanics and content | 34.95 / 35 | All 40 personal objectives have campaign wins. Individual reviews, other victory tracks and long-term balance remain open |
| Traits and synergies | 11.95 / 12 | All 765 charter suggestions with zero to four traits kept, all native four-signature sets and 300 linked challenges. Long-term strategy review remains |
| Politics and legislation | 9.95 / 10 | Constituency histories, live effect previews, sponsor and replacement checks. Long-term political balance remains open |
| Leadership and ceremonies | 9.95 / 10 | 765 titles, 748 paired handovers, 710 transfers and personal outcomes. Inspect visible movement and sound |
| UI and nation designer | 9.95 / 10 | Career previews and confirmation, market orders, legislative records and transitions. Verify high DPI, keyboard travel and visual accessibility |
| AI | 7.95 / 8 | All offices acted in the shuffled audit. Fourteen ports and three first vessels on small connected coasts. The development build passed the matched payroll and national food checks. Individual meal deficits remain |
| Evolution and diplomacy | 4.95 / 5 | Transfers, visits, alliances and five autonomous wars verified. Continue late-Age and sustained allied play |
| Save compatibility | 3.0 / 3 | Representative fixtures satisfy scenario L. All original traits, all 765 preview charters, paid orders and active effects checked. Coverage excludes private historical archives |
| Performance | 2.4 / 3 | [Live Windows measurements](Performance.md#live-windows-results) cover High at 1440 × 900. The longer 1× run recorded 8 of 707 inputs over 33 ms. Accelerated day changes, battle frame spikes and physical device latency remain open |
| Testing and polish | 3.95 / 4 | 144 Release checks, 4,129 opening offers, 100 targeted government reviews, matched campaigns, migrations and Windows smoke tests. Displayed and individual design checks remain |

## Phase handoff

| Phase | Status and remaining work |
| --- | --- |
| G0 | Audit recorded. Reference branch and versions above |
| G1–2 | Registry, state, requirements, prices and consequences integrated. All opening loops present. Deep design acceptance pending |
| G3 | Four slots, shared choices and funded challenges in place. Recheck stacking, AI selection and strategic variety |
| G4–5 | Catalogue search, filters, comparison, favourites, leadership and 14 optional political dimensions implemented. Dashboard includes all 16 navigation destinations. Verify display size, clipping, shortcuts and keyboard-only travel graphically |
| G6–9 | Leadership, elections, ceremonies, cabinet and named successors connected. Daily pay and food records, term verdicts, challenge ballots and retirements. Expand family relationships, art, animation and rivalries |
| G10–13 | Daily census, issue groups, coalition, opinion trends, sponsored laws, succession reform and voluntary charter changes integrated. Expand party histories, law-specific outcomes and transitions |
| G14–16 | Working reviews and six annual starts per government. Extend the long campaigns, evaluate crisis recovery and verify player-facing presentation |
| G17–18 | Industry, finance, research, examinations, health and agricultural follow-ups integrated. Expand economic and international consequences |
| G19–21 | All families received additional scenarios. Complete the detailed competition, restaurant and piracy checklists |
| G22–23 | All families received additional scenarios. Expand industrial transitions, mission consequences and map integration |
| G24 | All 40 personal objectives achieved from founding resources. Broaden the range of seeds and play styles |
| G25–26 | Community invitations, hobby returns and experimental follow-ups integrated. Verify deep objectives, location constraints and long-run consequences |
| G27–29 | Political branches and convertible buildings tested. Visits and report uses in place. Modular converted buildings added. Royal marriages and asylum implemented. More specialist structures, agreements and victories outstanding |
| G30–32 | Task queue, recommendations, personal restrictions, limited approvals, alerts, construction quotes, research, freight and field supply tested. Added payroll projection, automatic reserves, resident notes paid gathering, shortage alerts and local meal delivery. Recheck multi-town strategy, household debt and later Age starts |
| G33–35 | Recorded 1×, 2× and 4× outcomes and timings. Confirm displayed pacing and physical input, including congested battles |
| G36–37 | Original wing designs installed and checked headlessly. Graphical review and individual design checks remain open. Older builds are retained |

Further evidence is in [Testing.md](Testing.md), [Coverage.csv](Coverage.csv) and [Performance.md](Performance.md). No species expansion work has begun.

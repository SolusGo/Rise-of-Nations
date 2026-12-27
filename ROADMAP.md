# Roadmap

## Playable foundation

- Continuous seeded terrain and procedural low-poly art
- Free placement, construction priority, citizen-led housing and demographic change
- Physical hauling, local and national stocks, shared meal allocations, household accounts, taxes, wages and a treasury
- Influence-driven territory and a political map
- Military companies, formations, field supply, naval transport and rival nations
- Negotiated tariffs, protectorates, vassalage, independence and overseas refuge
- Configurable maps and rosters, a searchable national directory, and persistent settlements
- Named campaign saves, automatic rotation, recoverable backups, and a headless campaign runner
- Civilian evacuation and return by land or ship, household journeys, local loyalty and language classes with interpreters
- Plot surveys, role-specific recruitment, service terms, veterans’ pay, wage relief and industrial safeguards
- Coalition withdrawal, restoration after capital loss, military supply detours and emergency grain diversion
- Horse carts, priority freight circuits, train timetables, field ammunition and equipment replacement
- Siege supply denial, reconstruction and archived campaign results with witnessed events

## Current gameplay evidence

The [campaign record](Docs/Campaign/README.md) covers the five-worker start, crisis, reload, second settlement and victory. All twelve story files still match after the field supply, political, trade and research updates. In a separate branch, extending a freight permit produced two additional sea deliveries. In six 20-nation games under fog there were 53 wars, including six with multiple defenders. An ally left one war on day 84 after its defence pact expired. The principals continued fighting until day 91.

In five ordinary three-nation island games, five nations researched rail engineering, up from zero before the university supply changes. No stations appeared. Prepared industrial tests cover actual track investment, international service for three years, a train carrying kiln fuel and last-mile supply to a working foundry.

On a continent, the Verdant League developed its own railway from a five-citizen start. Run `--industrial-opening` to follow a complete 550-day game, reload in transit and compare production with a copy in which the same line closes as soon as it is built. With the 0.11.258 evacuation rules the textile mill completed 450 batches with rail service and 428 in the closure branch. Keeping households together changes later worker assignments. The same seed on 0.11.260 built two lines and supplied a power station as well as mills. Both lines needed repairs by day 550. On 0.11.261, their owners hauled the missing steel and tools to the platforms and repaired each line twice. Their trains delivered 1,014 fuel between them, up from 522 before the maintenance fix. The station takes deliveries by road too. Only the train's delivery counter measures rail cargo.

Across the five continent starts on 0.11.261, three campaigns opened six domestic railways and two stayed on roads. The trains delivered 3,049 fuel. All six lines had workers supplying at least one local industry from the receiving platform. The [release record](IMPLEMENTATION_STATUS.md#011262--windows-release-and-gameplay-checks) separates these outcomes from the prepared international contracts.

Seed 19 now connects the Crimson March and Aurelia by rail from an ordinary start. In `--export-opening`, both sides had to develop their own industries, negotiate passage and arrange a sale. The exporter laid 186 metres of track on day 616. The first train loaded on day 677 and the third payment arrived on day 763. Other seeds may keep using roads.

## Current release

- A family held two beds during an eight-day blockade and landed together after a relief transfer. On a separate Large Archipelago map, a warship lifted a blockade and a supply ship delivered 7.4 food. Both ships made it home. The blockades were staged.
- Five governments completed the mining-town opening. The original Commonwealth elected another governor. The Pirate Republic and Mining Syndicate held succession events on days 186 and 190. The other two governments retained their appointments.
- Briar Crossing now shows how many people and how much stored food each government would receive. In a prepared drought the AI split peacefully on day 14 and reunited on day 28. Both sides had to ratify the return. Separately, the six recorded player branches cover two concessions and four recognitions.
- Accepting a request to sell grain after a referendum can still leave shipments waiting for reserves. The four additional replies record population, meals, stock, treasury and deliveries from each side. Flooded lines can switch new loads to a dry rail connection, a road carrier or a ship.
- Seed 19 repeated its three paid international trains. Seeds 58 and 2412 opened no export line by day 800. Each had one opportunity to survey a route. These starts are examples of different choices.

Optimisation has resumed with [matched simulation and Windows trials](PERFORMANCE.md). The historical checkpoints remain unchanged. See [the release checks](IMPLEMENTATION_STATUS.md) for reproduction and evidence by milestone.

## Living World validation and follow-through

[The complete player campaign](Docs/Campaign/README.md) reached an Endurance victory with 88 residents after a leadership transition, a settlement founding, a trade agreement with twelve sea deliveries, a war and a recovered food shortage. Recheck these orders when balance changes affect the opening. The separate [20-nation endurance run](Docs/Endurance/README.md) has completed 1,066 years. See [the live tracker](IMPLEMENTATION_STATUS.md) for the latest checkpoint and remaining work.

The 0.11.36 replays covered all five seeds in Standard local-store and Archipelago campaigns with reconnaissance and diplomacy. All 30 nations survived 100 elapsed days. The island results include an autonomous iron dispute and ten combat deaths. Keep the national endurance campaign separate from the local-store campaign when resuming.

The six 20-nation starts under fog produced 53 wars, six involving multiple defenders. One ally left early on day 84. The historical national campaign had no new wars after day 94. The earlier review found few current disputes and no active pressure in the last snapshot. The intervening days cannot all be explained from that snapshot. War remains a response to circumstances.

### Further playtesting

Use independent starts to measure how often governments separate, reunite or dispatch a blockade relief mission. The controlled tests demonstrate those choices under the right conditions. Recheck them after changes to food supply, elections or naval balance.

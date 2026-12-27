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

## Next iterations

1. Follow a family through a prolonged blockade. Families now reserve beds and move as a group in local weather emergencies. Controlled tests cover transfers of the departure and arrival towns, a closed quay and interrupted domestic rail freight on one voyage.
2. Repeat the Ashforge mining-town campaign with other governments. The five-person branch now follows the same town through a change of industry and governor with 110 daily reload comparisons.
3. Compare long expeditions on larger island maps. Current company checks include a 48-day rotating siege, a mixed unit withdrawing under fire, a paused merger and a full receiving company.
4. Extend the six recorded Briar Crossing replays to more weather and trade conditions. Check the effects of a failed grain negotiation after a change of government.
5. Compare the seed 19 export service with other climates, distances and trade partners. Record when freight switches back to road or sea.

Optimisation and checkpoint advancement are paused. Earlier [performance trials](PERFORMANCE.md) remain available. The milestone checklist, evidence and next implementation steps live in [IMPLEMENTATION_STATUS.md](IMPLEMENTATION_STATUS.md).

## Living World validation and follow-through

[The complete player campaign](Docs/Campaign/README.md) reached an Endurance victory with 88 residents after a leadership transition, a settlement founding, a trade agreement with twelve sea deliveries, a war and a recovered food shortage. Recheck these orders when balance changes affect the opening. The separate [20-nation endurance run](Docs/Endurance/README.md) has completed 1,066 years. See [the live tracker](IMPLEMENTATION_STATUS.md) for the latest checkpoint and remaining work.

The 0.11.36 replays covered all five seeds in Standard local-store and Archipelago campaigns with reconnaissance and diplomacy. All 30 nations survived 100 elapsed days. The island results include an autonomous iron dispute and ten combat deaths. Keep the national endurance campaign separate from the local-store campaign when resuming.

1. Exercise strategic restraint and recovery across identical seed matrices, coastal campaigns, and hostile starts. A staged blockade and a natural mine war passed. Exercise autonomous naval deployment and relief on more island maps. A protected voyage, a merchant loss, a returning escort and two-way patrols pass controlled checks.
2. The staged ballot, coup, divided railway, crew, passenger, reunification, repeated independence and neutral mediation checks pass. Observe organic movements and multi-party settlements in long campaigns.
3. The opening now demonstrates unassisted cross-border rail service. Matched Frontier offers and autonomous mine conflict now use the same starting stock. Loaded grain now waits out a flood or diverts to another depot. Test repeated storms on a rail and sea route, local price effects and an organic political split.
4. Investigate the lack of new wars since day 94 in the historic national campaign. Compare independent starts under the same rules and check for sources of unresolved tension, viable peaceful trade, reliable intelligence and the recovery of displaced governments. Keep performance work paused.

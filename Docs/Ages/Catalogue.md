# Discovery coverage · v0.12.0

The packaged table has 281 entries. All 281 were completed in [82 controlled starts](Attendance.csv) across both inventory modes with a cost, a working scholar, credited progress and a dated entry. All 281 also had a before and after comparison in a live system. The [286 measurements](Effects.csv) cover 14 systems and show no corresponding change in a neighbour’s research factor. The fixture also checks 37 construction grants. **AI** marks the 172 distinct discoveries learned during the seed 42 solo AI Blitz trial through day 971 on an earlier preview build. **Player** marks the 170 learned through normal commands in the player-order replay. Together these runs observed 181 unique entries. A dash means unobserved in the relevant trial, including ineligible entries.

★ identifies the two foundations per Age. All 305 dependencies, 265 early Age restrictions and 25 identity restrictions were tested through simulation orders. [144 AI openings](Governments.csv) reached Agricultural.
The intended use is the authored goal. The effects column lists measured modifiers, permits, equipment, 130 paid orders and thirteen surface services. The test suite exercises the orders, services and equipment separately. Completion and numeric effects are tested separately from campaign behaviour. See the [release checklist](Progress.md).

Field totals · Administration 19, Agriculture 21, Commerce 23, Communications 19, Culture 21, Engineering 22, FrontierScience 7, Industry 21, Medicine 19, Military 26, Navigation 19, Power 19, Scholarship 25, Transport 20

## Verification by Age

Each advance takes two foundations, eight common discoveries, four fields and two pieces of evidence. At the ceiling the requirements rise to ten common discoveries and five fields. All 136 possible start and ceiling pairs passed the inventory and frontier checks. The final column is the day of Scientific victory in a separate fixed-Age test at 0.1× work. The tests alternate independent and shared frontiers. The AI and player columns count unique technologies from two separate full-progression campaigns.

| Age | Common | Exclusive | Completed in each economy | AI | Player | Fixed victory day |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Primitive | 16 | 0 | 16 | 13 | 16 | 28 |
| Agricultural | 16 | 0 | 16 | 11 | 16 | 21 |
| Bronze | 16 | 0 | 16 | 11 | 12 | 21 |
| Iron | 16 | 1 | 17 | 14 | 14 | 22 |
| Classical | 16 | 5 | 21 | 11 | 11 | 26 |
| Medieval | 16 | 6 | 22 | 9 | 9 | 25 |
| Renaissance | 16 | 5 | 21 | 8 | 8 | 30 |
| Exploration | 16 | 4 | 20 | 9 | 9 | 27 |
| Industrial | 16 | 1 | 17 | 11 | 11 | 25 |
| Electrical | 16 | 1 | 17 | 10 | 9 | 29 |
| Modern | 16 | 0 | 16 | 9 | 9 | 32 |
| Atomic | 16 | 0 | 16 | 10 | 8 | 39 |
| Information | 16 | 2 | 18 | 11 | 10 | 36 |
| Synthetic | 16 | 0 | 16 | 10 | 9 | 32 |
| Space | 16 | 0 | 16 | 12 | 9 | 34 |
| Transcendent | 16 | 0 | 16 | 13 | 10 | 33 |

## 1 · Primitive

AI entry day 1. Programme — First permanent settlement.

| Discovery | Field | Eligible | Intended use | Effects and direct unlocks | AI | Player |
| --- | --- | --- | --- | --- | --- | --- |
| Oral tradition ★ `oral-tradition` | Scholarship | common | Preserve practical lessons at the Elders’ Circle and apprentice another learner | Research +1.5%, Apprentice another learner | Yes | Yes |
| Stone tools ★ `stone-tools` | Engineering | common | Repair tools at the Hearth and shape stone for durable foundations | Construction +1.5%, Repair stone tools · +15% construction within 26 m for 8 days | Yes | Yes |
| Seed selection `crop-selection` | Agriculture | common | Improve food yield and begin seed stores from wild forage | Food +10.0% | Yes | Yes |
| Clean water `clean-water` | Medicine | common | Protect a water point and reduce household illness pressure | Recovery +2.0% | Yes | Yes |
| Spearcraft `spearcraft` | Military | common | Train a spear guard from a hunter and brace against a charge | Training +2.0%, Spear guard | Yes | Yes |
| Trail signs `trail-signs` | Navigation | common | Mark safe crossings and return paths for scouts | Sailing +2.0%, Mark paths · 6 days of extra watch and swifter scouts | Yes | Yes |
| Hideworking `hideworking` | Industry | common | Equip cold-weather wraps and make hunting camps usable in bad weather | Materials +2.0%, Fit winter wraps · protect hunts for 12 days | – | Yes |
| Balanced packs `balanced-packs` | Transport | common | Balance carried loads and improve porter capacity | Storage +4.0%, Capacity +5 | – | Yes |
| Cave painting `cave-painting` | Culture | common | Give the settlement a founding mural and preserve a local achievement | Influence +2.0%, Paint a founding mural | Yes | Yes |
| Signal fires `signal-fires` | Communications | common | Send a visible warning between staffed hill posts | Scouting +2.0%, Maintain a signal fire · 6 nights | – | Yes |
| Hearthcraft `hearthcraft` | Power | common | Share hearth warmth with nearby huts and protect cooking uptime | Industry +2.0%, Share heat with nearby huts · 6 days | Yes | Yes |
| Barter `barter` | Commerce | common | Exchange local surpluses in kind at a meeting place | Trade +2.0%, Sell surplus firewood | Yes | Yes |
| Kin council `kin-council` | Administration | common | Sponsor a second household work crew with consent | Growth +2.0%, MeetingHouse | Yes | Yes |
| Game trails `game-trails` | Agriculture | common | Track replenishing herds and set sustainable hunting limits | Food +2.0% | Yes | Yes |
| Lashings `lashings` | Engineering | common | Reinforce huts and repair palisade joints | Construction +2.0% | Yes | Yes |
| Herbal lore `herbal-lore` | Medicine | common | Let healers stock field remedies using gathered supplies | Recovery +2.0%, Dress wounds of four nearby workers | Yes | Yes |

## 2 · Agricultural

AI entry day 10. Programme — Communal surplus.

| Discovery | Field | Eligible | Intended use | Effects and direct unlocks | AI | Player |
| --- | --- | --- | --- | --- | --- | --- |
| Cultivation ★ `cultivation` | Agriculture | common | Establish renewable farms and farmhouse intake points | Food +1.5%, Farm, Farmhouse | Yes | Yes |
| Irrigation ★ `irrigation` | Engineering | common | Build labour-maintained ditches to improve crop recovery | Construction +1.5%, Dig irrigation channels · 24 days | Yes | Yes |
| Domestication `domestication` | Agriculture | common | Herd livestock and operate a pasture with births and grazing limits | Food +2.0%, Pasture | Yes | Yes |
| Village silos `village-silos` | Agriculture | common | Build a granary with protected seed and emergency grain reserves | Storage +16.0%, Granary | Yes | Yes |
| Tally sticks `tally-sticks` | Administration | common | Track shared stock obligations and settle work contributions | Growth +2.0%, Pay four workers one gold each for recorded shifts | Yes | Yes |
| Mud brick `mud-brick` | Engineering | common | Construct permanent cottages and durable communal stores | Construction +2.0% | – | Yes |
| Pottery `pottery` | Industry | common | Preserve a portion of food in fired storage jars | Materials +2.0% | Yes | Yes |
| Sledges `sledges` | Transport | common | Haul heavy stone loads slowly without draft animals | Storage +2.0%, Quarry → TownHall · 9 capacity | – | Yes |
| Sanitation `sanitation` | Medicine | common | Improve waste handling in dense villages | Recovery +2.0% | – | Yes |
| Harvest feasts `harvest-feasts` | Culture | common | Host a paid surplus feast to recover local loyalty | Influence +2.0%, Fund a four-day harvest feast | Yes | Yes |
| Village watch `village-watch` | Military | common | Staff a wooden watch platform and rotate night sentries | Training +2.0%, Watchtower | Yes | Yes |
| Reed boats `reed-boats` | Navigation | common | Launch a small shore fishing craft carrying a food load home | Sailing +2.0%, TownHall → TownHall · 5 capacity | Yes | Yes |
| Seasonal calendar `seasonal-calendar` | Scholarship | common | Forecast sowing periods and plan harvest shifts | Research +2.0% | – | Yes |
| Market days `market-days` | Commerce | common | Exchange goods between nearby settlements on scheduled market days | Trade +2.0%, Warehouse → Warehouse · 4 capacity | Yes | Yes |
| Charcoal pits `charcoal-pits` | Power | common | Supply small craft hearths from local managed woodlots | Industry +2.0%, Burn pit charcoal | Yes | Yes |
| Message runners `message-runners` | Communications | common | Run a paid courier service between settlements | Scouting +2.0%, TownHall → TownHall · 1 capacity | – | Yes |

## 3 · Bronze

AI entry day 29. Programme — Founders’ charter.

| Discovery | Field | Eligible | Intended use | Effects and direct unlocks | AI | Player |
| --- | --- | --- | --- | --- | --- | --- |
| Bronze casting ★ `bronze-casting` | Industry | common | Unlock copper extraction, alloy workshops and bronze fittings | Materials +1.5%, Forge, Cast bronze fittings from stone and charcoal | Yes | Yes |
| Writing ★ `writing` | Administration | common | Record agreements, keep archives and open a scribal school | Growth +1.5%, School | Yes | Yes |
| Wheel `wheel` | Transport | common | Commission horse carts for freight and rations | Storage +2.0% | – | – |
| Surveying `surveying` | Engineering | common | Improve construction and mark territorial survey points | Construction +12.0% | Yes | Yes |
| Crop rotation `crop-rotation` | Agriculture | common | Improve food and growth through crop rotations | Food +14.0%, Growth +6.0%, TerracedReservoir | Yes | Yes |
| Quarry tools `quarry-tools` | Engineering | common | Expand stone quarries and improve extraction | Materials +12.0%, Refit stone cutters · +25% yield for 12 days | Yes | Yes |
| Looms `looms` | Industry | common | Make cloth in small quantities from worked fibres | Materials +2.0%, Hand weave cloth | Yes | Yes |
| Shield casting `shield-casting` | Military | common | Fit heavier shields and form a protected front rank | Training +2.0%, Shield guard | – | – |
| Composite bows `composite-bows` | Military | common | Train ranged companies and replenish arrows with local inputs | Training +2.0% | Yes | Yes |
| Reckoning `reckoning` | Scholarship | common | Teach arithmetic and reduce workshop measurement waste | Research +2.0%, Calibrate cutting patterns · save 10% of materials for 12 days | – | – |
| River pilots `river-pilots` | Navigation | common | Build a landing stage and move cargo on sheltered water | Sailing +2.0%, Dock | Yes | Yes |
| Weighed trade `weighed-trade` | Commerce | common | Standardise cargo lots for merchants | Trade +2.0% | Yes | Yes |
| Midwifery `midwifery` | Medicine | common | Improve care during household growth | Recovery +2.0%, Visit households · reduce illness pressure for 10 days | – | Yes |
| Monuments `monuments` | Culture | common | Build civic stelae honouring named founders | Influence +2.0%, Raise a stele naming a settlement elder | Yes | Yes |
| Seals `seals` | Communications | common | Authenticate dispatches and improve reliability of received reports | Scouting +2.0%, Dispatch news lasts six days | – | – |
| Draft power `draft-power` | Power | common | Use animal traction at fields and mills | Industry +2.0%, Harness a team · +15% field growth for 10 days | Yes | Yes |

## 4 · Iron

AI entry day 50. Programme — Public works programme.

| Discovery | Field | Eligible | Intended use | Effects and direct unlocks | AI | Player |
| --- | --- | --- | --- | --- | --- | --- |
| Ironworking ★ `ironworking` | Industry | common | Mine and work iron for common tools and arms | Materials +1.5%, IronMine, Recover bog iron | Yes | Yes |
| Company drill ★ `drill` | Military | common | Build formal barracks and teach advanced formation drills | Training +13.0%, Train eight soldiers in formation | Yes | Yes |
| Tempered arms `tempered-arms` | Military | common | Improve weapon performance and unlock armour fitting | Damage +10.0%, Iron guard | Yes | Yes |
| Precision masonry `masonry` | Engineering | common | Construct stone walls, gates and fortified entrances | Construction +13.0% | Yes | Yes |
| Roadbeds `roadbeds` | Transport | common | Build maintained gravel roads and improved cart approaches | Storage +2.0% | – | – |
| Iron ploughs `iron-ploughs` | Agriculture | common | Use iron equipment to work denser fields | Food +2.0%, Fit iron ploughs · +20% field growth for 16 days | Yes | Yes |
| Field dressings `field-dressings` | Medicine | common | Supply first aid to wounded companies before a return march | Recovery +2.0%, Treat up to six wounded soldiers | Yes | Yes |
| Coinage `coinage` | Commerce | common | Open mints and settle merchant payments with fewer losses | Trade +2.0%, Mint 8 gold from local metal | Yes | Yes |
| Standards of measure `standards-of-measure` | Administration | common | Improve storage and survey administration | Influence +9.0%, Storage +5.0%, Index standard bins · add 40 storage per material | Yes | Yes |
| Land navigation `mapmaking` | Navigation | common | Extend land navigation and chart stable routes | Influence +8.0%, Sight +5, Survey national approaches every third day for 9 days | Yes | Yes |
| Geometry `geometry` | Scholarship | common | Improve survey accuracy and enable longer straight works | Research +2.0%, Train engineers to survey longer public works | Yes | Yes |
| Public games `public-games` | Culture | common | Fund games to promote cohesion in crowded towns | Influence +2.0%, Hold local games for nearby residents | Yes | Yes |
| Beacon lines `beacon-lines` | Communications | common | Relay observed threats between frontier watchtowers | Scouting +2.0%, Light nearby signal towers · 10 days | – | – |
| Waterwheels `waterwheels` | Power | common | Power small workshops and grain milling near viable sites | Industry +2.0%, Install a shore wheel · +20% field growth within 16 m for 16 days | Yes | Yes |
| Charcoal ovens `charcoal-ovens` | Industry | common | Build kilns to produce inventory fuel from wood | Materials +13.0%, CharcoalKiln | Yes | Yes |
| Siege carpentry `siege-carpentry` | Engineering | common | Enable assembled battering rams for gate assaults | Construction +2.0% | Yes | Yes |
| Trail relays `trail-relays` | Transport | group/Frontier | Stage one extra ration cache on a long land route | Storage +2.0%, Prepare a six-meal field cache | – | – |

## 5 · Classical

AI entry day 72. Programme — Charter of institutions.

| Discovery | Field | Eligible | Intended use | Effects and direct unlocks | AI | Player |
| --- | --- | --- | --- | --- | --- | --- |
| Civil registers ★ `civil-register` | Administration | common | Establish a Civic Office and improve household registration | Growth +12.0%, CivicOffice, HallOfRecords | Yes | Yes |
| Public libraries ★ `public-libraries` | Scholarship | common | Build libraries, archive discoveries and support visiting scholars | Research +1.5% | Yes | Yes |
| Commercial ledgers `ledger-books` | Commerce | common | Build permanent marketplaces with accountable merchant income | Trade +13.0%, Marketplace | Yes | Yes |
| Trade contracts `contracts` | Commerce | common | Allow longer, guaranteed commercial orders | Trade +13.0%, Capacity +3, Supply agreements up to 180 days, deposit protection up to 18 days | Yes | Yes |
| Warehouse inventory `warehouse-inventory` | Commerce | common | Build indexed warehouses and reserve freight by destination | Storage +19.0%, inspect reserved goods, hauler and destination | – | – |
| Civic training `civic-training` | Administration | common | Improve trained administration, growth and public works | Growth +9.0%, Construction +5.0%, Train two local administrators | Yes | Yes |
| Paving `paving` | Transport | common | Increase road capacity and improve cart speed on finished stone | Storage +2.0% | – | – |
| Aqueducts `aqueducts` | Engineering | common | Bring clean water to dense neighbourhoods through paid works | Construction +2.0%, Supply nearby homes with water · 24 days | – | – |
| Medicine `medicine` | Medicine | common | Establish staffed clinics and reduce illness downtime | Recovery +2.0%, Clinic | Yes | Yes |
| Organisation `organisation` | Military | common | Maintain reserves and improve rotation of depleted companies | Training +2.0%, Rest and drill the most fatigued reservists | – | – |
| Deep keels `deep-keels` | Navigation | common | Build a permanent dock and larger coastal traders | Sailing +2.0%, Cargo ships +12 capacity | Yes | Yes |
| Public forum `public-forum` | Culture | common | Host open hearings and negotiate grievances | Influence +2.0% | – | – |
| Postal roads `postal-roads` | Communications | common | Maintain relay stops to shorten official communication delays | Scouting +2.0%, Road couriers +60% speed | – | – |
| Orchards `orchards` | Agriculture | common | Establish slow-maturing orchards with repeat harvests | Food +2.0%, Plant an orchard · 18 days of fruit | – | – |
| Mill gearing `mill-gearing` | Power | common | Feed a mill and adjacent workshop from the same shaft | Industry +2.0%, Share wheel power with workshops within 16 m for 12 days | Yes | Yes |
| Glassmaking `glassmaking` | Industry | common | Fit improved windows in civic buildings and produce optical blanks | Materials +2.0%, Glaze district windows · protect homes from cold for 16 days | Yes | Yes |
| Public oaths `public-oaths` | Administration | group/Traditional | Let an incoming ruler reaffirm a town charter for a paid loyalty benefit | Growth +2.0%, Reaffirm the charter under the current leader | Yes | Yes |
| Public lectures `public-lectures` | Culture | group/Civic | Offer open lectures that train a learner outside the academic workforce | Influence +2.0%, Open a lecture to a local worker | – | – |
| Sanctuary care `sanctuary-care` | Medicine | group/Faith | Give a staffed communal hall a small emergency care capacity for displaced households | Recovery +2.0%, Open the hall to households in distress | – | – |
| Hidden markets `hidden-markets` | Commerce | group/Outlaws | Operate a small irregular surplus outlet with explicit reputational risk | Trade +2.0%, Sell surplus off the books · lose 4 loyalty | – | – |
| Civic wards `civic-wards` | Administration | origin/aurelia | Give the capital a funded district office to shorten access to public services | Growth +2.0%, Run district services for twelve days | Yes | Yes |

## 6 · Medieval

AI entry day 89. Programme — Endowment of learning.

| Discovery | Field | Eligible | Intended use | Effects and direct unlocks | AI | Player |
| --- | --- | --- | --- | --- | --- | --- |
| Universities ★ `universities` | Scholarship | common | Build a university and train specialist researchers | Research +1.5%, University | Yes | Yes |
| Fortified towns ★ `fortified-towns` | Engineering | common | Raise keeps, stone castles and gatehouse garrisons | Construction +1.5% | Yes | Yes |
| Windmills `windmills` | Agriculture | common | Build staffed windmills to support nearby harvests | Food +2.0%, Windmill | Yes | Yes |
| Horsemanship `horsemanship` | Military | common | Build stables, train mounted scouts and maintain cavalry | Training +2.0%, Mounted scout | – | – |
| Plated armour `plated-armour` | Military | common | Equip heavy cavalry and armoured infantry at a supply cost | Training +2.0%, Men-at-arms | – | – |
| Guilds `guilds` | Commerce | common | Organise artisan apprenticeships and certify skilled labour | Trade +2.0%, Train two workshop apprentices | – | – |
| Boroughs `boroughs` | Administration | common | Delegate local maintenance and enrol chartered districts | Growth +2.0%, Repair up to four damaged district buildings by 30 | Yes | Yes |
| Shipyards `shipyards` | Navigation | common | Establish shipyards for freight vessels and troop transports | Sailing +2.0%, Shipyard | Yes | Yes |
| Coach roads `coach-roads` | Transport | common | Maintain coach inns and scheduled passenger coaches | Storage +2.0%, TownHall → TownHall · 3 capacity | – | – |
| Infirmaries `infirmaries` | Medicine | common | Staff hospitals for longer recovery and chronic care | Recovery +2.0%, Hospital | Yes | Yes |
| Scriptoria `scriptoria` | Culture | common | Preserve a second local copy of a scholar’s work | Influence +2.0%, Copy a signed discovery into the local archive | – | – |
| Heralds `heralds` | Communications | common | Extend reliable envoy reach for independent settlements | Scouting +2.0% | – | – |
| Blast furnaces `blast-furnaces` | Industry | common | Improve metal throughput using kiln fuel | Materials +2.0%, Fire the furnace · +25% line speed for 12 days | Yes | Yes |
| Wind power `wind-power` | Power | common | Drive an unconnected coastal workshop with local wind | Industry +2.0%, Rig coastal sails · drive this off-grid workshop for 14 days | – | – |
| Navigation tables `navigation-tables` | Scholarship | common | Record port distances and shorten later charting work | Research +2.0% | Yes | Yes |
| Counterweights `counterweights` | Engineering | common | Operate a siege engine with setup time and ammunition | Construction +2.0%, Counterweight thrower | Yes | Yes |
| Tournament circuit `tournament-circuit` | Culture | group/Competitive | Host a rotating inter-town competition to spread training and local income | Influence +2.0%, Host a tournament and pay the local entrants | – | – |
| Reserve drills `reserve-drills` | Military | group/Military | Refresh one reserve formation in peacetime without occupying a barracks slot | Training +2.0%, Train nearby reserves in peacetime | – | – |
| Public bakeries `public-bakeries` | Agriculture | group/Food | Convert local grain into limited ready rations for relief crews | Food +2.0%, Bake six field rations | – | – |
| Living legends `living-legends` | Culture | group/Fantasy | Sponsor an epic about a real citizen to rally a recovering community | Influence +2.0%, Sponsor an epic about a living citizen | – | – |
| Field kitchens `field-kitchens` | Agriculture | government/Restaurant | Operate a paid mobile kitchen using delivered food | Food +2.0%, Prepare six meals for nearby troops | – | – |
| Relief columns `relief-columns` | Military | origin/crimson-march | Train a reserve escort to meet an incoming relief convoy at a threatened gate | Training +2.0%, Train an escort at the gate | – | – |

## 7 · Renaissance

AI entry day 105. Programme — National survey.

| Discovery | Field | Eligible | Intended use | Effects and direct unlocks | AI | Player |
| --- | --- | --- | --- | --- | --- | --- |
| Experimental method ★ `experimental-method` | Scholarship | common | Run repeatable scholarly trials and record experimental findings | Research +1.5%, Conduct a repeatable trial in the active field | Yes | Yes |
| Printing press ★ `printing-press` | Communications | common | Publish newspapers and enable local public opinion over current events | Scouting +1.5%, PrintingHouse, Print a public bulletin for six days | Yes | Yes |
| Gunpowder `gunpowder` | Military | common | Equip early firearms and support field artillery with abstract supplies | Training +2.0%, Musketeer | – | – |
| Banking `banking` | Commerce | common | Build banks and finance workshops through capped credit | Trade +2.0%, Bank, Issue 20 gold credit, repay 22 | Yes | Yes |
| Civic patronage `civic-patronage` | Culture | common | Commission named works and attract visiting specialists | Influence +2.0%, Dedicate a work to a local patron | – | – |
| Optics `optics` | Navigation | common | Issue telescopes to scouts and staff an observatory | Sailing +2.0%, MeridianObservatory | Yes | Yes |
| Anatomy `anatomy` | Medicine | common | Train surgeons for modern wards and improve recovery | Recovery +2.0%, Train surgeons · two extra patients per shift for 16 days | Yes | Yes |
| Seed exchanges `seed-exchanges` | Agriculture | common | Exchange seed stock to rehabilitate damaged farms | Food +2.0%, Resow nearby fields below half yield | – | – |
| Urban planning `urban-planning` | Engineering | common | Lay out paid blocks with better access to services | Construction +2.0% | – | – |
| Public accounts `public-accounts` | Administration | common | Audit spending and recover administrative losses | Growth +2.0%, staffed audits cut fees by 20% | Yes | Yes |
| Freight brokers `freight-brokers` | Transport | common | Pool suitable deliveries with scheduled carriers | Storage +2.0%, Check up to six local destinations and carry a train receipt to a warehouse by road | – | – |
| Mine pumps `mine-pumps` | Power | common | Keep deep extraction sites working through seasonal disruption | Industry +2.0%, Pump shafts · protect extraction for 18 days | – | – |
| Steelmaking `steelmaking` | Industry | common | Produce steel at a working forge and unlock the Industrial foundry design | Materials +6.0%, Foundry, Hand forge steel | Yes | Yes |
| Regimental command `regimental-command` | Military | common | Enable field officers to rally dispersed regiments | Training +2.0%, Rally the eight least experienced soldiers | – | – |
| Academies `academies` | Scholarship | common | Fund focused fellowships through learned societies | Research +2.0%, Fund a fellowship in the current research field | Yes | Yes |
| Theatres `theatres` | Culture | common | Stage performances to ease prolonged local unrest | Influence +2.0%, Stage a play for discontented residents | – | – |
| Supplier credit `supplier-credit` | Commerce | group/Business | Advance a capped deposit on a booked shipment with settlement or refund on failure | Trade +2.0% | – | – |
| Visiting fellows `visiting-fellows` | Scholarship | group/Science | Exchange a consenting specialist on a time-limited appointment | Research +2.0% | – | – |
| Travelling exhibits `travelling-exhibits` | Culture | group/Arts | Fund a travelling exhibition that boosts two towns on actual arrival | Influence +2.0%, Prepare an exhibition for the next intertown road shipment | – | – |
| Peer review `peer-review` | Scholarship | government/UniversitySenate | Have a second scholar accelerate a struggling project at a staff cost | Research +2.0% | – | – |
| Seed bourse `seed-bourse` | Commerce | origin/verdant-league | Link an agricultural surplus sale to a partner’s seed recovery | Trade +2.0% | – | – |

## 8 · Exploration

AI entry day 124. Programme — Mechanisation exhibition.

| Discovery | Field | Eligible | Intended use | Effects and direct unlocks | AI | Player |
| --- | --- | --- | --- | --- | --- | --- |
| Frontier wayfinding ★ `wayfinding` | Navigation | common | Build ocean-going vessels and chart new shores | Influence +10.0%, Sight +7, HarbourBeacon | Yes | Yes |
| Overseas charters ★ `overseas-charters` | Administration | common | Organise distant outposts and staffed colonial offices | Growth +1.5% | Yes | Yes |
| Bluewater ships `bluewater-ships` | Navigation | common | Operate oceanic fleets and long expeditions | Sailing +2.0% | Yes | Yes |
| Supply bases `supply-bases` | Transport | common | Stock coastal depots and stage expedition rations | Storage +2.0%, Stock six rations for troops near the pier | – | – |
| Chartered companies `chartered-companies` | Commerce | common | Commission trading posts and share returns with investors | Trade +2.0%, Charter a trading post · 8 gold proceeds, share with local investors | Yes | Yes |
| Insurance `insurance` | Commerce | common | Insure a registered shipment with capped payouts from premiums | Trade +2.0% | Yes | Yes |
| Maritime health `maritime-health` | Medicine | common | Equip voyages with a surgeon and better provisioning | Recovery +2.0% | – | – |
| Star charts `star-charts` | Scholarship | common | Improve fleet navigation and permit observatory surveys | Research +2.0% | – | – |
| Field cannons `field-cannons` | Military | common | Train limbered artillery with a vulnerable deployment phase | Training +2.0%, Field artillery | – | – |
| Precision tools `precision-tools` | Industry | common | Make hand-fitted tools at a small workshop and improve construction | Materials +10.0%, Construction +11.0%, Hand fit two tool sets · aid nearby builders for 12 days | Yes | Yes |
| Dry docks `dry-docks` | Engineering | common | Repair large hulls and refit naval equipment | Construction +2.0% | Yes | Yes |
| Crop exchange `crop-exchange` | Agriculture | common | Adapt crops to a newly settled climate | Food +2.0% | – | – |
| Translation `translation` | Culture | common | Teach interpreters and spread verified texts across language groups | Influence +2.0%, Teach two interpreters and circulate translated study notes | – | – |
| Gazettes `gazettes` | Communications | common | Publish market and war reports subject to visibility | Scouting +2.0%, Publish local news · 8 days | Yes | Yes |
| Efficient furnaces `efficient-furnaces` | Power | common | Recover usable heat to reduce batch fuel demand | Industry +2.0% | Yes | Yes |
| Staff college `staff-college` | Military | common | Establish officer training and improve command effectiveness | Training +17.0%, Damage +4.0%, Train the three senior officers | – | – |
| Tidal almanac `tidal-almanac` | Navigation | group/Maritime | Improve safe port turnaround for repeat voyages with recent observations | Sailing +2.0% | – | – |
| Rotating command `rotating-command` | Military | government/Directorate | Switch a serving officer without losing an established rally order | Training +2.0% | – | – |
| Bonded cargo `bonded-cargo` | Commerce | government/MerchantRepublic | Protect a capped trade deposit across one negotiated port closure | Trade +2.0% | – | – |
| Prize charts `prize-charts` | Navigation | government/PirateRepublic | Extract a dated navigational clue from a legitimately captured vessel | Sailing +2.0% | – | – |

## 9 · Industrial

AI entry day 144. Programme — National electrification survey.

| Discovery | Field | Eligible | Intended use | Effects and direct unlocks | AI | Player |
| --- | --- | --- | --- | --- | --- | --- |
| Mechanical workshops ★ `mechanical-workshops` | Industry | common | Build toolworks and textile mills with physical inputs | Materials +16.0%, Toolworks, TextileMill | Yes | Yes |
| Steam engines ★ `steam-engines` | Power | common | Drive factories and open the national Research Institute | Materials +8.0%, ResearchInstitute | Yes | Yes |
| Rail engineering `rail-engineering` | Transport | common | Survey rails, build freight stations and dispatch locomotives | Storage +7.0%, FreightStation | Yes | Yes |
| Mechanised farming `mechanised-farming` | Agriculture | common | Lease machinery to work farms with fewer labourers | Food +2.0% | Yes | Yes |
| Rifling `rifling` | Military | common | Refit line infantry with rifles and standard ammunition | Training +2.0%, Rifle infantry | – | – |
| Industrial artillery `industrial-artillery` | Military | common | Field heavy guns that require road or rail support | Training +2.0%, Rail and road howitzer | – | – |
| Steamships `steamships` | Navigation | common | Fit powered engines and schedule reliable sea freight | Sailing +2.0% | – | – |
| Structural steel `structural-steel` | Engineering | common | Build steel-frame halls and industrial apartments | Construction +2.0% | – | – |
| Joint stock `joint-stock` | Commerce | common | Fund shared industrial projects with limited claims | Trade +2.0%, Fund a tools venture with up to four investors | Yes | Yes |
| Labour inspection `labour-inspection` | Administration | common | Employ inspectors to identify unsafe workplaces | Growth +2.0% | Yes | Yes |
| Public health `public-health` | Medicine | common | Build sanitation services and reduce neighbourhood illness | Recovery +2.0% | – | – |
| Research labs `research-labs` | Scholarship | common | Equip specialist laboratories for a selected discipline | Research +2.0%, Equip a laboratory for the active field | Yes | Yes |
| Mass education `mass-education` | Culture | common | Expand public schools and broaden access to education | Influence +2.0%, Open a public class for three workers | Yes | Yes |
| Telegraph `telegraph` | Communications | common | Install dispatch lines linking stations and government offices | Scouting +2.0%, Wire public offices and stations within 46 m for 18 days | Yes | Yes |
| Standard parts `standard-parts` | Industry | common | Exchange compatible service parts between workshops | Materials +2.0% | Yes | Yes |
| Passenger rail `passenger-rail` | Transport | common | Fit railway coaches and manage civilian and military seats | Storage +2.0% | Yes | Yes |
| Refit standards `refit-standards` | Industry | group/Industry | Salvage reusable components during scheduled machinery replacement | Materials +2.0% | – | – |

## 10 · Electrical

AI entry day 159. Programme — Mass production charter.

| Discovery | Field | Eligible | Intended use | Effects and direct unlocks | AI | Player |
| --- | --- | --- | --- | --- | --- | --- |
| Electricity ★ `electricity` | Power | common | Build fuelled power stations and supply nearby factories | Industry +1.5%, PowerStation | Yes | Yes |
| Telephone ★ `telephone` | Communications | common | Connect staffed exchanges and improve dispatch between towns | Scouting +1.5%, Open a staffed exchange · relay news to homes for 12 days | Yes | Yes |
| Distribution grid `distribution-grid` | Engineering | common | Extend substations and prioritise essential loads in outages | Construction +2.0%, Substation | Yes | Yes |
| Refrigeration `refrigeration` | Agriculture | common | Preserve local and transported food in powered cold stores | Food +2.0% | – | – |
| Automobiles `automobiles` | Transport | common | Replace carts with road trucks after a paid refit | Storage +2.0% | Yes | Yes |
| Motor logistics `motor-logistics` | Military | common | Maintain mobile supply columns that need fuel and spares | Training +2.0%, Motor scout | Yes | Yes |
| Steel hulls `steel-hulls` | Navigation | common | Add armoured cruisers and improve resistance to storms | Sailing +2.0% | – | – |
| Assembly lines `assembly-lines` | Industry | common | Build vehicle plants with interchangeable production lines | Materials +2.0%, VehiclePlant, Assemble a vehicle chassis | Yes | Yes |
| Modern hospitals `modern-hospitals` | Medicine | common | Replace infirmary wings with powered surgery and critical care | Recovery +2.0% | – | – |
| Technical colleges `technical-colleges` | Scholarship | common | Train electrical engineers and expand applied research | Research +2.0%, Train two power engineers | Yes | Yes |
| Retail chains `retail-chains` | Commerce | common | Allow grocers to send surplus to short stores | Trade +2.0%, Farmhouse → Warehouse · 7 capacity | – | – |
| Public utilities `public-utilities` | Administration | common | Fund minimum power service in vulnerable districts | Growth +2.0% | Yes | Yes |
| Photography `photography` | Culture | common | Record named civic projects in an illustrated town collection | Influence +2.0%, Exhibit a portrait of a working scholar | Yes | – |
| Turbines `turbines` | Power | common | Improve generation efficiency under sustained demand | Industry +2.0% | – | – |
| Radio `radio` | Communications | common | Broadcast warnings and extend military coordination using relay towers | Scouting +2.0%, Broadcast local warnings · 12 days | – | – |
| Electric transit `electric-transit` | Transport | common | Operate commuter trams between staffed stops | Storage +2.0%, TownHall → TownHall · 8 capacity | Yes | Yes |
| Clinical network `clinical-network` | Medicine | government/MedicalCollege | Exchange surplus care slots across connected hospitals | Recovery +2.0% | – | – |

## 11 · Modern

AI entry day 191. Programme — National science commission.

| Discovery | Field | Eligible | Intended use | Effects and direct unlocks | AI | Player |
| --- | --- | --- | --- | --- | --- | --- |
| Motor industry ★ `motor-industry` | Industry | common | Produce serviced engines and vehicle chassis at scale | Materials +1.5% | Yes | Yes |
| Applied science ★ `applied-science` | Scholarship | common | Commission multi-discipline research programmes | Research +1.5%, Convene an interdisciplinary team for the lead subject | Yes | Yes |
| Aviation `aviation` | Transport | common | Construct airfields and operate aircraft with fuel and landing slots | Storage +2.0%, Airfield | Yes | Yes |
| Armoured warfare `armoured-warfare` | Military | common | Train tank crews with repair, terrain and supply requirements | Training +2.0% | Yes | Yes |
| Air support `air-support` | Military | common | Operate reconnaissance and support squadrons from staffed bases | Training +2.0% | Yes | Yes |
| Carriers `carriers` | Navigation | common | Embark aircraft on a carrier with finite sortie capacity | Sailing +2.0% | – | – |
| Highways `highways` | Engineering | common | Build controlled arterial roads for high-volume truck traffic | Construction +2.0% | – | – |
| High rises `high-rises` | Engineering | common | Construct vertical housing with utility demand | Construction +2.0% | – | – |
| Emergency care `emergency-care` | Medicine | common | Dispatch ambulances and prioritise time-critical patients | Recovery +2.0%, Staff an emergency ward for twelve days | – | – |
| Farm cooperatives `farm-cooperatives` | Agriculture | common | Share machinery across neighbouring agricultural districts | Food +2.0% | – | – |
| Containerisation `containerisation` | Commerce | common | Transfer sealed cargo between ships, trains and trucks | Trade +2.0% | Yes | Yes |
| Welfare services `welfare-services` | Administration | common | Support displaced households from an explicit budget | Growth +2.0%, Pay two gold to each of four homeless residents | Yes | Yes |
| Broadcasting `broadcasting` | Culture | common | Fund public news and national cultural programming | Influence +2.0%, Fund national radio programmes · 10 days | – | – |
| Radar `radar` | Communications | common | Detect visible approach corridors with powered stations | Scouting +2.0% | – | – |
| Load dispatch `load-dispatch` | Power | common | Schedule plant output around industrial shifts | Industry +2.0% | Yes | Yes |
| Air mail `air-mail` | Transport | common | Carry documents and small priority shipments over water | Storage +2.0% | Yes | Yes |

## 12 · Atomic

AI entry day 207. Programme — Computing initiative.

| Discovery | Field | Eligible | Intended use | Effects and direct unlocks | AI | Player |
| --- | --- | --- | --- | --- | --- | --- |
| Atomic science ★ `atomic-science` | Scholarship | common | Establish a peaceful atomic research programme | Research +1.5%, Fund a peaceful energy research grant | Yes | Yes |
| Atomic power ★ `atomic-power` | Power | common | Operate regulated civilian generating stations with maintenance and decommissioning | Industry +1.5% | Yes | Yes |
| Diagnostic imaging `diagnostic-imaging` | Medicine | common | Diagnose illness earlier at equipped hospitals | Recovery +2.0%, Calibrate scanners · 24 days | Yes | Yes |
| Semiconductors `semiconductors` | Industry | common | Produce electronics for civil and industrial use | Materials +2.0%, Fabricate an electronics batch | Yes | Yes |
| Television `television` | Communications | common | Provide televised public debates and emergency announcements | Scouting +2.0%, Hold a televised debate · 8 days | – | – |
| Integrated defence `integrated-defence` | Military | common | Coordinate air-defence coverage and aircraft alerts | Training +2.0%, Defence section | – | – |
| Jet travel `jet-travel` | Transport | common | Expand flight range and civilian seat capacity | Storage +2.0% | – | – |
| Maritime search `maritime-search` | Navigation | common | Improve shipwreck location and rescue dispatch | Sailing +2.0% | – | – |
| Food science `food-science` | Agriculture | common | Raise shelf life through centralised processing | Food +2.0% | – | – |
| Intermodal ports `intermodal-ports` | Commerce | common | Automate transhipment scheduling at mixed ports | Trade +2.0%, Check up to nine dock destinations and send a dock load to a scheduled freight service | Yes | Yes |
| Disaster planning `disaster-planning` | Administration | common | Reserve powered shelter space for a region | Growth +2.0%, Prepare eight sheltered homes · 12 days | Yes | Yes |
| Resilient structures `resilient-structures` | Engineering | common | Retrofit tall buildings for storm and flood protection | Construction +2.0% | – | – |
| Cultural archives `cultural-archives` | Culture | common | Preserve recorded civic memory across political transitions | Influence +2.0%, Publish a historical edition | Yes | – |
| Atmospheric observation `atmospheric-observation` | FrontierScience | common | Commission an early atmospheric observation programme | Research +2.0%, Run an atmospheric survey · 12 days of advance watch | Yes | Yes |
| Reserve power `reserve-power` | Power | common | Store a limited emergency electrical supply | Industry +2.0% | Yes | – |
| Computing `computing` | Scholarship | common | Build computing centres and automate administrative workloads | Research +2.0%, ComputingCentre | Yes | Yes |

## 13 · Information

AI entry day 223. Programme — Automation accord.

| Discovery | Field | Eligible | Intended use | Effects and direct unlocks | AI | Player |
| --- | --- | --- | --- | --- | --- | --- |
| Networking ★ `networking` | Communications | common | Build data centres and an internet backbone | Scouting +1.5%, Connect the national network · +20% study for 8 days | Yes | Yes |
| Data science ★ `data-science` | Scholarship | common | Analyse known national records for better forecasts | Research +1.5% | Yes | Yes |
| Programmable factories `programmable-factories` | Industry | common | Convert a factory between compatible recipes with setup loss | Materials +2.0% | Yes | Yes |
| Smart dispatch `smart-dispatch` | Transport | common | Route scheduled freight using current, permitted reports | Storage +2.0%, Largest uncovered shortage first | – | – |
| Port networks `port-networks` | Navigation | common | Share trustworthy berth and transfer information | Sailing +2.0%, inspect berth staffing and availability | Yes | Yes |
| Digital command `digital-command` | Military | common | Coordinate formations and logistics through operational command posts | Training +2.0%, Signals section | – | – |
| Telemedicine `telemedicine` | Medicine | common | Extend staffed urban care to connected rural clinics | Recovery +2.0% | Yes | – |
| Precision agriculture `precision-agriculture` | Agriculture | common | Use soil and harvest records to schedule local inputs | Food +2.0% | Yes | Yes |
| Digital administration `digital-administration` | Administration | common | Process public services remotely during office closures | Growth +2.0%, Staff remote office services for 12 days | Yes | Yes |
| Electronic commerce `electronic-commerce` | Commerce | common | Match distant orders with stocked merchants and actual freight | Trade +2.0% | Yes | Yes |
| Intelligent buildings `intelligent-buildings` | Engineering | common | Meter apartment utilities and reduce avoidable demand | Construction +2.0%, Two homes per residential circuit | Yes | Yes |
| Digital media `digital-media` | Culture | common | Distribute performances to connected settlements | Influence +2.0%, Stream live performances · 14 days | – | – |
| Smart grid `smart-grid` | Power | common | Balance intermittent supply and protect priority loads | Industry +2.0% | – | – |
| Orbital survey `orbital-survey` | FrontierScience | common | Plan orbital mapping and use limited aerial survey passes pending launch | Research +2.0%, Launch survey satellite · 18 days | Yes | Yes |
| Simulation labs `simulation-labs` | Scholarship | common | Rehearse industrial layouts and reduce failed pilot runs | Research +2.0% | Yes | Yes |
| Remote teaching `remote-teaching` | Communications | common | Support geographically dispersed apprentices | Scouting +2.0%, Teach three distant workers | – | – |
| Replay analysis `replay-analysis` | Communications | government/EsportOrganization | Train with recorded domestic engagements at a staffed data centre | Scouting +2.0%, Study the last domestic battle | – | – |
| Interactive models `interactive-models` | Scholarship | government/GameStudio | Turn local production records into an optional simulation exercise for apprentices | Research +2.0%, Train apprentices using workshop records | – | – |

## 14 · Synthetic

AI entry day 311. Programme — Launch programme.

| Discovery | Field | Eligible | Intended use | Effects and direct unlocks | AI | Player |
| --- | --- | --- | --- | --- | --- | --- |
| Robotics ★ `robotics` | Industry | common | Build a robotics works and field industrial machines | Materials +1.5%, RoboticsWorks, Assemble handling equipment | Yes | Yes |
| Machine intelligence ★ `machine-intelligence` | Scholarship | common | Build supervised AI planning facilities and automate approved schedules | Research +1.5%, Second daily dispatch under staffed, powered supervision | Yes | Yes |
| Automated industry `automated-industry` | Industry | common | Operate automated factory lines with maintenance jobs | Materials +2.0% | Yes | Yes |
| Driverless freight `driverless-freight` | Transport | common | Commission autonomous road vehicles with breakdown recovery | Storage +2.0%, Warehouse → Warehouse · 16 capacity | – | – |
| Autonomous farms `autonomous-farms` | Agriculture | common | Equip farms with serviceable robotic harvesters | Food +2.0%, Farm → Farmhouse · 6 capacity | Yes | Yes |
| Assistive care `assistive-care` | Medicine | common | Staff clinics with assisted rehabilitation devices | Recovery +2.0%, Fit rehabilitation devices · 16 days | Yes | Yes |
| Transition training `transition-training` | Administration | common | Fund retraining for workers affected by automation | Growth +2.0%, Retrain a production crew for automation | Yes | Yes |
| Automated ports `automated-ports` | Navigation | common | Move cargo between piers and stores with powered cranes | Sailing +2.0%, Dock → Warehouse · 12 capacity | Yes | Yes |
| Rescue drones `rescue-drones` | Military | common | Operate unarmed recovery drones for stranded crews | Training +2.0% | – | – |
| Predictive orders `predictive-orders` | Commerce | common | Predict shortages from accessible demand histories | Trade +2.0%, Three days of recent demand, target 6–30 units | – | – |
| Generative design `generative-design` | Culture | common | Run public design commissions with named human curators | Influence +2.0%, Curate a public design exhibition | – | – |
| Modular housing `modular-housing` | Engineering | common | Assemble prefabricated housing modules from paid stock | Construction +2.0% | – | – |
| Distributed storage `distributed-storage` | Power | common | Attach emergency cells to essential facilities | Industry +2.0% | – | – |
| Resilient networks `resilient-networks` | Communications | common | Reroute services around failed relays | Scouting +2.0% | Yes | – |
| Autonomous probes `autonomous-probes` | FrontierScience | common | Prepare uncrewed survey probes and run field missions before spaceflight | Research +2.0%, Deploy short-range survey probes · 6 days | Yes | Yes |
| Specialist models `specialist-models` | Scholarship | common | Assist a selected scientific field with capped computational support | Research +2.0%, Train a model for the active field | Yes | Yes |

## 15 · Space

AI entry day 487. Programme — Planetary congress.

| Discovery | Field | Eligible | Intended use | Effects and direct unlocks | AI | Player |
| --- | --- | --- | --- | --- | --- | --- |
| Spaceflight ★ `spaceflight` | FrontierScience | common | Build spaceports and manage civilian launch windows | Research +1.5%, Spaceport | Yes | Yes |
| Orbital construction ★ `orbital-construction` | Engineering | common | Assemble maintained orbital infrastructure from delivered modules | Construction +1.5%, Assemble service platform · 24 days | Yes | Yes |
| Satellites `satellites` | Communications | common | Launch relay satellites and replace expired coverage | Scouting +2.0%, Launch communications relay · 24 days | Yes | – |
| Orbital labs `orbital-labs` | Scholarship | common | Run research shifts on an orbital platform | Research +2.0%, Launch laboratory · 24 days | Yes | Yes |
| Orbital solar `orbital-solar` | Power | common | Provide reliable power during assigned ground-station windows | Industry +2.0%, Deploy solar array · 18 days of district power | – | – |
| Orbital industry `orbital-industry` | Industry | common | Process high-value industrial consignments in orbit and return them | Materials +2.0%, Refine the pod and return three steel | Yes | Yes |
| Orbital freight `orbital-freight` | Transport | common | Schedule launches and recover cargo with finite payloads | Storage +2.0%, Launch one pod · four iron · 12 days in orbit | Yes | Yes |
| Closed farms `closed-farms` | Agriculture | common | Establish high-reliability indoor farms with power dependency | Food +2.0%, Fit indoor growing beds · 30 days on power | Yes | Yes |
| Global rescue `global-rescue` | Navigation | common | Coordinate ocean rescue through an active satellite pass | Sailing +2.0% | – | – |
| Orbital warning `orbital-warning` | Military | common | Give limited warning of large observed mobilisations | Training +2.0%, Launch early warning relay · 16 days | – | – |
| Remote surgery `remote-surgery` | Medicine | common | Staff field clinics using connected specialist teams | Recovery +2.0% | Yes | – |
| Orbital charters `orbital-charters` | Administration | common | Issue finite civilian station permits with inspection duties | Growth +2.0%, Inspect the platform and issue two permits | Yes | Yes |
| Launch brokers `launch-brokers` | Commerce | common | Sell launch capacity to known partners and settle on completion | Trade +2.0%, Advertise berths to research partners · 18 days | Yes | Yes |
| Planetary museum `planetary-museum` | Culture | common | Exhibit verified discoveries from multiple nations | Influence +2.0%, Exhibit an international study · +2 approval for 18 days | Yes | – |
| Deep surveys `deep-surveys` | FrontierScience | common | Reveal rare off-map industrial opportunities through paid expeditions | Research +2.0%, Survey an asteroid and return six iron | Yes | Yes |
| Fusion power `fusion-power` | Power | common | Operate a high-output experimental fusion grid | Industry +2.0% | – | – |

## 16 · Transcendent

AI entry day 597. Programme — No further Age.

| Discovery | Field | Eligible | Intended use | Effects and direct unlocks | AI | Player |
| --- | --- | --- | --- | --- | --- | --- |
| Frontier theory ★ `frontier-theory` | Scholarship | common | Convene a cross-disciplinary institute and select a frontier programme | Research +1.5%, Commission a frontier fellowship | Yes | Yes |
| Planetary works ★ `planetary-works` | Engineering | common | Coordinate continent-scale public projects using contributions from towns | Construction +1.5%, Pledge building materials · contributions from two towns | Yes | Yes |
| Deep space observatory `deep-space-observatory` | FrontierScience | common | Build a great observatory and commission recurring discoveries | Research +2.0%, Observatory | Yes | Yes |
| Stellar collectors `stellar-collectors` | Power | common | Support power-hungry projects using collector arrays | Industry +2.0%, Deploy collector array · 36 days of district power | – | – |
| Adaptive fabrication `adaptive-fabrication` | Industry | common | Change advanced production lines while recovering part of setup inputs | Materials +2.0% | Yes | Yes |
| Ecological restoration `ecological-restoration` | Agriculture | common | Repair depleted landscapes through long-lived restoration crews | Food +2.0%, Restore hunting grounds and scrub local pollution for 12 days | Yes | Yes |
| Longevity care `longevity-care` | Medicine | common | Improve healthy lifespans within demographic and housing limits | Recovery +2.0%, Support older households · 12 days | Yes | – |
| Skybridges `skybridges` | Transport | common | Create high-capacity surface freight terminals using limited transit windows | Storage +2.0%, Warehouse → Warehouse · 32 capacity | Yes | Yes |
| Civil shields `civil-shields` | Military | common | Protect civilian shelters while powered with finite capacity and cooldown | Training +2.0%, Charge a civilian shield · 12 hits | Yes | – |
| Ocean arcologies `ocean-arcologies` | Navigation | common | Establish sea-based habitat extensions dependent on a staffed home port | Sailing +2.0%, Moor habitat · 4 beds, 2 food and 1 tool every six days | – | – |
| Planetary relay `planetary-relay` | Communications | common | Maintain a resilient global civic network with terrestrial fallbacks | Scouting +2.0%, Launch civic relay · 36 days | – | – |
| Intergenerational trust `intergenerational-trust` | Administration | common | Endow a long project that survives succession and budget shocks | Growth +2.0%, Endow the next three national projects | Yes | Yes |
| Resource recovery `resource-recovery` | Commerce | common | Recover capped materials from decommissioned assets | Trade +2.0%, Recover iron from retired tools | Yes | Yes |
| Living memory `living-memory` | Culture | common | Establish a public memory archive linked to actual people and places | Influence +2.0%, Preserve a resident’s life story | Yes | – |
| Interstellar mission `interstellar-mission` | FrontierScience | common | Dispatch a civilian expedition as a national undertaking | Research +2.0%, Construct mission stage · three required | Yes | Yes |
| Synthesis `synthesis` | Scholarship | common | Open advanced repeatable studies and a capstone research option | Research +2.0%, Convene a synthesis · halve the next refinement’s work | Yes | Yes |

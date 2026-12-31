SOVEREIGN
THE SEAT OF POWER
MASTER EXPANSION IMPLEMENTATION DIRECTIVE

============================================================
SECTION 1 — PRIMARY OBJECTIVE
============================================================

Implement a major, complete government, political identity,
leadership and national customisation expansion for SOVEREIGN.

Expansion name

THE SEAT OF POWER

Use the next appropriate major feature version after inspecting
the current repository and any expansion already in development.

This is a substantial expansion to the existing game.

The central objective is to make choosing a government one of
the most exciting and consequential decisions in the entire
campaign.

Players should be able to create extraordinary nations with
genuinely different gameplay experiences, from conventional
historical monarchies to esports organisations, football clubs,
restaurants, secret societies, ant keepers, eccentric characters,
fantasy kingdoms and absurd experimental societies.

The player must retain direct control of their nation and the
ability to choose their government during nation creation.

The expansion must integrate with the existing real-time
strategy simulation, living citizens, physical resources,
economy, warfare, research, diplomacy, settlement management,
food system, construction, military companies and technology
progression.

Implement the complete expansion described in this prompt.

Do not stop after creating a framework, architectural plan,
demonstration, handful of governments, UI mock-up, documentation
or incomplete database.

The final expansion must contain all 765 governments listed
in this directive.

Each of those 765 governments requires a genuinely distinctive
and functional gameplay mechanic.

This is a major long-term implementation objective.

Work through manageable phases, preserve functioning builds
and continue through all phases while execution resources are
available.

============================================================
SECTION 2 — CRITICAL EXISTING PROJECT REQUIREMENTS
============================================================

Before making changes, inspect the current repository, working
tree, branches, build configuration, pending changes, tests,
save formats and implementation progress.

The project is an existing Godot C# RTS game.

Preserve the existing game and build upon its architecture.

Pay particular attention to existing systems including

- Core/NationProfile.cs
- Core/Leadership.cs
- Core/Elections.cs
- Core/Council.cs
- Core/CouncilVotes.cs
- Core/PoliticalTransitions.cs
- Core/LocalGovernment.cs
- Core/GovernmentExile.cs
- Core/Administration.cs
- Core/Companies.cs
- Core/CompanySupply.cs
- Core/Ages.cs
- Core/AgeProgression.cs
- Core/AgesRules.cs
- Core/Research.cs
- Core/LivingPopulation.cs
- Core/Simulation.cs
- Core/CampaignSaves.cs
- Core/CampaignSnapshot.cs
- Core/Nations.cs
- Core/Diplomacy.cs
- Core/StrategicDiplomacy.cs
- Core/Economy.cs
- Core/MonetaryEconomy.cs
- Core/Industry.cs
- Core/Food.cs
- Core/Model.cs
- View/NationDesigner.cs
- View/NationPresets.cs
- View/ElectionPanel.cs
- View/ResearchAndCouncil.cs
- View/AdministrationPanel.cs
- View/Hud.cs
- View/Game.cs
- Data/nations.json
- Data/ages.json
- Data/balance.json
- Docs/Governments.md
- Tests/GovernmentChecks.cs
- Tests/ElectionChecks.cs
- Tests/PoliticalTransitionChecks.cs

These paths reflect the previously inspected version. Locate
their current equivalents wherever necessary.

Preserve all existing expansions and ongoing work, including

- Ages of Humanity
- The Untamed World
- Food and survival systems
- Command and Control
- The Art of War, wherever implemented or in progress
- Existing simulation performance improvements
- Frame pacing and optimisation work
- Government presets
- Imported national flags
- Military company management
- Formation systems
- Research and local logistics
- Existing campaign settings

If another feature is partially implemented, integrate around
it carefully.

Never erase unrelated working changes, unfinished expansion
work, player-created content or existing saves.

Do not use destructive repository resets.

Do not overwrite the player's installed build or campaign
saves during testing.

Maintain save compatibility wherever reasonably possible.

Maintain the existing free-placement RTS world.

Do not introduce hex grids or turn-based movement.

Do not introduce third-person commander mode in this expansion.

============================================================
SECTION 3 — NON-NEGOTIABLE CONTENT TARGETS
============================================================

The completed expansion must provide

- 765 selectable governments
- 35 government categories
- All 144 existing governments preserved and expanded
- 621 additional governments
- 765 unique government mechanics
- At least eight exclusive traits per government
- At least 6,120 exclusive government traits
- At least 200 shared national traits
- At least 6,320 selectable traits in total
- Four selectable national trait slots
- At least 150 meaningful leader personalities
- At least 20 ministerial responsibilities
- At least 500 distinct political events
- At least 100 national legislation options
- At least 100 meaningful constitutional reforms
- Government-specific leadership transitions
- Government-specific titles
- Government-specific AI behaviour
- Government-specific mechanics interfaces
- Government evolution across all 16 existing Ages
- Government-specific achievements and historical milestones
- Political parties and organised interests where appropriate
- Government-specific crises
- Cabinet appointments and dismissals
- National legitimacy and public opinion
- Government succession and leadership ceremonies
- Government history and political statistics
- Fully integrated save and load support
- Complete AI support
- Comprehensive automated testing
- Performance safeguards

These counts are minimum delivery targets.

Do not reduce these targets simply because the expansion is
large.

Additional content is welcome once the required roster is
complete and verified.

Do not inflate completion counts using aliases, duplicates,
unimplemented entries, placeholders or cosmetic variants.

============================================================
SECTION 4 — CORE GOVERNMENT DESIGN PHILOSOPHY
============================================================

Every government should answer the following questions.

1. What is this government?
2. Who holds authority?
3. How does leadership change?
4. What makes this government enjoyable to play?
5. What decisions can only this government make?
6. What special resources or internal conditions matter?
7. What risks does this government face?
8. How does it interact with the existing world?
9. How does it evolve through the Ages?
10. How does an AI nation play it competently?
11. What makes it different from every other government?
12. What happens when the player performs exceptionally well?
13. What happens when they neglect its central mechanic?
14. How does the government recover from failure?
15. What stories can emerge from playing it?

Government identity must influence actual gameplay.

A mechanic consisting solely of a percentage modifier is
insufficient.

A government-specific mechanic must have

- Persistent state
- At least one distinctive gameplay interaction
- Meaningful player decisions
- At least two viable strategic approaches
- At least one meaningful opportunity cost
- At least one consequence of neglect
- A recovery mechanism
- An observable effect on the campaign
- Clear feedback
- AI decision logic
- Save and load support
- Relevant historical records
- Contextual interface controls
- Automated functional tests

Most governments should have multiple interactions.

For example, a Football Club government could have a youth
academy, player development, international transfers, fan
confidence and competitive seasons.

A Bouldering Gym government could have climbing routes,
difficulty grades, climbing competitions, route setters,
athlete development and gym reputation.

A Restaurant government could have menus, ingredient supply,
food critics, culinary reputation and regional dishes.

Do not implement these as three copies of the same progress bar.

Shared systems should be reused intelligently, while government
rules, choices, outcomes and relationships remain distinctive.

============================================================
SECTION 5 — GOVERNMENT ARCHITECTURE
============================================================

Build a scalable, data-driven government architecture.

Avoid enormous central conditional statements containing every
government.

Use appropriate typed systems such as

- GovernmentDefinition
- GovernmentRegistry
- GovernmentCategoryDefinition
- GovernmentMechanicDefinition
- GovernmentMechanicState
- GovernmentActionDefinition
- GovernmentActionResult
- GovernmentRequirement
- GovernmentProgression
- GovernmentCrisisDefinition
- GovernmentEventDefinition
- GovernmentTraitDefinition
- GovernmentTraitEffect
- GovernmentTraitSynergy
- GovernmentLeadershipRules
- GovernmentSuccessionRules
- GovernmentAIPolicy
- GovernmentPresentation
- GovernmentHistoryEntry
- GovernmentCompatibility
- GovernmentSaveMigration
- GovernmentPerformanceMetrics

Adapt the exact names to the existing codebase.

Use stable identifiers.

Preserve existing government identifiers and serialized values.

If the existing enum-based implementation becomes unsuitable,
introduce a compatibility layer and explicit migrations instead
of breaking existing campaigns.

Do not create 765 completely separate simulation loops.

Develop reusable mechanical systems, including

- Elections and voting
- Elections by specific professions
- Tournaments
- Competitive leagues
- Contracts
- Royal succession
- Family dynasties
- Appointments
- Research programmes
- National experiments
- Projects and commissions
- Reputation
- Fame
- Public approval
- Media influence
- Financial investment
- Industrial design
- Product generations
- International franchises
- Voluntary membership
- Cultural influence
- Religious authority
- National ceremonies
- Resource quotas
- Production planning
- Expedition planning
- Trade networks
- Political coalitions
- Autonomous territories
- National challenges
- Personal objectives
- National records
- Loyalty and faction management
- Historical legacies
- Environmental stewardship
- Government transformations
- Character development

Combine these systems with government-specific rules.

Provide a robust interface for unusual mechanics that need
dedicated C# implementations.

Government definitions may use validated structured data,
typed commands, conditions and effects.

Never execute arbitrary code from imported government data.

Provide validation for malformed definitions, missing assets,
unknown effects, duplicate identifiers, circular dependencies,
invalid references and unreachable mechanics.

============================================================
SECTION 6 — GOVERNMENT SELECTION AND NATION DESIGNER
============================================================

Retain direct government selection before starting a campaign.

Every government must be available from the beginning.

Technology should govern the sophistication of its mechanics,
while the selected national identity remains available.

Do not force players to begin as tribes.

The nation designer must support

- Nation name
- National adjective
- National motto
- Flag
- Primary colour
- Secondary colour
- Architecture
- Government category
- Government selection
- Government mechanic preview
- National traits
- Leadership title
- Initial leader
- Initial leader personality options
- Succession system
- Military doctrine
- National AI priorities
- Initial political priorities
- Government difficulty
- Starting Age
- Historical or anachronistic presentation
- Preset saving and loading
- Future species compatibility

Improve the government browser significantly.

Include

- Search by government name
- Search by mechanic
- Search by keyword
- Search by leadership title
- Search by trait
- Search by gameplay effect
- Search by succession type
- Search by category
- Search by economic focus
- Search by military focus
- Search by difficulty
- Search by fictional or realistic theme
- Favourites
- Recently selected
- Random government
- Random government within category
- Random government within filters
- Recommended governments
- Recommended trait combinations
- Comparison between governments
- Alphabetical sorting
- Category sorting
- Complexity sorting
- Portrait or emblem preview
- Keyboard navigation
- Scroll position preservation
- Collapsible categories
- Advanced filters
- Compact list mode
- Expanded card mode

Selecting a government should display

- Its name
- Its category
- A short thematic description
- Its unique gameplay mechanic
- Its primary gameplay decisions
- Its strengths
- Its weaknesses
- Its typical leadership system
- Its special actions
- Its eight exclusive traits
- Its starting complexity
- Its recommended playstyle
- Its future Age development
- Its recommended starting conditions
- A practical gameplay example

Allow filtering for government styles including

- Beginner friendly
- Economic
- Military
- Diplomatic
- Cultural
- Scientific
- Expansionist
- Tall
- Defensive
- Maritime
- Agricultural
- Industrial
- Character-focused
- High risk
- High complexity
- Low micromanagement
- Historical
- Modern
- Fantasy
- Science fiction
- Absurd
- Experimental

Ensure that browsing 765 governments and thousands of traits
remains responsive.

Use virtualised or recycled lists where appropriate.

Do not instantiate thousands of complex controls simultaneously.

============================================================
SECTION 7 — COMPLETE GOVERNMENT ROSTER
============================================================

The following roster is mandatory.

Numbers are catalogue references and must not replace existing
serialized identifiers.

Preserve the existing 144 government identities throughout
the migration.

Each line specifies a government and its distinctive central
gameplay mechanic.

Expand every concept into a complete playable mechanic using
the requirements above.

============================================================
CATEGORY 01 — MONARCHIES AND ARISTOCRACIES
25 GOVERNMENTS
============================================================

001. Crowned Monarchy — Dynastic marriages, legitimate heirs and disputed royal succession.
002. Elective Kingdom — Secure the support of competing noble electors through royal promises.
003. Grand Duchy — Consolidate smaller duchies through inheritance and negotiated privileges.
004. Patrician Oligarchy — Rival wealthy households compete for governing seats and public contracts.
005. Constitutional Monarchy — Balance royal prerogatives against parliamentary authority.
006. Absolute Monarchy — Issue royal decrees while managing accumulating opposition to personal rule.
007. Dual Monarchy — Govern two constituent realms with separate budgets and shared institutions.
008. Regency Kingdom — Govern through temporary regents until a designated heir matures.
009. Imperial Dynasty — Develop a multigenerational imperial legacy through dynastic accomplishments.
010. Merchant Crown — Sell monopolies and commercial privileges to finance the royal household.
011. Warrior Monarchy — Royal legitimacy depends on victories and personal military leadership.
012. Maritime Kingdom — Commission royal expeditions and establish protected overseas possessions.
013. Sacred Kingship — Fulfil ceremonial obligations that maintain the ruler's spiritual authority.
014. Matrilineal Kingdom — Manage inheritance through maternal family lines and marriage alliances.
015. Rotating Crown — Noble houses alternate rule according to negotiated succession agreements.
016. Palace Aristocracy — Competing court factions struggle for access to royal appointments.
017. Enlightened Despotism — Sponsor ambitious reforms while controlling resistance from established elites.
018. Federal Monarchy — Regional crowns contribute troops and taxation to a common sovereign.
019. Exiled Monarchy — Recover confiscated estates and rebuild legitimacy among displaced subjects.
020. Royal Protectorate — Manage dependent territories through appointed royal protectors.
021. Knightly Monarchy — Establish chivalric orders with competing vows and territorial obligations.
022. Hereditary Principality — Divide or concentrate family estates between eligible successors.
023. Scholar Monarchy — Demonstrate royal competence through examinations and intellectual patronage.
024. Ceremonial Crown — Shape national unity through public appearances and ceremonial patronage.
025. Crown of Conquest — Integrate conquered titles without overwhelming the royal administration.

============================================================
CATEGORY 02 — DEMOCRATIC SYSTEMS
30 GOVERNMENTS
============================================================

026. City State — Develop civic districts competing for representation in the city assembly.
027. Neutral Charter — Negotiate foundational rules while preserving broad internal neutrality.
028. Citizen Assembly — Convene citizens physically for major national decisions.
029. Civic Commonwealth — Accumulate civic obligations and redeem them for public services.
030. Direct Democracy — Conduct binding citizen referendums on national proposals.
031. Federal Republic — Negotiate taxation and authority between member states.
032. Judicial Republic — Resolve constitutional disputes through precedent-setting judicial decisions.
033. Municipal League — Coordinate independent municipalities through collective development agreements.
034. Parliamentary Republic — Form governing coalitions and survive confidence votes.
035. Sortition Senate — Randomly selected citizens bring their occupations and experiences into government.
036. Presidential Republic — Campaign for executive mandates and exercise limited veto powers.
037. Semi-Presidential Republic — Divide responsibilities between president and prime minister.
038. Representative Democracy — Draw constituencies and respond to regional electoral competition.
039. Participatory Democracy — Allocate portions of the public budget through citizen proposals.
040. Liquid Democracy — Citizens delegate their votes to trusted representatives for individual issues.
041. Consensus Democracy — Negotiate compromises until major constituencies withdraw their objections.
042. Deliberative Democracy — Commission citizen panels to investigate difficult policy questions.
043. Council Republic — Settlement councils elect delegates to progressively larger assemblies.
044. Bicameral Republic — Reconcile legislation between population-based and territorial chambers.
045. Constitutional Republic — Amend a binding constitution through supermajority procedures.
046. Green Republic — Citizens vote on long-term environmental commitments and conservation budgets.
047. Social Republic — Maintain a negotiated social contract covering housing, wages and food.
048. Cooperative Republic — Public enterprises elect representatives according to employee participation.
049. Pirate Democracy — Crews vote on national expeditions and the distribution of spoils.
050. Frontier Democracy — Newly founded settlements earn political representation through development.
051. Digital Democracy — Develop communication infrastructure for faster remote citizen participation.
052. Citizens' Initiative Republic — Gather signatures to place proposed legislation on the national agenda.
053. Town Meeting Federation — Organise rotating national meetings hosted by different settlements.
054. Recall Democracy — Citizens can initiate mid-term removal of underperforming officials.
055. Coalition Commonwealth — Sustain agreements between ideological blocs with incompatible priorities.

============================================================
CATEGORY 03 — AUTHORITARIAN SYSTEMS
25 GOVERNMENTS
============================================================

056. Imperial Bureaucracy — Establish administrative offices and manage document backlogs.
057. Military Directorate — Balance the interests and loyalties of senior commanders.
058. Military Dictatorship — Maintain officer allegiance while limiting rival military power.
059. Personalist Dictatorship — Concentrate authority around a leader whose absence destabilises institutions.
060. One-Party State — Resolve internal party factions through leadership congresses.
061. Emergency Government — Renew or surrender emergency powers as national crises evolve.
062. Security State — Allocate security personnel between public protection and institutional oversight.
063. Centralised Autocracy — Manage command delays between the capital and distant settlements.
064. Technocratic Dictatorship — Enforce expert development plans despite popular disagreement.
065. Supreme Council — Divide executive control among powerful unelected councillors.
066. Corporate Dictatorship — Control political participation through ownership of essential industries.
067. Revolutionary Directorate — Preserve revolutionary legitimacy while consolidating administrative power.
068. Military Junta — Negotiate rotating command between competing branches of the military.
069. Surveillance Republic — Balance abstract public monitoring coverage against declining trust.
070. Authoritarian Federation — Assign autonomy selectively to prevent regional administrative collapse.
071. Emergency Protectorate — Protect vulnerable territories while facing demands to restore self-government.
072. Bureaucratic Absolutism — Standardise administrative procedures to control corruption and delay.
073. National Unity State — Absorb opposition organisations into negotiated national institutions.
074. Command Economy State — Assign production priorities through centrally controlled distribution schedules.
075. Executive Presidency — Spend executive authority to bypass legislative delays at political cost.
076. Imperial Viceroyalty — Appoint regional viceroys and audit their tribute obligations.
077. Managed Democracy — Balance controlled electoral competition against public demands for reform.
078. Strongman Republic — Demonstrate leadership through public commitments with escalating expectations.
079. Permanent Mobilisation State — Rotate civilians between productive labour and military preparedness.
080. Dissolving Autocracy — Manage a gradual transfer of absolute authority into emerging institutions.

============================================================
CATEGORY 04 — COMMUNIST AND SOCIALIST SYSTEMS
20 GOVERNMENTS
============================================================

081. Trade Union — Negotiate collective bargaining agreements across organised professions.
082. Workers' Cooperative — Workers vote on investment and the distribution of enterprise surpluses.
083. Communist State — Establish multiyear national production plans and redistribute collective output.
084. Socialist Republic — Balance public ownership with independent household and business activity.
085. Syndicalist Federation — Industrial unions operate production chains and negotiate mutual support.
086. Council Communism — Workers' councils coordinate local production through regional delegates.
087. Agrarian Socialism — Organise collective harvests and distribute land according to household needs.
088. Market Socialism — Public enterprises compete while returning profits to national services.
089. Democratic Socialism — Win electoral mandates for welfare expansion and public ownership.
090. Communal Republic — Maintain communal stores with household-level distribution agreements.
091. Industrial Commune — Unite factories into production networks with shared maintenance responsibilities.
092. Resource Distribution Council — Allocate scarce resources through transparent priority queues.
093. Labour Commonwealth — Convert completed public labour into transferable service entitlements.
094. Planned Federation — Coordinate regional production plans with national supply requirements.
095. Participatory Socialism — Citizens propose production targets and vote on investment priorities.
096. Cooperative Confederation — Negotiate shared logistics between autonomous cooperative enterprises.
097. Public Housing State — Establish housing guarantees that govern settlement growth and construction.
098. Universal Provision Republic — Maintain guaranteed minimum access to food and essential services.
099. Post-Scarcity Collective — Gradually remove resource restrictions as automation thresholds are reached.
100. Mutual Aid Commune — Organise voluntary assistance networks between households and settlements.

============================================================
CATEGORY 05 — TRIBAL AND KINSHIP SOCIETIES
20 GOVERNMENTS
============================================================

101. Council of Clans — Negotiate shared decisions between family clans with separate loyalties.
102. Highland Clans — Resolve ancestral territorial disputes through gatherings and shared defence.
103. Tundra Commune — Coordinate winter shelters and seasonal communal provisions.
104. Wetland Compact — Allocate water access and maintain collective flood protection.
105. Tribal Confederacy — Unite autonomous tribes through shared military and ceremonial commitments.
106. Elder Council — Accumulate embodied knowledge through the surviving elder population.
107. Matriarchal Clan — Manage extended household networks through senior family representatives.
108. Warrior Tribe — Promote proven warriors through public trials and military accomplishments.
109. Hunter Council — Allocate hunting grounds according to wildlife populations and seasonal demand.
110. Gatherer Confederation — Establish rotating gathering rights to preserve natural resources.
111. River Clan Society — Coordinate settlements according to river access and seasonal movement.
112. Ancestral Fellowship — Preserve family histories and inherit ancestral obligations.
113. Sacred Grove Council — Protect ceremonial landscapes used for political gatherings.
114. Kinship Federation — Form binding relationships between families across separate settlements.
115. Seasonal Council — Change governing representatives according to seasonal economic priorities.
116. Great Gathering Society — Assemble dispersed communities for periodic leadership and resource decisions.
117. Mountain Clan Compact — Coordinate mountain passes, sheltered valleys and shared transport.
118. Coastal Clan League — Negotiate fishing waters and rescue responsibilities between coastal households.
119. Oral Tradition Council — Pass national knowledge through named storytellers and apprentices.
120. Gift Economy Society — Build reciprocal obligations through ceremonial exchanges of real resources.

Ensure these governments are presented respectfully.
Avoid treating real Indigenous peoples as interchangeable
fantasy stereotypes.

============================================================
CATEGORY 06 — FEUDAL SYSTEMS
15 GOVERNMENTS
============================================================

121. Feudal Empire — Grant territories to vassals who maintain their own military obligations.
122. Mountain Hold — Assign fortress households responsibility for supplies, mining and defence.
123. Feudal Kingdom — Negotiate service contracts between sovereign and hereditary lords.
124. Marcher Lordship — Grant frontier commanders exceptional authority over border settlement.
125. Knightly Fiefdom — Assign land in exchange for equipped military service.
126. Manor Confederation — Develop manor estates through negotiated labour obligations.
127. Merchant Fiefdom — Lease regional trading rights in exchange for public infrastructure.
128. Ecclesiastical Principality — Administer religious estates and secular settlements through competing councils.
129. Castle League — Maintain a network of autonomous castle commanders.
130. Baronial Republic — Negotiate charters with powerful territorial barons.
131. Tribute Empire — Extract negotiated tribute while managing tributary independence.
132. Landed Aristocracy — Consolidate agricultural estates through mortgages and inheritance.
133. Frontier Principality — Reward successful settlers with local titles and development rights.
134. Imperial Marches — Coordinate semi-independent military provinces against common threats.
135. Vassal Confederation — Elect a temporary high lord during collective emergencies.

============================================================
CATEGORY 07 — RELIGIOUS GOVERNMENTS
30 GOVERNMENTS
============================================================

136. Theocracy — Interpret religious mandates while maintaining spiritual authority.
137. Archive Priesthood — Preserve sacred records that unlock institutional privileges.
138. Hospitaller State — Establish protected care networks for travellers and wounded citizens.
139. Monastic Order — Organise self-sufficient monasteries with specialised disciplines.
140. Oracle Council — Interpret uncertain predictions and commit to contingency plans.
141. Pilgrim League — Establish pilgrimage routes, hospitality sites and seasonal gatherings.
142. Reform Synod — Debate institutional reforms while managing doctrinal divisions.
143. Sacred Dynasty — Confirm royal succession through ceremonial recognition.
144. Shrine Federation — Maintain independent shrines competing for patronage.
145. Temple City — Develop a central ceremonial complex through collective labour.
146. Papal Republic — Convene an electoral conclave among senior religious officials.
147. Missionary Order — Establish voluntary cultural missions in consenting foreign settlements.
148. Ascetic Commonwealth — Adopt voluntary restrictions in exchange for communal achievements.
149. Monastic Federation — Coordinate multiple orders with competing interpretations of service.
150. Holy See — Mediate disputes between other nations through recognised moral authority.
151. Cathedral State — Construct multigenerational ceremonial monuments funded through patronage.
152. Mystical Fellowship — Develop philosophical traditions through contemplative retreats.
153. Clerical Republic — Balance elected representatives against senior spiritual officials.
154. Prophetic Movement — Pursue publicly declared predictions and respond to unfulfilled expectations.
155. Sacred Council — Reach agreement through representatives of several religious communities.
156. Covenant Society — Establish binding communal promises with periodically renewed commitments.
157. Temple Guardians — Protect sacred sites and rescue endangered cultural artefacts.
158. Religious Commonwealth — Establish voluntary community service and shared charitable institutions.
159. Wandering Mission — Operate a mobile spiritual leadership visiting settlements.
160. Cult of Personality — Build a personality-centred movement dependent on leader reputation.
161. Apocalyptic Fellowship — Prepare emergency resources around predicted national catastrophes.
162. Astral Priesthood — Organise ceremonial calendars around observed celestial events.
163. Nature Faith — Protect culturally significant ecosystems through seasonal obligations.
164. Ancestor Veneration State — Maintain memorial traditions tied to real national family histories.
165. Interfaith Republic — Negotiate shared institutions between multiple belief communities.

Keep real-world religious representations respectful and
accurate where directly referenced.

============================================================
CATEGORY 08 — MILITARY GOVERNMENTS
25 GOVERNMENTS
============================================================

166. Archer Brotherhood — Establish professional archery schools and compete in marksmanship trials.
167. Border Legion — Rotate experienced companies between threatened border sectors.
168. Fortress Command — Establish defensive zones whose readiness depends on integrated fortifications.
169. Knightly Order — Assign vows and specialised duties to individual knightly companies.
170. Mercenary Company — Accept military contracts and negotiate service payment.
171. People's Militia — Convert local civilian groups into temporary defensive companies.
172. Royal Guard — Develop elite protection units around designated national figures.
173. Siege Guild — Design specialised siege projects and certify siege engineers.
174. Stratocracy — Grant political influence according to military service and rank.
175. Ranger Compact — Maintain dispersed patrol territories and intelligence networks.
176. Military Academy — Develop officer classes through practical training and field examinations.
177. Expeditionary Force — Organise long-distance military campaigns with staged logistics.
178. Veteran Republic — Establish veteran settlements and allocate political privileges for completed service.
179. Warrior Federation — Compete for leadership through inter-company military exercises.
180. Cavalry Dominion — Maintain breeding programmes, remount reserves and mounted traditions.
181. Artillery Directorate — Develop specialised artillery crews and coordinated battery deployments.
182. Defensive Coalition — Build shared regional defence plans with allied nations.
183. Military Industrial State — Coordinate weapons production contracts with mobilisation objectives.
184. Professional Army Republic — Manage career advancement, military salaries and pension commitments.
185. Guerrilla Council — Establish abstract local resistance networks when territory is occupied.
186. Naval Military State — Allocate political responsibility according to fleet command.
187. Strategic Command — Develop conditional contingency plans for multiple theatres of war.
188. Honour Guard Confederacy — Assign ceremonial honours that carry real military obligations.
189. Peacekeeping Directorate — Conduct agreed interventions and maintain international peacekeeping mandates.
190. Last Stand Republic — Prepare layered evacuation and defence plans for existential threats.

============================================================
CATEGORY 09 — CORPORATE GOVERNMENTS
35 GOVERNMENTS
============================================================

191. Architects' Guild — Design settlement masterplans and compete for architectural commissions.
192. Car Brand — Develop vehicle generations and secure civilian and military contracts.
193. Clothing Store — Design seasonal collections using physically available textiles.
194. Merchant Republic — Competing merchant families finance expeditions and influence legislation.
195. Software Cooperative — Develop modular administrative programmes with compatibility and maintenance costs.
196. Multinational Corporation — Establish international subsidiaries with separate balance sheets.
197. Technology Corporation — Manage product development roadmaps and successive product generations.
198. Retail Empire — Optimise shop placement, inventory turnover and customer satisfaction.
199. Supermarket Chain — Coordinate perishable stock between regional distribution centres.
200. Furniture Company — Manufacture configurable household furnishings using available materials.
201. Hotel Corporation — Establish accommodation networks and attract international visitors.
202. Electronics Manufacturer — Develop increasingly sophisticated consumer devices.
203. Toy Company — Create product collections tied to household demographics and seasonal demand.
204. Publishing Company — Commission original books and establish educational distribution networks.
205. Agricultural Corporation — Negotiate cultivation contracts across privately managed farms.
206. Pharmaceutical Corporation — Fund abstract healthcare innovation, regulate production quality and improve treatment access.
207. Cosmetics Company — Develop consumer brands with ingredient sourcing and cultural preferences.
208. Telecommunications Company — Expand communication coverage and manage access subscriptions.
209. Insurance Corporation — Underwrite economic risks and fulfil claims following actual disasters.
210. Real Estate Company — Develop residential estates and respond to changing housing demand.
211. Construction Conglomerate — Manage competing construction divisions and large development contracts.
212. Space Corporation — Finance commercial launch projects and establish orbital service agreements.
213. Entertainment Conglomerate — Coordinate multiple entertainment divisions through shared intellectual properties.
214. Sportswear Company — Sponsor athletes and develop equipment through competition feedback.
215. Luxury Goods Company — Establish prestigious products with controlled availability.
216. Farming Equipment Company — Design machinery according to specific agricultural challenges.
217. Restaurant Franchise — Grant regional operators rights to reproduce approved restaurant formats.
218. Auction Corporation — Establish recurring commercial auctions for scarce production assets.
219. Consulting Company — Resolve organisational problems through time-limited advisory contracts.
220. Recruitment Agency — Match available citizens with vacancies through commissioned placements.
221. Security Company — Negotiate settlement protection contracts and assign guards.
222. Aerospace Manufacturer — Coordinate specialised component production for aircraft programmes.
223. Shipping Corporation — Manage commercial shipping schedules and cargo contracts.
224. Animation Studio — Produce original animated projects through competing creative departments.
225. Corporate Conglomerate — Acquire and coordinate subsidiaries while managing integration costs.

============================================================
CATEGORY 10 — FINANCIAL INSTITUTIONS
15 GOVERNMENTS
============================================================

226. Banking House — Provide development loans and balance deposits against outstanding credit.
227. Auction Exchange — Establish price discovery through competitive bidding for goods.
228. Central Bank — Manage monetary stability using an abstract simulation of currency issuance.
229. Investment Fund — Allocate capital among domestic enterprises and infrastructure.
230. Cooperative Bank — Members collectively vote on regional credit distribution.
231. Insurance Mutual — Pool contributions to recover from actual household and settlement losses.
232. Merchant Bank — Finance international expeditions against expected commercial returns.
233. Development Bank — Issue infrastructure loans tied to public development milestones.
234. Stock Exchange — Operate simulated company valuations responding to production and confidence.
235. Treasury Republic — Manage long-term public debt and national repayment commitments.
236. Credit Union — Establish local savings groups supporting household development.
237. Venture Capital State — Fund risky inventions and retain ownership of successful innovations.
238. Sovereign Wealth Fund — Invest accumulated national surpluses into long-term productive assets.
239. Pension Commonwealth — Maintain retirement funds across generations of working citizens.
240. Commodity Exchange — Negotiate future delivery agreements for physical resources.

============================================================
CATEGORY 11 — SCIENTIFIC INSTITUTIONS
25 GOVERNMENTS
============================================================

241. Research Collective — Allocate scholars between competing collaborative research projects.
242. Academy of Engineers — Certify engineering projects through increasingly difficult practical challenges.
243. Astronomers' Circle — Establish observatories and complete long-term celestial observation campaigns.
244. Botanical Society — Catalogue regional plant diversity and establish conservation gardens.
245. Cartographers' Guild — Commission map surveys and exchange verified geographic knowledge.
246. Inventors' Union — Develop prototypes and decide which inventions receive production licences.
247. Technocracy — Appoint experts according to demonstrated technical competence.
248. Physics Institute — Conduct abstract fundamental research through limited observation facilities.
249. Archaeological Society — Discover and reconstruct historical sites from campaign ruins.
250. Geological Institute — Survey terrain and establish documented geological resource maps.
251. Meteorological Bureau — Establish local weather observations and forecast seasonal risks.
252. Oceanographic Institute — Map marine environments and plan coastal research expeditions.
253. Mathematical Academy — Complete theoretical research challenges that unlock planning capabilities.
254. Robotics Institute — Develop automation prototypes and certify their reliability.
255. Environmental Institute — Establish long-term monitoring of pollution and ecosystem health.
256. Materials Laboratory — Evaluate alternative construction materials through abstract durability testing.
257. Agricultural Research Institute — Conduct controlled field trials comparing crop performance.
258. Wildlife Research Society — Establish observation programmes and track non-invasive wildlife records.
259. Myrmecological Society — Discover, document and protect simulated ant colonies.
260. Archaeological Expedition — Organise mobile field teams recovering valuable historical artefacts.
261. Linguistic Academy — Document languages and develop translation support for foreign relations.
262. Philosophy Institute — Develop competing philosophical schools influencing public institutions.
263. Scientific Expeditionary State — Organise research missions into previously unexplored regions.
264. Innovation Republic — Establish open challenges rewarding citizen-generated inventions.
265. Experimental Method Society — Require independent replication before adopting major discoveries.

Keep research gameplay abstract and appropriate for an RTS.
Do not introduce real-world hazardous laboratory procedures.

============================================================
CATEGORY 12 — EDUCATIONAL INSTITUTIONS
15 GOVERNMENTS
============================================================

266. Examination State — Select government officials through national competency examinations.
267. University Senate — Balance faculty representation and competing academic departments.
268. Public School District — Establish school catchments and track educational access.
269. Private Academy — Attract students through prestige and scholarship programmes.
270. Boarding School — Manage residential education, student welfare and alumni networks.
271. Vocational College — Train workers directly for available national occupations.
272. Military Boarding Academy — Develop cadets through education and leadership exercises.
273. Open University — Distribute adult learning across settlements through flexible courses.
274. Apprenticeship Guild — Pair experienced workers with apprentices who inherit professional knowledge.
275. Library Commonwealth — Build connected libraries and distribute accumulated national knowledge.
276. Teachers' Federation — Assign travelling teachers to districts with educational shortages.
277. International University — Host foreign scholars through negotiated academic exchanges.
278. Scholarship Foundation — Fund talented citizens from disadvantaged households.
279. Student Republic — Student organisations compete to influence educational priorities.
280. Lifelong Learning Society — Support citizens changing professions throughout their lives.

============================================================
CATEGORY 13 — HEALTHCARE ORGANISATIONS
10 GOVERNMENTS
============================================================

281. Medical College — Train physicians through supervised abstract clinical education.
282. Hospital Network — Coordinate patient referrals between specialised treatment facilities.
283. Public Health Authority — Allocate preventative healthcare services according to regional needs.
284. Emergency Response Service — Dispatch rescue teams to actual accidents and disasters.
285. Rehabilitation Institute — Help injured citizens return to suitable occupations.
286. Rural Healthcare Union — Maintain mobile healthcare coverage across remote settlements.
287. Volunteer Ambulance State — Organise citizen response teams and emergency transport.
288. Veterinary Council — Maintain livestock and wildlife welfare through abstract veterinary services.
289. Mental Wellness Foundation — Manage community stress, rest opportunities and social support.
290. Universal Healthcare Republic — Negotiate service commitments against staffing and funding constraints.

============================================================
CATEGORY 14 — AGRICULTURAL GOVERNMENTS
20 GOVERNMENTS
============================================================

291. Agrarian Union — Organise regional planting agreements and shared harvest labour.
292. Orchard League — Establish multiyear fruit cultivation and orchard succession plans.
293. Farming Commune — Coordinate communal fields and collective storage responsibilities.
294. Pastoral Kingdom — Manage grazing rights and herd movement through seasonal pastures.
295. Grain Republic — Establish strategic grain reserves and international grain agreements.
296. Rice Federation — Maintain coordinated irrigation and shared water allocation.
297. Vineyard Confederacy — Develop regional agricultural specialities through harvest quality.
298. Plantation Council — Balance large agricultural estates with worker welfare and local land access.
299. Beekeepers' Commonwealth — Maintain pollination coverage and seasonal honey production.
300. Agricultural Cooperative — Pool farm machinery and negotiate shared operating schedules.
301. Agricultural Export State — Fulfil regional export quotas without compromising domestic nutrition.
302. Permaculture Society — Develop complementary crop ecosystems and sustainable soil management.
303. Seed Preservation Union — Maintain seed diversity and recover from local crop failures.
304. Livestock Republic — Organise livestock markets and balance herd sizes against feed supply.
305. Irrigation Kingdom — Coordinate canals and water rights across farming districts.
306. Greenhouse Federation — Develop protected agriculture with material and heating requirements.
307. Mountain Farming League — Construct terraced fields and maintain slope infrastructure.
308. Mushroom Cultivation Guild — Establish food production in suitable sheltered facilities.
309. Orchard Monastery — Preserve specialist cultivation techniques through agricultural apprenticeships.
310. Harvest Festival Republic — Organise seasonal harvest events linked to genuine production surpluses.

============================================================
CATEGORY 15 — INDUSTRIAL GOVERNMENTS
20 GOVERNMENTS
============================================================

311. Mining Syndicate — Allocate extraction rights across competing mining concessions.
312. Construction Firm — Accept development contracts with deadlines, material deliveries and workforce constraints.
313. Energy Utility — Maintain power generation capacity and prioritise service interruptions.
314. Glassmakers' Guild — Develop specialised glass products for construction and research.
315. Steel Consortium — Coordinate iron processing and industrial steel contracts.
316. Timber Company — Balance forestry concessions against regrowth and construction demand.
317. Volcanic Enclave — Exploit hazardous geothermal terrain while planning emergency evacuations.
318. Factory Republic — Establish production lines with configurable shifts and maintenance schedules.
319. Industrial Federation — Coordinate specialised manufacturing districts through interdependent production chains.
320. Shipbreaking Company — Salvage eligible retired vessels and recover existing materials.
321. Toolmakers' Council — Produce specialist tools matched to national workforce shortages.
322. Ceramic Guild — Develop kiln production and storage container supply.
323. Textile Federation — Manage seasonal clothing requirements and industrial textile demand.
324. Paper Mill State — Produce administrative materials supporting expanding government institutions.
325. Machinery Works — Commission specialised production equipment for existing industries.
326. Precision Engineering Guild — Certify components with demanding performance requirements.
327. Recycling Commonwealth — Recover materials from demolished buildings and discarded goods.
328. Industrial Automation State — Replace selected labour requirements with maintained automation infrastructure.
329. Artisan Republic — Develop master artisans and limited production of exceptional goods.
330. Megaproject Authority — Coordinate multistage national construction programmes spanning several Ages.

============================================================
CATEGORY 16 — TRANSPORTATION GOVERNMENTS
20 GOVERNMENTS
============================================================

331. Railway Company — Develop railway concessions and schedule passenger and freight services.
332. Airline Alliance — Establish connecting passenger networks and coordinate international journeys.
333. Courier Company — Fulfil time-sensitive delivery contracts through physical couriers.
334. Trucking Federation — Manage depot networks and long-distance vehicle delivery routes.
335. Taxi Cooperative — Respond to household transport demand with assigned civilian vehicles.
336. Public Transit Authority — Establish scheduled routes connecting housing to workplaces.
337. Maritime Freight Company — Manage containerised cargo capacity and delivery windows.
338. National Postal Service — Deliver correspondence between real households and institutions.
339. Canal Authority — Develop navigable infrastructure and allocate passage rights.
340. Bridge Builders' Union — Commission strategic crossings and maintain access agreements.
341. Highway Authority — Develop road classifications, maintenance and traffic capacity.
342. Logistics Corporation — Coordinate multimodal delivery contracts across national supply networks.
343. Airport Administration — Allocate limited departure and arrival capacity between aircraft.
344. Caravan Company — Organise escorted merchant caravans with scheduled departure requirements.
345. Ferry Operator — Run repeated civilian crossings between isolated settlements.
346. Railway Engineering Guild — Design rail infrastructure that responds to geographical constraints.
347. Bicycle Courier Republic — Establish low-cost short-distance urban delivery networks.
348. Freight Brokerage — Match available carriers to outstanding commercial loads.
349. International Transport Union — Negotiate shared transport corridors with foreign governments.
350. Space Transit Authority — Develop long-distance launch and landing schedules for future transportation.

============================================================
CATEGORY 17 — SPORTS ORGANISATIONS
30 GOVERNMENTS
============================================================

351. Baseball Franchise — Develop batting orders, pitching rotations and a competitive league season.
352. Basketball Club — Manage a starting five, substitutions and coordinated tactical plays.
353. Boxing Gym — Train individual fighters and negotiate progressively prestigious bouts.
354. Chess Federation — Develop ranked competitors through tactical and positional tournaments.
355. Cricket Board — Manage touring schedules, player fatigue and multi-stage competitions.
356. Cycling Federation — Organise stage races with specialist riders and team support.
357. Football Club — Develop youth academies, transfer players, manage tactics and supporter confidence.
358. Ice Hockey Club — Manage line rotations, physical endurance and seasonal competition.
359. Motorsport Team — Design vehicles, manage drivers and make race-day strategic decisions.
360. Racing Stable — Develop competitive animals through training, rest and welfare management.
361. Rugby Union — Train coordinated forward and backline units with distinct responsibilities.
362. Wrestling League — Organise rivalries, championship lineages and audience-driven performances.
363. Bouldering Gym — Set climbing problems, grade routes, train climbers and host competitions.
364. Sport Climbing Federation — Develop endurance, technical climbing and competitive qualification pathways.
365. Athletics Federation — Train competing athletes across distinct track and field disciplines.
366. Swimming Federation — Develop training facilities, relay teams and qualification standards.
367. Tennis Academy — Manage individual professional careers and tournament calendars.
368. Badminton Club — Develop singles and doubles partnerships around complementary player abilities.
369. Volleyball Club — Manage rotational formations, specialist positions and team chemistry.
370. Table Tennis Association — Develop playstyle matchups through technical training.
371. Gymnastics Federation — Design routines balancing technical difficulty and execution quality.
372. Martial Arts Academy — Develop martial schools, instructors and graded examinations.
373. Weightlifting Federation — Manage weight categories, personal records and recovery periods.
374. Marathon Organisation — Design race routes and manage endurance event logistics.
375. Surfing Association — Select competition locations according to coastal conditions.
376. Ski Resort — Develop seasonal facilities, route difficulty and visitor capacity.
377. Skateboarding Culture — Design public parks and organise creative performance competitions.
378. Golf Club — Construct courses shaped by terrain and host prestigious tournaments.
379. Archery Federation — Run competition circuits and equipment standardisation.
380. Multi-Sport Committee — Qualify national athletes across multiple sporting disciplines.

============================================================
CATEGORY 18 — ESPORTS AND GAMING
20 GOVERNMENTS
============================================================

381. Esport Organization — Manage competitive rosters, coaching, scrims, sponsorships and international tournaments.
382. Game Studio — Develop original games through design, development, testing and release cycles.
383. Esports Academy — Identify young competitive talent and promote players into professional teams.
384. Streaming Guild — Coordinate individual creators, audience overlap and collaborative broadcasts.
385. Speedrunning Community — Complete campaigns and production challenges under timed conditions.
386. Competitive Gaming League — Establish league divisions, promotion and relegation systems.
387. Strategy Gaming Club — Analyse simulated strategic challenges and develop specialised doctrines.
388. Arcade Nation — Build entertainment venues and manage competing attractions.
389. Gaming Hardware Company — Develop hardware generations with performance and production tradeoffs.
390. Game Publisher — Finance independent developers and negotiate release contracts.
391. Indie Game Collective — Coordinate small creative teams under limited development budgets.
392. Virtual Reality Federation — Develop immersive training facilities and virtual competitions.
393. Tabletop Gaming Society — Create original rulesets and organise community campaigns.
394. Tournament Organiser — Host national and international brackets with qualification requirements.
395. Professional Coaching Network — Assign specialist coaches to improve competitive performance.
396. Gaming Convention — Organise seasonal exhibitions, announcements and international attendance.
397. Game Preservation Society — Recover and archive original historical games created by the simulation.
398. Sandbox Builders' Union — Conduct community-designed construction challenges.
399. Modding Community — Develop optional national rule variations through community contributions.
400. Ranked Ladder Republic — Allocate prestige through skill ratings and seasonal competitive resets.

============================================================
CATEGORY 19 — ARTS AND ENTERTAINMENT
25 GOVERNMENTS
============================================================

401. Fashion House — Design collections and influence regional clothing preferences.
402. Film Studio — Produce original films using actors, crews, sets and shooting schedules.
403. Museum Trust — Acquire legitimate historical collections and organise exhibitions.
404. Music Conservatory — Educate performers and develop original national musical traditions.
405. Theatre Republic — Commission plays, stage performances and respond to audience reception.
406. Writers' Republic — Patronise authors and establish literary movements.
407. Travelling Circus — Move attractions between settlements and build international reputation.
408. Opera House — Coordinate large performance productions with specialist workers.
409. Artist Commune — Allocate studios and support emerging artistic movements.
410. Dance Academy — Train performance groups and develop regional dance traditions.
411. Animation Collective — Develop original animated productions through collaborative creative pipelines.
412. Photography Society — Document actual national milestones through simulated photographic collections.
413. Architectural Movement — Develop visual design standards across entire settlements.
414. Sculpture Guild — Produce public monuments based on real national figures and events.
415. National Orchestra — Manage performers, rehearsal schedules and original concert programmes.
416. Comedy Club — Respond to national events through original satire and public performances.
417. Festival Federation — Organise rotating cultural festivals between settlements.
418. Talent Agency — Discover performers and match them with appropriate productions.
419. Cultural Heritage Foundation — Preserve historic buildings through renovation and public funding.
420. Street Art Republic — Establish public art districts responding to citizen participation.
421. Creative Advertising Agency — Develop promotional campaigns for real national industries.
422. Puppeteers' Guild — Produce travelling educational shows for geographically isolated communities.
423. Storytelling League — Develop collective fictional narratives shaped by national history.
424. Theme Park Corporation — Build attractions and manage visitor queues and entertainment demand.
425. Cultural Export State — Negotiate international distribution of original cultural works.

============================================================
CATEGORY 20 — MEDIA ORGANISATIONS
15 GOVERNMENTS
============================================================

426. Newspaper Syndicate — Publish reports about actual campaign events and influence public debate.
427. Streaming Network — Manage broadcasting schedules, viewership and creator contracts.
428. National Broadcaster — Allocate public broadcasting time between information and entertainment.
429. Radio Republic — Develop regional broadcast coverage through transmission infrastructure.
430. Investigative Journalism Guild — Investigate simulated government controversies through available evidence.
431. Documentary Studio — Produce historical accounts of genuine campaign events.
432. News Agency — Sell verified information to consenting foreign nations.
433. Social Media Company — Manage virtual communities and evolving public discussions.
434. Podcast Federation — Host conversations between named political and cultural figures.
435. Independent Press Republic — Protect editorial independence while sustaining publication finances.
436. Sports Broadcasting Network — Negotiate event coverage rights and audience subscriptions.
437. Educational Broadcasting Union — Distribute academic lessons to underserved settlements.
438. Local Media Cooperative — Establish town-specific reporting priorities and regional representation.
439. Public Information Bureau — Coordinate official information during national emergencies.
440. Historical Chronicle Society — Compile, compare and curate accounts of national history.

============================================================
CATEGORY 21 — FOOD AND HOSPITALITY
25 GOVERNMENTS
============================================================

441. Restaurant — Design menus using existing food supplies and respond to customer reviews.
442. Bakers' Guild — Establish bakery production schedules and regional bread specialities.
443. Coffee Roasters — Develop sourcing relationships, roasting preferences and café culture.
444. Culinary Academy — Train chefs and unlock original recipes through ingredient experimentation.
445. Dairy Cooperative — Coordinate milk collection, processing and spoilage management.
446. Fisherfolk Council — Allocate fishing rights and respond to changing fish populations.
447. Spice Company — Establish high-value ingredient routes and culinary trade agreements.
448. Tea House — Develop social gathering establishments and regional tea preferences.
449. Vineyard Republic — Develop harvest-based product vintages and long-term storage decisions.
450. Fast Food Chain — Standardise production for rapid service and consistent supply.
451. Fine Dining Republic — Pursue prestigious culinary reviews through complex dishes.
452. Street Food Federation — Allocate vendor locations according to moving crowds.
453. Food Truck Nation — Relocate mobile kitchens in response to changing local demand.
454. Community Kitchen Society — Provide collective meals through shared food contributions.
455. Hotel and Restaurant League — Coordinate accommodation bookings with visitor food requirements.
456. Seafood Restaurant State — Design menus according to seasonal marine catches.
457. Vegetarian Commonwealth — Develop diverse plant-based nutrition supply chains.
458. Chocolate Company — Establish specialist ingredient sourcing and luxury food production.
459. Ice Cream Federation — Manage temperature-sensitive products and seasonal customer demand.
460. Food Preservation Guild — Develop long-term food preservation contracts.
461. Agricultural Restaurant Commune — Operate an integrated farm-to-table production network.
462. Culinary Competition League — Conduct cooking contests using ingredients sourced from actual inventories.
463. International Cuisine Republic — Introduce recipes through cultural exchange agreements.
464. Soup Kitchen Commonwealth — Prioritise feeding vulnerable households through donations and relief.
465. National Catering Company — Provision military, civic and ceremonial events through scheduled contracts.

============================================================
CATEGORY 22 — CRIMINAL AND OUTLAW GOVERNMENTS
20 GOVERNMENTS
============================================================

466. Bandit Kingdom — Manage outlaw camp loyalty and negotiate abstract territorial protection.
467. Bounty Hunters — Accept lawful simulated contracts to locate wanted fictional campaign figures.
468. Freebooters' League — Distribute expedition proceeds between independent crews.
469. Salvage Syndicate — Compete for legitimate recovery rights following destruction.
470. Smuggler Ring — Manage abstract illicit trade pressure and diplomatic consequences.
471. Thieves' Guild — Maintain fictional guild influence through abstract underworld assignments.
472. Outlaw Confederacy — Negotiate truces between competing outlaw groups.
473. Black Market Republic — Balance unofficial markets against national economic stability.
474. Pirate Syndicate — Coordinate shared maritime bases and independent fictional crews.
475. Underground Arena — Organise regulated fictional combat spectacles and championship rivalries.
476. Rogue Traders — Undertake uncertain commercial expeditions beyond established markets.
477. Exiled Brotherhood — Rebuild a displaced organisation through negotiated pardons and alliances.
478. Crime Family — Manage fictional family succession and competing internal loyalties.
479. Outcast Colony — Integrate displaced citizens with diverse backgrounds.
480. Renegade Mercenaries — Balance independent military contracts against international recognition.
481. Fence Network — Operate an abstract disputed-goods economy with restitution opportunities.
482. Hidden Bazaar — Host concealed fictional markets exposed to changing political pressure.
483. Rebel Traders — Supply politically isolated communities through abstract campaign agreements.
484. Disgraced Nobility — Restore historical family status through public achievements.
485. Reformed Outlaw Republic — Transition from fictional illicit revenue to legitimate enterprise.

Keep all criminal gameplay fictional, abstract and confined to
the simulation.

============================================================
CATEGORY 23 — SECRET SOCIETIES
15 GOVERNMENTS
============================================================

486. Shadow Cabinet — Influence competing public institutions through hidden fictional faction support.
487. Illuminated Council — Uncover a generated chain of fictional historical mysteries.
488. Masked Republic — Separate public leadership titles from private successor identities.
489. Hidden Library — Recover concealed knowledge archives from historical campaign sites.
490. Silent Brotherhood — Coordinate national activity through secret ceremonial agreements.
491. Order of the Compass — Complete geographic mysteries through exploration.
492. Veiled Court — Maintain competing public and private diplomatic priorities.
493. Philosophers' Circle — Influence national development through competing ideological manuscripts.
494. Secret Academy — Develop specialist apprentices through concealed fictional examinations.
495. Ancient Order — Recover institutional traditions lost across earlier Ages.
496. Society of Witnesses — Monitor documented events and adjudicate conflicting historical claims.
497. Keeper of Seals — Control access to significant historical archives through elected custodians.
498. Council of Masks — Rotate anonymous public offices and reveal identities after serving terms.
499. Forgotten Brotherhood — Reconnect dispersed members through surviving historical records.
500. Society of the Last Door — Pursue a procedurally assembled national mystery with branching resolutions.

============================================================
CATEGORY 24 — NOMADIC GOVERNMENTS
15 GOVERNMENTS
============================================================

501. Arctic Expedition — Establish temporary research camps with severe seasonal supply requirements.
502. Desert Caravan — Coordinate water capacity and movement between trade destinations.
503. Frontier Confederation — Move national development priorities along expanding settlement frontiers.
504. Nomad Confederacy — Relocate designated mobile institutions between seasonal camps.
505. Oasis Confederacy — Negotiate temporary access to essential resource locations.
506. Steppe Khanate — Coordinate mounted households, grazing lands and seasonal assembly points.
507. Wandering Kingdom — Relocate the royal court and portable administrative services.
508. Migratory Republic — Vote on seasonal relocation between established destinations.
509. Pastoral Confederacy — Move livestock through a negotiated grazing circuit.
510. Travelling Merchants — Operate mobile trading communities without permanent market dependence.
511. Wandering Scholars — Exchange educational services for accommodation and supplies.
512. Mobile Workshop Guild — Travel between settlements completing temporary production contracts.
513. Refugee Caravan — Find safe destinations while maintaining community cohesion.
514. Seasonal Fisherfolk — Move temporary fishing camps according to resource availability.
515. Pilgrim Caravan — Visit distant cultural destinations through multistage national journeys.

These mechanics must be compatible with the future dedicated
nomadic civilisation expansion.

============================================================
CATEGORY 25 — MARITIME GOVERNMENTS
20 GOVERNMENTS
============================================================

516. Shipwright Guild — Design ship classes and fulfil negotiated naval construction contracts.
517. Free Port — Manage harbour access rights and international commercial privileges.
518. Pirate Republic — Vote on naval expeditions and distribute actual captured resources.
519. Admiralty — Establish naval theatres and promote officers through service records.
520. Floating City — Develop mobile maritime administrative facilities where supported.
521. Hanseatic League — Establish interconnected merchant ports with shared commercial privileges.
522. Island Federation — Coordinate separate island governments and inter-island representation.
523. Lighthouse Compact — Maintain navigation coverage across dangerous coastal routes.
524. Naval Arsenal — Develop dockyard specialisations and naval construction reserves.
525. Pearl Principality — Manage valuable marine resource sites and long-term ecological recovery.
526. River Republic — Coordinate upstream and downstream transport obligations.
527. Whaling Fleet — Manage historically themed marine expeditions, conservation pressures and economic transition.
528. Coastal Trading League — Coordinate scheduled merchant voyages between regional harbours.
529. Oceanic Exploration State — Commission voyages with discovery objectives and return requirements.
530. Maritime Rescue Union — Maintain rescue readiness and respond to vessels in distress.
531. Harbour Republic — Allocate scarce docking capacity between civilian and military ships.
532. Fishing Fleet Federation — Coordinate offshore fishing areas and vessel maintenance.
533. Marine Research Commonwealth — Establish coastal observation stations and maritime research missions.
534. Naval Engineering Academy — Train specialised ship engineers and conduct vessel trials.
535. Archipelago Commonwealth — Maintain distributed public services between geographically isolated islands.

Ensure maritime governments remain playable on maps with
limited navigable water through carefully designed alternative
mechanics, inland waterways or appropriate campaign warnings.

============================================================
CATEGORY 26 — ENVIRONMENTAL GOVERNMENTS
15 GOVERNMENTS
============================================================

536. Forest Wardens — Designate protected forests and regulate sustainable timber harvests.
537. Wildlife Sanctuary — Rescue displaced animals and maintain suitable protected habitats.
538. Animal Sanctuary — Care for rescued animals and attract voluntary public donations.
539. Conservation Republic — Establish national conservation targets through protected land agreements.
540. National Park Authority — Develop public visitor facilities while maintaining ecosystem integrity.
541. Reforestation Commonwealth — Restore depleted forests and monitor long-term regrowth.
542. Climate Council — Plan settlement adaptation against changing seasonal conditions.
543. Water Conservation League — Allocate scarce water resources through conservation commitments.
544. River Guardians — Protect connected waterways from upstream industrial pressure.
545. Sustainable City State — Develop compact settlements with measurable environmental standards.
546. Renewable Energy Federation — Transition industry towards geographically appropriate energy sources.
547. Wilderness Preservation Order — Preserve contiguous natural habitats during territorial expansion.
548. Ecological Restoration Guild — Rehabilitate previously damaged industrial districts.
549. Environmental Research Republic — Balance regional economic decisions against ecological observations.
550. Animal Welfare Commonwealth — Establish humane livestock management and wildlife protection standards.

============================================================
CATEGORY 27 — REVOLUTIONARY MOVEMENTS
15 GOVERNMENTS
============================================================

551. Exiles' Council — Maintain political recognition while seeking a permanent homeland.
552. Underground Republic — Restore representative institutions following political suppression.
553. Revolutionary State — Manage revolutionary enthusiasm and the transition to permanent government.
554. Liberation Front — Coordinate restoration of politically occupied territories.
555. Reformist Movement — Build broad support for gradual institutional reform.
556. Peasant Republic — Redistribute agricultural responsibilities following rural political mobilisation.
557. Workers' Revolution — Transfer control of productive institutions to organised workers.
558. Student Revolution — Mobilise academic communities around educational and political reform.
559. Constitutional Convention — Assemble delegates to draft a new national political system.
560. Independence Movement — Establish diplomatic recognition and viable domestic institutions.
561. Transitional Council — Complete a limited governing mandate before a scheduled transfer of power.
562. Restoration Movement — Rebuild a former government through support from surviving institutions.
563. Anti-Corruption Republic — Investigate simulated misuse of public funds and restore accountability.
564. Decentralisation Movement — Transfer authority from the capital into local governments.
565. National Reconciliation Council — Negotiate settlements between previously hostile national factions.

============================================================
CATEGORY 28 — UTOPIAN SOCIETIES
15 GOVERNMENTS
============================================================

566. Utopian Commonwealth — Establish ambitious national wellbeing standards and fulfil them sustainably.
567. Egalitarian Republic — Reduce disparities in consumption and access to public services.
568. Pacifist Federation — Resolve external disputes through mediation and non-military agreements.
569. Scientific Utopia — Guarantee educational opportunities and reward collective discoveries.
570. Garden City — Integrate housing, agriculture and natural areas into coordinated settlements.
571. Happiness Republic — Treat measured citizen wellbeing as the primary government performance requirement.
572. Post-Work Society — Gradually reduce working hours through verified productivity improvements.
573. Universal Education State — Guarantee continuous education across every age group.
574. Cooperative Paradise — Eliminate preventable shortages through inter-household assistance.
575. Open Knowledge Society — Exchange research openly while managing cultural and diplomatic consequences.
576. Artistic Utopia — Give citizens protected creative time and establish public cultural institutions.
577. Universal Sanctuary — Accept displaced populations while maintaining integration and infrastructure.
578. Ecological Utopia — Maintain measurable harmony between resource use and regeneration.
579. Compassionate Commonwealth — Prioritise recovery of the most disadvantaged households.
580. Federation of Friendship — Establish relationship networks linking citizens of different nations.

============================================================
CATEGORY 29 — DYSTOPIAN SOCIETIES
15 GOVERNMENTS
============================================================

581. Ministry Republic — Manage institutional rivalry between powerful government ministries.
582. Endless Bureaucracy — Process escalating procedural requirements and resolve administrative congestion.
583. Corporate Megacity — Balance corporate development against increasingly unequal living conditions.
584. Algorithmic State — Delegate policy decisions to an imperfect simulated decision system.
585. Ration Card Republic — Distribute essential resources through restrictive entitlement systems.
586. Concrete Commonwealth — Pursue extreme urban density while mitigating social and environmental costs.
587. Perpetual Emergency State — Maintain public compliance with continually renewed emergency measures.
588. Ministry of Happiness — Resolve disparities between reported public satisfaction and actual wellbeing.
589. Scheduled Society — Assign regulated daily activities while managing resistance to rigidity.
590. Merit Ranking State — Assign occupational privileges through changing national performance rankings.
591. Vertical City — Concentrate development into expensive multi-tier residential districts.
592. Consumption Republic — Maintain economic activity against escalating consumption expectations.
593. Debt Society — Manage escalating household debt and the risk of economic restructuring.
594. Mechanical Bureaucracy — Automate government services while responding to exceptional citizen needs.
595. The Perfect Plan — Execute an inflexible development sequence and manage unexpected disruptions.

============================================================
CATEGORY 30 — FANTASY GOVERNMENTS
30 GOVERNMENTS
============================================================

596. Adventurers' Guild — Generate quests and dispatch named adventuring parties.
597. Alchemists' Lodge — Discover fictional material transformations through abstract fantasy experimentation.
598. Dragon Court — Negotiate tribute and territorial agreements with original fictional guardian creatures.
599. Dwarven Kingdom — Develop ancestral underground halls and master craftsmanship traditions.
600. Elven Court — Preserve ancient landscapes and maintain multigenerational diplomatic agreements.
601. Orc Warband — Resolve leadership challenges through martial trials and collective achievements.
602. Sky Monastery — Establish elevated retreats and maintain difficult supply routes.
603. Undead Dominion — Maintain fictional ancestral echoes through memorial energy.
604. Wizard Council — Research original magical disciplines through competing schools.
605. Kingdom of Giants — Commission monumental construction requiring exceptional material deliveries.
606. Fairy Court — Negotiate unpredictable seasonal bargains with original woodland spirits.
607. Arcane Republic — Establish legal frameworks for the use of fictional magical abilities.
608. Enchanted Forest — Respond to a procedurally simulated relationship with the surrounding wilderness.
609. Guild of Heroes — Recruit, develop and assign exceptional named champions.
610. Demon Court — Negotiate fictional infernal agreements with explicitly visible future consequences.
611. Angelic Order — Maintain protective vows and resolve abstract spiritual obligations.
612. Rune Kingdom — Design original fictional inscriptions for specialised building effects.
613. Crystal Commonwealth — Allocate magical crystal resonance between competing districts.
614. Phoenix Dynasty — Rebuild political institutions after defeat through limited renewal cycles.
615. Kingdom of Dreams — Convert citizen aspirations into temporary national dream projects.
616. Mirror Realm — Maintain an abstract parallel representation of national decisions.
617. Kingdom of Shadows — Develop an original shadow influence system responding to simulated daylight.
618. Eternal Winter Court — Establish permanent cold-adapted institutions and seasonal resource planning.
619. Sun Kingdom — Allocate stored solar energy between ceremonial and productive uses.
620. Moonlit Republic — Organise specialised nighttime production and lunar festivals.
621. Realm of Spirits — Preserve the memories of deceased citizens through ancestral institutions.
622. Elemental Council — Balance competing elemental schools with distinct landscape interactions.
623. Kingdom of Beasts — Form fictional guardian bonds with eligible wildlife populations.
624. Floating Castle Dominion — Maintain elevated fortresses through specialised fictional infrastructure.
625. Chronomancer Assembly — Store limited temporal opportunities to accelerate individual projects without rewinding the simulation.

Use original fantasy concepts and assets.

These are political and cultural identities until the dedicated
species expansion is implemented.

Avoid making species assumptions that prevent future combinations.

============================================================
CATEGORY 31 — SCIENCE-FICTION GOVERNMENTS
30 GOVERNMENTS
============================================================

626. Cybernetic Republic — Develop voluntary citizen augmentation programmes with maintenance requirements.
627. Space Agency — Establish multistage exploration missions and scientific milestones.
628. Machine Intelligence — Coordinate automated institutions through abstract processing capacity.
629. Hive Mind — Synchronise distributed administrative decisions through collective coordination.
630. Galactic Federation — Establish an expanding diplomatic federation with shared development objectives.
631. Planetary Directorate — Manage geographically distributed authorities through planetary planning.
632. Generation Ship — Maintain a closed-community survival programme across multiple generations.
633. Terraforming Authority — Conduct gradual, bounded terrain restoration and adaptation projects.
634. Orbital Republic — Develop orbital services dependent on functioning ground infrastructure.
635. Stellar Monarchy — Establish a dynasty pursuing progressively ambitious celestial projects.
636. Quantum Council — Allocate fictional advanced computing capacity between research programmes.
637. Synthetic Commonwealth — Negotiate civil participation for gradually automated institutions.
638. Nanotechnology Cooperative — Maintain fictional advanced manufacturing systems through resource allocation.
639. Interstellar Trading League — Prepare abstract future trade expeditions and long-term commercial commitments.
640. Galactic Empire — Manage escalating administrative distance and regional governor autonomy.
641. Space Explorers' Union — Establish exploration records and complete successive frontier milestones.
642. Post-Human Republic — Manage fictional societal transformation through voluntary identity choices.
643. Virtual Nation — Transfer eligible administrative services into simulated virtual institutions.
644. Artificial Intelligence Council — Resolve conflicting recommendations from specialised decision systems.
645. Megastructure Collective — Combine national industries into enormous multistage construction programmes.
646. Dyson Initiative — Pursue a long-term fictional stellar energy collection project.
647. Exoplanet Foundation — Prepare candidate founding expeditions through strict resource commitments.
648. Galactic Archive — Preserve national histories through redundant advanced storage institutions.
649. Astral Research Union — Complete abstract observations of distant fictional astronomical phenomena.
650. Time Capsule Society — Send resources and institutional commitments to future generations.
651. Replication Directorate — Develop fictional automated production templates with strict material conservation.
652. Drone Commonwealth — Allocate automated service fleets between production and transport.
653. Frontier Space Colony — Sustain remote logistical outposts and establish independent institutions.
654. Galactic Custodians — Protect shared environmental and historical assets across nations.
655. Singularity Assembly — Manage a branching advanced automation transition with uncertain social consequences.

Do not implement a separate space RTS layer merely to fulfil
these governments.

Use integrated strategic projects, existing campaign systems
and appropriate abstract future destinations until a dedicated
space expansion exists.

============================================================
CATEGORY 32 — CHARACTER GOVERNMENTS
40 GOVERNMENTS
============================================================

656. The Protagonist — Complete branching personal story arcs through actual national accomplishments.
657. The Genius — Predict potential future crises and prepare conditional responses.
658. The Conqueror — Develop a personal legacy through territorial campaigns.
659. The Immortal — Witness successive generations while retaining a persistent original leadership identity.
660. The Hero — Gain public trust through personally sponsored emergency resolutions.
661. The Villain — Accumulate fictional notoriety while managing international opposition.
662. The Celebrity — Maintain popularity through appearances, accomplishments and public controversies.
663. The Strategist — Prepare conditional strategic plans with rewards for accurate anticipation.
664. The Mentor — Train successors who inherit selected abilities and institutional knowledge.
665. The Chosen One — Fulfil generated prophecies with multiple possible interpretations.
666. The Lazy Ruler — Delegate responsibilities while balancing minister competence and ambition.
667. The Ordinary Guy — Begin with minimal specialisation and develop through lived experience.
668. The Ant Keeper — Establish a simulated collection of documented ant colonies and research records.
669. The Speedrunner — Complete national objectives within increasingly ambitious time requirements.
670. The Philosopher — Develop an evolving personal philosophy through difficult political decisions.
671. The Scientist — Conduct an abstract lifelong research programme with competing interests.
672. The Explorer — Establish a personal record of geographic discoveries.
673. The Merchant — Build a personal commercial dynasty through legitimate investments and trade.
674. The General — Develop individual tactical doctrines through recorded military campaigns.
675. The Pacifist — Resolve international disputes without initiating armed conflict.
676. The Gambler — Make explicitly bounded, fictional risk-reward decisions with recovery safeguards.
677. The Collector — Assemble legitimate historical collections through trade, discovery and craftsmanship.
678. The Perfectionist — Maintain demanding national quality standards and manage associated delays.
679. The Comedian — Develop public performances responding to contemporary national events.
680. The Architect — Design a recognisable national city-building legacy.
681. The Climber — Establish climbing facilities and pursue increasingly difficult personal climbing achievements.
682. The Gamer — Complete evolving challenges across different competitive disciplines.
683. The Underdog — Gain momentum by overcoming disadvantages against stronger nations.
684. The Rival — Develop a dynamic lifelong rivalry with another eligible national leader.
685. The Teacher — Educate citizens who can become prominent national figures.
686. The Inventor — Create a personal portfolio of original prototypes and practical applications.
687. The Historian — Record, investigate and preserve significant campaign events.
688. The Dreamer — Commit resources to ambitious national visions before conventional requirements are met.
689. The Survivor — Recover from successive crises while developing adaptive personal skills.
690. The Judge — Establish a history of rulings with long-term institutional consequences.
691. The Diplomat — Negotiate increasingly difficult multilateral agreements.
692. The Philanthropist — Invest personal and institutional resources into voluntary public causes.
693. The Gardener — Transform settlement environments into interconnected cultivated landscapes.
694. The Revolutionary — Build support for successive phases of social and political reform.
695. The Nobody — Rise from obscurity through a generated personal history and national achievements.

Character governments must still function as complete nations.

Create an optional personal victory track for these governments.

Character governments require a clear response to death,
retirement, incapacity, succession and national defeat.

The Immortal requires explicit exceptional rules, with balanced
limitations and support for removal from office.

Allow players to customise the character's identity, original
portrait, colours, flavour text, titles and national story.

============================================================
CATEGORY 33 — INTERNET CULTURES
20 GOVERNMENTS
============================================================

696. Meme Republic — Develop original cultural jokes responding to actual simulation events.
697. Online Forum — Moderate competing discussion communities and citizen proposals.
698. Content Creator Nation — Maintain a sustainable publication schedule and audience loyalty.
699. Viral Video Collective — Produce short original entertainment releases with uncertain popularity.
700. Fan Community — Organise conventions and projects celebrating original national cultural works.
701. Online Marketplace — Connect regional sellers and manage public trust in transactions.
702. Review Site Republic — Evaluate public services and commercial offerings through citizen reviews.
703. Wiki Commonwealth — Build a collaborative national knowledge archive with editorial oversight.
704. Livestream Republic — Host scheduled live events influenced by audience participation.
705. Virtual Community — Maintain connected national interest groups across remote settlements.
706. Internet Café Federation — Establish shared access facilities and competitive gaming venues.
707. Digital Art Collective — Coordinate original creative commissions and exhibitions.
708. Community Moderator Council — Resolve disputes through transparent community standards.
709. Subscription Society — Maintain optional public membership programmes with recurring benefits.
710. Influencer Republic — Build relationships between prominent personalities and public institutions.
711. Viral Challenge League — Organise harmless, original community challenges across settlements.
712. Recommendation Engine State — Manage abstract recommendation priorities and cultural diversity.
713. Open Source Republic — Coordinate collaborative development and public release of national projects.
714. Online Education Network — Distribute remote courses and verify learning achievements.
715. Community Server — Establish specialised community channels, elected moderators and shared projects.

============================================================
CATEGORY 34 — HOBBY-BASED GOVERNMENTS
20 GOVERNMENTS
============================================================

716. Ant Keeping Society — Maintain simulated colony displays and participate in ethical educational exhibitions.
717. Rock Climbing Club — Explore natural climbing areas, protect access and develop climbing communities.
718. Aquarium Federation — Establish aquatic exhibitions with habitat and welfare requirements.
719. Birdwatching Society — Document seasonal bird sightings and establish observation locations.
720. Gardening Club — Organise local gardening competitions and community garden projects.
721. Model Railway Society — Build miniature representations of real national rail networks.
722. Astronomy Club — Host public observation nights and observational competitions.
723. Hiking Federation — Establish scenic trails and maintain safe visitor facilities.
724. Historical Reenactment Society — Recreate fictional campaign events through voluntary performances.
725. Collectors' Republic — Establish specialised collections and public exchange exhibitions.
726. Camping Commonwealth — Maintain seasonal camps and outdoor recreation programmes.
727. Fishing Club — Conduct sustainable recreational fishing competitions.
728. Cooking Society — Exchange household recipes and host neighbourhood culinary events.
729. Photography Club — Complete themed photographic challenges based on regional landscapes.
730. Board Game Society — Organise original game nights and local competitive leagues.
731. Book Club Republic — Select reading programmes and conduct national literary discussions.
732. Cat Lovers' Republic — Rescue simulated cats, establish shelters and coordinate adoptions.
733. Dog Training Federation — Develop trained companion animals for suitable civilian assistance.
734. Fitness Republic — Establish public exercise programmes reflecting citizen preferences and recovery.
735. Hobby Workshop Guild — Provide shared workshop facilities supporting citizen crafting projects.

============================================================
CATEGORY 35 — ABSURD AND EXPERIMENTAL GOVERNMENTS
30 GOVERNMENTS
============================================================

736. The One City Republic — Develop a single extraordinary settlement under a permanent founding restriction.
737. The Government of Yesterday — Receive limited institutional benefits from preserving previous Age practices.
738. The Eternal Construction Site — Maintain an evolving national construction project that continuously changes requirements.
739. The Nation of Procrastination — Defer decisions for potential advantages while accumulating deadlines.
740. The Ministry of Bad Ideas — Choose unconventional national experiments with unpredictable but bounded consequences.
741. The Republic of Meetings — Resolve national issues through committees whose membership and duration must be managed.
742. The Nation of Cats — Allocate ceremonial authority according to a simulated national cat population.
743. The Infinite Queue — Manage a single national priority queue for major public undertakings.
744. The Empire of One — Designate one unusually influential citizen whose responsibilities must be carefully scheduled.
745. The Republic of Luck — Accumulate limited opportunities to influence eligible random outcomes.
746. The Government of Opposites — Pursue inverted policy objectives with explicitly communicated consequences.
747. The Nation That Never Sleeps — Coordinate staggered shifts while preventing exhaustion.
748. The World's Largest Restaurant — Develop the entire national economy around feeding an enormous public dining network.
749. The Ministry of Happiness Surveys — Manage increasingly elaborate public consultations and survey fatigue.
750. The Country of Elections — Hold frequent elections while managing uninterrupted public services.
751. The Kingdom of Paperwork — Create administrative documents that unlock additional institutional permissions.
752. The Republic of Complaints — Resolve registered citizen complaints through a public accountability system.
753. The Nation of Introverts — Develop distributed public services that minimise mandatory gatherings.
754. The Extrovert Commonwealth — Establish social networks through frequent voluntary community events.
755. The Competitive Queue — Reward settlements that complete coordinated infrastructure challenges.
756. The Country With No Capital — Distribute national institutions among multiple settlements.
757. The Rotating Government — Rotate governing institutions according to a published schedule.
758. The Empire of Roads — Build national identity through continuous transport connectivity.
759. The Kingdom of Small Things — Accumulate national achievements through thousands of bounded everyday accomplishments.
760. The National Waiting Room — Prioritise public requests according to genuine waiting times.
761. The Republic of Side Quests — Generate branching optional objectives from citizen needs.
762. The Main Character Republic — Citizens compete for national prominence through personal achievements.
763. The Tutorial Nation — Receive progressively difficult guided national development challenges.
764. The Final Boss Empire — Prepare for escalating international opposition as national dominance increases.
765. The Completely Normal Country — Attempt to maintain ordinary national life while increasingly unusual events demand explanations.

END OF MANDATORY GOVERNMENT ROSTER

============================================================
SECTION 8 — GOVERNMENT MECHANIC QUALITY REQUIREMENTS
============================================================

Treat the government catalogue as mandatory design directions.

Each government must have a dedicated mechanic specification.

For every government, author and implement

1. Unique mechanic name.
2. Mechanic description.
3. Thematic background.
4. Persistent mechanic state.
5. Primary player interaction.
6. Secondary player interaction.
7. Strategic choices.
8. Government-specific resource or state where appropriate.
9. At least three government-specific actions or decisions.
10. At least one significant drawback.
11. At least one government-specific crisis.
12. A means of recovering from that crisis.
13. At least one government-specific achievement.
14. At least one interaction with existing national systems.
15. At least one interaction with citizens or leadership.
16. Early Age behaviour.
17. Middle Age behaviour.
18. Industrial Age behaviour.
19. Modern Age behaviour.
20. Late and future Age behaviour.
21. AI decision rules.
22. Dedicated UI information.
23. Tooltips explaining consequences.
24. Persistent historical records.
25. Save migration behaviour.
26. Functional tests.
27. Eight exclusive national traits.
28. Relevant leader titles.
29. Government-specific succession presentation.
30. A clearly documented distinguishing feature.

Avoid repetitive mechanics disguised through renamed resources.

For example

Football Club must involve football-oriented squad management,
competitions and supporter expectations.

Boxing Gym must involve individual fighters, weight divisions,
training decisions, recovery and negotiated bouts.

Bouldering Gym must involve route setting, difficulty, movement
styles, climbers and attempts.

These should share suitable infrastructure while presenting
different gameplay decisions.

Include a mechanic comparison and validation report that
identifies suspiciously similar implementations for review.

============================================================
SECTION 9 — EXPANDED NATIONAL TRAITS
============================================================

Expand the national trait system substantially.

Every government receives a minimum of eight government-
exclusive traits.

Preserve its existing four signatures where applicable.

Give every existing government at least four additional traits.

Give every new government at least eight unique traits.

Total minimum exclusive traits

765 × 8 = 6,120

Introduce at least 200 additional shared national traits,
while preserving existing shared traditions.

Players receive four selectable trait slots by default.

Recommended configuration

Slot 1 — Government signature
Slot 2 — Government signature
Slot 3 — Signature or shared tradition
Slot 4 — Signature or shared tradition

Provide an advanced campaign option for unrestricted trait
selection.

Preserve existing two-trait presets through migration.

Do not silently grant extra traits to existing saves.

Allow existing players to select newly available slots through
a clear optional transition interface.

Provide

- Trait search
- Trait category filters
- Trait comparison
- Recommended pairings
- Trait incompatibilities
- Trait synergies
- Negative traits
- Conditional traits
- Trait previews
- Government-specific trait explanations
- Starting trait summaries
- Random compatible trait selection
- Saved trait combinations
- Trait interaction summaries
- Active effect explanations
- Clear numeric descriptions
- Dynamic values showing current campaign conditions

Each trait requires

- Stable identifier
- Unique name
- Category
- Icon or icon composition
- Short description
- Detailed description
- Actual implemented gameplay effect
- Conditions under which it applies
- Drawback or balancing consideration where appropriate
- Compatibility information
- AI valuation
- Save compatibility
- Tests or parameterised functional validation

Avoid creating thousands of repetitive minor percentage bonuses.

Use varied effect structures.

Examples include

- Changing production recipes
- Unlocking actions
- Allowing additional contracts
- Changing recruitment requirements
- Changing succession options
- Altering settlement specialisation
- Improving particular decisions
- Enabling alternative construction materials
- Activating emergency reserves
- Granting conditional recovery abilities
- Increasing particular storage limits
- Modifying specific unit behaviours
- Unlocking specialised administrative positions
- Activating passive national projects
- Adjusting diplomatic conditions
- Changing terrain preferences
- Establishing household traditions
- Unlocking different research approaches
- Improving particular cultural institutions
- Creating conditional national advantages
- Introducing corresponding vulnerabilities

============================================================
SECTION 10 — SHARED NATIONAL TRAIT CATALOGUE
============================================================

Implement at least 200 shared national traits across the
following categories.

Every named concept below should become a distinct functional
trait with meaningful behaviour.

CATEGORY A — ECONOMY

001. Industrious
002. Frugal
003. Commercially Minded
004. Entrepreneurial
005. Resourceful
006. Wealth Accumulators
007. Independent Traders
008. Export Specialists
009. Domestic Market Focus
010. Bargain Hunters
011. Financial Discipline
012. Collectivist Ownership
013. Luxury Consumers
014. Self-Sufficient
015. Opportunistic Investors
016. Household Savings
017. Infrastructure Investors
018. Efficient Administration
019. Credit Economy
020. Strategic Stockpilers

CATEGORY B — MILITARY

021. Militaristic
022. Professional Soldiers
023. Citizen Militia
024. Defensive Specialists
025. Aggressive Commanders
026. Rapid Mobilisation
027. Tactical Discipline
028. Veteran Culture
029. Expert Archers
030. Cavalry Tradition
031. Siege Engineers
032. Mountain Fighters
033. Forest Fighters
034. Coastal Defenders
035. Martial Honour
036. Strategic Patience
037. Flexible Formations
038. Experienced Officers
039. Logistics First
040. Last Stand

CATEGORY C — SCIENCE AND TECHNOLOGY

041. Curious
042. Inventive
043. Experimental
044. Academic Excellence
045. Practical Engineering
046. Independent Researchers
047. Collaborative Research
048. Scientific Rivalry
049. Rapid Prototyping
050. Knowledge Preservation
051. Early Adopters
052. Traditional Expertise
053. Open Research
054. Field Researchers
055. Exceptional Teachers
056. Mechanically Gifted
057. Astronomical Curiosity
058. Natural Philosophers
059. Adaptive Technology
060. Interdisciplinary Scholars

CATEGORY D — SOCIETY

061. Family Oriented
062. Communal
063. Individualistic
064. Highly Competitive
065. Cooperative
066. Compassionate
067. Proud Heritage
068. Socially Mobile
069. Hospitable
070. Reserved
071. Independent Households
072. Strong Neighbourhoods
073. Multigenerational Families
074. Civic Participation
075. Volunteer Culture
076. Respect for Elders
077. Youth Empowerment
078. Natural Leadership
079. Optimistic
080. Resilient Communities

CATEGORY E — GOVERNANCE

081. Bureaucratic
082. Decentralised
083. Centralised
084. Transparent Government
085. Loyal Citizens
086. Independent Thinkers
087. Political Activism
088. Constitutional Tradition
089. Strong Institutions
090. Flexible Administration
091. Public Accountability
092. Local Autonomy
093. Participatory Budgeting
094. Coalition Builders
095. Stable Succession
096. Merit Appointments
097. Reformist
098. Traditionalist
099. Emergency Preparedness
100. Pragmatic Governance

CATEGORY F — FOOD AND SURVIVAL

101. Hunter Gatherers
102. Skilled Farmers
103. Experienced Fisherfolk
104. Animal Husbandry
105. Efficient Kitchens
106. Food Preservation
107. Diverse Diet
108. Emergency Foraging
109. Seasonal Planning
110. Communal Feasts
111. Agricultural Innovation
112. Wild Food Knowledge
113. Expert Bakers
114. Orchard Culture
115. Strategic Grain Reserves
116. Low Waste
117. Sustainable Harvests
118. Rural Expertise
119. Adaptable Diet
120. Culinary Excellence

CATEGORY G — EXPLORATION AND ENVIRONMENT

121. Adventurous
122. Nomadic Tradition
123. Mountain Born
124. Forest Dwellers
125. Coastal Heritage
126. Desert Adaptation
127. Cold Adaptation
128. Wilderness Survival
129. Explorers
130. Natural Conservationists
131. Sustainable Builders
132. Efficient Water Use
133. Wildlife Enthusiasts
134. Ant Enthusiasts
135. Geographical Knowledge
136. Environmental Awareness
137. Skilled Navigators
138. Weather Watchers
139. Long Distance Travellers
140. Frontier Settlers

CATEGORY H — DIPLOMACY AND CULTURE

141. Diplomatic
142. Isolationist
143. Internationalist
144. Cultural Ambassadors
145. Peacekeepers
146. Skilled Negotiators
147. Trusted Partners
148. Alliance Builders
149. Cosmopolitan
150. Cultural Preservation
151. Artistic Expression
152. Festival Culture
153. Religious Devotion
154. Religious Tolerance
155. Musical Tradition
156. Storytellers
157. Architectural Prestige
158. National Pride
159. Cultural Curiosity
160. Hospitality Tradition

CATEGORY I — SPECIALISED TRAITS

161. Marathon Workers
162. Precision Craftsmen
163. Master Builders
164. Urban Planners
165. Rural Communities
166. Maritime Engineers
167. Industrial Expertise
168. Cartographers
169. Professional Athletes
170. Competitive Gaming Culture
171. Climbing Enthusiasts
172. Animal Lovers
173. Dedicated Educators
174. Community Organisers
175. Scientific Method
176. Specialist Workforce
177. Skilled Mechanics
178. Military Families
179. Merchant Families
180. Experienced Administrators

CATEGORY J — QUIRKY AND EXPERIMENTAL TRAITS

181. Main Character Syndrome
182. Plot Armour
183. Underdog Mentality
184. Late Game Specialists
185. Early Game Specialists
186. Extremely Stubborn
187. Perfectionists
188. Workaholics
189. Procrastinators
190. Night Owls
191. Early Risers
192. Dramatic Personalities
193. Meme Culture
194. Hero Worship
195. Ridiculously Competitive
196. Accidental Geniuses
197. Chaotic Creativity
198. Against All Odds
199. Somehow It Works
200. One More Turn

All humorous traits require actual bounded mechanics.

Plot Armour must not grant unconditional invulnerability.

One More Turn could allow one limited extension to an eligible
project deadline at a subsequent fatigue or political cost.

Extremely Competitive could generate incentives to outperform
other nations in tracked accomplishments.

Ant Enthusiasts could develop educational interest and discovery
events involving simulated local ant colonies.

Ensure similarly named existing traits are differentiated
or preserved through explicit compatibility mappings.

============================================================
SECTION 11 — TRAIT SYNERGIES AND NATIONAL BUILDS
============================================================

Implement a substantial synergy system.

Some combinations of traits should unlock special effects,
interactions, decisions or optional challenges.

Examples

- Militaristic + Veteran Culture
  Establish a prestigious veterans' association.

- Family Oriented + Agricultural Innovation
  Establish hereditary farming knowledge programmes.

- Competitive Gaming Culture + Ridiculously Competitive
  Establish a national ranked competition ladder.

- Scientific Method + Ant Enthusiasts
  Unlock specialist myrmecological observation projects.

- Climbing Enthusiasts + Underdog Mentality
  Unlock breakthrough achievements for difficult climbing projects.

- Strategic Patience + Defensive Specialists
  Unlock prepared defensive contingency planning.

- Night Owls + Industrial Expertise
  Establish specialist overnight production shifts.

- Resourceful + Low Waste
  Recover additional eligible production by-products.

- Isolationist + Self-Sufficient
  Develop domestic alternative supply programmes.

- Main Character Syndrome + Hero Worship
  Generate competing personalities seeking public recognition.

Target at least 300 meaningful synergy definitions.

Support government-specific synergies as well as shared
national synergies.

Display active and potential synergies accurately.

Avoid evaluating every possible trait combination on every
simulation tick.

Validate incompatible effects and prevent trivial infinite
production, resource duplication, permanent invulnerability
and unbounded modifiers.

============================================================
SECTION 12 — POLITICAL IDENTITY AND IDEOLOGY
============================================================

Introduce an optional political identity model.

Governments can have different tendencies across dimensions
such as

- Centralisation
- Individual autonomy
- Economic ownership
- Religious influence
- Militarisation
- Environmental priorities
- Scientific priorities
- Tradition
- Expansionism
- International cooperation
- Social equality
- Political participation
- Cultural openness
- Administrative complexity

Use these dimensions to support

- Political agreements
- AI diplomacy
- Public opinion
- Cabinet disagreements
- Government reforms
- Political movements
- International relationships
- Election priorities
- Citizen preferences

Avoid forced real-world ideological comparisons.

The system should support unusual governments without
requiring every government to fit a conventional political
spectrum.

Allow players to adjust compatible ideological tendencies
during nation creation through advanced settings.

Governments must retain their distinctive mechanics.

============================================================
SECTION 13 — LEADERSHIP SYSTEM
============================================================

Expand the existing named citizen leadership system.

Government leaders must remain connected to actual citizens
wherever the rules permit.

Track

- Full name
- Portrait
- Age
- Birthplace
- Family
- Previous occupation
- Education
- Military service
- Political interest
- Ideological tendencies
- Current office
- Previous offices
- Election history
- Family relationships
- Major accomplishments
- Failures
- National reputation
- Domestic popularity
- Foreign reputation
- Health
- Happiness
- Personal wealth where supported
- Campaign promises
- Rivalries
- Friendships
- Date of accession
- Expected end of term
- Reason for succession
- Cause of departure from office
- Historical legacy

Introduce meaningful leadership attributes.

Suggested attributes

- Administration
- Diplomacy
- Intelligence
- Strategy
- Military command
- Charisma
- Economic management
- Integrity
- Ambition
- Compassion
- Creativity
- Adaptability
- Courage
- Discipline
- Strategic foresight
- Public speaking
- Negotiation
- Loyalty
- Organisation
- Resilience

Use bounded values and appropriate progression.

Experience should arise from meaningful actions and actual
outcomes.

Do not create constantly increasing attributes without limits.

Do not give every leader the same optimal background.

A former farmer could be particularly competent during famine.

A former soldier could receive strong support from veterans.

A former scholar could accelerate educational projects.

A successful merchant could improve commercial negotiations.

Make these relationships understandable and visible.

============================================================
SECTION 14 — 150 LEADER PERSONALITIES
============================================================

Implement at least the following 150 personality traits.

They must influence real decisions, preferences, leadership
events, cabinet relationships or conditional national effects.

01. Ambitious
02. Calculating
03. Compassionate
04. Ruthless
05. Diplomatic
06. Aggressive
07. Defensive
08. Patient
09. Impulsive
10. Charismatic
11. Introverted
12. Extroverted
13. Visionary
14. Pragmatic
15. Idealistic
16. Traditionalist
17. Reformist
18. Revolutionary
19. Conservative
20. Progressive
21. Merciful
22. Unforgiving
23. Intelligent
24. Cunning
25. Honest
26. Deceptive
27. Loyal
28. Opportunistic
29. Suspicious
30. Trusting
31. Brave
32. Cautious
33. Fearful
34. Reckless
35. Disciplined
36. Lazy
37. Industrious
38. Perfectionist
39. Creative
40. Eccentric
41. Humble
42. Arrogant
43. Proud
44. Modest
45. Generous
46. Greedy
47. Frugal
48. Extravagant
49. Curious
50. Scholarly
51. Analytical
52. Emotional
53. Stoic
54. Optimistic
55. Pessimistic
56. Resilient
57. Stubborn
58. Flexible
59. Organised
60. Disorganised
61. Authoritarian
62. Egalitarian
63. Militaristic
64. Pacifist
65. Expansionist
66. Isolationist
67. Internationalist
68. Religious
69. Secular
70. Philosophical
71. Competitive
72. Cooperative
73. Manipulative
74. Transparent
75. Reserved
76. Dramatic
77. Humorous
78. Serious
79. Adventurous
80. Homebound
81. Natural Teacher
82. Mentor
83. Builder
84. Explorer
85. Merchant
86. Inventor
87. Commander
88. Administrator
89. Negotiator
90. Orator
91. Strategist
92. Tactician
93. Logistician
94. Industrialist
95. Environmentalist
96. Humanitarian
97. Nationalist
98. Cosmopolitan
99. Populist
100. Elitist
101. Perceptive
102. Absent-Minded
103. Quick Learner
104. Slow and Steady
105. Risk Taker
106. Risk Averse
107. Methodical
108. Spontaneous
109. Accessible
110. Aloof
111. Protective
112. Vengeful
113. Forgiving
114. Honourable
115. Scheming
116. Traditional Scholar
117. Experimental Thinker
118. Family Oriented
119. Independent
120. Team Player
121. Inspiring
122. Intimidating
123. Charming
124. Awkward
125. Obsessive
126. Easily Distracted
127. Resourceful
128. Wasteful
129. Adaptable
130. Inflexible
131. Crisis Manager
132. Peacetime Specialist
133. Wartime Specialist
134. Underdog
135. Reluctant Leader
136. Born Leader
137. Fame Seeker
138. Legacy Builder
139. Animal Lover
140. Nature Enthusiast
141. Athlete
142. Gamer
143. Artist
144. Dreamer
145. Rivalry Driven
146. Unpredictable
147. Secretive
148. Relentless
149. Entirely Ordinary
150. Accidentally Brilliant

Leaders should normally possess a limited compatible subset.

Allow personalities to evolve through exceptional campaign
experiences.

Ensure similar personality concepts have differentiated
conditions and behaviour.

AI leaders must use these personalities to influence their
actual decisions.

Maintain strategic competence and avoid suicidal behaviour
caused by personality modifiers.

============================================================
SECTION 15 — IMMERSIVE LEADERSHIP TRANSITIONS
============================================================

This is a major visual priority of the expansion.

Whenever a new national leader assumes office, provide an
immersive government-appropriate presentation.

Use SOVEREIGN's existing dark blue, gold, parchment and
ornamental visual language.

Avoid generic debug-style panels.

Include

- National flag
- Government emblem
- Leader portrait
- Full leader name
- Official title
- Date
- Age
- Former occupation
- Previous office
- Leadership attributes
- Signature personality traits
- Public approval
- Political affiliation where relevant
- Campaign promises
- Succession reason
- Previous leader
- Term duration
- Relevant supporters
- Immediate national consequences
- Selected government mechanic changes
- Original contextual flavour quotation

Support animated transitions with

- Banner unfurling
- Restrained camera transitions
- National emblem reveals
- Smooth vote counting
- Candidate result bars
- Portrait transitions
- Ceremonial decorations
- Original short sound cues
- Original ceremonial music where supported
- Reduced motion mode
- Independent audio volume
- Skip button
- Keyboard dismissal
- Readable text at all supported resolutions

Use only original or appropriately licensed audio and assets.

Do not reproduce protected national recordings, commercial
music, melodies, game assets or recognisable copyrighted
character designs.

Use deterministic generated portraits or original portrait
assets with persistent citizen identities.

Avoid generating unrelated appearances whenever the same
leader appears again.

Provide transition presentation settings

- Full ceremonies
- Compact ceremonies
- Dispatch notifications
- Silent mode
- Pause on national succession
- Pause on election results
- Pause on government crisis
- Show foreign leadership changes
- Show allied leadership changes
- Show rival leadership changes

Prevent repeated pop-ups from overwhelming the player.

Default to significant domestic ceremonies and compact
foreign notifications.

In multiplayer-compatible architecture, presentation pauses
must not silently desynchronise the simulation.

============================================================
SECTION 16 — ELECTION RESULTS INTERFACE
============================================================

Build upon existing election records.

Create an attractive election presentation that can show

- Government name
- National flag
- Current political situation
- Election type
- Total eligible voters
- Actual turnout
- Candidate portraits
- Candidate biographies
- Candidate parties or affiliations
- Candidate occupations
- Candidate priorities
- Individual vote counts
- Vote percentages
- Constituency support
- Regional support
- Winning margin
- Majority or plurality
- Coalition requirements
- Previous election comparison
- Final election outcome
- Promised policies
- Inauguration

Display illustrated result cards with accessible charts.

Example presentation

TRENT ESPORTS
GENERAL MANAGER ELECTION
Year 22, Day 18

MARA REED
Development Bloc
48 votes
54.5%

ALEXANDER STONE
Competitive Bloc
31 votes
35.2%

OLIVIA HART
Financial Bloc
9 votes
10.2%

MARA REED HAS BEEN ELECTED GENERAL MANAGER

Present the winning candidate's biography, leadership
attributes, promises and responsibilities.

These are illustrative data only.

Use real simulation-generated candidates and vote counts.

Never generate fake election results solely for display.

The animation should reveal an already determined authoritative
result without recomputing the election.

Provide buttons for

- View leader
- Review results
- Review campaign promises
- Examine regional voting
- Manage cabinet
- View government
- Continue campaign

Support different electoral systems including

- Direct popular election
- Parliamentary election
- Electoral college
- Regional representation
- Proportional representation
- Ranked-choice voting
- Runoff election
- Council election
- Profession-specific voting
- Guild voting
- Shareholder election
- Team board election
- Religious conclave
- Officer election
- Clan election
- Leadership challenge
- Random selection
- Merit examination
- Hereditary accession
- Appointed successor
- Temporary regency
- Joint leadership

Implement election mathematics correctly for supported systems.

Display the actual electoral mechanism and explain why the
candidate won.

Avoid applying arbitrary election rigging.

============================================================
SECTION 17 — GOVERNMENT-SPECIFIC CEREMONIES
============================================================

Different governments require distinct leadership presentation.

Examples

Monarchy
- Coronation
- Crown insignia
- Dynasty
- Line of succession
- Royal oath

Parliamentary Republic
- Parliamentary seat distribution
- Coalition agreement
- Prime minister announcement
- Confidence support

Military Government
- Promotion ceremony
- Officer endorsements
- Service record
- Military honours

Theocracy
- Conclave
- Ceremonial recognition
- Spiritual responsibilities

Corporate Government
- Board meeting
- Shareholder vote
- Annual performance
- Executive appointment

Esport Organization
- Team announcement
- General manager appointment
- Competitive record
- Seasonal objectives
- Sponsor expectations

Football Club
- Club president announcement
- Supporter confidence
- Transfer budget
- Academy objectives

Bouldering Gym
- Head setter or gym director appointment
- Community support
- Competition goals
- Route setting priorities

Pirate Republic
- Crew gathering
- Captain election
- Expedition commitments
- Share of the proceeds

Tribal Government
- Gathering of representatives
- Clan agreements
- Leadership recognition

Character Government
- Personal milestone
- Legacy transition
- New chapter
- Successor announcement

Revolutionary Government
- New political declaration
- Transfer of authority
- Institutional changes

Fantasy Government
- Original thematic accession ceremony
- Appropriate symbolic imagery
- Government-specific responsibilities

Provide reusable ceremony components with genuinely distinct
government-specific context, layouts, titles and information.

============================================================
SECTION 18 — CABINET AND MINISTERS
============================================================

Introduce a comprehensive cabinet system.

Ministers must normally be real citizens.

Implement at least the following responsibilities

01. Defence
02. Agriculture
03. Finance
04. Foreign Affairs
05. Research
06. Education
07. Health
08. Infrastructure
09. Labour
10. Internal Affairs
11. Logistics
12. Trade
13. Industry
14. Housing
15. Environment
16. Culture
17. Justice
18. Transport
19. Energy
20. Intelligence
21. Maritime Affairs
22. Regional Development
23. Public Welfare
24. Emergency Management
25. Government-Specific Affairs

Do not require 25 ministers in a village of five residents.

Scale cabinet complexity with population, technology,
government structure and player settings.

Small nations may consolidate several responsibilities under
one individual.

Large nations may form specialised ministries.

Government-specific equivalents must be implemented.

Example Esport Organization offices

- General Manager
- Head Coach
- Assistant Coach
- Performance Analyst
- Talent Scout
- Academy Director
- Sponsorship Manager
- Team Captain
- Tactical Analyst
- Player Welfare Manager

Example Monarchy offices

- Royal Chancellor
- Marshal
- Treasurer
- Steward
- Court Scholar
- Royal Diplomat
- Master of Works
- Court Physician

Example Restaurant offices

- Executive Chef
- Sous Chef
- Procurement Manager
- Restaurant Manager
- Food Quality Inspector
- Hospitality Director

Minister responsibilities should depend on

- Relevant skills
- Experience
- Personality
- Relationships
- Political affiliation
- Professional background
- Current workload
- Health
- Loyalty
- Available resources
- Institutional capacity

Allow

- Appointments
- Dismissals
- Resignations
- Interim appointments
- Automatic appointments
- Merit-based appointments
- Political appointments
- Promotions
- Performance reviews
- Portfolio changes
- Cabinet reshuffles

Show consequences before confirming significant changes.

Respect the physical workforce.

Do not treat a citizen as simultaneously performing several
full-time jobs without an explicit workload model.

Ensure small nations can function without cabinet appointments
consuming their entire productive workforce.

============================================================
SECTION 19 — POLITICAL PARTIES AND INTEREST GROUPS
============================================================

Expand the existing political interest system.

Build on current interests such as

- Labour
- Commerce
- Scholarship
- Officers
- Clergy
- Property
- Regional
- Industry

Introduce additional interests where justified

- Farmers
- Traders
- Industrial workers
- Rural households
- Urban households
- Veterans
- Students
- Environmentalists
- Medical professionals
- Civil servants
- Transport workers
- Religious communities
- Independent settlements
- Cultural organisations
- Business owners
- Athletes
- Competitive players
- Academics
- Traditionalists
- Reformists

Where appropriate, interests may form political parties.

Parties should emerge from actual conditions.

Examples

Food shortages could create an agricultural reform movement.

Frequent wars could generate a peace coalition.

High taxation could create a taxpayer association.

An underfunded military could organise an officers' bloc.

A nation with extensive industrial pollution could develop
an environmental movement.

A neglected regional settlement could demand representation.

An esports government suffering repeated defeats could
develop a roster reform bloc.

Party information should include

- Generated original name
- Emblem
- Colour
- Leader
- Founding date
- Ideology
- Membership
- Popular support
- Core constituencies
- Seat count where applicable
- Policy priorities
- Current grievances
- Rival parties
- Coalition partners
- Historical election performance

Ensure that party naming fits the selected government.

A football club may have supporter associations.

A monarchy may have noble factions.

A corporation may have board factions.

An esports organisation may have coaching and investor blocs.

Do not force modern political party structures onto
incompatible governments.

Allow meaningful political activity without creating a new
faction for every minor disagreement.

Merge or archive inactive groups appropriately.

============================================================
SECTION 20 — PUBLIC OPINION AND LEGITIMACY
============================================================

Create a national public opinion system connected to actual
simulation outcomes.

Expose separate measurements for

- Citizen happiness
- Government approval
- Leader popularity
- Institutional legitimacy
- Economic confidence
- Military confidence
- Food security confidence
- Regional loyalty
- Political stability
- Public trust

These measurements must remain understandable and avoid
unnecessary duplication.

Citizens may be personally unhappy while still supporting
the government.

Citizens may enjoy prosperity while disapproving of their
current leader.

Track relevant contributors including

- Hunger
- Housing shortages
- Unemployment
- Wages
- Taxation
- Family wellbeing
- Personal safety
- Healthcare access
- Education
- Military service
- Recent casualties
- Government promises
- Political participation
- Regional neglect
- Economic development
- Public projects
- Environmental conditions
- Government-specific performance

Allow the player to inspect exactly why approval changed.

Every major opinion modifier should include

- Source
- Magnitude
- Date
- Population affected
- Duration
- Recovery conditions

Use decaying memories and bounded historical records.

Avoid permanent negative spirals from recoverable early-game
mistakes.

Provide warning thresholds, clear recovery options and
accessible explanations.

============================================================
SECTION 21 — LEGISLATION AND POLICY DEVELOPMENT
============================================================

Expand existing council policies and parliamentary systems.

Implement at least 100 meaningful national laws.

Cover

- Economic policy
- Tax policy
- Property policy
- Labour rights
- Working schedules
- Military recruitment
- Service duration
- Veterans' benefits
- Mandatory and voluntary service
- Agricultural support
- Food distribution
- Emergency rationing
- Housing policy
- Public education
- Research funding
- Healthcare
- Trade
- Immigration
- Refugee reception
- Citizenship
- Settlement autonomy
- Environmental protection
- Pollution control
- Infrastructure
- Road investment
- Maritime access
- Public transport
- Diplomatic representation
- Elections
- Term limits
- Succession
- Public accountability
- Cabinet responsibility
- Judicial authority
- Government expenditure
- Emergency powers
- Cultural preservation
- Religious institutions
- Wildlife protection
- Sporting institutions
- Media independence
- International cooperation
- Industrial regulation
- Automation
- Future society policies

Each law must have

- Clear effects
- Implementation requirements
- A cost where appropriate
- Relevant supporters
- Relevant opponents
- Consequences for repeal
- Compatibility rules
- Government-specific passage requirements
- AI evaluation
- Historical records

Support temporary policies and enduring laws.

Preserve the existing council system.

Allow legislation to be proposed by

- The player
- The current leader
- Cabinet ministers
- Political parties
- Eligible citizen petitions
- Regional governments
- Government-specific institutions

Provide clear explanations of why a proposal may or may not
pass.

Show predicted voting outcomes before committing.

============================================================
SECTION 22 — CONSTITUTIONS AND GOVERNMENT REFORMS
============================================================

Implement a government reform system with at least 100
meaningful reforms.

Possible reforms include

- Expanding voting rights
- Introducing term limits
- Establishing an independent judiciary
- Creating regional assemblies
- Granting local taxation rights
- Introducing cabinet elections
- Establishing a royal council
- Creating a military command structure
- Professionalising the civil service
- Establishing public education
- Protecting emergency reserves
- Creating national welfare programmes
- Implementing balanced budget requirements
- Introducing parliamentary oversight
- Establishing a constitutional monarchy
- Reforming succession arrangements
- Introducing worker representation
- Enabling citizen initiatives
- Establishing independent academic institutions
- Introducing government-specific reforms

Reforms must have practical consequences.

Allow governments to evolve while retaining their existing
identity.

A monarchy should be able to adopt parliamentary limitations.

A corporation should be able to introduce employee representation.

An esports organisation should be able to transfer authority
between owners, supporters and professional management.

Allow voluntary changes of government through an explicit
political transition system.

Government changes must clearly explain

- Retained national identity
- Lost government-exclusive traits
- Replacement trait options
- New mechanics
- Retained citizens
- Retained resources
- Retained buildings
- Existing obligations
- Outstanding promises
- Transition costs
- Diplomatic consequences
- Political consequences
- Existing government-specific projects

Never silently delete valid national resources, armies or
settlements when a government changes.

Where practical, complete or compensate incompatible projects
through explicit transition rules.

Allow campaign settings that preserve the original government
against involuntary changes for players who want that experience.

============================================================
SECTION 23 — LEADERSHIP SUCCESSION AND DYNASTIES
============================================================

Expand the current succession system.

Support

- Hereditary succession
- Elected leadership
- Appointed leadership
- Merit-based succession
- Military succession
- Religious appointment
- Council vote
- Clan leadership
- Board appointment
- Shareholder election
- Professional qualification
- Leadership tournaments
- Popularity-based selection
- Seniority
- Rotating office
- Co-leadership
- Regency
- Constitutionally designated succession
- Character-specific succession
- Emergency administration

For hereditary systems

- Maintain family trees
- Track eligible heirs
- Track succession priority
- Allow designated heirs where applicable
- Recognise adopted heirs where supported
- Permit disputed succession
- Support regencies
- Track family marriages
- Preserve historical dynasties
- Display royal lineage
- Resolve missing or deceased heirs safely

For elected systems

- Maintain candidate eligibility
- Respect actual voting rights
- Display election dates
- Support election campaigns
- Handle tied votes
- Record previous results
- Track promises
- Handle coalition formation
- Handle leader resignations
- Support early elections where permitted

For all systems

- Ensure leadership never becomes permanently stuck.
- Handle death, retirement, migration and imprisonment safely.
- Preserve the continuity of gameplay.
- Never create duplicate citizens during office changes.
- Keep important historical data after leaders die.

============================================================
SECTION 24 — POLITICAL CRISES AND NATIONAL STORIES
============================================================

Implement at least 500 distinct political and government events.

Use genuine branching decisions.

Cover at minimum

- Leadership succession disputes
- Election disputes
- Cabinet resignations
- Minister incompetence
- Legislative deadlock
- Coalition collapse
- Regional dissatisfaction
- Labour strikes
- Emergency food shortages
- Military supply failures
- Housing crises
- Government spending disputes
- Budget deficits
- Diplomatic incidents
- Scandals
- Corruption investigations
- Political scandals involving fictional figures
- Royal succession
- Religious disagreements
- Scientific controversies
- Environmental protests
- Economic recessions
- Infrastructure failures
- Sports victories and defeats
- Sponsorship disputes
- Corporate restructuring
- Character government storylines
- Cultural celebrations
- Historical anniversaries
- Military victories
- National defeats
- Public rebuilding campaigns
- Generational change
- Government-specific achievements
- Unexpected positive opportunities

Every event should specify

- Identifier
- Preconditions
- Involved people or institutions
- Reason for triggering
- Title
- Description
- Choices
- Immediate effects
- Delayed consequences
- Relevant cooldown
- AI decision weights
- Outcome record
- Recovery or resolution route

Use actual campaign data.

Do not generate a veteran protest in a nation that has never
had veterans.

Do not announce a failed harvest when agricultural production
was successful.

Do not generate government-specific controversies without
the relevant government or institution.

Use the existing Chronicle and history systems.

Prevent excessive event spam.

Allow minor issues to be delegated to ministers.

============================================================
SECTION 25 — GOVERNMENT-SPECIFIC GAMEPLAY EXAMPLES
============================================================

The following examples define the expected depth of content.

Implement comparable quality across the full roster.

EXAMPLE A — ESPORT ORGANIZATION

Provide a dedicated team management interface.

Include

- Team branding
- Team president or general manager
- Head coach
- Coaching staff
- Professional roster
- Substitute roster
- Academy roster
- Player recruitment
- Player contracts
- Player roles
- Individual attributes
- Personality
- Mechanical performance
- Decision making
- Teamwork
- Communication
- Consistency
- Adaptability
- Competitive form
- Champion-independent tactical specialisations
- Training schedules
- Scrim results
- Match preparation
- Domestic league
- International competitions
- Sponsorships
- Team finances
- Fan support
- Seasonal achievements
- Historical results
- Player career records

Develop original competitive games and simulation terminology.

Do not replicate an existing commercial video game.

The player can choose competitive strategies such as

- Aggressive early pressure
- Defensive development
- Objective control
- Late-game scaling
- Balanced competition
- High-risk individual play
- Coordination-focused strategy
- Adaptation-focused strategy

Tournament outcomes should incorporate real roster attributes,
training, fatigue, team chemistry, decisions and opponents.

Winning should influence national prestige, commercial
opportunities and public confidence.

Losing should create meaningful opportunities for adaptation.

EXAMPLE B — BOULDERING GYM

Implement dedicated climbing-government mechanics.

Include

- Climbing wall construction
- Route setters
- Route difficulty
- Slab routes
- Vertical routes
- Overhang routes
- Roof routes
- Technical routes
- Coordination routes
- Crimps
- Pinches
- Slopers
- Pockets
- Volumes
- Footwork challenges
- Route turnover
- Climbing competitions
- Personal projects
- Flash achievements
- Successful ascents
- Climber progression
- Strength
- Technique
- Flexibility
- Balance
- Power
- Endurance
- Recovery
- Injury prevention
- Coaching
- Membership income
- International competition

Use an appropriate original simulation of difficulty and
attempt outcomes.

Allow V-scale and alternative grade display options.

A strong technical climber should be capable of outperforming
a physically stronger climber on suitable routes.

Route completion should consider skill profiles and fatigue.

EXAMPLE C — RESTAURANT

Provide

- Menu management
- Recipes
- Ingredient requirements
- Existing food inventory integration
- Local ingredient access
- Cooking facilities
- Chefs
- Seasonal menus
- Food preservation
- Customer preferences
- Food quality
- Waiting times
- Pricing
- Restaurant reputation
- Critics
- Culinary competitions
- Regional dishes
- Branch management
- Foreign visitors

Food consumed by restaurant production must use physically
available ingredients.

No duplicate food generation.

Avoid inadvertently consuming all civilian food without
player warning and reserve controls.

EXAMPLE D — CROWNED MONARCHY

Provide

- Royal family tree
- Royal household
- Crown authority
- Royal estates
- Heir designation
- Marriage agreements
- Royal ceremonies
- Noble loyalty
- Court positions
- Competing claims
- Regency
- Succession disputes
- Royal legitimacy
- Dynastic achievements
- Family history
- Royal funerals
- Coronations
- Optional constitutional reforms

EXAMPLE E — CHARACTER GOVERNMENT

Provide

- Personal biography
- Character attributes
- Life goals
- Relationships
- Ambitions
- Personal milestones
- Character title
- National identity
- Leadership portrait
- Rivalries
- Personal challenges
- Unique storyline
- Character abilities
- Limited personal actions
- Character-specific victory path
- Succession planning
- Historical legacy

Ensure the nation can still be governed through normal RTS
controls.

EXAMPLE F — THE ONE CITY REPUBLIC

Provide

- A permanent single-settlement founding restriction
- Explicit rules for conquered settlements
- Optional integration, release or administration choices
- Vertical or intensified development
- Advanced housing density
- District planning
- Infrastructure pressure
- Long-distance trade
- Specialist workforce development
- Exceptional capital projects
- Metropolitan influence
- Urban quality of life
- A unique single-city achievement track

Do not allow accidental settlement creation through generic
automation.

Do not prevent legitimate military occupation or temporary
infrastructure.

============================================================
SECTION 26 — GOVERNMENT EVOLUTION THROUGH ALL 16 AGES
============================================================

Integrate with the existing Ages of Humanity expansion.

Support

01. Primitive
02. Agricultural
03. Bronze
04. Iron
05. Classical
06. Medieval
07. Renaissance
08. Exploration
09. Industrial
10. Electrical
11. Modern
12. Atomic
13. Information
14. Synthetic
15. Space
16. Transcendent

A player selecting an Esport Organization must retain that
identity throughout the campaign.

Provide historically contextual interpretations where
appropriate.

Example esports development

Primitive — Tribal competitive games.
Agricultural — Seasonal games.
Bronze — Organised local competitions.
Iron — Professional competitors.
Classical — Competition arenas.
Medieval — Regional leagues.
Renaissance — Sponsored competitions.
Exploration — International competitive tours.
Industrial — Professional organisations.
Electrical — Broadcast competitions.
Modern — National competitive leagues.
Atomic — Global entertainment competitions.
Information — Professional digital esports.
Synthetic — AI-assisted competition.
Space — Interplanetary competition.
Transcendent — Civilisation-wide virtual competition.

Provide a historical progression mode and an optional
anachronistic presentation mode.

The player should be able to enjoy unusual government identities
without needing to wait through fourteen Ages before any unique
gameplay appears.

All governments must have a meaningful early-game mechanic.

Use appropriate substitutions when a technology has not yet
been discovered.

A technology-dependent benefit must never silently grant an
unresearched technology or production capability.

Include visible future development previews for every government.

Provide functional compatibility when the Ages system is disabled.

============================================================
SECTION 27 — NEW GOVERNMENT INTERFACE
============================================================

Create a dedicated Government button within the main HUD.

Preserve access to

- Political map
- Nations
- Towns
- Menu
- Existing resource display
- Time controls

Use a configurable keyboard shortcut that does not conflict
with existing bindings.

Create an immersive Government screen with the following tabs.

01. Overview
02. Unique Mechanic
03. Leader
04. Cabinet
05. Politics
06. Legislation
07. Elections
08. Constitution
09. Reforms
10. National Traits
11. Public Opinion
12. Regions
13. Government Projects
14. National History
15. Statistics
16. Automation

Hide or adapt irrelevant tabs.

For example, a hereditary monarchy should prominently display
succession and dynasty information.

An esports organisation should have accessible roster and
competition controls.

The government overview should feature

- National flag
- Nation name
- Government type
- Emblem
- National motto
- Leader portrait
- Leader title
- Leadership attributes
- Current term
- National popularity
- Stability
- Legitimacy
- Current political challenges
- Government mechanic status
- Upcoming events
- Current projects
- Active laws
- Active promises
- Important notifications

Maintain an attractive hierarchy.

Avoid walls of unformatted text.

Use

- Gold section headings
- Restrained decorative borders
- Readable typography
- Consistent iconography
- Appropriate spacing
- Expandable sections
- Accessible charts
- Interactive tooltips
- Progress indicators
- Portraits
- National banners
- Responsive layouts
- Keyboard navigation
- Searchable controls

Support common resolutions including

- 1280 × 720
- 1366 × 768
- 1600 × 900
- 1920 × 1080
- 2560 × 1440
- Ultrawide displays
- High-DPI displays

Ensure no buttons become inaccessible below the screen.

Support UI scaling and reduced motion.

Use symbols and labels alongside colour indications for
players with colour vision differences.

============================================================
SECTION 28 — NATIONAL HISTORY AND LEGACY
============================================================

Expand the Chronicle.

Record

- Founding government
- Government changes
- Elections
- Coronations
- Leadership appointments
- Resignations
- Deaths
- Cabinets
- Constitutional amendments
- Significant laws
- Political crises
- Cabinet achievements
- Public opinion milestones
- Dynastic marriages
- Leadership rivalries
- Government-specific accomplishments
- Tournament results
- Economic transformations
- Scientific achievements
- National celebrations
- Major historical decisions
- Historical government statistics

Provide a dedicated historical leadership gallery.

For every previous leader show

- Portrait
- Name
- Title
- Government
- Term dates
- Time in office
- Approval on entry
- Approval on departure
- Principal achievements
- Major failures
- Major promises
- Reason for departure
- Historical legacy
- Successor
- Predecessor

Implement national records.

Examples

- Longest-serving leader
- Shortest-serving leader
- Most popular leader
- Largest electoral victory
- Closest election
- Largest coalition
- Most prosperous administration
- Most successful sporting era
- Most successful military administration
- Longest period of peace
- Largest economic recovery
- Most scientifically productive administration

Use real recorded data.

Provide historical comparison charts where appropriate.

Allow players to revisit significant leadership transitions
without changing the simulation.

============================================================
SECTION 29 — GOVERNMENT AUTOMATION AND QUALITY OF LIFE
============================================================

The player must never be forced to manage hundreds of
government decisions manually.

Provide levels of automation

- Manual
- Assisted
- Delegated
- Fully automated

Allow per-system automation for

- Cabinet appointments
- Cabinet replacement
- Routine legislation
- Elections
- Political response
- Government-specific projects
- Tournament management
- Production contracts
- Research grants
- Domestic disputes
- Regional spending
- Public celebrations
- Routine diplomatic requests
- Government-specific recurring tasks

Automation must respect

- Player decisions
- Resource reserves
- Treasury reserves
- Civilian food security
- Military food security
- Manual worker orders
- Government goals
- Selected automation thresholds
- Existing active projects
- Construction capacity
- Building availability
- Current military emergencies

Implement a government task queue.

Explain all blocked tasks.

Examples

- Waiting for a minister.
- Waiting for an available worker.
- Insufficient local stone.
- No reachable food depot.
- No eligible candidates.
- Election scheduled in three days.
- Requires public approval above 60%.
- Requires legislation approval.
- Requires a staffed University.
- Requires a completed competition facility.
- Treasury reserve prevents expenditure.

Every blocked task should provide a practical solution.

Where appropriate include actions such as

- Locate building
- Locate worker
- Assign minister
- Assign carrier
- Arrange delivery
- View resource shortage
- Change budget
- Open relevant settings
- Review prerequisites
- View relevant law
- Queue required research
- Delegate task

Integrate government automation with the existing recruitment,
food, company supply, research freight and administration systems.

Where these systems currently expose ambiguous messages,
provide direct explanations of the actual blocker.

Do not introduce additional logistics micromanagement simply
to operate a government.

Create optional emergency priority rules for essential national
food and military supply shortages.

Preserve player-configured reserves and require explicit
permission for emergency overrides.

============================================================
SECTION 30 — GOVERNMENT-SPECIFIC BUILDINGS
============================================================

Introduce special institutions where appropriate.

Potential institutions include

- Royal Palace
- Parliamentary Hall
- Senate House
- Supreme Court
- Government Ministry
- Cabinet Office
- Election Office
- Royal Archive
- National Archive
- Treasury Department
- Public Forum
- Union Hall
- Monastery
- Cathedral
- Guild Hall
- Corporate Headquarters
- Research Laboratory
- Esports Arena
- Training House
- Football Stadium
- Bouldering Gym
- Climbing Academy
- Outdoor Climbing Area
- Tournament Grounds
- Restaurant
- Culinary Institute
- Television Studio
- Film Studio
- Recording Studio
- Museum
- Art Gallery
- Wildlife Sanctuary
- Animal Shelter
- Ant Exhibition Centre
- Community Centre
- Tribunal
- Civic Plaza
- Convention Centre
- Government-specific project sites

Integrate buildings with

- Construction placement
- Builders
- Worker slots
- Local inventories
- Storage
- Roads
- Workplace selection
- Production
- Maintenance
- Damage
- Repair
- Government ownership
- Technology
- Age renovations
- Building information
- Save and load

Use multipurpose existing buildings in early Ages.

Avoid requiring hundreds of entirely new buildings to appear
simultaneously in the construction browser.

Show relevant buildings based on current government, technology,
settings and available actions.

Allow government buildings to convert to suitable civilian or
historical functions following government changes.

Provide appropriate original visual designs and architectural
variants.

============================================================
SECTION 31 — ORIGINAL VISUAL ASSETS
============================================================

Develop a consistent visual identity for the expansion.

Required asset families include

- Government emblems
- Political party symbols
- Government category icons
- Leader portraits
- Cabinet portraits
- Trait icons
- Ministerial icons
- Law icons
- Reform icons
- Election badges
- Leadership banners
- Ceremony decorations
- Government-specific building art
- Government-specific project icons
- National achievement medals

Use a coherent visual system compatible with SOVEREIGN.

Provide government-specific recognisable iconography.

Use procedural vector composition, layered original assets,
reusable icon components, texture atlases and original artwork
where appropriate.

Do not generate thousands of identical icons with minor
colour changes.

Include distinguishing shapes, emblems, borders and visual
motifs.

Preserve imported player logos and flags.

Respect existing player-created presets and branding.

Avoid loading every large portrait and government texture
simultaneously.

Support on-demand asset loading, caching and appropriate
memory limits.

============================================================
SECTION 32 — AI GOVERNMENT INTELLIGENCE
============================================================

Every government must be playable by AI nations.

Implement government-specific AI goals and strategic priorities.

An AI government must understand

- Its unique actions
- Its resources
- Its advantages
- Its weaknesses
- Its elected or appointed leaders
- Its government-specific crises
- Its available institutions
- Its current Age
- Its trait combinations
- Its economic conditions
- Its public opinion
- Its military situation
- Its political opponents
- Its long-term objectives
- Its recovery opportunities

AI governments should behave recognisably differently.

Examples

A Merchant Republic pursues profitable relationships and
merchant influence.

A Pirate Republic seeks suitable maritime opportunities and
manages crew expectations.

A Scientific Collective prioritises viable research networks.

A Military Directorate develops organised defence and values
experienced officers.

A Bouldering Gym invests in routes, climbing facilities,
athlete development and competition.

An Esport Organization recruits competitors, manages training
and participates in tournaments.

A Restaurant government develops viable menus according to
available local ingredients.

A Character government pursues its designated personal goals.

A pacifist government exhausts reasonable diplomatic options
before supporting military intervention.

AI personalities and government identity must influence the
existing strategic AI without removing its ability to

- Feed citizens
- Build housing
- Expand settlements
- Defend itself
- Recruit soldiers
- Supply companies
- Conduct diplomacy
- Declare war where permitted
- Make peace
- Advance research
- Recover from crises

The AI must pay legitimate resource costs.

Avoid hidden resource generation.

Inactive mechanics should not receive continuous simulation work.

Use bounded strategic reviews, incremental planning and
event-based updates.

Ensure AI nations remain competent during government changes,
succession crises and late-game expansion.

============================================================
SECTION 33 — DIPLOMACY AND INTERNATIONAL POLITICS
============================================================

Expand existing international relations.

Introduce

- Governmental affinity
- Leadership relationships
- Historical rivalries
- Ideological disagreements
- Political recognition
- Diplomatic legitimacy
- Election reactions
- Coronation congratulations
- International sporting invitations
- Research exchanges
- Cultural agreements
- Commercial concessions
- Corporate contracts
- Royal marriages
- Student exchange programmes
- Scientific conferences
- International competitions
- Government-specific treaties
- Political asylum
- Cabinet-level diplomatic missions
- Multilateral development agreements

Ensure government relationships are understandable.

Show reasons for changes in foreign opinions.

Use actual historical events.

A neighbouring nation should remember

- Previous alliances
- Broken promises
- Historical conflicts
- Assistance during famine
- Trade relationships
- Military assistance
- Succession support
- Government recognition
- Actions of previous leaders

Foreign countries should retain historical memories following
leadership transitions.

Individual leader relationships can change more quickly than
long-term national relations.

Avoid preventing interaction simply because two governments
have unusual themes.

An esports organisation should be able to negotiate with a
medieval monarchy.

A corporate state should be able to ally with a tribal federation.

============================================================
SECTION 34 — GOVERNMENT-SPECIFIC VICTORY OBJECTIVES
============================================================

Add optional government-specific victory tracks.

Preserve existing victory conditions.

Allow the campaign designer to enable or disable these tracks.

Examples

Monarchy — Establish a successful dynasty spanning several
generations.

Merchant Republic — Develop an internationally dominant
commercial network.

Military State — Complete a declared military doctrine and
secure defined strategic objectives.

Research Collective — Complete major collaborative research
milestones.

Esport Organization — Establish a championship dynasty.

Football Club — Win national and international competitions
while developing homegrown talent.

Bouldering Gym — Establish an internationally renowned climbing
community and complete elite climbing achievements.

Restaurant — Establish a renowned culinary network while
maintaining sustainable food production.

One City Republic — Reach extraordinary economic and cultural
development within a single settlement.

Character Government — Complete the leader's personal story arc.

Provide meaningful progress trackers.

Avoid excessively easy victories created by short government
activities.

Support optional continued play after completing a government
victory.

Allow AI participation under equivalent rules.

============================================================
SECTION 35 — GOVERNMENT DIFFICULTY AND BALANCING
============================================================

Assign each government an understandable complexity rating.

- Beginner
- Accessible
- Intermediate
- Advanced
- Expert
- Experimental

Balance governments across several dimensions.

- Early survival
- Food security
- Housing
- Economic development
- Construction
- Technology
- Military power
- Logistics
- Diplomacy
- Political stability
- Long-term development
- Micromanagement
- Recovery potential
- Map dependency
- Government-specific victory difficulty

Avoid giving every government an identical numerical power
budget if its gameplay requires different strategic conditions.

Use controlled simulation tests to identify outliers.

Maintain meaningful strengths and weaknesses.

Ensure unusual governments remain viable.

Prevent traits, government mechanics and national bonuses from
stacking into unrestricted exponential growth.

Preserve powerful combinations that require genuine effort,
investment and opportunity costs.

Include advanced campaign options

- Balanced government mode
- Unrestricted national builds
- Historical government themes
- Anachronistic government themes
- Experimental governments
- Government-specific victory conditions
- Government evolution
- Involuntary government transitions
- Cabinet complexity
- Political event frequency
- Succession ceremony frequency
- Government micromanagement
- Government automation

Provide recommended defaults for new players.

============================================================
SECTION 36 — PERFORMANCE REQUIREMENTS
============================================================

This section is critically important.

SOVEREIGN has previously experienced periodic freezes during
campaigns with around 100 or more citizens.

Do not worsen existing performance problems.

Preserve and extend any ongoing simulation optimisation work.

Do not rely only on average FPS.

Measure

- Frame time
- Simulation tick time
- P50
- P95
- P99
- Worst frame
- Worst simulation tick
- Memory consumption
- Garbage collection
- Government AI processing
- Citizen political processing
- Election processing
- Government UI opening
- Government browser search
- Save time
- Load time
- Active government mechanics
- Number of processed political events
- Number of cached government definitions

Architectural requirements

1. Load and validate static government definitions predictably.

2. Instantiate runtime mechanic state only for active nations
   and genuinely required supporting content.

3. Do not run all 765 government mechanics every tick.

4. Do not evaluate all 6,320 traits per citizen or per frame.

5. Compile active trait effects into efficient runtime structures.

6. Cache stable government calculations.

7. Recalculate derived effects when dependencies change.

8. Use dirty flags and revision counters where appropriate.

9. Schedule political reviews across different simulation ticks.

10. Avoid synchronising every nation's election and political
    processing into the same frame.

11. Avoid repeated global citizen searches.

12. Reuse existing citizen, occupation, building and nation indexes.

13. Avoid unnecessary LINQ allocations in hot simulation paths.

14. Avoid constructing UI controls for invisible government panels.

15. Avoid storing duplicate historical snapshots.

16. Bound political event histories while retaining significant
    permanent historical records.

17. Maintain deterministic simulation behaviour.

18. Preserve appropriate simulation accuracy at 1×, 2× and 4×.

19. Ensure a single political review cannot monopolise a frame
    through unbounded work.

20. Ensure interface animations remain independent from simulation
    outcomes.

21. Do not simulate fictional sporting events at full RTS unit
    resolution unless explicitly viewed and supported by measured
    performance budgets.

22. Resolve offscreen tournaments through appropriate bounded
    event simulation.

23. Avoid generating every possible foreign competition participant
    as a full persistent citizen.

24. Maintain lightweight supporting entities with clear ownership
    and stable records.

25. Use compact cached projections for public opinion and regional
    election information.

Run comparative benchmarks using representative scenarios.

Include

- One nation with 5 citizens
- One nation with 50 citizens
- One nation with approximately 113 citizens
- Multiple nations with approximately 500 total citizens
- Multiple nations with 1,000 total citizens
- Multiple nations with 2,000 total citizens
- Larger supported campaign sizes
- Multiple simultaneous elections
- Active military campaigns
- Active production chains
- Domestic political crises
- Government transitions
- Full cabinet management
- Long-running historical campaigns
- Government browser with all 765 definitions
- Trait browser with the complete trait catalogue
- Existing saved campaign copies where safely available

Test paused and unpaused gameplay.

Test camera movement.

Test 1×, 2× and 4×.

Include a representative campaign resembling the previously
observed settlement with 113 residents, walls, multiple farms,
local inventories, military companies, active automation,
research and established industry.

Compare against the pre-expansion baseline using the same
machine, seed, settings and scenarios.

Investigate significant frame pacing regressions.

Aim to keep routine government simulation overhead small
relative to existing simulation costs.

Treat a sustained regression above 5% in comparable simulation
or frame-time benchmarks as an investigation threshold.

Do not hide performance problems by silently reducing the
accuracy or functionality of unrelated systems.

Where profiling identifies expensive government calculations,
optimise or distribute that work before adding further layers.

Keep optimisation focused on measured problems.

Do not spend the entire development cycle repeatedly optimising
unrelated systems while the expansion remains unfinished.

============================================================
SECTION 37 — SAVE COMPATIBILITY
============================================================

Implement versioned save migration and validation.

Preserve existing

- Campaigns
- Citizens
- Government selections
- National profiles
- Flags
- Presets
- Cities
- Settlements
- Military companies
- Military orders
- Food inventories
- Resource inventories
- Research progress
- Age progression
- Historical records
- Diplomacy
- Construction
- Family histories
- Economic systems

For an older government save

- Load the existing government.
- Preserve existing selected traits.
- Initialise compatible new mechanic state safely.
- Preserve the current leader.
- Preserve existing election results.
- Preserve the current historical government record.
- Avoid immediate crisis generation during migration.
- Offer newly available trait selections clearly.
- Provide an introductory explanation of the new government
  controls.

Do not apply a destructive government reset.

Test migration from representative older save versions.

Test saving and loading during

- Elections
- Coronations
- Government transitions
- Political events
- Cabinet appointments
- Government projects
- Sporting competitions
- Character story arcs
- Legislation
- Diplomatic negotiations
- Active government crises

Ensure that reloading does not duplicate rewards, replay
completed actions, create duplicate leaders, erase obligations
or change predetermined results.

Never use the user's only campaign save for destructive testing.

============================================================
SECTION 38 — FUTURE SPECIES EXPANSION COMPATIBILITY
============================================================

The next major content direction will involve fundamentally
different species and civilisation types.

Prepare the architecture without implementing the entire
species expansion now.

Future examples include

- Humans
- Robots
- Machine civilisations
- Ant colonies
- Termite colonies
- Nomadic civilisations
- Sky civilisations
- Gaseous civilisations
- Infernal civilisations
- Aquatic civilisations
- Underground civilisations
- Other original species

Keep the following independently configurable

- Species
- Government
- National traits
- Architecture
- Culture
- Economy
- Military doctrine
- Leadership identity
- Reproduction model
- Settlement model
- Resource requirements
- Movement capabilities
- Political participation
- Technology progression

Avoid government logic that universally assumes

- Human biology
- Human food requirements
- Human reproduction
- A conventional family structure
- A single terrestrial settlement style
- Conventional individual employment
- A single lifespan model
- Human political participation
- Ground-only movement
- A mortal individual leader

Provide appropriate interfaces and capability checks for
future systems.

Future combinations should be architecturally possible.

Examples

- Ant colony with parliamentary government
- Robot civilisation with hereditary monarchy
- Termite construction corporation
- Aquatic esports organisation
- Infernal animal sanctuary
- Sky civilisation airline
- Human hive mind
- Robotic theocracy
- Gaseous research collective
- Nomadic restaurant franchise

Do not hardcode an assumption that a government name determines
the biological species of its citizens.

============================================================
SECTION 39 — EXPANSION DEVELOPMENT PHASES
============================================================

Maintain a dedicated development tracker in the repository.

The player should not need to provide additional external
documents for this expansion.

Create suitable internal documentation such as

Docs/SeatOfPower/Progress.md
Docs/SeatOfPower/Governments.md
Docs/SeatOfPower/Traits.md
Docs/SeatOfPower/Mechanics.md
Docs/SeatOfPower/Leadership.md
Docs/SeatOfPower/AI.md
Docs/SeatOfPower/Testing.md
Docs/SeatOfPower/Performance.md
Docs/SeatOfPower/Compatibility.md

Adapt paths to repository conventions.

Use the following implementation phases.

G0 — Repository audit and baseline

- Inspect existing implementation.
- Preserve other work.
- Record current government count.
- Record trait count.
- Record existing election capabilities.
- Record save compatibility.
- Establish performance baseline.
- Establish available build and test commands.

G1 — Government architecture

- Stable identifiers.
- Registry.
- Definitions.
- Runtime state.
- Capability checks.
- Validation.
- Compatibility adapters.

G2 — Government mechanics framework

- Actions.
- Conditions.
- Events.
- Persistent resources.
- Requirements.
- Consequences.
- AI evaluation.
- Government effects.

G3 — National trait overhaul

- Four slots.
- Signature traits.
- Shared traits.
- Synergies.
- Compatibility.
- Existing preset migration.

G4 — Nation designer

- Government browser.
- Search.
- Filtering.
- Comparisons.
- Favourites.
- Mechanic previews.
- Trait previews.
- Performance improvements.

G5 — Government dashboard

- Main government interface.
- Overview.
- Government tabs.
- Contextual controls.
- Status explanations.

G6 — Leader system

- Attributes.
- Personalities.
- Citizen histories.
- Leadership records.
- Portraits.
- Experience.
- Retirement and death.

G7 — Elections

- Existing election integration.
- Election models.
- Candidate biographies.
- Voting calculations.
- Political mandates.
- Election history.

G8 — Leadership ceremonies

- Election results.
- Coronations.
- Government-specific transitions.
- Animations.
- Presentation options.
- Accessibility.

G9 — Ministerial cabinets

- Citizen appointments.
- Workload.
- Cabinet effects.
- Relationships.
- Automation.
- Government-specific roles.

G10 — Parties and political interests

- Factions.
- Representation.
- Constituencies.
- Party formation.
- Coalitions.
- Institutional interests.

G11 — Public opinion and legitimacy

- Opinion contributors.
- Regional differences.
- Leader approval.
- Institutional stability.
- Historical trends.

G12 — Laws

- Expanded council.
- Legislation.
- Voting.
- Proposals.
- Temporary and permanent policies.

G13 — Constitutions and reforms

- Reforms.
- Government transition.
- Succession rules.
- Constitutional changes.
- Migration of active mechanics.

G14 — Core government systems

Implement the reusable government systems required to support
the complete catalogue.

G15 — Existing government expansion

Implement unique mechanics and complete eight-trait sets for
all 144 existing governments.

Initially prove the architecture with representative, complete
vertical slices from several very different categories.

Recommended early examples

- Crowned Monarchy
- Parliamentary Republic
- Esport Organization
- Restaurant
- Pirate Republic
- Car Brand
- University Senate
- Direct Democracy
- Military Directorate
- Research Collective
- Football Club
- Medical College

Continue until all existing governments are complete.

G16 — Traditional government expansion

Complete all remaining entries in categories 01 to 06.

G17 — Institutional government expansion

Complete all remaining entries in categories 07 to 12.

G18 — Economic government expansion

Complete all remaining entries in categories 13 to 16.

G19 — Sports and gaming expansion

Complete all remaining entries in categories 17 and 18.

G20 — Cultural government expansion

Complete all remaining entries in categories 19 to 21.

G21 — Outlaws and unconventional governments

Complete all remaining entries in categories 22 to 27.

G22 — Utopian and dystopian governments

Complete all remaining entries in categories 28 and 29.

G23 — Fantasy and science-fiction governments

Complete all remaining entries in categories 30 and 31.

G24 — Character governments

Complete all 40 entries in category 32.

G25 — Internet and hobby governments

Complete all remaining entries in categories 33 and 34.

G26 — Absurd and experimental governments

Complete all 30 entries in category 35.

Confirm total government roster reaches 765 unique playable
governments.

G27 — Political events

Complete at least 500 distinct political events and associated
choices.

G28 — Government-specific institutions

Complete government-specific buildings, projects, artwork and
Age development.

G29 — International political systems

Integrate leadership relationships, government diplomacy,
competition and specialised agreements.

G30 — AI validation

Ensure every government can be played by AI.

Validate economic survival, realistic government decisions
and recovery from problems.

G31 — National history and achievements

Complete government history, leadership gallery, government
records and optional victory paths.

G32 — Automation and quality of life

Complete delegated government management, warnings, contextual
actions and blocked-task explanations.

G33 — Save compatibility

Complete migrations, round-trip tests, transition tests and
legacy campaign validation.

G34 — Performance

Complete profiling, scalability testing and optimisation.

G35 — Balancing

Run comparative campaigns, identify government outliers and
repair exploitable interactions.

G36 — Visual polish

Review all major interfaces, ceremonies, portraits, icons,
tooltips, responsiveness and accessibility.

G37 — Final integration and release validation

Build the complete expansion.
Run all applicable tests.
Verify content counts.
Verify existing expansion compatibility.
Generate release notes.
Produce a fresh playable build where supported.

============================================================
SECTION 40 — CONTENT DEVELOPMENT WORKFLOW
============================================================

The expansion is intentionally enormous.

Use structured content authoring wherever practical.

It is acceptable to develop internal content authoring tools,
catalogue processors, rule validators, asset composition tools
and automated tests.

Use these to improve consistency and development efficiency.

However

- Do not mechanically generate 765 identical governments.
- Do not fill unimplemented entries with generic bonuses.
- Do not use numbered placeholder content.
- Do not create fake gameplay functionality.
- Do not create traits whose effects are never consumed.
- Do not use random combinations of words as completed content.
- Do not count data-only stubs as complete governments.
- Do not count text descriptions as functioning mechanics.
- Do not create 765 copies of a single minigame.
- Do not use generic progress bars as the sole interaction.
- Do not report automatic generation as proof of gameplay quality.

Use templates for common infrastructure and hand-authored
government-specific rules, data and decisions.

Complete each government through a defined content pipeline.

Recommended states

- Planned
- Designed
- Mechanic implemented
- Traits implemented
- UI integrated
- AI integrated
- Save compatible
- Functional tests passing
- Balance reviewed
- Complete

A government must meet every required state before being
counted as complete.

============================================================
SECTION 41 — AUTOMATED TESTING
============================================================

Create automated validation covering all 765 governments.

For every government test

- Definition exists.
- Identifier is unique.
- Government is selectable.
- Government name is valid.
- Government category is valid.
- Leader title exists.
- Succession behaviour works.
- Unique mechanic is registered.
- Mechanic begins in a valid state.
- Unique player actions can be executed.
- Unique actions affect authoritative game state.
- Invalid actions are rejected safely.
- Costs are actually paid.
- Benefits are actually applied.
- At least eight exclusive traits exist.
- Trait effects have functioning consumers.
- Government-specific failure conditions are reachable.
- Recovery conditions function.
- AI can execute meaningful actions.
- UI information is available.
- Save and load preserve mechanic state.
- Age progression preserves functionality.
- Government changes resolve existing obligations.
- Existing national systems remain functional.

Use parameterised tests where appropriate.

Implement integration tests covering

- Small starting population
- Large population
- Insufficient resources
- Local inventories enabled
- Local inventories disabled
- Diplomacy enabled
- Diplomacy disabled
- Ages enabled
- Ages disabled
- Living population enabled
- Supported alternative campaign modes
- Leader death
- Election
- Succession
- Cabinet vacancy
- Government crisis
- Government transition
- Foreign relations
- Military conflict
- National famine
- Housing shortage
- Active resource deliveries
- Long-running campaigns
- Saving during an event
- Loading during an election
- Loading during a competition
- Replaying a recorded transition

Validate the government browser with every entry.

Validate all trait searches and categories.

Use automated UI checks and representative rendered screenshots.

Inspect actual rendered interfaces when the environment supports
them.

Do not claim graphical verification if only headless validation
was performed.

Preserve all existing regression tests.

Do not weaken existing tests merely to achieve passing results.

============================================================
SECTION 42 — SIMULATION AND BALANCE BENCHMARKS
============================================================

Create government-focused simulation scenarios.

Scenario A — Small historical monarchy

- Start with a small village.
- Develop the settlement.
- Establish a dynasty.
- Resolve succession.
- Verify government continuity.

Scenario B — Parliamentary economy

- Establish several settlements.
- Conduct elections.
- Form coalitions.
- Pass legislation.
- Resolve a budget dispute.

Scenario C — Esports organisation

- Establish early competitions.
- Develop a roster.
- Conduct training.
- Enter tournaments.
- Secure sponsorships.
- Advance through Ages.

Scenario D — Bouldering Gym

- Establish routes.
- Develop climbing skills.
- Host competitions.
- Track personal achievements.
- Maintain athlete recovery.

Scenario E — Restaurant nation

- Establish ingredient production.
- Design menus.
- Manage shortages.
- Operate multiple branches.
- Maintain civilian food reserves.

Scenario F — Character nation

- Establish an original leader.
- Complete personal milestones.
- Develop attributes.
- Resolve succession.
- Preserve national history.

Scenario G — Government transition

- Change government during an established campaign.
- Preserve active construction.
- Preserve military companies.
- Preserve research and economy.
- Resolve incompatible government projects.

Scenario H — Multi-government world

- Create as many varied AI governments as supported.
- Observe strategic diversity.
- Verify economic survival.
- Verify active diplomacy.
- Verify declarations of war where legal.
- Verify political changes.
- Verify AI use of unique mechanics.

Scenario I — Long campaign

- Simulate multiple generations.
- Observe elections and cabinet changes.
- Observe leadership history growth.
- Verify memory remains bounded.
- Verify stable frame pacing.

Scenario J — Extreme content browser

- Load all government definitions.
- Browse all categories.
- Search all traits.
- Compare governments.
- Apply presets.
- Save and reload custom nations.

Scenario K — Government catastrophe

- Simulate famine, military defeat and leadership death.
- Ensure the national simulation remains recoverable.
- Ensure government changes do not corrupt campaign state.

Scenario L — Existing campaign migration

- Use safe copies of legacy saves or representative fixtures.
- Verify all existing governments remain correctly mapped.
- Verify existing traits remain active.
- Verify the expansion introduces no destructive migration.

============================================================
SECTION 43 — COMPLETION REPORTING
============================================================

Maintain an accurate progress report.

Track separate totals for

- Governments listed
- Governments designed
- Governments with playable mechanics
- Governments with all eight traits
- Governments with completed AI
- Governments with completed UI
- Governments with verified saves
- Governments with passing functional tests
- Governments fully complete
- Shared national traits
- Exclusive national traits
- Trait synergies
- Leader personalities
- Laws
- Reforms
- Political events
- Government-specific buildings
- Leadership ceremonies
- Government-specific achievements
- Performance checks
- Save migrations
- Regression tests

Use explicit numeric progress.

Example format

THE SEAT OF POWER

Playable governments           144 / 765
Complete unique mechanics       89 / 765
Exclusive traits               820 / 6120
Shared traits                  120 / 200
Government AI                   75 / 765
Leadership personalities        60 / 150
Political events                80 / 500
Laws                            25 / 100
Constitutional reforms           8 / 100

These numbers are examples only.

Report actual measured implementation status.

Do not inflate overall completion by counting inexpensive
catalogue entries as equivalent to implemented gameplay.

Provide a weighted progress estimate based on verified
deliverables.

Suggested weighting

Government mechanics and content       35%
National traits and synergies           12%
Politics and legislation                10%
Leadership and ceremonies               10%
Government UI and nation designer       10%
AI integration                           8%
Government evolution and diplomacy       5%
Save compatibility                       3%
Performance                              3%
Testing and final polish                 4%

Total                                  100%

Maintain a machine-readable government coverage report where
practical.

A government is fully complete only when its complete mechanic,
traits, UI, AI and functional validation are present.

An expansion with 765 registered government names and 100
working government mechanics is not complete.

============================================================
SECTION 44 — BUILD AND DEVELOPMENT REQUIREMENTS
============================================================

Continue using the existing repository workflow.

Inspect the current project documentation and supported build
commands.

At appropriate milestones

- Compile the project.
- Run relevant tests.
- Run government content validation.
- Run supported Godot checks.
- Verify interface construction.
- Check current performance measurements.
- Update the progress tracker.
- Keep changes organised.
- Generate representative screenshots where possible.

Preserve a functioning playable build throughout development.

When a stable milestone is reached, produce a fresh development
export if the existing environment supports it.

Clearly distinguish

- Code implemented
- Compilation successful
- Tests passed
- Godot runtime tested
- Graphical interface tested
- Playable export generated
- Installed build updated

Do not describe source code as available in the installed game
unless the relevant build has actually been generated and
deployed.

Do not overwrite the player's existing stable export without
appropriate authorisation.

Use a separate versioned output directory when appropriate.

If the working environment lacks Godot, .NET dependencies,
export templates or graphical capabilities, record the precise
limitation and complete all independent work that remains
possible.

Do not fabricate runtime or benchmark results.

============================================================
SECTION 45 — DEFINITION OF DONE
============================================================

THE SEAT OF POWER is complete only when the following
requirements have been satisfied.

[ ] All 765 government identities are present.
[ ] All 35 government categories are present.
[ ] All 144 existing governments remain compatible.
[ ] All 621 new governments are selectable.
[ ] Every government has a distinct playable mechanic.
[ ] Every government has meaningful player decisions.
[ ] Every government has a meaningful tradeoff.
[ ] Every government has a recovery path.
[ ] Every government has a government-specific achievement.
[ ] Every government has at least eight exclusive traits.
[ ] At least 6,120 exclusive traits exist.
[ ] At least 200 shared national traits exist.
[ ] At least 6,320 total selectable traits exist.
[ ] Four trait slots work.
[ ] Existing two-trait campaigns remain compatible.
[ ] At least 300 trait synergies exist.
[ ] Government search and filtering work.
[ ] Government comparisons work.
[ ] Government previews work.
[ ] Government favourites work.
[ ] Custom nation presets work.
[ ] Imported national flags remain functional.
[ ] Government-specific interfaces work.
[ ] Leadership attributes work.
[ ] At least 150 personalities exist.
[ ] Leadership personalities influence actual gameplay.
[ ] Election results use actual authoritative data.
[ ] Leadership ceremonies work.
[ ] Government-specific ceremonies work.
[ ] Leader portraits remain consistent.
[ ] Historical leaders remain accessible.
[ ] Dynasty systems work.
[ ] Cabinet positions work.
[ ] Cabinet automation works.
[ ] Political parties and interest groups work.
[ ] Public opinion reflects actual national conditions.
[ ] Legitimacy works.
[ ] At least 100 laws exist.
[ ] At least 100 reforms exist.
[ ] At least 500 political events exist.
[ ] Government transitions work.
[ ] Government-specific projects work.
[ ] Government-specific institutions work.
[ ] Government-specific buildings integrate with construction.
[ ] Government mechanics integrate with all 16 Ages.
[ ] Governments remain functional without Ages where supported.
[ ] Optional government victory tracks work.
[ ] Government diplomacy works.
[ ] AI governments use their unique mechanics.
[ ] AI nations can maintain basic economic survival.
[ ] AI nations can defend themselves.
[ ] Existing AI war declaration remains functional.
[ ] Existing food logistics remain functional.
[ ] Existing military company logistics remain functional.
[ ] Existing research and local inventory systems remain functional.
[ ] Existing military strategy systems remain functional.
[ ] Existing quality-of-life features remain functional.
[ ] Existing performance improvements are preserved.
[ ] Campaign saves migrate safely.
[ ] Government mechanic state survives save and load.
[ ] Leadership history survives save and load.
[ ] Political event results cannot be duplicated through reloads.
[ ] All mandatory government content validators pass.
[ ] Representative gameplay scenarios pass.
[ ] Performance benchmarks are recorded honestly.
[ ] Significant new performance regressions are resolved.
[ ] Main UI is readable at supported resolutions.
[ ] Accessibility settings work.
[ ] Original visual assets are integrated.
[ ] Documentation is complete.
[ ] Appropriate regression tests pass.
[ ] Final game build compiles successfully.
[ ] Runtime verification is complete where supported.
[ ] A fresh playable export is generated where supported.
[ ] Outstanding limitations are reported accurately.

============================================================
SECTION 46 — FINAL DEVELOPMENT DIRECTIVE
============================================================

This expansion is deliberately enormous.

Treat it as a major long-term development project.

The goal is to make SOVEREIGN one of the most customisable
and replayable nation-building RTS games possible.

I want a player to start a campaign as a medieval monarchy,
then begin another campaign as a professional esports team,
then another as a bouldering gym, another as a restaurant,
another as a pirate republic, another as an individual character
and another as a completely absurd fictional government.

Each campaign should produce genuinely different decisions,
strategies, political experiences and stories.

I specifically want A LOT of governments.

The requested 765 governments are the mandatory roster.

Preserve every government listed in this prompt.

Do not silently reduce the expansion to a smaller collection of
conventional governments.

Do not replace the player's ability to choose a government
with procedural government generation.

Do not restrict unusual governments to AI nations.

Do not lock government selection behind technology progression.

Do not turn the expansion into a collection of passive modifiers.

Do not remove existing gameplay depth to accommodate the new
systems.

Do not prematurely begin the species expansion.

Keep the architecture ready for it.

Prioritise meaningful gameplay, authentic integration,
performance, usability, immersion and replayability.

Use the existing project as the foundation.

Begin by inspecting the actual current repository and preserving
all ongoing work.

Implement G0 and proceed through the remaining phases.

Do not finish after writing the implementation plan.

Do not stop after the initial architecture.

Do not stop after demonstrating a few government mechanics.

Continue completing the full expansion in verified batches.

If a session boundary or execution limit is reached, leave the
repository in a consistent state with a precise progress tracker,
the next unfinished task and reproducible test instructions.

When resumed, continue from the recorded implementation state
without restarting completed work.

Make reasonable engineering decisions independently while
preserving the complete requested scope.

Report genuine blockers and unresolved requirements honestly.

The finished expansion should feel like 765 different ways
to govern a civilisation.

BEGIN IMPLEMENTATION.
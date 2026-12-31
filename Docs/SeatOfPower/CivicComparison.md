# Comparing civic decisions

The eleven governments below form thirteen flagged pairs in [Coverage.csv](Coverage.csv). There are three reasons their controls can look alike. Six pairs share numbered choices across Direct Democracy and the three personal careers. A seventh pair links Direct Democracy and the moderator council. Three pairs share tutor and pupil names, and three more reuse citizens’ names for personal activities.

[SeatChecks.cs](../../Tests/SeatChecks.cs) uses a fixed founding seed, funds the treasury with 500 gold and takes the highest-priority available opening. It compares the **set of button names before the first spaced middle dot** on each board after that decision. It flags a pair when the common names cover at least half the smaller set. Disabled choices participate. For example, “1 · Build new homes” and “1 · Full tables” both contribute the single character “1”. The test also checks for duplicate action identifiers on one opening board and identical ordered lists across governments.

This comparison can identify a confusing menu. It cannot tell whether two actions have the same cost, evidence, outcome or difficulty. The report deliberately prints `False` in the Complete column. The guidance in [SeatStrategyCivic.cs](../../View/SeatStrategyCivic.cs) explains the changing decision in each case. It leaves those flags and the simulation intact.

## Numbered choices

The common controls hide five different decisions. The three personal careers also share a leader, pressure, skill awards and setback review. Their national records survive a change of leader, while an unfinished undertaking and the personal tally belong to the outgoing leader.

| Government | What to plan for | What can go wrong |
| --- | --- | --- |
| 030 Direct Democracy | File a housing or guard proposal, then spend the two intervening decision days on turnout or persuasion. The count needs at least 50% turnout and **more than** 50% support. | Reaching absent voters boosts turnout once. A debate adds eight support points. A failed proposal leaves the prior mandate in force. A successful one raises housebuilding or training by 15% and reduces the other by 5%. |
| 669 The Speedrunner | Complete three consecutive days of meal coverage, food output or treasury growth. Switch away from the last successful discipline. | A missed day erases the streak. Treasury growth uses the opening balance rounded up, plus three gold. The next window tightens after a record down to a three-day minimum. |
| 674 The General | Select a recorded engagement involving the nation. Accumulate three study days with at least 95% meal coverage and no missed pay. Publish before the review deadline. | Publishing a lesson closes that battle ID and all lower IDs. One 9% doctrine applies at a time. Formation training is the general option. Archery requires shots, recovery requires losses or routs. |
| 680 The Architect | Choose a style, then a centre. Start two qualifying works within 28 m and inspect each on a different day. | The centre must survive and the first work must remain usable for the second inspection. The programme checks IDs issued after commissioning, distance and building type. It does not score architectural appearance or street connectivity. |
| 708 Community Moderator Council | Hear both sides. Merge repeated notices and restore missing attribution. Resolve both case types to earn the badge. | A mismatched ruling costs three trust and adds six pressure. Review community concerns before reopening. A later joint settlement costs two authority and preserves the ruling. |

The referendum uses approval, trust and census proportions to estimate the vote. Individual ballots are outside this mechanic. The three career goals count four trials, three doctrines and three city ensembles respectively. The general can choose from up to eight eligible engagements in a scan of the last 512 historical entries. The moderator uses a fixed set of two cases and two remedies.

**Source trail**<br>
[Assembly and referendum support](../../Core/SeatAssembly.cs) · [Voter outreach](../../Core/SeatRepublicAssemblies.cs) · [Personal records and trials](../../Core/SeatCharacters.cs) · [Campaign evidence](../../Core/SeatCharactersAccounts.cs) · [Architecture](../../Core/SeatCharactersCraft.cs) · [Hearing procedure](../../Core/SeatInternetCommunities.cs) · [Community responses](../../Core/SeatInternetPublic.cs)

## Three ways to teach

All three can offer “Teach” followed by a founding resident’s name. In each case, choosing a pupil commits time and relies on participants remaining available. The choice of pupil matters for different reasons.

| Government | What earns credit | A useful check |
| --- | --- | --- |
| 569 Scientific Utopia | A new technology must finish with the mentor and student still available. The scholarship gives 15% research at a cost of 7% industry. | Check the research queue before enrolling. One extra gold buys four more days once. Repeating a discovery adds six fatigue to each participant and earns study credit without increasing the discovery count. |
| 685 The Teacher | The leader must be in range of the pupil for three reviews during a five-day course. An alumnus must then enter the cabinet, become governor or take national office. | The register holds the last four graduates. Check for a suitable office before an older graduate leaves the register. Paying a graduate to teach a class grants experience and adds fatigue without appointing them. |
| 714 Online Education Network | A senior tutor and learner need three teaching days with at least 95% meal coverage. Spend one timber to submit work, then certify with both people available and learner happiness above 50. | Leave time for the two separate decisions. The learner receives two experience on certification. A bursary adds three more experience and transfers two gold to that graduate without a second certificate. |

Scientific Utopia tracks the national count of completed technologies. It does not attribute individual research output. The Teacher checks the last four graduate slots at review. Remote instruction uses available residents and food coverage without a distance threshold. These measures are distinct from a full curriculum simulation.

**Source trail**<br>
[Scholarships](../../Core/SeatUtopia.cs) · [Confirmation](../../Core/SeatUtopiaObligations.cs) · [Tuition and appointments](../../Core/SeatPersona.cs) · [Graduate invitation](../../Core/SeatPersonaLegacies.cs) · [Course and certification](../../Core/SeatInternetProjects.cs) · [Bursary](../../Core/SeatInternetPublic.cs)

## Choosing a resident

The report strips the activity after each resident’s name. The shared names come from a bounded selection of available citizens. Their needs, households and fatigue decide which project is viable.

| Government | What to look for | Constraint or remedy |
| --- | --- | --- |
| 615 Kingdom of Dreams | Select a resident whose current wish fits an attainable outcome. Shelter needs a home, Harvest needs food, Invention needs a new technology and Belonging needs sufficient happiness. | Trade falls 5% during the wish. A Harvest breakfast may relieve hunger. The resident must still fall below 15 hunger while national food output reaches at least one unit and covers consumption. |
| 728 Cooking Society | Rotate cooks and choose a recipe missing from the book. The guest comes from a different household. Keep both people near the hall until a review confirms the serving. | A serving spends a reachable meal and preserves the greater of locked reserves and two meals per resident. The return meal helps the guest. The badge counts three distinct dishes from four recipes. |
| 734 Fitness Republic | Rotate participants to cover Balance, Endurance and Mobility. Enrol at fatigue 50 or less. Two visits require proximity and fatigue no higher than 60. | Each visit adds six fatigue. Subsequent recovery reviews remove eight until fatigue reaches the recorded starting threshold. Extra recovery time is available once. A follow-up class spends one benefit day and one gold. |

The wish is selected by the resident’s current circumstances. Cooking uses a fixed recipe list indexed by citizen and event count. Exercise preferences come from a deterministic assignment. The controls share an invitation and review pattern. The badge checks respectively count completed wishes, distinct recipes and distinct programmes.

**Source trail**<br>
[Dreams](../../Core/SeatRealmSky.cs) · [Breakfast](../../Core/SeatRealmFollowup.cs) · [Cooking](../../Core/SeatHobbyGatherings.cs) · [Pantry and reserves](../../Core/SeatCollectives.cs) · [Exercise](../../Core/SeatHobbyCommunity.cs) · [Return invitations](../../Core/SeatHobbyInvitations.cs)

## What the checks cover

These are source-level descriptions of the existing scenarios. They identify what can be verified and where controlled fixtures supply evidence. They do not establish win rates, long-term balance or completion of every personal goal.

| Test command | Scenario |
| --- | --- |
| [`--seat-coverage`](../../Tests/SeatChecks.cs) | Opening action, rejected decisions, queue and notification behaviour, save and reload, three daily polls and the display-name comparison. |
| [`--seat-republic`](../../Tests/SeatRepublicChecks.cs) | 030 loses on turnout despite high approval, then passes the same housing motion with outreach. |
| [`--seat-characters`](../../Tests/SeatCharactersChecks.cs) | 669 misses a streak, sets a record and changes leader. 674 uses a supplied battle record, rejects recovery without losses and prevents repeat publication. 680 inspects two test houses and rejects counting the same house twice. |
| [`--seat-internet`](../../Tests/SeatInternetChecks.cs) | 708 rejects a mismatched remedy as a successful ruling, reviews the failure, resolves another case and offers settlement. 714 misses a course, retries, submits, certifies and offers a bursary. |
| [`--seat-utopia`](../../Tests/SeatUtopiaChecks.cs) | 569 waits for a new completion. The fixture adds a technology to the completed set, then [replays confirmation](../../Tests/SeatUtopiaObligationChecks.cs) without a second award. |
| [`--seat-persona`](../../Tests/SeatPersonaChecks.cs) | 685 completes tuition. The fixture gives the graduate a cabinet seat and checks that repeated reviews count it once. |
| [`--seat-realm`](../../Tests/SeatRealmChecks.cs) | 615 fulfils Belonging. A [second scenario](../../Tests/SeatRealmReviewChecks.cs) spends breakfast food and still waits for adequate harvest output. |
| [`--seat-hobby`](../../Tests/SeatHobbyChecks.cs) | 728 debits a pantry meal. 734 checks that attendance alone falls short until recovery. Both repeat a saved invitation scenario and reject duplicate credit. |

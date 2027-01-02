# 0.18.20 Windows compatibility

The [official launcher](../../Play%20SOVEREIGN.cmd) opens `.tools/seat-01820-final` with the standard Windows campaign library and save format 31. The previous releases and development profiles remain in their own installation folders. See [Open a checkpoint](Playing.md#open-a-checkpoint) for continuing a preview campaign and [Shared designs](../NationPresets.md#shared-designs-on-windows) for personal nations.

The [0.18.20 release](Testing.md#01820-windows-release) calculates delivery limits from the active recipe and known orders. Continuing a campaign keeps stored goods, stock settings, manual routes and cargo already in transit. A worker whose automatic destination can no longer take a load seeks another store. Existing stock may exceed the new intake limit until it is used or moved. The [0.18.19 launcher](../../Play%20SOVEREIGN%200.18.19.cmd) remains available.

The [0.18.19 release](Testing.md#01819-windows-release) reads existing orders and cargo without conversion. Workers check the new spacing on their next step. Arrival times can change in a crowded street. The [0.18.18 launcher](../../Play%20SOVEREIGN%200.18.18.cmd) remains available.

The [0.18.18 release](Testing.md#01818-windows-release) draws uniforms using the soldier's role, equipment and nation. It adds no saved fields. Continue a 0.18.17 campaign from the same library. Campaigns without Ages use medieval dress. The [0.18.17 launcher](../../Play%20SOVEREIGN%200.18.17.cmd) remains available.

The [0.18.17 release](Testing.md#01817-windows-release) keeps the inventory mode of each campaign. Older saves open with Normal priority and no redistribution orders. Each campaign saves its own filters, limits, dedicated posts and active trips. Keep an earlier checkpoint if you plan to go back to a version without storage rules.

The [0.18.16 release](Testing.md#01816-windows-release) reads older sound settings and keeps their volume levels. Forest lo-fi plays until you save a different selection. The playlist lives in the sound settings and applies to all campaigns. If none of the saved tracks are available, the player falls back to Forest lo-fi.

The [0.18.15 release](Testing.md#01815-windows-release) updates lighting and music for new and existing campaigns. Your saved music level still applies. The playlist starts a fresh shuffle when the game launches.

The [0.18.14 release](Testing.md#01814-windows-release) updates the built-in catalogue. Existing campaigns, saved personal presets and remembered setup choices retain their original traits. To apply the new choices to a remembered lineup, [load the built-in preset](Playing.md#built-in-nation-traits) in the desired slot before starting.

The [0.18.13 release](Testing.md#01813-windows-release) preserves the hills, resources and movement limits of existing campaigns. Tree Farms and finite timber work on those maps too. Keep a separate save from before the update if you plan to use the [0.18.12 launcher](../../Play%20SOVEREIGN%200.18.12.cmd). That build predates Tree Farms and the new terrain rules.

The [0.18.12 release](Testing.md#01812-windows-release) uses the existing campaign and nation libraries. Older imported flags use the flag accent as their background. The new background colour and worker rally settings are optional. Scout provisions use the existing ration balance. Keep an earlier save slot when switching back to an older build.

The [0.18.11 release](Testing.md#01811-windows-release) keeps one new campaign setup in `user://nation-presets.setup.json` in the current profile. The first time you open the designer it uses defaults. Starting a game with **Remember setup** enabled saves a copy of the chosen settings and nation designs. Loading a save leaves that copy alone. An unreadable setup falls back to defaults.

Continue a 0.18.11 campaign from the same library. Pins use the existing list of favourite buildings in that campaign. The [0.18.11 launcher](../../Play%20SOVEREIGN%200.18.11.cmd) still opens the previous installation.

The [0.18.8 release](Testing.md#0188-windows-release) changes the appearance of [buildings and terrain](Playing.md#buildings-and-terrain). You can continue a 0.18.7 campaign with the same shared nation designs and graphics settings. The [0.18.7 launcher](../../Play%20SOVEREIGN%200.18.7.cmd) still opens the previous installation.

The [0.18.7 release](Testing.md#0187-windows-release) changes [map loading](Playing.md#preparing-the-map) and the timing of autosave previews. Your existing 0.18.6 campaigns and shared nation designs remain available. The [0.18.6 launcher](../../Play%20SOVEREIGN%200.18.6.cmd) still opens the previous installation.

The [0.18.6 release](Testing.md#0186-windows-release) updates [citizens and soldiers](Playing.md#citizens-and-soldiers). Existing 0.18.5 campaigns open in the regular library. The [0.18.5 launcher](../../Play%20SOVEREIGN%200.18.5.cmd) remains available if you retain that installation.

The [0.18.5 release](Testing.md#0185-windows-release) changes rendering. It keeps the simulation and save format from 0.18.4. The [0.18.4 launcher](../../Play%20SOVEREIGN%200.18.4.cmd) remains available in installations that retain that version.

## 0.18.4 Windows compatibility

The [0.18.4 release](Testing.md#0184-windows-release) changes music and rendering. The simulation and save format are unchanged from 0.18.3. A checkpoint opened from another profile creates a separate campaign.

## 0.18.3 Windows compatibility

The [0.18.3 release checks](Testing.md#0183-windows-release) cover 39 generated worlds from 0.18.2, paid orders and shared nations. Indoor jobs use the existing workplace and activity records. Age research uses the existing research queue and saved plan. Keep a backup when updating an older save.

## 0.18.2 Windows compatibility

The [0.18.2 release checks](Testing.md#0182-windows-release) cover 0.18.1 campaign upgrades, paid orders and the shared nation library. Keep a backup before saving an older campaign in 0.18.2.

## 0.18.1 Windows compatibility

The [release tests](Testing.md#0181-windows-release) covered 39 worlds from 0.18.0 and 32 worlds from 0.15.6. All four paid orders tested from 0.18.0 survived the upgrade and another save.

Back up older campaigns before continuing them in 0.18.1. Opening a copied checkpoint creates a separate paused campaign. Older executables can lose newer fields or reject an upgraded save.

## 0.17.23 development compatibility

Run [Play SOVEREIGN 0.17.23 Dev.cmd](../../Play%20SOVEREIGN%200.17.23%20Dev.cmd) to open the preview. Its installation is `.tools/seat-01723-dev`. The launcher keeps campaigns and preferences under `%LOCALAPPDATA%\SOVEREIGN\SeatOfPower-01723` and uses the [shared nation library](../NationPresets.md). Existing installations, launchers and campaigns stay in place. Keep original saves when importing copies.

The save format remains 31. Food deliveries use existing local stock, and maritime orders use the current port and vessel records. The decision requirements display and frame timing changes do not create any new save fields.

* From 0.17.22, 39 generated worlds with all 765 governments and 1,530 distinct traits advanced one day and reloaded. All 26,775 named adjustments matched. Orders for #191–194 retained their stock and commitments through the next dawn and another save.
* From 0.15.6, 32 generated worlds with 144 governments and 584 distinct traits covered 576 countries. Four of 20,160 adjustments differed. All four reproduced the previously recorded +0.02 trade change for Esport Organization.
* The disposable nation library passed flag, conflict, edit, deletion, isolation and damaged-file checks. These tests used generated data only.

## 0.17.22 development compatibility

The normal launcher, shortcut and prior Windows exports retain their original targets. The preview launcher points to .tools/seat-01722-dev. It sets APPDATA within the launched process to %LOCALAPPDATA%\SOVEREIGN\SeatOfPower-01722. Run the launcher to keep profiles separate. Starting the executable directly bypasses that setting. Keep an original copy of a legacy save outside the development profile.

0.17.22 retains format 31. Optional treasury settings, a cumulative collection receipt and each household member’s current contribution default to off, absent and zero respectively. The federation remembers a provincial consultation in its existing institutional accounts. Earlier readers may discard these fields. Keep the original save and upgrade a copy.

The 0.17.21 import check reached the following day and reloaded all 39 generated worlds. All 765 governments, 1,530 distinct traits and 26,775 named adjustments matched. Four paid business orders for #191–194 kept their material commitments through dawn and a new save. The separate shared-nation check exercised flags, conflicting names, edits, deletions, isolation and damaged files.

The 0.15.6 check covered 32 generated worlds, 144 governments, 576 countries and 584 traits. Four of 20,160 named adjustments differed. All four were the known Esport Organization trade change of +0.02. None of the checks opened a player campaign.

0.17.21 retains format 31. Battle presentation timing lives only in the running window. The compatibility test loaded 0.17.20 worlds and continued the simulation in 0.17.21.

0.17.20 keeps format 31. Family grants, recovery shifts and the Survivor's public accounting use the existing decision records and national accounts. The new launcher leaves older campaign folders in place.

0.17.19 keeps format 31. Personal orders use existing campaign records for construction crews, research, cabinet appointments, work assignments and laws. Unconfirmed proposals are discarded on reload. Harvest evidence for the current daily review and chapters presented to the public use the existing government accounts. Older saves start those counts at zero. Use a copy for upgrades. Older versions may discard fields or interpret site staffing differently.

0.17.17 keeps format 31. The temporary wage rate uses the existing tax record. A clerk's guard delivery is settled inside the daily meal calculation. There is no new task or debt to migrate.

0.17.16 keeps save format 31. The Dairy Cooperative records pasture batches in the existing office register. Older records start with zero pasture batches. A new count larger than all butter batches fails validation. Butter awaiting transport uses the same saved product list and stock total as the herd's milk. A new booking can select another store. A round already in progress retains its destination.

0.17.15 keeps save format 31. A leadership term starts its three coalition counters at zero when they are absent. Earlier decisions are not assigned to the current leader. Cart ownership and booking counts use the Dairy Cooperative’s existing office register. Only a cart built under the new rule qualifies for free rebooking. A builder’s current pickup keeps the existing saved route format.

### Verifying imported bonuses

The [migration tool](../../Tests/Measure-SeatMigration.ps1) generates worlds using the source assembly, writes them through a pipe to the target and compares nation profiles, government and trait identifiers, policy names and named modifiers. The target advances the clock and verifies active modifier values again after reloading. A modifier mismatch between releases appears in the report. A change across a reload within the target fails the test.

* In 32 generated 0.15.6 worlds, 576 countries covered all 144 original governments and all 584 trait identifiers. Of 20,160 modifier comparisons, 20,156 matched within the 0.00001 comparison tolerance. All four differences were the Esport Organization’s Trade adjustment, including a repeated trait pair. Its competition rules start with 40 fans and add 0.002 per fan above 30, a gain of 0.02. See [CompetitionEffects](../../Core/SeatCompetition.cs). No modifier drifted on reload.
* In 39 generated 0.17.14 worlds, all 765 governments, 1,530 selected traits and 26,775 modifiers matched. Four separate paid orders for #191–194 survived the next day, with their stock and a new save.
* The six longer runs sampled 20 offices per build. Each source ran for 24 days before import. The target ran for 24 more days with a reload every six days. All 4,200 comparisons matched at import and all 24 reloads retained active values. The tests use generated fixtures. Keep private campaign archives separate.

| Source version | Selected countries | Distinct traits in sample | Nonzero modifiers at import |
| --- | ---: | ---: | ---: |
| 0.15.6 | 20 | 40 | 153 |
| 0.16.0 | 20 | 18 | 139 |
| 0.16.9 | 20 | 40 | 165 |
| 0.17.0 | 20 | 40 | 165 |
| 0.17.4 | 20 | 40 | 165 |
| 0.17.14 | 20 | 40 | 180 |

### Previous save changes

0.17.14 keeps schema 31. The optional Outcomes record belongs to one leadership term. A term imported without it starts counting on the first new report or decision. Completed terms without reports stay blank. The game records survey days, the fitted pasture and the last produce buyer in the existing office state.

0.17.13 uses schema 31. The income warning reads the last closed accounts. Household pickup, camp dispatch and dairy capture use the existing stores, residents, fitted stalls and wildlife. There are no new save fields.

0.17.12 retains schema 31. Older telecommunications subscriptions continue as mobile lines. New household subscriptions record the home alongside the customer and remaining days. A household cannot also receive the portable relay. The three-day service record persists between reviews. Homes can disappear during a campaign, so the next service review checks current coverage.

The [upgrade trials](Testing.md#01711-campaign-results) used generated saves from 0.15.6 and 0.17.10. Four paid contracts and personal nation library behaviour were checked separately. An old executable may ignore new office data even when the schema number is unchanged. Import only a copy.

0.17.10 also uses schema 31. A government with no hearing keeps the old representation. New cases preserve the original goal, date, witness, cost, officeholder, linked exchange and results. Loading checks participant bounds and ensures the tally fits the days already reviewed. New trait recommendations apply when generating or editing designs. A reload preserves chosen traits.

The [Timeless opening reserve](FiscalAI.md) uses the saved founding date. Upgrading a campaign does not restart the two years. Older profiles use the fixed treasury reserve and start without payroll notes. Borrowing is off for players. Save checks validate each creditor, outstanding principal, issue and repayment totals, latest payment amounts and the review date. Keep the original save when upgrading. An earlier executable cannot honour new claims.

0.17.7 retains schema 31. Older nations begin with no current programme, no cooldown, delegation off for player countries and no charter exchange. New exchange records agree on participants, dates, charter numbers and deliveries. New programmes validate the pair or law, goal, bonus and time since the last review. The new diplomatic visit follows the thirteen existing values. Keep a separate copy of each older campaign. Earlier builds cannot preserve the new commitments.

0.17.6 keeps schema 31. Older business ledgers have no temporary tax rate. A previous market expedition keeps its venue and previously booked dairy rounds have no priority pasture. Missing stand permits, repair fees and completed stand records start at zero. The launcher passes the original application folder to the [shared nation library](../NationPresets.md).

0.17.5 keeps schema 31. The new visit kinds follow the previous ten entries in their original order. Old foreign offices can have no marriage register or asylum grant. Two reciprocal household entries are required for each international marriage. Older software boards start with no peer shift or waiting time. Existing branch profit history survives. The new distributed-gold counter starts at zero for an older branch. Use a copy for upgrades and keep new campaigns on the new executable.

Since 0.17.4, **Saved nations** uses a [shared Windows library](../NationPresets.md) across linked profiles. Only nation designs and their embedded flags migrate. Original files are read in place and remain usable in earlier versions. The shared file tracks imported designs so unchanged older copies stay deleted after a removal. The launcher captures the original Windows application data path before redirecting campaign storage. Schema 31 remains in use.

The 0.17.3 preview retains format 31. Unsold clothes keep their pattern and price. The new receipts and hand-loom accounts start from recorded activity. No collection is packed by default. Existing expeditions continue under the original commercial proof. An inland expedition stores the market and the first customer so a reload cannot substitute a second purchase by that customer. Keep a separate original when upgrading. Earlier builds cannot be relied upon to interpret the new contracts.

[Upgrade tests](Testing.md#0173-campaign-results) loaded twelve freshly generated campaigns from 0.17.0, 0.17.1 and 0.17.2 with paid business still open. They checked order state, funds and stock, advanced the simulation and tested the next save. They did not use a player profile or an archive of older long campaigns.

The 0.17.2 preview still uses save schema 31. Earlier vehicle orders keep the same generation, customer, inventory and deadline. With no market recorded they follow the existing road or army rules. The market ID and consecutive trials travel with a new circuit. A missing building can make a valid trial fail. Inventory, trial and settlement checks reject impossible combinations before play. Earlier Dairy Cooperative games have no milking stalls until purchased. A local workforce can now reassign an idle automatic builder when a home lacks timber. This can change later outcomes in a resumed AI country.

In 0.17.1 the save schema remains 31. New Architects' Guild contracts store up to two construction receipts. A contract loaded without receipts retains its original net building count until it closes or the player changes its brief. The next award uses receipts. Demolition, capture or a damaged site can affect what the jury accepts. Changing government clears the commission. Invalid or duplicate identifiers are refused. Earlier terms keep their actual recorded commitments, including blank entries. New leaders sign the live office register on arrival.

The 0.16.0, 0.16.1, 0.16.2, 0.16.3, 0.16.4, 0.16.5, 0.16.6, 0.16.7, 0.16.8, 0.16.9 and 0.17.0 previews and save directories remain separate. Older nation profiles can omit the optional founding portrait and national story. A chosen portrait is a number from 1 to 256. A national story accepts up to 180 plain-text characters. New institutions reuse the version 31 account map. This build can introduce decisions and signature identifiers unknown to earlier builds. Keep original campaigns in their original profiles.

In 0.17.0 the save schema remains 31. Missing manual reservations leave all choices available. An old approved task can run once. Repeated approvals track remaining uses and the day of approval. A charter change clears its task list and private choices. Missing historical registers stay blank. A ruler already in office keeps the stored ceremony.

Mountain Hold preserves stored reserves and assignments. Older households start with Provisions first, no named relief and no compensated or unpaid shift markers. The next review checks eligibility and household overlaps. Ordnance contracts carry fractions of new production in thousandths. An earlier contract starts with no fractional remainder. An ongoing chronicle retains its remaining reviews. Older binaries may reject or discard these fields.

In 0.16.9, new decisions may carry a receipt inside the existing history limit. It identifies the acting office and records the posted charge and immediate changes. A missing receipt stays absent. Older terms do not acquire a new accession record when loaded. New terms for 056–120 capture the commitments then outstanding. A file without an evidence extension keeps its original hearing date. A new extension survives succession. An extension without a live appeal is invalid. See [verification](Testing.md#0169-campaign-results).

The 0.16.8 [district registers](Districts.md) use optional accounts. A Federal Republic grant keeps its fixed rate, a meeting stays in the capital and a pending referendum keeps its original question. No payments or people are invented during an upgrade. Older terms can omit the handover. New terms store eight interest counts by value. A negative count, inconsistent total or invalid coalition makes the handover invalid.

The current preview keeps schema 31. The optional government queue and royal register default to absent. Dynastic victory tracking is off in existing campaigns. The new national alert list is rebuilt from the loaded world and command preferences. No live orders or one-time approvals are invented when the fields are missing. Courts retain their pre-existing accounts. The [Crown migration notes](Crown.md) explain limits on reconstructing relatives. An older program can discard these additions when saving.

The 0.16.7 [court reviews](Mechanics.md#systems-added-in-0167) retain schema 31. They add entries to the existing government accounts. Older tenders have no escrow, bills have no amendments, decrees carry no invented labour detail, and ancient records receive no fabricated signatories. Existing honours remain. The public record, active council, individual household membership, supply and battle record determine what the new court can verify. A change of government settles outstanding deposits or unspent grants under the outgoing rules. Approvals are checked against current terms before execution. A choice with a changed title, price, terms or leader can require fresh approval.

In 0.16.6 a missing payday limit means no sales by the player. The computer may sell surplus in Ages 1–6 under the [new budget rules](Payroll.md), including on a loaded copy. The last sale is a receipt. Loading a campaign does not repeat it. Appointments and pending claims for [002](Elective.md) and [003](Duchy.md) use the existing account map. Institutional architecture is derived from the host, installed design and service record. Looking at another model does not upgrade the host.

The 0.16.5 preview adds optional diplomatic offices, coalition promises, constitutional records, report receipts, leadership challenges, terms of office, competition histories and standing orders. Older terms can lack their original accession details. The screen explains when the original information was never saved. No past appointments are reconstructed. New political changes keep a separate history of up to 24 transitions. Historical ministerial titles and household references remain in that record. Outstanding research and supply proposals close with the old government. Signed visits lose their fee and affect trust when a participating charter changes.

The 0.16.4 preview adds optional charter victories, a record of earned distinctions and a construction order with an approval tied to a term of office. Old worlds default to disabled charter victories and have no pending construction order. Existing One City residential tiers without a house reference count as historic. New tiers track the actual building. The conversion quote is validated against the building plan on load and rechecked against live stocks before use. The preview does not alter a campaign running in an earlier build.

Version 31 adds the active institution, mandate, ministry, agenda, polls, party and ledger data. Before schema 31 the existing profile migration still runs first. The loader retains the existing elected citizen, rebuilds the active national policy, samples the starting census and begins deliberations without retroactive charges or events. A legacy roster keeps its existing trait selections. Extra empty slots do not silently grant benefits. Existing schema numbers are accepted from 1 through 30, subject to the existing game’s validation. No backwards writer for 0.15.x is provided.

The Government button and the Home key open the dashboard. For a player who had already bound Home, the bindings migration tries unoccupied alternatives without changing the old commands. Battlefield Command keeps F10 for the lens. The optional settings for the fourteen political preferences are under Leadership. A missing value is neutral.

A voluntary change under Constitution previews exclusive traits lost, replacement options, cost and legitimacy. Existing laws, stock, leaders, citizens, structures and armies remain. Leaving Corporate Dictatorship closes an outstanding bid and releases the deposit. The original filing fee remains spent. Financial charters settle funded balances when closing, with a recorded default if a public bond is underfunded. A departing temporary militia keeps its service term. Forecast gold is returned, active personal attempts close and temporary travel assignments are released. The original institutions’ action-specific accounts close and are not restored by switching back. Existing institutional rooms can become dormant. Review coalition promises before changing government. The One City founding restriction continues after a charter change. The 765 transfer trials include physical construction, military orders, research, cabinet service and store balances. A separate branch transferred a real monarchy with a consort, heir and active statute. More combinations of simultaneous obligations remain to be exercised.

The full expansion is incomplete. A passing schema-30 sample, the founding matrix and targeted older fixtures do not verify every historical campaign, mod, third-party preset or future content extension. Report actual coverage separately in Progress.md.

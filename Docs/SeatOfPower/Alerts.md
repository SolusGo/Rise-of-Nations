# National alerts

For [Clothing Store](ClothingStore.md), **End of season** appears during the last two days if stock remains. **Collection launch** takes priority when a fresh pair is packed. The date is the last day to clear the old rack. The new pair opens the following morning.

For [Merchant Republic](MerchantRepublic.md), **Merchant expedition** shows the deadline. The inland reminder identifies the original market or **Hall stand** and remaining bundles. Return on a later day to sell to a different customer. On an external expedition, check the commercial shipment or crewed voyage instead.

For **445 Dairy Cooperative**, open **Cooperative milk round**. Check the pasture, crew and store until three milk arrive. After collection, check freshness and finish processing before the deadline.

For [Car Brand](CarBrand.md), open **Vehicle proving deadline** in the upper-left petitions list. The reminder shows which trial is due and whether you need to assemble stock. A market circuit shows the named market and consecutive shifts. Reopening the market resets neither the expiry date nor the material cost. The reminder closes when the order settles or expires.

For the [Architects' Guild](Architects.md), select **Architectural commission** to open the government desk. The date includes any consultation extension. A successful review or rejection clears the reminder. The [office registers](OfficeIndex.md) also provide review dates for 139 governments. A distant review appears in dispatches. The last two days appear under petitions, even if the daily order has been spent. The last order date precedes a dawn settlement by one day. Corporate integrations, publication contracts, tabletop turns and building blueprints can still receive orders on the named date. Settled business stops generating those reminders.

For governments 121–190, the upper-left reminders include unpaid hearths, honouring a territorial contract, an unresolved baronial moot, service deadlines and ordnance deliveries. Open the reminder to review the relevant government. A date marks the last day when you can still intervene before review. A blocked order can remain visible after today’s decision is spent. Use the register to see obligations passed to a new leader.

In a player campaign, look below the calendar at the upper left. Select **All** or press **Ctrl+Shift+J** to review the whole list. Rebind **National alerts** in the command shortcuts. **Ctrl+J** still opens idle units and dispatches. The alert strip stays out of spectator mode.

In Ages 1–6, **Wages at risk** appears under Decisions when cash falls below about one and a half times the last net payday, sales are off and national stocks exceed a protected floor. Click to review [payday sales](Payroll.md). Local access and delivery commitments can limit actual sales. **Unpaid wages or upkeep** takes priority after an actual shortfall. It opens the treasury even when the sales order is already active.

Pennants stay visible while the underlying condition is active. Each has its own symbol and caption. Hover over a pennant for up to three explanations, including exact dates. Click to review a single case or see the list for that category. The first button counts all items, including any categories that cannot fit. An urgent flag takes priority, then the nearest deadline. A number counts issues or available choices. Several projects can share a site or compete for the same stock.

| Pennant | What to look for | Where to respond |
| --- | --- | --- |
| Urgent | Siege, lost seat, critical damage, war, low meals or loyalty, unpaid wages, succession disputes, coup risk, institutional crisis and serious field reports | Evacuation, capital recovery, diplomacy, site inspector, government, town or dispatch screen |
| Petition | National petition, request for a food charter, strike, local grievance or possible joint relief request | Docket, town details or council vote. A petition with one day left is urgent |
| Decisions | Wages at risk, council vote, approaching term change, independence ballot, next [queued task](Tasks.md), research or supply proposal, or available institutional choices | Treasury, current motion, leadership, town, Automation or the government's own board |
| Diplomacy | Unanswered treaties, demands, mediation requests, invitations and uncast votes | Embassy or international assembly, respecting contact and membership rules |
| Buildings | Affordable upgrades, repairs, new designs, researched site orders, food annexes, scheduled conversions and suspended rooms | Filter by project type. **Institutions** opens the conversion schedule, new room options and current service issues |
| Orders | Warnings from the existing worker, production and army survey | Dispatch centre with location, selection and response tools |

A rival claim, electoral promise, guild contract, supply bill, joint advance or concession hearing stays visible even when routine suggestions are off. Each shows the last day to act. These deadlines can appear after the current day's decision has been used. The related general warning can stay active if the outcome leaves a crisis unresolved.

A flag alone never pauses play or submits an order. Reviewing a case uses the usual campaign panels. Close them to resume. Check the card for the last day to act. The national council can resolve a petition at its deadline, so respond in advance. A scheduled conversion accepts approval through its displayed date.

## Follow a payment warning

An unpaid payroll or upkeep warning opens **Treasury**. The last close shows military and civilian amounts separately. The treasury and staffing links do not automatically reassign workers or sell goods. Expand **Missed payments by name** for up to twenty of the largest shortfalls. Check market staffing and outside sales. If no market exists, the review explains the next building or research requirement. **Review spending** opens Automation. In an Ages campaign, **Town Hall orders** shows whether the hall can trade five wood for two gold. This is limited relief and still needs the research, supplies and staffed shift.

An incoming [state visit](ForeignOffice.md) opens the sender's embassy. Choose **State visits** to accept or decline. An operating national building can also offer a new [report](Reports.md). Each edition can be applied once.

## Find a bonus

Open **Buildings**, then **Site orders**. For example, after the Stone tools discovery, a Town Hall can use two wood and two stone to repair tools. A one-day shift grants +15% construction within 26 metres for eight days. Check the requirements and confirm the order in the site panel. In food campaigns, **Processing** and **Storage** open the indicated depot. **Institutions** shows shared and dedicated rooms. Their base specialist bonus is 1% and 3% respectively while operating.

The list checks ownership, completion, active works, research, local materials and the applicable project rules. A listed order may still need labour, power or a delivery to finish. Prices are quotes, with nothing reserved. A fresh eligibility check runs before navigation. A completed or unavailable action drops out at the next survey. The work is split over consecutive updates, so a large settlement can take longer to refresh.

## Follow a scheduled conversion

Open **Buildings → Institutions** and select **Institution** on the **Scheduled conversion** card. It identifies the host, the last day to approve and the current hold reason. The card becomes urgent when that date is today or tomorrow. A final check runs at the following dawn. Another eligible conversion may also appear in the same list. Commissioning it directly replaces the schedule.

To release a hold, check the site, meal coverage, missed pay and leadership first. **Government → Automation** controls the treasury reserve, fee limit and wartime hold. The decision interval applies only to the [government task queue and delegated decisions](Tasks.md). A queued decision, a conversion and approved research and supply proposals can all run on the same day. The pennant lists deadlines for proposals. Open **Automation → Research and supply** to see current staffing, resource and route checks. The alert list avoids repeating route searches between dispatch reviews.

Once the order is paid, track construction and assign builders in **Government → Projects → Institutional buildings**. Completed rooms that are out of service show their status under **Buildings**. Check staffing, repairs, occupation, upkeep and whether the original charter still governs. The scheduled order and suspended-room alerts remain visible with building suggestions turned off.

## Preferences and verification

In **All → Preferences**, switch off building suggestions or routine government suggestions independently. The latter leaves deadlines and explicitly queued decisions visible. Dispatches also use the existing worker, army, production, severity and mute settings. Critical damage remains visible even with ordinary building suggestions off. There is no new periodic sound, input capture, or permanent alert history in the save.

The simulation tests are `--seat-attention`, `--seat-coverage` and `--seat-projects`. The Windows smoke check covers the layout, shortcut, petition resolution, institution link, scheduling, approval, withdrawal, cancellation, site benefit and task controls. Headless layout checks cover control geometry. Display scaling, contrast in motion and visible frame times still need a graphical run.

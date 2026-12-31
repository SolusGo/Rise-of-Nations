# How to cover early wages

In 0.17.6 a computer-controlled business can temporarily raise its ordinary income tax when repeated payday sales leave too little cash. The treasury shows the temporary rate and the previous rate. Households keep less of their pay. The ceiling stays at 48 gold in daily payday sales. Player nations retain control of their tax rate, including when they delegate government decisions. See [AI budgets](FiscalAI.md#business-payroll-in-0176) for the exact conditions.

In Ages 1–6, open **Treasury → Payday sales**. With currency enabled, open **National economy → Treasury**. Choose **8**, **24** or **48 gold/day**. Select **Stop sales** to withdraw the order. A player begins with sales off. The computer uses a ceiling of 48. The daily treasury ledger shows the materials sold and the money included in outside sales.

Use **Wages at risk** under the upper-left Decisions pennant to inspect the budget before money runs out. An actual shortfall appears under Urgent. **Government → Decisions → Protect cash** filters the displayed fees using the greater of the existing reserve and last net payday. It keeps free choices. It does not authorise transactions, reserve money or include future costs. Use **Ready now** to hide choices with unmet requirements. The search also matches requirements and effects.

## Results for 0.16.8

The [computer budget rules](FiscalAI.md) look ahead four paydays when gathering early materials or planning the first staffed market after Age 6. Goods still need to reach a suitable store. Later towns earn receipts from a working merchant.

On the same 765 starts a year of simulation produced 178 missed paydays, down from 645. [The annual audit](Testing.md#ordinary-budgets-in-0168) includes 73 countries with shortfalls. Ages 1–5 accounted for 156 of the 178 days. There were 15 worse starts across all Ages. Check lumber and stone supply, time to first merchant and the cost of local transport in the 11 countries with new arrears.

In the six 004–017 campaigns the number of short days fell from 157 to 100, affecting 28 of the 84 starts. All six patrician contracts settled. Five of those countries earned an honour. Among the 13 countries tracked for four years the last shortfall fell on day 55. Four still lacked a staffed market at the end. The historical figures below describe earlier releases.

## What can be sold

A surviving, open capital Town Hall and at least one wage earner are required. A displaced government, occupation or suspended administration stops sales. The game checks the current workers, wage rates, army upkeep and wage tax before paying anyone. The cash target is 1½ estimated net payrolls plus the largest individual wage as a margin. The outside market ceiling still applies. An unused allowance expires. There is no sale when there is enough cash already.

The hall sells the larger surplus first. Keep at least 100 wood and 70 stone. A higher government material reserve applies to both. With local stores, only reachable supplies at the Town Hall, lumber camps, quarries and warehouses count. Uncollected construction claims are deducted. A warehouse on a carrier's route is excluded for the specified material. Existing sales, repairs, construction and research can consume their own materials independently. If goods are unavailable, the sale can fall short. A subsequent payday cannot retroactively erase losses.

| Best discovery held | Gold per wood | Gold per stone |
| --- | ---: | ---: |
| Local exchange | 0.40 | 0.50 |
| Barter | 0.48 | 0.60 |
| Market days | 0.64 | 0.80 |
| Weighed trade | 0.80 | 1.00 |
| Coinage | 0.90 | 1.10 |

The standing order sells to the same outside economy as merchants. The gold is a receipt for physical goods. No emergency currency is issued. The separate staffed firewood order still sells five wood for two gold. Research commercial ledgers and staff a Marketplace for income after Age 6. See [computer priorities](FiscalAI.md).

## What changed in the trials

The Crown on seed 12164 had only 5.28 gold at the end of day 9. It first underpaid on day 10. On day 288 there were 142 residents, no staffed market, 1.75 gold, 1,943 wood and 1,948 stone. The original run missed at least one payment on 279 days. Repeating the opening with the revised rules produced a staffed market on day 165. The Crown had 163 residents and active institutional rooms for 102 days by the end of the trial.

The matched tests use ordinary starting money, no traits, four computer governments, a Large map, diplomacy, living population, legacy and charter objectives. Each run reloads every 24 days. Here are the results for 288 days starting in Age 1. Each arrow runs from the initial measurement to 0.16.6.

| Seed | Government | Days with missed pay | First staffed market | Final Age | Final gold |
| ---: | ---: | ---: | ---: | ---: | ---: |
| 12164 | 001 | 279 → 0 | none → 165 | 5 → 10 | 1.75 → 2717.09 |
| 12164 | 121 | 197 → 0 | 205 → 169 | 8 → 9 | 2686.76 → 2216.16 |
| 12164 | 381 | 246 → 0 | 262 → 187 | 5 → 8 | 2409.50 → 2519.23 |
| 12164 | 736 | 228 → 0 | 232 → 162 | 7 → 10 | 2673.25 → 2806.22 |
| 12189 | 001 | 206 → 0 | 213 → 158 | 8 → 10 | 2618.44 → 2801.86 |
| 12189 | 121 | 274 → 0 | none → 207 | 4 → 8 | 0.00 → 2394.06 |
| 12189 | 381 | 208 → 0 | 224 → 177 | 7 → 7 | 2635.55 → 855.61 |
| 12189 | 736 | 181 → 0 | 190 → 160 | 9 → 9 | 2823.40 → 2860.70 |

In the smaller 48-day comparisons, the same four governments on both seeds started in each of Ages 4, 5 and 6. Age 4 recorded 277 → 23 shortfall days, Age 5 recorded 74 → 2 and Age 6 recorded 24 → 0. Five of eight Age 4 starts had staffed markets on day 48 or earlier, compared with six initially. All Age 5 and 6 starts reached one. The delayed Age 4 cases warrant follow-up.

Across all 3,456 nation-days, the opening run had 2,194 days with a missed payment and seven days below 98% meal coverage. The first revision, with fixed exchange prices and developing AI changes, still had 748 missed-pay days. The final sample had 25 missed-pay days and no observed meal shortages. Summing rounded trial totals gives 61,772.37 gold unpaid initially and 133.80 after revision. Multiple changes went into the final run. These comparisons do not isolate the effect of each feature.

## Recovery after the first year

The [0.16.7 follow-up](Testing.md#four-years-of-wages) tracks thirteen governments. On seed 16620, four countries that previously made every first-year payment fell short. The latest missed payment among those four was on day 67. On seed 16628, Patrician Oligarchy missed a payment on day 12, staffed its first market on day 13 and then paid in full through day 96.

In 0.16.6, the three Age 4 governments with at least six missed paydays out of 24 were followed in the same 20-country worlds. The repeat matched their original missed days and empty treasuries at day 24, then continued to day 96 with a reload every twelve days.

| Government | Seed | Days short | Last miss | First staffed market | Days selling surplus | Total unpaid gold | Ending gold | Ending population |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 101 Council of Clans | 16604 | 12 | 31 | 59 | 43 | 118.89 | 271.63 | 74 |
| 416 Comedy Club | 16620 | 8 | 26 | 45 | 31 | 54.17 | 291.03 | 59 |
| 570 Garden City | 16604 | 16 | 38 | 52 | 27 | 186.79 | 288.97 | 62 |

Every shortfall coincided with both national stocks at or below the protected floor at the end of the day. Other actions can still spend materials after a sale. This observation is consistent with a supply shortage but does not identify which transaction was decisive. None of the three fell below 98% meal coverage. All three resumed paying before their first market opened. The recovery records later payment in full, without back pay.

## Reproducing the checks

Use [the isolated test runner](Testing.md) with `--seat-payroll` for the matched trials, `--seat-audit` for the four-trait roster survey and `--seat-recovery` for the worst early starts. Keep the [individual campaign records](CampaignAudit.csv) separate from these four-government worlds. The 24-day audit rotates the starting Age, uses a Huge map and adds seasons, food and different neighbours.

`--seat-payroll-rules` verifies the player controls, missing worker, pause, destroyed or lost capital, reserve protection, freight stops, construction claims, discovery prices, standard and monetary accounts, local and national stores, save validation, and prevention of a second sale. It uses an actual three-person gather order and an empty treasury for the first daily close. Each configuration sold 4.46 gold of goods and paid the crew. A player leaving all five residents idle received no payment. Targeted controls and AI tests do not establish long-term manually played balance.

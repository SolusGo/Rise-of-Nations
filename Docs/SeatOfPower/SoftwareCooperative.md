# 195 Software Cooperative

**Administrative programme registry** · Lead Developer · Popular vote · *Review of the common code*

> Each contributor shall see which changes were tested together.

Early administrations use templates and written procedures. Later ones can run the same departments on digital tools. You choose which services the government depends on and take public responsibility for keeping them running. A change during a service guarantee can cost trust even if the replacement works.

## From one service to three

Start with 195 in **Browse & compare**. Open **Government → Unique mechanic**. Check the installed services against the active ones in the office register. An installation adds two credits and first operates at the next daily review. Removal stops that benefit immediately. Maintenance credits are separate from public gold. The account holds at most twenty.

| Day | Decision after the daily review | Gold | Expected result |
| --- | --- | ---: | --- |
| 1 | Install Freight | 4 | Two maintenance credits. At the next review, freight gains 10% and one credit remains |
| 2 | Fund support shifts | 5 | More credits for daily service. Keep the suite unchanged for now |
| 3 | Guarantee the installed suite | 2 | The register records Freight as the exact service promised for three reviews |
| 4–5 | Leave the programmes alone | 0 | Check the remaining guarantee time. Uninstalling Freight or adding a second service breaks it |
| 6 | After the service audit, build a compatibility bridge | 4 | The successful audit restores six credits up to the cap and gives 6% research for a limited period |
| 7 | Install Research | 4 | Research gains 8% when active |
| 8 | Install Construction | 4 | Two services are still active. Three will operate at the next review |
| 9 | Check the register and medal | 0 | **Compatible by design** requires all three services active and eight total days of uptime. Construction gives 10% |

This sequence costs 23 public gold before ordinary wages and expenses. In six three-country trials on seed 42, a human-controlled country started with 100 gold and no national traits. All six earned the medal on day nine. Timing refers to the government review. The date can advance before its decisions have settled. Without support, or with a different set of national traits, check the posted costs before placing an order.

## Maintain the suite

Each active programme normally requires one credit per daily review. If Freight and Construction are both installed when compatibility expires, they conflict. The entire suite goes offline and the bill rises by two credits. A low balance can also interrupt service. A successful guarantee needs the same active services at each of three reviews. Reserve three credits per installed service and leave additional time on the bridge. An outage or change during the guarantee adds four risk.

| Ages | Support credits purchased | Bridge duration | Audit reward duration | Credits on day 9 |
| --- | ---: | ---: | ---: | ---: |
| 1–4 | 8 | 6 | 4 | 9 |
| 5–8 | 10 | 7 | 5 | 11 |
| 9–10 or Timeless | 12 | 8 | 6 | 13 |
| 11–13 | 14 | 9 | 7 | 15 |
| 14–16 | 16 | 10 | 8 | 17 |

With a programme installed, choose **Peer repair shift** to spend four nearby wood in place of a cash payment. Two willing residents near the capital must be available. Their names appear in the register. The shift adds six credits plus the development bonus, capped at twenty, and clears three risk. It takes three reviews before another shift is available. You still need a bridge to run Freight and Construction together.

The delegate prefers a peer shift during a funding emergency if enough wood remains for a house and at least 99% of meals are covered. The delegate prioritises support when credits are low or risk is high. It can remove Construction in a conflict, restore compatibility and guarantee a funded suite. A player can keep just one inexpensive service running during a cash shortage. Open **National history** to compare the promise with its settlement. Review the remaining credits and compatibility cover after a leadership change.

## Evidence and limits

The [preview trial](../../Tests/Measure-SeatSoftware.ps1) compares the original campaign with a mid-guarantee reload. Another branch removes the promised service and must lose the guarantee. The successful branch saves again while Construction is waiting and after the award. The separate `--seat-enterprise` cases cover conflict, recovery and adding a service during a guarantee. See [verification](Testing.md#software-cooperative).

The [register](CompanyRegisters.md#195-software-cooperative) lists the eight exclusive traits and the opening advice. In the [delegated survey](CampaignSurvey.csv) five of six first-year starts earned an honour. Three starts missed ten paydays in total. In 0.17.5 the crisis on 17201 cleared at least once by day 24. Peer repairs were also used in all [three twelve-year trials](Testing.md#0175-campaign-results). The manual route demonstrates an attainable award. Long-term spending, automatic recovery and graphical acceptance remain open.

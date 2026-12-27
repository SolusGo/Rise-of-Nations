# The vote at Briar Crossing

Eighty people live in a town that shares one farm with the capital. When the petition arrives, paying relief in the capital alone leaves the town waiting. You can address both petitions, or let the vote go ahead and see how the new government feeds its people.

Open **Frontier scenario**, turn on **Lead Briar Reach instead** and leave **All-AI spectator** off. Choose **Open with an iron offer** or **Let the dispute develop**. Ironwood Works and Gullhaven handle the mine dispute themselves. The campaign selects a suitable map from a fixed list. All six recorded branches selected seed 2412 on 0.11.274.

## Play the decision

Pause when the movement forms on day 28 (year 2, day 4). Open **Towns → Details** for the capital, Briar Reach, and **Fund relief**. Then open Briar Crossing. The recorded branches used these orders at the start of the day.

| Aim | Day 28 in Briar Crossing | Later decision |
| --- | --- | --- |
| Keep the town | Fund relief and use **Order farm and crew** twice. | The petition was settled that day. With the iron offer, all meals were served by day 36. |
| Prepare for independence | Order one farm. | Order a second after the drought warning on day 31. Recognise the vote on day 36. |
| Try independence with one new farm | Order one farm. | Recognise on day 36. Check the embassy the following day. |

![The referendum shows both projected populations, empty stores and the two decisions](Briar-vote.png)

*Windows capture at 1280×720 from the one-farm dispute branch. The game reached this referendum by playing the recorded orders. Eighty people would form the new state and ten would remain. Both sides have farmland and empty stores.*

The panel counts recruits with their barracks and people aboard ships with their home port. The transfer divides pooled reserves by population. In local inventory games, goods at each depot stay with that depot. A completed field provides an opportunity to harvest. Its crops still have to be gathered.

## Who pays for the shortage?

In the negotiated opening, Gullhaven held 27 iron on day 24 at a recorded price of 7 gold for 3 iron. With a dispute, it held no iron and had no transaction price. Two wars broke out in each dispute branch. No war broke out in the three trade branches. All six reached the end of day 48 without a death.

On day 37 in the one-farm branch, the new government asked Briar Reach to sell it grain. Check **Our food reserve** in the embassy. The figures below cover the following twelve days.

| Opening and reply | From Briar Reach | From other suppliers | Total food delivered |
| --- | ---: | ---: | ---: |
| Iron offer, accepted | 30 | 330 | 360 |
| Iron offer, declined | 0 | 360 | 360 |
| Dispute, accepted | 0 | 360 | 360 |
| Dispute, declined | 0 | 360 | 360 |

Briar Reach began below the dispatch threshold in both openings. With the iron offer, it delivered 30 food by day 41. In the dispute it never held enough to release a shipment during the agreement. Other sellers covered the difference. In the negotiated one-farm campaign the town went from five employed residents on day 28 to 44 on day 48. These are outcomes for the recorded orders. Different timing or another map can change them.

## Reproduce the comparisons

Run these commands in PowerShell from the repository root. The first check writes the daily ledger, order history, saves and four separate grain replies under a new folder. The second uses a separate, prepared drought to exercise AI recognition, reunification and resistance. It starts with a prior food charter and deliberately depleted reserves.

```powershell
$run = Join-Path '.tools' ('briar-' + [guid]::NewGuid().ToString('N'))
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --frontier-replay $run
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --political-transition
```

For the five-worker campaign, see [Tess Moor and the founding of Mossfield](README.md).

# The 1,000-year campaign

Seed **2412** reached day **24,001** at tick **2,688,000**. All 20 nations were sovereign with 6,490 people between them. Each began with five citizens. The first day of year 1,001 is the point at which 1,000 years have elapsed. Each year is 24 days and each day is 112 ticks.

[Five-year checkpoints](checkpoints.tsv) cover the continuation from year 600. There are 81 rows including the starting state. Consecutive files accounted for every one of the next 9,600 days. Each interval was 13,440 ticks. This is a multi-version campaign. The year-600 save continued through years 650 and 700 before the 0.11.87 runner completed the final 300 years.

![The day 24,001 historical atlas in the Windows build](atlas.png)

The atlas reports both the historical census of 6,490 living people and 6,460 names on 54 settlement rolls. Settlement records and the living census are separate measurements. Only an unrestricted observer can see the full census. The game recorded 2,401 border maps and verified seeks at days 1, 12,001 and 24,001.

## What changed

| Measure | Year 600 | Year 1,000 |
| --- | ---: | ---: |
| Residents | 6,503 | 6,490 |
| Smallest national population | 253 | 252 |
| Treasury gold, all nations | 37,162,854 | 61,511,283 |
| History events | 451,941 | 787,979 |
| Retained biographies | 56,525 | 97,336 |
| Atlas frames | 1,441 | 2,401 |
| Compressed bytes | 33,134,593 | 56,617,104 |
| Time resolution, seconds | 0.015625 | 0.03125 |

- From year 600 onward there were 40,798 births, 40,811 deaths attributed to old age, 16,529 office events and 8,320 diplomatic events. The population change reconciles exactly. The smallest nation seen at a checkpoint had 246 residents.
- Daily meal coverage across active nations never fell below 100% during those 400 years. No audit flagged a carrier with the same continuous load within four metres of its previous position and no intervening rest. This screen can miss shorter obstructions.
- There were 57,562 failed route requests across the three legs. The largest planning queue reached 1,951 requests, and the oldest request reached 99 ticks. All three legs finished with empty queues. The final archive retained 2,147,378,070 available identifiers.
- The final leg ran 806,400 ticks in 5,239 seconds with other workloads running. The runner retained 81,280 timing samples. Their median was 4.115 ms and p95 was 14.538 ms. Working sets at the 60 audited saves ranged from 509 to 949 MiB. Early rows use the previous archive writer. Memory between audits may be higher.

## What still needs work

This world used Huge Classic Island, Sandbox, diplomacy and national inventories. The optional local-store, monetary, reconnaissance, living-population and weather systems were off. All seven recorded wars had ended by day 94. Only eleven structures were completed during the last 400 years. Even with turnover and diplomacy, this seed provides strong evidence of late-game stagnation. The growing treasuries also warrant investigation. This run predates the fractional treasury fix. It cannot establish retail price stability or the behaviour of every government and map.

## Reading the data

The first row is a baseline. Population, treasury, archive sizes, memory, available IDs and queued replans are point samples. Births, deaths, office changes, war and battle events, lowest meal coverage and nearby loads refer to the preceding five years. Treasury totals use rounded national balances. `ProcessMiB` and `ManagedMiB` are samples from the headless runner. The checkpoint reports and full game saves remain local.

To start a fresh trial from the repository root with .NET 8, run the following command. Later game versions can produce different decisions. Allow sufficient time and disk space.

```powershell
dotnet run --project Tests/SimulationChecks.csproj -c Release -- --campaign --seed 2412 --size Huge --nations 20 --all-ai --diplomacy --until-day 24001 --checkpoint .tools/endurance/checks --checkpoint-every 120 --checkpoint-slots 3 --compress-checkpoints --audit-checkpoints --output .tools/endurance/years.json
```

To view a saved checkpoint, use **Load campaign → Open checkpoint** and select the corresponding compressed slot in the run directory. To check a continuation against daily reloads, see [the current status](../../IMPLEMENTATION_STATUS.md).

# Dynastic victories

Turn on **Dynastic victories** in the campaign designer to enable three additional government goals for every nation. The setting defaults to off, including campaigns saved before the option existed. Progress appears in **Government → Unique mechanic** when the current charter supports a track. A completed award remains visible after a charter change.

Each court needs three different recognised rulers, 36 days in good standing, and ten consecutive qualifying days under the final sovereign. Each recognised ruler must serve at least eight qualifying days and meet that court's individual requirement. An incumbent cannot be counted twice in a register of three by winning another ballot.

| Government | Individual requirement | National objective |
|---|---|---|
| 001 Crowned Monarchy | Maintain a working estate through certification. Each new sovereign must descend from the previous holder. | Sustain three generations, establish a marriage in that line, and retain two working estates. |
| 002 Elective Kingdom | Secure three settled electors and ratify a diet under that ruler. | Ratify five mandates and keep at least eight promises. Resolve the last outstanding promise. |
| 009 Imperial Dynasty | Record the reign with evidence of a domestic building, technology, monument or settlement. An accession-only entry may be annotated later. | Verify works in three reigns after at least two successions. |

## Standing and continuity

Keep the government seat, a serving adult ruler, trust of at least 50, authority of at least 55 and approval of at least 40%. A failed check pauses the day count and resets the final streak. Resolving the problem allows the next review to qualify. A temporary regent cannot qualify or take the ward's place in the succession line.

A Crowned Monarchy must address royal mourning, settle disputed deeds and claims, and maintain 50 noble loyalty. A break in descent or a transfer from an uncertified predecessor resets the current line's register, marriage credit and accumulated days. The next eligible sovereign can found a new line. The Elective Kingdom must make good a default and wait until the following day. Imperial archivists must withdraw disputed embellishments before the next qualifying day. The annals check the latest 96 campaign history events for eligible work in the current reign. A new recorded work can replace an opportunity missed outside this window.

The campaign's existing succession law controls every change of ruler. A mandate of the Elective Kingdom secures the sitting monarch's diet. Its parliamentary ballot still determines the next monarch. The computer and player use the same daily review, goals and eligibility tests.

The royal panel shows current standing, the latest interruption and up to three preceding term reports. Each report records qualifying and missed days, certification, and the reason for any restart. Time without a sovereign or under a regent interrupts a streak without charging the former ruler a missed day. Up to eight reports remain in the save. Older saves collect reports from the next review.

Delegated electors reserve the cost of a promised office before recommending it. A district hearing can supply the final vote or keep negotiations open during a shortage. The court ratifies settled votes promptly, spacing its target of five mandates across three rulers. Once the current obligation is met it can wait, unless low authority or trust requires renewed support.

An imperial archivist can deposit one qualifying work during the daily review. Discovery still checks the latest 96 events and stops at accession. Once deposited, the dated evidence remains available for the rest of the reign, even if the court needs time to save the fee. Succession requires fresh evidence.

## Persistence and continued play

The daily review records at most one day for a nation. A charter change closes unfinished progress. The save stores the current attempt, up to three recognised rulers and at most one dated victory per participating charter. A completed victory is announced, entered in the government minutes and attached to the sovereign in campaign history. Play proceeds immediately. The selected campaign victory, its ordinary progress and its result remain independent.

New awards carry the actual qualifying days, final reign total and uninterrupted streak. Earlier awards without stored durations retain their original date and names. The court does not reconstruct missing historical counts.

## Checks

Run `--seat-legacy` to invoke `SeatLegacyChecks.Run`. The cases include disabled saves, a founding marriage, two ordinary hereditary transfers, a regency, a broken line, interrupted stability, an identical continuation after reloading, a repeated incumbent, three full objectives, a charter change, government-controlled economic decisions and continued play.

The scenarios use controlled ages, relatives, parliamentary eligibility and succession timing to exercise the register in a short campaign. The automated case lets the regular delegate choose its own decisions between the two controlled leadership changes. It checks eligibility under computer control. It does not measure the frequency of dynastic victories in unassisted long campaigns.

`Simulation.LegacyDiagnostic(nation)` reports standing, goals and the most recent transfer for long campaign checks. The controlled cases also follow an interruption over a reload, check the end of delegated spending and verify that archived evidence survives a busy news period without crossing an accession.

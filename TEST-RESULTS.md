# ORBIT solo SPT 5 test report

The [navigation comparison](NAVIGATION-COMPARISON.md) tests the author's map bundles, replacement ownership and physical movement separately. The [Customs follow-up](https://github.com/nanomoeamezao/PathingFixes-SPT5/blob/main/CUSTOMS-48982.md) records the converted mesh trials with ORBIT, SAIN and Gravity. The earlier survey manifests below contained the Waypoints DLL without the map bundles.

OpenAI Codex ran these tests on 25–26 December 2026 against SPT 5.0.0 and EFT 48982. The candidate is ORBIT 1.0.1-test.1 with the matching Pathing Fixes test build, [SAIN 4.5.1 cf0a332b](https://github.com/nanomoeamezao/SAIN/tree/cf0a332b121913be3242356a00eebcac118ece91), BigBrain 2.0.0 and Waypoints 1.9.0. See the [fork writeup](ORBIT-FORK.md) for the implementation and [setup guide](SPT5-TEST.md) for installation and rollback.

## Verdict

The solo test build demonstrated combat handoff, return to objectives and one controlled bot extraction. It remains experimental. The navigation survey found no change in matched raw path results, and none of the seven priority exits qualified for a new mesh connection. The gameplay extraction limit stays at 30 m.

| Question | Evidence | Conclusion |
|---|---|---|
| Did ORBIT compete with SAIN for movement? | ORBIT was inactive during all 254 SAIN combat-layer observations across three raids. | No conflict was observed in those samples. The separate SAIN Squad Layer was exercised offline. |
| Did bots resume objectives? | One solo USEC and four squad members resumed after combat in the longer Factory raid. | Observed on the packaged build. |
| Did the personality switcher work? | All five Factory PMCs received Rat. ORBIT classified all three PMC leaders as Cautious. | Forced-choice control passed on an earlier candidate. |
| Did bots loot? | Five, nine and six bots gained items in the three population trials. No item appeared in two bots' inventories at the same sample. | Gains were observed. Source containers and end-to-end transfers remain unverified. |
| Did bots wake up? | Four bots in the Interchange trial left Ghost Mode. | Observed on an earlier candidate. |
| Did a bot extract? | One staged BEAR walked 12.14 m on Ground Zero through seven checkpoints, reached the live exit and left both rosters. | Controlled extraction passed. The three ordinary populated runs had zero confirmed departures. |
| Did pathfinding improve? | 115,251 matching directed queries across 12 directly selectable map variants kept the same status. | No raw reachability gain or regression was measured on the matched subset. Dispatch and route stitching have separate behavioral checks. |

## How to read the live results

The [map and trial evidence](NAVIGATION-RESULTS.md) gives target counts, unmatched queries, entrance checks and distances. The reference build used ORBIT RC1 `8ef881c7` with Pathing Fixes `92c97f22`. Both sides used the same original fill geometry. Each survey ran on a private server with an invisible software-rendered client and a fresh disposable profile copy. Only a settled map with no bots and a verified return to the menu qualified. The regular installation was left untouched.

- Four initial Factory calibration walks passed. In a separate no-ORBIT control, the walker opened an ordinary Factory door through EFT after travelling 9.51 m. Opening that one door changed 519 blocked queries to complete.
- The player walker entered Ground Zero's Unity exit on both level variants and E5 on Streets. The early EMERCOM walks began inside the volume and received no entry credit. The exporter now requires a documented outside start.
- Chance-based exit trials were compared separately. The additional Streets and Shoreline pairs contributed 18,793 and 11,904 matched queries respectively, again with zero status changes. Streets E8 yard was 47.04 m from the nearest supported sample. Shoreline Pier Boat had supported mesh inside the volume, but both long approaches were incomplete.
- The controlled Ground Zero trial used a previously measured route, solo PMC spawns and ORBIT's extraction objective. Earlier attempts exposed an overstrict collider check, paired spawns and an incorrect final distance check. The successful attempt still required genuine entry, the leave callback and removal. The observer and report distinguish staging from unassisted play.
- The first Mixer and Interchange population runs preceded the final ORBIT rebuild. The longer Factory handoff, the regular paired maps and the successful controlled trial used the packaged ORBIT DLLs. The same SAIN and Pathing Fixes binaries are present in the recorded candidate stacks.

## Automated checks

| Check | Result |
|---|---|
| Solo .NET 10 regression programs | All 15 passed. Includes 86,088 travel and steering checks and 2,571 extraction checks. |
| Focused SPT 5 behavior checks | 23 passed on the candidate. RC1 failed 16 of 21 applicable cases. |
| SAIN | The blocked-sprint and item-transfer controls passed. Patch resolution found 106 classes and 105 target methods. See [SAIN change notes](https://github.com/nanomoeamezao/SAIN/blob/cf0a332b121913be3242356a00eebcac118ece91/SPT5/CHANGES.md) for the separate SAIN runs. |
| Pathing Fixes | Three shipped maps passed the fill checks. Swapped, foreign and malformed controls were rejected. |
| Survey report | 10 tests passed, including mismatched inputs, staged departures, reused IDs and arrival evidence. |
| [SPT Raid Tools 19f82e2](https://github.com/nanomoeamezao/SPT-Raid-Tools/tree/19f82e27b7b8c1290e8eff9e87b439da7b8ffc4e) | 9 driver, 27 observer and 12 scenario checks passed. |

## Publication checks

After the raid trials, the test launcher and observer were updated to locate their isolated runtime relative to the checkout. Clean source exports built the gameplay packages, driver, scanner and observer. A simulated launch from a relocated directory verified request handling and rejection of invalid profiles and missing runtime markers. The live results above predate that portability change.

## Open issues

- Gifter magazine checks produced missing utility events. Some survey runs logged Reflex or Partisan exceptions. The logs do not establish that the candidate introduced these errors.
- The high-level Ground Zero test used a level 21 copy. The reference save gained four available quests. Treat these runs as navigation tests only.
- Labyrinth, dark Labs and scripted or disabled variants lack direct raid coverage. Fika, normal rendering performance, long raids, the server editor UI, independent loot provenance and natural group extraction remain unverified.

Reproduce with the [runner guide](https://github.com/nanomoeamezao/PathingFixes-SPT5/blob/main/testing/README.md) and [controlled bot instructions](testing/observer/BotTrial.md). The separate navigation source ZIP includes the scanner, walker, observer, reports and tests. Raw raid logs, personal data and game assets are excluded.

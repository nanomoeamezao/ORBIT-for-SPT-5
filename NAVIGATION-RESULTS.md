# Navigation and raid evidence for ORBIT 1.0.1-test.1

Read the [four-way comparison](NAVIGATION-COMPARISON.md) for the original Waypoints bundles and the [Customs follow-up](https://github.com/nanomoeamezao/PathingFixes-SPT5/blob/main/CUSTOMS-48982.md) for the locally converted mesh. The survey and chance-exit manifests here contain the Waypoints DLL without map bundles. The gap distances below describe that earlier setup.

OpenAI Codex ran these solo tests against SPT 5.0.0, EFT 48982, BigBrain 2.0.0, Waypoints 1.9.0 and [SAIN cf0a332b](https://github.com/nanomoeamezao/SAIN/tree/cf0a332b121913be3242356a00eebcac118ece91). See the [fork writeup](ORBIT-FORK.md) for source links and the [runner guide](https://github.com/nanomoeamezao/PathingFixes-SPT5/blob/main/testing/README.md) for reproduction. [Raid Tools 19f82e2](https://github.com/nanomoeamezao/SPT-Raid-Tools/tree/19f82e27b7b8c1290e8eff9e87b439da7b8ffc4e) provided the invisible desktop, Raid Driver and Raid Observer infrastructure. Software rendering, an isolated loopback server and a disposable test profile kept the regular install out of the trials.

## What the counts mean

The reference pair is ORBIT RC1 `8ef881c7` with Pathing Fixes `92c97f22`. The candidate pair is version 1.0.1-test.1 of each. Both used the same original fill geometry. No-bot surveys measured Unity pathfinding, detected physical obstructions and sampled floor support. Each run checked for one live player, no bot owners, advancing ticks, disposal and menu return.

The scanner queried each target in both directions from two connected catalogue spawns where available. It checked the scene again for late additions. Interchange also included the player and the explicitly requested EMERCOM origin. The later batch dropped the random player origin once two connected anchors were available. The player spawn remains a target. Targets include inactive, locked and conditional objects. A target count includes objects without a usable standing point. A missing floor result means that the probe found no qualifying approach. It cannot by itself establish that a room lacks floor geometry.

The comparison uses identical input fingerprints, target and origin coordinates, direction and access conditions. Different loot, changed door states and random spawns can leave unmatched paths. Even a change between matched queries can come from an intervening door or a randomized obstruction. Only the walker measures actual movement. Only a separate eligible bot reaching the live trigger, leaving successfully and disappearing from the roster can establish extraction.

## Controls

Four Factory calibration raids recorded 717, 729, 717 and 713 targets. The two reference walks covered 3.89 and 3.92 m. The two candidate walks covered 3.51 and 3.47 m. All four passed the arrival and continuity checks. The first Interchange pair used player-relative anchors and had zero comparable queries. These early runs are excluded from paired counts.

A separate Factory trial with Pathing Fixes and SAIN, without ORBIT, tested door `door_Factory_Rework_Areas_00004` at (−35.27, 1.45, 9.24). After staging at a catalogue spawn the walker travelled 9.51 m through six intermediate points. The normal EFT interaction changed the door from Shut through Interacting to Open. Of 3,246 directed queries rechecked, 519 changed from blocked to complete, 35 to approach only and one to partial. The walker physically tested one door.

## Interchange

The original warmup checked only the 20 spawns nearest the player. A later Interchange attempt aborted before any paths because this search did not settle. The usable reference anchor ranked 468th in that spawn order. The scanner now considers the full catalogue during warmup, with three stable readings required. The repeat pair found the same two connected catalogue anchors.

The EMERCOM batch compared 20,748 directed queries. All retained the same status. The reference walker covered 16.88 m after staging and the candidate covered 17.18 m from the actual spawn. Both recorded ten checkpoints and finished inside the PMC trigger. The controlled bot trial rejected the route before staging because its start was also inside the trigger. These two walks show continuous movement within EMERCOM. They provide no proof of entry or extraction. The exporter now requires a recorded outside start for a forward exit walk. The bot trial retains its independent live check.

Both variants observed the same access conditions. These measurements use one native interaction position per object and the nearest all-area sample within 12 m. They do not rule out a different usable stand.

| Interchange object | Observation |
|---|---|
| KIBA outer `Shopping_Mall_DesignStuff_00050` and inner `door_Shopping_Mall_DesignMain_00000` | Both locked. The sampled mesh was 5.74 m below each floor ray. A direct link would join different floors. |
| Power `Shopping_Mall_DesignStuff_00055` | Awaiting manual activation. The sample was 5.00 m lower. |
| Mall alarm `Shopping_Mall_DesignStuff_00058` | Shut. The nearest point was 0.95 m from the ray hit and failed the interaction check. |
| KIBA console `Shopping_Mall_DesignStuff_00059` | Shut. The sample was 6.60 m lower. |

No key, power requirement or alarm was bypassed. A switch or door being present does not establish that a bot can operate it.

## Coverage

The private location catalogue marked Labyrinth as transition-only and dark Labs as unavailable through the direct selector. It excluded Icebreaker, Sandbox_start, Terminal and Terminal_ui as scripted. Eight more entries were disabled in the database. Those locations contribute no passing raids.

## Paired map results

Each row represents one complete raid per build. The last column counts identical directed queries that could be compared across both raids. Independently generated loot, spawn points and object states account for some differences in target counts. These totals count path queries, including rejected and incomplete paths. They cannot establish that bots travelled those paths.

| Map | Reference targets | Candidate targets | Matched queries |
|---|---:|---:|---:|
| Factory day | 886 | 870 | 3,048 |
| Factory night | 874 | 882 | 3,176 |
| Interchange | 4,363 | 4,317 | 20,748 |
| Shoreline | 3,585 | 3,594 | 11,884 |
| Lighthouse | 3,723 | 3,686 | 9,256 |
| Woods | 2,902 | 2,913 | 9,748 |
| Customs | 3,183 | 3,156 | 11,012 |
| Reserve | 3,427 | 3,420 | 10,528 |
| Ground Zero | 1,964 | 1,974 | 6,445 |
| Ground Zero high | 2,095 | 2,096 | 6,513 |
| Labs | 1,465 | 1,433 | 4,124 |
| Streets | 6,107 | 6,041 | 18,769 |
| **Total** | **34,574** | **34,382** | **115,251** |

All 115,251 matched queries retained their status. The report excluded 40,500 unmatched queries on the reference side and 39,548 on the candidate side. The Interchange reference player's random starting point lacked a usable floor, accounting for 8,124 unavailable-origin results. Every recorded target had a query result. A result such as `inactive`, `missing_floor`, `blocked` or `partial` still means the scanner could not establish a clear route. There was no measured increase in raw Unity reachability. ORBIT's dispatch, path stitching and combat handoff changes are tested separately.

Both Streets walkers entered E5 from outside. The reference covered 11.97 m and the candidate 11.93 m. The candidate recorded eight intermediate points. Neither walk proves a bot departure.

The first Ground Zero pair failed validation because the PMC and scav exits shared a name and a position. The scanner now distinguishes co-located exits by type. The replacement pair and the high-level pair passed. All four Ground Zero walkers entered `Unity_free_exit` from outside after about 10.2–10.4 m of measured movement. Each map other than Interchange also had a successful local movement control in both builds.

The high-level runs used level 21 on a disposable copy. The quest snapshot changed in both builds. Inspection of the high-level reference save showed four additional quests available to start, with the original 22 unchanged. The runner restores the original seed before the next attempt. This high-level test cannot demonstrate an unchanged quest list.

Initial attempts on Lighthouse, Woods and Streets observed a BTR gunner despite the No Bots setting. Those attempts failed the empty-raid check. The replacement surveys suppressed BTR startup in the private driver only in empty raids and kept roster validation enabled. Populated trials keep the normal BTR logic.

## Seven reported extraction gaps

The earlier `SPT5-PORT-CHANGES.md` notes list seven problem areas. Distances below measure the gap from the closest all-area sample found by the scanner to the live exit volume. The diagnostic search extends to 80 m. It does not show that a specific bot can use that mesh. The 30 m gameplay limit remains in place.

| Location | Observed result and access limits |
|---|---|
| Shoreline vehicle, `Shorl_V-Ex` | 32.14 m outside in both builds. Requires payment. Both approaches lacked a usable floor at the exit. |
| Shoreline secret, `shoreline_secret_heartbeat` | 34.49 m outside in both. Hidden, with an item requirement. |
| Woods, `wood_sniper_exit` | 37.06 m outside in both. The scene reported regular mode. ORBIT also checks the flare requirement in `Orbit/Navigation/FlareExfil.cs`. |
| Streets, `E8_yard` | At (−148.95, 1.79, 500.15) the trigger was inactive and marked `NotPresent` in both normal raids. The stock chance is 40%. See the separate availability test below. |
| Lighthouse, Coastal South Road | No sample within 80 m for either the PMC or scav exit in either build. |
| Lighthouse secret, `lighthouse_secret_minefield` | No sample within 80 m in either build. Hidden, with an item requirement. |
| Shoreline Lighthouse Road, `Lighthouse_pass` | Both found a supported sample 6.91 m outside. Both forward paths were partial in Unity. One also hit a physical obstruction. Neither anchor provided a complete approach. |

The old 80 m search miss on Shoreline Lighthouse Road did not reproduce. The physical survey still found no verified walk into that volume. No row provided two supported, hazard-free endpoints for a short connection or verified ground for a new fill. These builds ship no new exit geometry. A candidate repair needs an accessible live exit, floor and collision checks, a successful walk, and a bot departure that respects the exit requirements.

### What still needs work

- **Unsupported approaches.** An exit can be active while the walkable surface ends well outside it. Streets E8, the Shoreline vehicle and secret exits, and the Woods sniper exit need a survey along the missing stretch. Test floor continuity, obstacles and hazard zones before adding any mesh. A long link could carry bots through barriers. Increasing the extraction range could make them disappear before they arrive.
- **No nearby mesh sample.** For Lighthouse's Coastal South Road and secret exit, first check the correct elevation, terrain collision and agent type. If the surface is genuinely missing, test a small map-specific fill. The scanner's all-area search alone cannot justify baking new ground.
- **Broken routes to existing ground.** At Shoreline Lighthouse Road and Pier Boat, probe in shorter sections from each side of the last reachable point. Compare door states and test the gap on foot. These two locations need different follow-up from the long unsupported stretches.
- **Access and floor selection.** Keep payments, keys, flares, power and other conditions intact. On Interchange, find a supported interaction position on the correct floor before testing KIBA doors or controls. The nearest point below the floor would connect the wrong storey.

A working route needs a continuous walk and an eligible bot performing the intended action. The Ground Zero result below covers one controlled exit. It leaves autonomous squad extraction and the seven problem areas open.

## Streets with chance-based exits enabled

The two additional Streets raids used `-ChanceExtracts` in the [private runner](https://github.com/nanomoeamezao/PathingFixes-SPT5/blob/main/testing/run.ps1). OpenAI Codex used GhostFenixx's Server Value Modifier 2.2.3 as the reference for the setting. The runner applied the rule directly in the private database. The live inputs changed only the two chance fields on E8 yard (40 to 100) and E7 car (50 to 100). E6 stayed disabled. The two runs had the same modified map hash. The original map and location services files matched their pre-test hashes after both runs.

With E8 in `RegularMode`, the closest supported sample was (−154.53, 2.73, 452.06). The live volume began at Z 499.08. Both builds measured a **47.04 m gap**. Both catalogue anchors returned `missing_floor` in both directions. The reported gap reproduced. No movement across it was attempted.

The extra pair had 6,111 reference and 6,037 candidate targets. All 18,793 matched directed queries retained their status. The movement controls passed, including E5 entry after 11.93 m on the reference and 12.09 m on the candidate. These results are separate from the 12 normal map pairs. The private test setting has no effect on the gameplay packages. Other chance-dependent exits can still be absent from a normal survey, including Shoreline's Pier Boat in both original runs.

## Shoreline with chance-based exits enabled

The last pair used the same `-ChanceExtracts` rule. Only Pier Boat and CCP Temporary changed from 50% to 100% in the private database. Rock Passage stayed at zero. Both builds reported CCP Temporary as `Pending` and Pier Boat as active in `RegularMode`. The original private files matched their starting hashes after shutdown.

Both found a supported mesh point inside Pier Boat at (−327.85, −64.54, 552.30). Unity returned partial forward paths from both catalogue anchors. The first also hit `Slice_5_2` and ended 208.74 m short. The second stopped 84.22 m short. Reverse routes were blocked and partial respectively. This points to an approach problem. The exit itself had a supported sample, and the runs do not establish which part of the approach a bot could traverse. No Pier Boat crossing or bot extraction was scored.

The extra pair had 3,600 reference and 3,629 candidate targets. All 11,904 matched directed queries retained their status. The local movement controls passed on both builds. These counts are separate from the ordinary survey.

## Controlled exit trial

The observer rechecked the Ground Zero player route at `Unity_free_exit`. Initial attempts rejected an active exit because Unity reported `isTrigger=false`. The scanner and ORBIT use an enabled collider and geometric containment here. The corrected observer requires nonempty bounds, a closest-point check and live exit eligibility. A subsequent raid spawned four PMCs in two squads. No solo PMC qualified and the test left both squads intact.

The separate `-SoloPmcs` runs set PMC escort counts to zero in the private Ground Zero map. Spawn chances, entry sides and exit requirements stayed unchanged. The observer staged an eligible PMC at the previously walked start before scoring, then requested ORBIT's normal solo extraction objective. No staging distance counts as travel.

In the first solo trial, a USEC travelled 11.99 m and passed all seven ordered checkpoints. The observer stopped scoring when the bot moved 1.11 m beyond the last point. It had incorrectly applied the 1.10 m checkpoint radius throughout extraction. This attempt remains a failure. The [observer](testing/observer/BotTrial.cs) still checks each checkpoint in order. At departure it now requires a grounded bot within 0.65 m of the recorded floor, inside the actual live volume. It rejects loss of ownership, rescue, forced removal or teleport during the walk.

The repeat with an eligible solo BEAR passed. It covered **12.14 m**, visited all seven checkpoints in sequence, finished inside `Unity_free_exit`, generated a live leave callback and disappeared from both the EFT roster and ORBIT. The runner verified 35 samples, active bots, advancing world and controller ticks, disposal and menu return. The SAIN probe observed 16 stable personalities. Quest state was unchanged.

The independent population observer recorded a position jump from staging. Its simple profile-only eligibility check also returned false. The controlled trial checked ORBIT's live `CanUseExfil` before staging, during movement and at departure. ORBIT can resolve a missing entry from the squad's original spawn. A separate check found the closest labelled marker 5.4 m from the original position on the required east side. There were no rescue events. The results count one controlled trial and zero unassisted departures. Bot ID reuse after removal is tracked separately in the report.

This trial confirms one short approach and departure under controlled conditions. The observer had selected the exit and staged the bot. Autonomous selection, long-distance travel and squad extraction remain open.

## Observed errors

Some completed raids logged Unity errors in `NVIDIA.Reflex.AttachDetachCommandBuffers` during software rendering or a null reference in `AIPlaceLogicPartisan.PlayerWithWorstKarma`. Both variants produced errors. The affected raids still recorded world updates, disposal and menu return. The populated raids also logged missing weapon utility events during the gifter's magazine check. See the [populated raid notes](ORBIT-FORK.md#evidence) for the counts and attribution limits.

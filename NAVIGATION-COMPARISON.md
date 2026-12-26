# SPT 5 navigation comparison

OpenAI Codex ran these solo tests on SPT 5.0.0, EFT 48982. The earlier [navigation survey](NAVIGATION-RESULTS.md) compared ORBIT revisions with the Waypoints DLL alone. The 48 surveys here used the [author's 1.9.0 map bundles](https://github.com/DrakiaXYZ/SPT-Waypoints/releases/tag/1.9.0) in every Waypoints run. A [later Customs trial](#customs-conversion) evaluated a locally converted bundle separately.

## Recommendation

The original bundles worked on seven of the twelve direct-launch map variants. For testing both plugins together, use the [Waypoints compatibility build](https://github.com/nanomoeamezao/SPT-Waypoints/blob/navigation-comparison/SPT5/README.md) with [Pathing Fixes](https://github.com/nanomoeamezao/PathingFixes-SPT5/tree/main). Keep the SPT 5 DLL when copying the author's bundles. The older combination can register competing Shoreline meshes and duplicate links.

| Maps | Recommendation from these trials |
|---|---|
| Factory day and night | Both load the shared bundle. Keep the existing choice on tied clear-route counts. Only day has an ordinary door test. |
| Streets and Lighthouse | The repaired pair supported controlled departures at E8 and Coastal South Road. Other routes still regressed. Test autonomous exit selection and squads separately. |
| Shoreline | Use a single replacement provider. The vehicle position gained floor, but the road and pier still failed movement checks. |
| Reserve and Labs | Retain the existing choice pending interaction and floor checks. Gains came with lost routes. |
| Customs | The original bundle leaves the game's mesh active. The optional [Customs conversion](https://github.com/nanomoeamezao/PathingFixes-SPT5/blob/main/CUSTOMS-48982.md) gained 15 clear routes and lost three. Mazuto upstairs remains inaccessible. |
| Both Ground Zero variants | Keep the game's mesh. The shared Waypoints bundle failed the compatibility checks on both variants. |
| Woods | Allow the Pathing Fixes fill when Waypoints falls back. It gained 18 clear requests without a measured loss in the matched set. |
| Interchange | Keep the current fill experimental. [Two forward searches](#interchange-search-and-movement) recovered 21 direct failures in testing. No geometry change or new bot behavior is recommended. |

This comparison does not establish a single best configuration for every map. No map selection rules, door permissions or permanent geometry were changed. The earlier DLL-only setup was excluded from this comparison.

## What changed

| Finding | Change and direct check |
|---|---|
| Factory day had seven doors with both a Pathing Fixes link and a Waypoints link. | [Pathing Fixes](https://github.com/nanomoeamezao/PathingFixes-SPT5/blob/navigation-comparison/src/Doors/Doorways.cs) now processes doors after Waypoints and can reuse its links. The first corrected run counted 76 links and no duplicates. |
| Streets had 705 stock links. With [the original SPT 5 port](https://github.com/NeoMindStd/SPT-Waypoints/tree/a49fd40e129cc1fe521b0b0521f1dee67a627612) alone the count rose to 791, including 20 duplicates. | [Waypoints](https://github.com/nanomoeamezao/SPT-Waypoints/blob/navigation-comparison/Patches/DoorLinkPatch.cs) skips doors that already have an active link. Both repaired Waypoints runs counted 771 links with no duplicates. |
| On Shoreline, both plugins removed or emptied the original navigation data but kept two replacement handles active for the same agent. | [Pathing Fixes](https://github.com/nanomoeamezao/PathingFixes-SPT5/blob/navigation-comparison/src/Fills/NavmeshFills.cs) now observes the original surface, waits for Waypoints and skips its own fill if that surface was detached. The retest had one valid Waypoints replacement. Pathing Fixes alone still activated its fill. |
| Interchange and Woods use nondefault agents. Waypoints declined replacement, but Pathing Fixes found the rejected asset in memory and rejected its own fill. | [The Waypoints loader](https://github.com/nanomoeamezao/SPT-Waypoints/blob/navigation-comparison/Patches/WaypointPatch.cs) now releases the unused asset immediately. Pathing Fixes then activated its correct fill on both maps. Each retained 32 of 32 original samples and reached 32 of 32 fill samples. |
| Two Shoreline quest triggers shared a zone ID and position but differed in name and activation. | [The scanner](https://github.com/nanomoeamezao/PathingFixes-SPT5/blob/navigation-comparison/testing/Scanner/Targets.cs) keeps distinct scene names in trigger keys. We discarded ambiguous results and repeated the survey. |

## Method

The [runner](https://github.com/nanomoeamezao/PathingFixes-SPT5/blob/navigation-comparison/testing/README.md) uses [SPT Raid Tools](https://github.com/nanomoeamezao/SPT-Raid-Tools) and Raid Observer for invisible, isolated raids. Each survey uses one player, no bots and no ORBIT or SAIN. Stock means the game's navigation, Pathing means Pathing Fixes alone, Waypoints includes the relevant map bundle, and Combined uses both repaired plugins. Factory day and night share a bundle, as do the Ground Zero variants. Labyrinth requires a transition and is outside the direct-launch matrix. Flare and secret-item exits are excluded from route totals.

The [registration probe](https://github.com/nanomoeamezao/PathingFixes-SPT5/blob/navigation-comparison/testing/driver/NavigationProbe.cs) checks the active plugins, surface handles, agent types and door links around bot initialization and again after the scanner settles. A fallback, conflicting registration or failed cleanup cannot earn credit for a mesh replacement. The scanner uses all-area path queries. The recorded agent is an estimate, so these checks cannot certify every bot's movement.

The [paired report](https://github.com/nanomoeamezao/PathingFixes-SPT5/blob/navigation-comparison/testing/navigation_report.py) verifies build inputs and matches target identity, anchor, direction, position and access conditions. Each direction counts separately. Different spawns, loot and exit states leave some requests unmatched. The same object can appear as a catalogue point and a scene target, so the counts can include several queries for one destination.

Mesh reach means Unity completed the query at the target. A clear route must also pass the scanner's obstacle and hazard checks. A closed door can prevent that. Different meshes can project the same requested location to different positions. The report keeps exact sampled endpoint matches separate. The [walker](https://github.com/nanomoeamezao/PathingFixes-SPT5/blob/navigation-comparison/testing/Scanner/Walk.cs) tests actual movement from a staged start. Staging is recorded separately and any teleport during the scored walk disqualifies it.

## Map results

The 48 initial surveys returned to the menu. Of those, 36 passed the paired report's input, registration and quest checks. Ten runs fell back instead of loading the requested Waypoints mesh. Both high-level Ground Zero runs without Waypoints changed the available quest list. The two high-level runs with Waypoints had both issues. Additional runs below are separate. One scene spawn on each of Lighthouse and Interchange appeared with conflicting activation under an identical key. The report lists and excludes those spawns.

The first table covers every map where the Waypoints replacement was verified. Each cell gives matched directed queries and the number that gained or lost a clear route compared with stock. Only the same requests within each pair are counted. The sets differ between columns.

| Map | Waypoints vs stock | Pathing vs stock | Combined vs stock |
|---|---:|---:|---:|
| Factory day | 2,416 +0/−0 | 2,412 +0/−0 | 2,480 +0/−0 |
| Factory night | 2,516 +0/−0 | 2,508 +0/−0 | 2,544 +0/−0 |
| Shoreline | 3,448 +1/−21 | 3,484 +0/−2 | 3,452 +1/−21 |
| Streets | 12,492 +279/−75 | 12,468 +0/−0 | 12,496 +281/−74 |
| Lighthouse | 3,066 +50/−38 | 6,092 +0/−0 | 3,018 +48/−43 |
| Reserve | 3,288 +13/−37 | 6,536 +0/−73 | 3,292 +13/−39 |
| Labs | 4,024 +28/−36 | 3,960 +4/−1 | 3,960 +28/−32 |

For the combined comparison, the next table separates Unity's mesh reach from the clear-route counts above. Unmatched counts include different anchors, dynamic loot, activation and access conditions. None of the matched stock-to-combined queries on these seven maps had identical sampled endpoints and floor metadata. These are differences between responses to the same requests at different projected positions. A positive balance cannot establish an overall gameplay improvement.

| Map | Mesh reaches gained | Mesh reaches lost | Unmatched stock | Unmatched combined |
|---|---:|---:|---:|---:|
| Factory day | 22 | 38 | 420 | 468 |
| Factory night | 26 | 46 | 488 | 476 |
| Shoreline | 28 | 24 | 6,008 | 6,036 |
| Streets | 486 | 164 | 5,608 | 5,736 |
| Lighthouse | 82 | 23 | 8,682 | 8,862 |
| Reserve | 141 | 22 | 6,588 | 6,492 |
| Labs | 60 | 106 | 1,156 | 1,164 |

### Where the queries stopped

These are all scored directions from the same seven maps, including requests that could only be tested on one side. Each row covers seven completed raids. No additional failed-query category occurred in these runs. Use the paired counts above for comparisons.

| Setup | Clear | Partial | Blocked | Missing floor | Wrong floor | Approach only | Hazard | Inactive |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Stock | 3,514 | 9,436 | 29,002 | 11,368 | 1,002 | 791 | 283 | 4,796 |
| Pathing | 3,413 | 9,644 | 29,542 | 11,044 | 1,002 | 742 | 129 | 4,788 |
| Waypoints | 3,271 | 12,059 | 36,077 | 2,176 | 678 | 677 | 162 | 4,872 |
| Combined | 3,263 | 12,162 | 36,713 | 2,286 | 680 | 685 | 163 | 4,524 |

The scanner also picked up late targets in each setup. It recorded 51 on Stock, 55 on Pathing, 43 on Waypoints and 47 on Combined. Extra floor coverage frequently led to a blocked or partial route. Counting just the missing floors would hide that.

### Maps with a different agent type

The five remaining map variants had no active default-agent surface for the 1.9.0 bundles. Having the correct bundle installed does not guarantee a swap. We kept the port's compatibility check. Forcing a replacement would leave the bot agent's navigation unverified.

| Map | Active geometry with both repaired plugins | Pathing-only comparison with stock |
|---|---|---|
| Customs | Original with the 1.9.0 bundle | 6,408 matched, no clear-route changes. The [conversion trial](#customs-conversion) used a separate sample. |
| Ground Zero | Original | 4,352 matched, no clear-route changes |
| Ground Zero high | Original | 4,360 matched in a separate repeat, no clear-route changes |
| Interchange | Pathing Fixes fill | The automatic anchor pairs differed. See the shared-origin repeat below. |
| Woods | Pathing Fixes fill | 5,012 matched, 18 gains and no losses. Of those, 17 gains had identical samples. |

The first Interchange and Woods attempts preceded the rejected-asset cleanup. Separate combined retests verified fill registration and floor samples on both maps. The Waypoints door patch was active throughout the 48 surveys. The rejected-asset cleanup was introduced after the first five maps, before the Factory variants, Ground Zero, Customs, Reserve and Labs. Replacement failures stay excluded from bundle scores even if a different provider succeeds.

High-level Ground Zero added three daily quests and one weekly quest when the test character reached level 21. Copying just the quest statuses did not prevent regeneration. The final repeat used a separate copy of the test profile with the corresponding repeatable quest definitions. All four saved quest snapshots matched their input. Of the 4,360 paired stock and Pathing Fixes requests, 3,298 also had identical samples. Both runs with Waypoints still fell back to the original mesh.

### Door and terrain checks

- **Factory day.** The player walked 9.69 m with both plugins and 9.53 m with Pathing Fixes alone to the same ordinary door. Each run observed a shut-to-open state change. On the rechecked set after opening the door, 310 previously blocked requests became clear with both plugins and 488 with Pathing Fixes alone. Different recheck sets limit direct comparison. The closed-door scores above do not establish parity once a door opens.
- **Lighthouse.** Comparing Waypoints with both plugins found 12 clear-route losses at exactly matched samples. A repeat reproduced all 12. Nine crossed the locked `biotoilet_door_prefab`, two encountered terrain and one became partial. Pathing Fixes installs a one-way link for a bot approaching the padlock side. The player scanner respects that lock. A separate pair of stock links on a water-treatment door was present even without either provider.
- **Reserve.** Of the 73 clear-route losses with Pathing Fixes alone, 70 had identical endpoints. All 70 crossed locked doors with one-way padlock links. A repeat found 65 such cases. In one, the player walked the 86.75 m stock detour through 58 checkpoints. Pathing Fixes returned a shorter route through the locked `door_Reserve_Base_outside_BLOCK_1_00005`. The walker refused it before staging. A bot can approach this padlock from one side. This test did not establish that a bot would open it.
- **Interchange.** Both KIBA doors were locked. The outer door's sampled floor was 5.74 m below the interaction floor, the console's was 6.60 m below and the power switch's was 5.00 m below on the shared approach. A link to a different storey would be unsafe. We did not change door access or bridge those floors.

## Movement checks

The [walk requests](https://github.com/nanomoeamezao/PathingFixes-SPT5/blob/navigation-comparison/testing/README.md) used the same catalogue starts for each pair. The Shoreline and Streets checks enabled chance exits on the disposable server and still required a live trigger. No walk bypassed a key, payment, eligibility rule or hazard check. Travel is measured after staging. An entrance alone does not establish a bot departure.

| Route | Observed result |
|---|---|
| Lighthouse Coastal South Road | Pathing alone found no supported interior within the 80 m probe. With the bundle the walker initially stalled around 135 m. After the height correction, Combined reached the trigger from outside after 142.20 m and 87 intermediate checkpoints. |
| Shoreline vehicle | Combined walked 58.51 m through 37 checkpoints into the active trigger. The repeat could not establish the starting position. Pathing alone lacked floor at the destination. Payment and departure remain unverified. |
| Shoreline Pier Boat | Pathing alone stalled after 29.97 m and 31.42 m on the same route. Combined could not confirm the starting position. Another start met a collider. |
| Shoreline Road to Lighthouse | Pathing alone lost floor support after 33.14 m on the approach. With Combined, three origins encountered the terrain collider `Slice_4_4`. |
| Streets E8 | Combined entered the trigger after approximately 75 m on two attempts. Both lost support about 1.2 m above the intended endpoint. Neither passed the floor check. The second approach met a shut door. |

### A different endpoint at E8

The [first-entry check](https://github.com/nanomoeamezao/PathingFixes-SPT5/blob/navigation-comparison/testing/Scanner/Walk.cs) searched the existing clear route for supported ground inside the unchanged trigger. A new Unity path from the same spawn kept the first 12 corners. It ended on the upper floor at a height of 2.34 m, before the drop to 1.22 m. The player walked 75.44 m through 47 checkpoints, entering on the correct floor without a teleport. The final position was only 2.4 cm inside the trigger along the X axis. A second origin behind a shut door produced no permitted alternative. The [reproduction instructions](https://github.com/nanomoeamezao/PathingFixes-SPT5/blob/navigation-comparison/testing/README.md) include the request. This is a separate measurement. The original two failed walks still count as failures.

### Why Lighthouse changed

The walker used a straight line to estimate the height of intermediate checkpoints between Unity corners. Near the end of the Coastal South Road route the player was 0.19 m away horizontally but 0.71 m off vertically. This exceeded the 0.65 m floor tolerance. The [updated walker](https://github.com/nanomoeamezao/PathingFixes-SPT5/blob/navigation-comparison/testing/Scanner/Walk.cs) checked the ground and corrected the height of 16 intermediate points. All 14 original corners and both endpoints matched the failed trial. The player reached the exit without a teleport during the walk. This corrects the test instrument. The game's mesh and movement rules stayed the same.

The [bot trial exporter](https://github.com/nanomoeamezao/PathingFixes-SPT5/blob/navigation-comparison/testing/report.py) preserves the original corners and those measured heights. It rejects corrections that miss the route, move sideways or change the height by more than 1.25 m. A fresh [bot trial](testing/observer/BotTrial.md) checks the live floor again.

### Interchange repeat

The short movement control passed with stock navigation and Pathing Fixes in both trials. The long queries differed.

| Stock to Pathing Fixes | Matched requests | Clear gained / lost | Identical samples | Clear gained / lost on identical samples |
|---|---:|---:|---:|---:|
| First shared start | 3,102 | 10 / 29 | 1,848 | 0 / 25 |
| Same start repeated | 3,086 | 8 / 29 | 1,848 | 0 / 24 |

Every exact loss changed from a complete path to a partial path. The same 23 requests failed in both trials at the same final positions. Of the 24 repeat losses, 15 were clear in the opposite direction.

The automated walker tested two of those losses. Both stock walks were still moving at the original 90 second cutoff. The repeat allowed 0.75 seconds per metre for longer walks, preserving speed and all safety checks. The route endpoints stayed fixed.

| Interchange route | Stock | Pathing Fixes |
|---|---|---|
| Reverse between two outdoor spawn points | Walked 213.18 m through 132 checkpoints and arrived. | The planned path ended 12.25 m short. The walker rejected the incomplete reverse route before staging. |
| Forward to an open IDEA door | Walked 168.66 m but failed the final interaction-range check 0.54 m from the planned position. | Walked 151.85 m and stopped 4.99 m from the planned position. |

### Isolating the Interchange fill

One separate diagnostic kept Pathing Fixes active and set only `Interchange = false` under `[Navmesh fills]` in the disposable copy. The 138 staged files matched the preceding Pathing Fixes run. The input manifests differed only in the Pathing Fixes settings hash. The probe confirmed the fill was disabled and the original surface remained. This diagnostic is outside the four-way scores, which require an active fill on Interchange.

Both requested paths recovered the exact stock corner arrays. The walker completed the outdoor crossing in 213.35 m with 132 intermediate checkpoints. It reached the IDEA doorway after 168.64 m and again failed the range check. The fill accounts for the routing difference on these two tests. The door interaction still needs a separate fix.

Among 1,716 requests with identical samples across all three runs, 21 clear stock paths became partial with the fill and returned to complete when it was disabled. Across the wider 3,066 matched requests between the two Pathing Fixes configurations, turning off the fill gained 28 clear routes and lost 12. This is a useful diagnostic for the outdoor crossing. We kept the plugin default because disabling the fill costs routes elsewhere.

## Follow-up on the five fallback variants

The [surface checks](https://github.com/nanomoeamezao/PathingFixes-SPT5/blob/76caa334a1779c6ea755904d22e11c21f11e1570/tools/navmesh/README.md#check-an-existing-navigation-surface) use the observed AI scene and registered surface. The [replay guide](https://github.com/nanomoeamezao/PathingFixes-SPT5/blob/76caa334a1779c6ea755904d22e11c21f11e1570/testing/README.md#replaying-interchange) covers the saved evidence, cold-screen procedure and [timing tool](https://github.com/nanomoeamezao/PathingFixes-SPT5/blob/76caa334a1779c6ea755904d22e11c21f11e1570/testing/raid_timing.py). The [trial procedure](https://github.com/nanomoeamezao/PathingFixes-SPT5/blob/76caa334a1779c6ea755904d22e11c21f11e1570/testing/README.md#local-interchange-trials) keeps experimental inputs out of normal comparisons. OpenAI Codex added this tooling and ran the follow-up using [Raid Tools and Raid Observer](https://github.com/nanomoeamezao/SPT-Raid-Tools/tree/19f82e27b7b8c1290e8eff9e87b439da7b8ffc4e).

### Which Waypoints bundles fit EFT 48982?

OpenAI Codex checked each original Waypoints 1.9.0 bundle against the surface observed in the survey and the serialized asset referenced by that map's AI scene. All five variants failed the geometry checks. All those bundles use agent 0, and their source build could not be established. Changing the ID would leave incompatible bounds, vertical geometry and portal edges.

| Variant | Stock tiles | Waypoints tiles | Decision |
|---|---:|---:|---|
| Customs | 989 | 3,396 | Reject the original bundle. Build settings match apart from the agent, but tile coverage and boundaries differ. See the [selective conversion](#customs-conversion). |
| Ground Zero | 1,080 | 3,305 | Keep game navigation. Level 508 has a 0.07 m cell size versus about 0.110 m in the bundle. |
| Ground Zero high | 1,080 | 3,305 | Keep game navigation. Level 512 references a different asset from level 508, with the same cell-size mismatch. |
| Woods | 6,552 global and 38 depot | 6,277 | Keep the current global fill and the separate depot. The two stock surfaces share an agent. The recorded replacement retained the depot. |
| Interchange | 2,408 | 3,350 | Keep the current fill. Stock and Waypoints differ in climb (0.33 vs 0.38 m), radius (0.31 vs 0.33 m), height (1.78 vs 1.70 m) and cell size (0.07 vs 0.11 m). |

These are serialized tile counts, including empty records. They do not measure walkable area. The original bundles failed the checks for direct replacement on all five variants. The seven working variants keep their existing bundles.

### Customs conversion

The [Customs testing report](https://github.com/nanomoeamezao/PathingFixes-SPT5/blob/main/CUSTOMS-48982.md) covers a separate conversion for EFT 48982. It retained 681 stock tiles and replaced 308 using Waypoints geometry for the Customs agent. The original bundle still falls back, so the count of seven working variants out of twelve stays unchanged.

Across 8,700 matched queries from two eastern spawns, Unity completed 737 paths on stock and 854 on the conversion. The scanner found 245 clear routes on stock and 257 on the conversion. A shut door blocked one previously clear approach and terrain blocked two. The scans used different plugin builds.

The player completed six walking legs. All 95 path checks passed in each populated raid, but neither controlled ORBIT bot completed the round trip. The [movement results](https://github.com/nanomoeamezao/PathingFixes-SPT5/blob/main/CUSTOMS-48982.md#what-moved-in-game) show where each bot stopped following the test objective.

### Interchange search and movement

The three-way replay recovered all 21 original regressions as distinct requests. They involve one catalogue anchor and collapse to 12 directed endpoint pairs at 0.1 m precision. There are 18 spawn queries, two quest-trigger queries and one door approach. The two stock comparisons found 10 and eight gains. The union of these and the 12 lost when disabling the fill contains 12 distinct requests to protect.

The current fill preserves the stock set of 2,408 horizontal tile coordinates. Of 895 changed groups, 741 populate previously empty tiles. The anchor tile is unchanged. Ten paths stopped at an adjacent tile edge. Two groups near the anchor changed from 77 to 90 polygons and 119 to 125 polygons. They account for 12 stops. The other nine stops fell in three unchanged groups. Endpoints were 4.8–23.8 m short. The partial paths contained 15–51 corners, below the scanner limit of 160.

All 21 direct paths still returned partial. Fourteen reverse searches completed. For each of the 21, the focused scanner found an intermediate point and completed **two forward searches** for the active agent on the unchanged fill. It used corners from a reverse or partial path only to choose points. Both legs passed obstruction and hazard checks, and their join coordinates matched exactly. The evidence supports a limitation of long path searches. It does not identify a particular Unity node budget or a broken tile.

This distinction matters for repairs. Restoring those tiles could remove useful routes while leaving the search behavior intact. We kept the original fill and tested serialization controls separately. The diagnostic uses the same principle as [ORBIT's PathStitch](https://github.com/nanomoeamezao/ORBIT-for-SPT-5/blob/5c3d6330b7d57f33917548c0e36ac6cb8a371afe/Orbit/Navigation/PathStitch.cs). Its selection of intermediate points differs. The diagnostic does not establish that a bot will choose the same route.

### Matched cold controls

The new full surveys used the same two requested walks and a fresh client per configuration. They reproduced all 21 original stock-complete, fill-partial, disabled-complete results among 1,753 identical three-way samples. All 32 nearby controls stayed complete. The original fill and disabled control shared the same plugin hashes and differed only in the fill setting. An intentional disabled run was validated separately.

| Comparison | Shared requests | Clear gains | Clear losses | Identical samples | Gains and losses on identical samples |
|---|---:|---:|---:|---:|---|
| Stock to current fill | 3,126 | 10 | 30 | 1,875 | 0 gained, 24 lost |
| Current fill to disabled | 3,120 | 29 | 10 | 1,888 | 24 gained, 0 lost |
| Stock to disabled | 6,224 | 0 | 0 | 4,103 | 0 gained, 0 lost |
| Stock to stock clone, isolated trial | 6,308 | 0 | 0 | 4,126 | 0 gained, 0 lost |
| Current fill to stock clone, isolated trial | 3,128 | 31 | 12 | 1,889 | 25 gained, 0 lost |

Exact-sample counts omit requests that lack floor on one side. This removes an important benefit of the fill. Of the original 12 protected gains, ten were complete on this fill run. Eight matched the disabled run and all eight lost floor. Four of the 12 were unavailable on at least one side. The wider comparison also found two losses outside the original set. These are fresh results. The earlier 28 gains and 12 losses came from a different set of active targets.

| Controlled walk | Outdoor crossing, reverse query | IDEA approach |
|---|---|---|
| Stock | 212.86 m, 132 intermediate checkpoints | 168.77 m, outside interaction range |
| Current fill, ordinary direct queries | Partial, no movement | Partial, timed out after 150.15 m |
| Fill disabled | 213.20 m, 132 intermediate checkpoints | 168.56 m, outside interaction range |
| Stock clone in the fill bundle | 212.81 m, 132 intermediate checkpoints | 168.52 m, outside interaction range |
| Current fill, separate focused walk using two forward legs | 208.89 m, 127 intermediate checkpoints | 168.36 m, outside interaction range |

The stock and disabled walks matched on every path corner for both requests. Measured distances include the player's actual movement between checkpoints. An earlier stock repeat also crossed in 212.87 m with 132 intermediate checkpoints. Separate opposite-direction checks passed on stock (208.33 m) and the original fill (204.35 m in a full survey and 204.38 m in a focused survey). The ordinary fill also stopped short of IDEA after 151.78 m in that full survey. No IDEA interaction was verified.

Three interrupted disabled-fill attempts were excluded. The third recorded timeouts at 126 of 132 and 117 of 123 intermediate checkpoints before the batch ended without clean disposal. The matched repeat used the original two walks with the same time limits. All successful movement here was staged player travel. No provider change qualified for populated bot or same-bot combat testing. These results cannot establish autonomous bot movement, combat return, or extraction.

### Repacking controls

The [local writer](https://github.com/nanomoeamezao/PathingFixes-SPT5/blob/76caa334a1779c6ea755904d22e11c21f11e1570/tools/navmesh/repair.py) reserialized the unchanged mesh and reproduced the original fill bundle byte for byte. It reloaded both that output and a stock clone independently. The round-trip manifest has different formatting and the same JSON values. The trial registered one fill with 234 stable door links and no duplicate registrations. One earlier attempt failed before launch because the generated directory could not be read. All three file hashes were verified after copying.

The focused round trip and a fresh original-fill control used the same two requested container walks, scanner, driver, settings and profile seed. Only the recipe identity and the formatting of the fill manifest differed. Of 138 directed requests, 132 matched on target and state. All 132 had the same outcome, including 128 with identical floor samples and four inactive container queries. Six more container queries changed availability and remain unresolved. Both runs refused the two unverified approaches before movement. Both found two clear forward legs for all 21 partial paths.

As a separate cross-check, the round trip matched all 138 direct outcomes from a full original-fill survey, including 134 exact samples and four inactive requests. That survey used different walk requests. The trial scorer requires a matched original-fill baseline and rejects that survey as a trial baseline.

All 12 protected gains were complete on an earlier original-fill screen. Three other container requests in the wider comparison were unavailable then. The later focused walk matched ten protected gains. The full three-walk original-fill survey and the focused round trip matched eight. Missing container states remain unresolved for those runs. All 32 nearby controls stayed complete.

The stock clone replaced all fill tiles with stock tiles. It retained the 32 stock probes and substituted 32 additional stock samples for the 32 fill probes. Both sets passed before the loader emptied the original data. At that point the two surfaces overlapped, so these checks alone could not prove replacement. The loader then reported the original data emptied, with the original handle still present. The clone registered on a separate handle for agent `-334000983`. All 234 door links remained stable without duplicates.

The clone matched stock on all 4,126 identically sampled outcomes and every corner of both walks. One quest trigger with different samples changed from blocked to partial. Across all four configurations, 1,672 requests had identical samples. The clone completed all 21 priority requests and all 32 nearby controls. Like native stock, it lacked floor for **all 12 protected gains**. This rules it out as a repair.

The trial rows above compare separately validated requests. The ordinary report rejects this pairing because the clone has a candidate manifest. The fixed controls and walks matched. Only the bundle and its accompanying manifest changed in the staged fill files. The clone's bundle, manifest and recipe have SHA-256 prefixes `1EBCF1169D48`, `9EC7703E0206` and `C3B38B315BE5`. The round-trip recipe starts with `D937B0D37345`.

The [trial scorer](https://github.com/nanomoeamezao/PathingFixes-SPT5/blob/76caa334a1779c6ea755904d22e11c21f11e1570/testing/focus.py) excludes outcomes that changed on the original fill between the archived and fresh controls. All 21 priority failures reproduced in both pairs. The scorer flags both experiments as incomplete against the frozen set of gains. Four protected requests were unavailable in the matched round-trip pair. The clone lost floor for ten protected requests present in its matched original-fill control. The other two were absent from that control.

### How much faster is screening?

A focused Interchange screen asked 69 explicit origin and target pairs in both directions. That gave 138 direct queries, including the priority losses, gains and 32 nearby controls. The following two empty raids used identical plugin hashes, the normal deployment settings and separate clients. The full Scan used automatically selected origins, so it is a timing comparison only. The Walk runs supplied the shared origin for route comparisons.

| Wall time in seconds | Full Scan | Focused Scan |
|---|---:|---:|
| Driver acceptance to entry menu | 32.63 | 32.80 |
| Entry menu to play | 1.93 | 0.44 |
| Play to raid request | 3.44 | 3.14 |
| Raid request to game start | 151.36 | 134.24 |
| Game start to driver observing scan completion | 52.35 | 18.93 |
| Completion to menu ready | 14.32 | 14.15 |
| Menu ready to quit | 15.18 | 2.19 |
| **Total** | **271.21** | **205.89** |

The scanner and menu waits together saved **47.58 seconds** in this pair. Within the work interval, the scanner's own world-to-complete timestamps fell from 51.50 to 18.39 seconds. The two menu waits saved 14.47 seconds. The entire 65.32-second difference includes 17.12 seconds of faster startup. That part varied independently.

Matching took 0.12 seconds in each run. Map loading took 36.45 and 35.94 seconds, creation 5.09 and 5.17 seconds, and object pooling 84.95 and 66.99 seconds. Pooling ended 24.76 and 26.02 seconds before game start. These phases are part of the raid request to game start interval.

The timing pair excluded travel. In separate Walk runs the outdoor crossing took 135.42 seconds on stock, 131.37 with the fill disabled and 122.45 on the stock clone. The focused two-leg crossing took 129.63 seconds. These are elapsed times from walk start to the recorded outcome. Frame rate and path length can both vary.

Eight earlier empty runs took 83.49–103.48 seconds from request to game start. Each made a bot generation request despite having no bots in play. Those requests took 1.11–2.04 seconds and overlapped preparation. Adding them to the load total would double count time. The logs do not isolate the deployment countdown. The 90–130 second estimate for a complete cold screen was too low.

The first focused attempt stopped on an invalid area-cost argument. It kept the full return delay and restored the runtime. The corrected probe supplies the engine's costs for all 32 areas. Successful screens require a settled mesh, current menu observations, completed output, both disposal signals and a stable profile save to shorten the waits. We kept cold launches because the fill empties the original surface in place, the scanner tracks one world and a second raid cannot yet prove equivalent surface and profile state.

## Local rebuild previews

The [preview tool](https://github.com/nanomoeamezao/PathingFixes-SPT5/blob/navigation-comparison/testing/Scanner/Rebuild.cs) builds a bounded mesh from scene physics colliders in memory after the normal scan. Both test raids verified removal of the temporary registration before returning to the menu.

| Test | Result |
|---|---|
| Shoreline vehicle with Pathing Fixes | The nearest supported edge was 32.14 m short. The straight approach crossed a sniper zone. A build from 35 sources produced floor inside the trigger but no complete connection from the edge. Payment still applies. |
| Streets E8 with stock navigation and exit availability enabled | The edge was 47.04 m short. The direct corridor had standing-clearance, slope and step problems. A build from 299 sources yielded no supported endpoint inside the trigger. |

Neither preview justified a permanent floor change or a link across the gap. These tests cover the sampled approaches. They leave alternate corridors open for investigation.

## Populated raids

The full stack used [ORBIT 1.0.1-test.1](https://github.com/nanomoeamezao/ORBIT-for-SPT-5/tree/9a591240e3c7f4fac62b7a3dcd9d58af40088641), [SAIN 4.5.1](https://github.com/nanomoeamezao/SAIN/tree/cf0a332b121913be3242356a00eebcac118ece91), BigBrain 2.0.0, both repaired navigation plugins and the matching bundle. SAIN extraction stayed off in the disposable preset. [Raid Tools and Raid Observer](https://github.com/nanomoeamezao/SPT-Raid-Tools/tree/19f82e27b7b8c1290e8eff9e87b439da7b8ffc4e) verified live updates and disposal. The [ORBIT observer](testing/observer/OrbitObserver.cs) tracked a return only if the same bot travelled, yielded to SAIN in combat and later resumed an ORBIT objective.

| Map | Active provider | Samples | SAIN bots | Bots in SAIN combat | Returned to ORBIT | Rescues | Unassisted departures |
|---|---|---:|---:|---:|---:|---:|---:|
| Factory day | Waypoints | 120 | 11 | 5 | 1 | 0 | 0 |
| Shoreline | Waypoints | 100 | 32 | 0 | 0 | 0 | 0 |
| Interchange | Pathing Fixes | 100 | 34 | 1 | 0 | 0 | 0 |
| Woods | Pathing Fixes | 100 | 34 | 0 | 0 | 0 | 0 |

These are short observations. A zero in the return column may mean that no qualifying sequence occurred within the sample. The four raids passed the independent SAIN check. Unity logged missing weapon `UtilityOperationEvent` errors once on Factory, six times on Shoreline and three times on Woods. They remain unresolved. The first Interchange launch stopped before the raid during client identity verification. The [runner](https://github.com/nanomoeamezao/PathingFixes-SPT5/blob/navigation-comparison/testing/run.ps1) now waits briefly for missing process information and rejects a different path, a stale start time or an exited process. The table uses the successful retry.

### Controlled solo bot trials

The [controlled observer](testing/observer/BotTrial.cs) checks a measured route and requests a specific exit for an eligible solo bot. It can stage that bot before scoring. Each run keeps the trigger, floor, checkpoint, continuity, eligibility, departure and removal checks. Controlled departures stay separate from the ordinary raid totals.

| Test | Result |
|---|---|
| Ground Zero, Unity free exit | Two controls extracted, travelling 11.48 m and 12.33 m. Both passed seven of seven checkpoints with a native leave signal and confirmed removal. Both used the solo PMC test preset and the original map surface. |
| Lighthouse, Coastal South Road | The recorded corner route with the 16 height adjustments failed the independent floor check twice before staging. The new diagnostic identified segment 13 at approximately (−193.45, 5.25, 435.14). The bot observer samples floor at most 0.4 m apart. Replaying all 89 measured player positions passed those checks. After 134.73 m the bot started extracting inside the bounding box but 0.36 m outside the actual trigger. It had passed 80 of 88 checkpoints and was 0.91 m above the planned endpoint. |
| Streets, E8 | The first bot walked 76.13 m through all 44 checkpoints but failed the arrival check. A repeat stopped at checkpoint 17 after 29.20 m on a movement discontinuity. The diagnostic repeat completed all 44 checkpoints and 76.57 m. Its feet were inside the collider and 0.04 m from the expected height, but the bot was airborne when extraction started. None of these attempts established departure. |

### Testing stricter arrival checks

These two failures came from different conditions. For these exits only, [ORBIT now requires ground contact and the actual collider](Orbit/Navigation/ExfilArrival.cs) in regular extraction mode. [Approach recovery](Orbit/Tasks/Actions/GotoObjectiveAction.cs) no longer forces an outside extraction after a stall at either exit. [The extraction action](Orbit/Tasks/Actions/ExtractAction.cs) checks again during the countdown and at removal. A stalled bot can abandon the exit. The change leaves the activation rules, geometry, trigger shape and other exits alone.

The [regression cases](tests/ExtractionHarness/Program.cs) reproduced both premature countdowns before the fix. They also check a bot leaving the trigger, a failed approach, watchdog removal and a timed-out approach.

On Streets, the same E8 request with the stricter checks produced a controlled extraction. The bot travelled 77.80 m through all 44 checkpoints, with a verified grounded arrival, live leave and removal. This test enabled chance exits and still checked eligibility.

On Lighthouse, we also changed the test endpoint to the first supported entry. The player walked 132.54 m from the same spawn through 79 intermediate checkpoints. The `--measured` export supplied all 81 observed positions, including start and finish. Two raids with ordinary spawns yielded no eligible solo bot. With the separate solo PMC preset the bot walked 137.76 m through all 81 bot checkpoints, entered on supported ground and departed with a confirmed leave and removal. This establishes a controlled departure under those conditions. The new endpoint and solo preset prevent attributing the result solely to the code change.

The Ground Zero solo control on the revised build reached the trigger but stopped on a movement discontinuity. A repeat passed all seven checkpoints over 11.73 m and confirmed extraction. We kept both outcomes. The SAIN observer verified live updates and disposal in the successful controlled raids on all three maps. None of these trials proves autonomous exit selection or squad departure.

The Lighthouse tests also exposed errors outside the arrival checks. On separate runs EFT threw in `BotMemory.set_GoalEnemy` for a boss and a follower. The [existing ORBIT diagnostic](Orbit/Patches/GhostSpawnContactPatch.cs) logged the exceptions and passed them through. One occurred during the successful Lighthouse trial. Other runs logged errors in `AIPlaceLogicPartisan.PlayerWithWorstKarma` and `Player.TryProceed`. Their causes remain unverified.

### Ordinary raids after the arrival fixes

We repeated the populated test with the revised ORBIT client and observer. No bot received an exit assignment from the test tools. These totals exclude the controlled trials above.

| Map | Active provider | Samples | SAIN bots | Bots in SAIN combat | Returned to ORBIT | Rescues | Unassisted departures |
|---|---|---:|---:|---:|---:|---:|---:|
| Streets | Waypoints | 100 | 26 | 0 | 0 | 0 | 0 |
| Lighthouse | Waypoints | 100 | 23 | 2 | 0 | 0 | 0 |
| Factory day | Waypoints | 120 | 12 | 6 | 0 | 0 | 0 |

The first Lighthouse raid ended after 57 of the required 100 active samples. The observer saw disposal before the driver requested an exit. The table uses the completed retry. Both links on the water-treatment door belonged to the game. Unity logged seven missing weapon `UtilityOperationEvent` errors on Streets and three on the Lighthouse retry.

The first Factory repeat completed 120 active samples and returned to the menu, but failed the [independent SAIN check](https://github.com/nanomoeamezao/SPT-Raid-Tools/blob/19f82e27b7b8c1290e8eff9e87b439da7b8ffc4e/observer/verify_sain.py). For Tagilla, one of 89 live muzzle samples put the fire point at the weapon root. None of the 3,933 checks during transform updates reproduced that observation. The [probe](https://github.com/nanomoeamezao/SPT-Raid-Tools/blob/19f82e27b7b8c1290e8eff9e87b439da7b8ffc4e/observer/SainProbe.cs) also recorded one missing weapon event for the Gifter. The cause of the mismatch remains open. This attempt is excluded from the table.

The Factory retry passed with no fallback in 80 live muzzle samples for Tagilla. The Gifter weapon event error recurred and Unity also reported a missing item node. All three raids shown in this table passed the independent SAIN check, including the personality and cleanup checks. None captured a complete return from combat to an ORBIT objective or an unassisted departure during the observation window.

### Regression checks

The extraction harness passed 2,585 checks, the Woods interaction suite passed 105 and the SPT 5 suite passed 23. The report suite passed 35 tests. The staging tests restored all six configurations and verified 11 upstream bundle hashes. The fill and plugin checks also passed. These checks cover the tools and simulated cases. The raid tables use separate in-game observations.

The follow-up passed 62 runner and reporting tests and 22 offline mesh tests. The six staging configurations and 11 upstream hash checks passed again, including interrupted staging and contamination tests. Release builds of the scanner, driver, fill checks and plugin checks completed without warnings or errors. Both check programs passed. Rebuilding with the original assembly version metadata reproduced the final two trial DLLs byte for byte.

### Build identification

The following are SHA-256 prefixes of the tested DLLs. A rebuild from a later commit can change the assembly metadata.

| Component | Prefix |
|---|---|
| ORBIT before and after the two arrival fixes | `32C9C2BC2A1F`, `58267CD82682` |
| SAIN, BigBrain | `DA1A7E603D12`, `FF917A03FC7E` |
| Pathing Fixes, raid driver | `C4E9396B7731`, `063F7D61F593` |
| Waypoints with the door fix, then with rejected-asset cleanup | `BA400EF224EA`, `AB7917F6A60F` |
| Scanner for the primary survey, then corrected checkpoint heights | `FA41C3146207`, `2E2645E8CCDC` |
| Scanner with the separate first-entry check | `72BE83867644` |
| Scanner with the longer walk allowance | `7F9214664AEA` |
| Raid Observer for empty and populated raids | `F2612B9E12C6`, `969EC16BAAD8` |
| ORBIT observer before and after the additional diagnostics | `01DA6538E14F`, `D9F4B6BFAFC9` |
| Follow-up timing comparison, driver and scanner | `B2D5F483D785`, `086BFD2EC837` |
| Two-direction walk and stock repeat, driver and scanner | `B18608DE45B5`, `213735BCC9DB` |
| Final Interchange controls, driver and scanner | `FC77FC9A44A3`, `C1A473F3E5B1` |

The [survey pins](https://github.com/nanomoeamezao/PathingFixes-SPT5/blob/b1486892297f658fa1742dd1f1bd5ca16f5a40a9/testing/stage.ps1#L22-L34) identify all eleven original Waypoints bundles. The [Interchange pins](https://github.com/nanomoeamezao/PathingFixes-SPT5/blob/b1486892297f658fa1742dd1f1bd5ca16f5a40a9/testing/candidate.py) identify the stock asset file, original Pathing Fixes bundle and original manifest. All comparisons use local copies. No derived game files are published.

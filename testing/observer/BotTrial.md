# Controlled ORBIT exit recheck

The test observer can recheck one measured forward route per populated raid. Use the private Candidate runtime with ORBIT and SAIN, and keep SAIN extraction disabled in its disposable preset. The ordinary population observer runs with no controlled bot when you omit the request. Export a verified walk from an attempt folder with `python -B testing/report.py ATTEMPT --bot-trial TARGET ORIGIN --output testing/work/trial.json` in the Pathing Fixes checkout. A forward exit walk must have recorded an outside start and an inside finish. The observer checks these positions against the new live trigger again.

Run the examples from the [Pathing Fixes checkout](https://github.com/nanomoeamezao/PathingFixes-SPT5). Use the scanner's exact exit key, origin key, access state and measured route. Supply the route as a single JSON object with `target`, `origin`, `direction`, `state` and `corners`. Set `direction` to `forward` and `state` to `RegularMode`. Each corner is an object with numeric `x`, `y` and `z`. Include the measured start and the end inside the live trigger. The route must have 2–128 corners and span 4–450 m. Use a bot-accessible origin away from the stationary human player and include the working control route in a separate attempt.

```powershell
.\testing\run.ps1 -Map factory4_day -Mode Populated -Variant Candidate -WithOrbit -BotTrial .\factory-exit.json
```

The observer waits up to 60 seconds after agents arrive for an eligible solo ORBIT bot. Before scoring it can stage that bot at the measured start from elsewhere on the map. The `bot_trial_stage` event records both positions. The test rechecks floor, clearance, borders, mines and the live trigger along the recorded route. A nearby bystander, an unconfirmed landing, a blocked route or an ineligible bot leaves the route unresolved. The observer temporarily prevents sleep and uses ORBIT's existing solo extraction objective, movement and extraction action. Movement may take up to 90 seconds from the scoring start.

On Ground Zero and Lighthouse, a raid may have no eligible solo PMC. For a separate controlled trial, add `-SoloPmcs` to a `Sandbox`, `Sandbox_high` or `Lighthouse` request with `-BotTrial`. This sets the PMC escort counts to zero in the private map for that attempt. It keeps the spawn probabilities, faction checks and entry-side restrictions intact. The runner records the modified map hash and restores the original file at shutdown. The following example uses a previously exported Ground Zero route.

```powershell
.\testing\run.ps1 -Invisible -Map Sandbox -Mode Populated -Variant Candidate -WithOrbit -BotTrial .\sandbox-trial.json -SoloPmcs -PopulatedSamples 35 -Batch sandbox-solo
```

On build 48982 an active exit collider can have Unity's `isTrigger` flag unset. The observer requires a live enabled collider with nonzero bounds and tests both bounds and closest-point containment. This follows the scanner's volume check. The departure still needs all checkpoints, eligibility, grounded arrival, the live leave callback and removal.

Read `orbit.events.jsonl` in the attempt folder. `bot_trial_start` records the start and staging status. `bot_trial_checkpoint` records measured route progress. The terminal `bot_trial` record passes only when its status is `extracted`. It includes the number of ordered checkpoints, observed travel, the live trigger result, the matching bot's native leave signal and removal from the native roster and ORBIT. All other statuses record unresolved or failed attempts. A missing terminal event is incomplete evidence.

The controlled observer supports individual exits that are already active and eligible in ORBIT, including supported exits whose world-event requirements are satisfied. It does not activate gates or switches. Closed keyed gates, unsupported requirements, paid or shared timers, equipment transfers, flares, loot, quests and non-exit interactions need separate evidence. Combat or other loss of ownership, death, rescue, teleport after scoring starts, large movement discontinuities, leaving the measured corridor, or a watchdog removal invalidate the recheck. Navigation completed via a different route also needs a separate measured route.

## Diagnosing a rejected route

On the navigation comparison branch, the [walker and exporter](https://github.com/nanomoeamezao/PathingFixes-SPT5/blob/navigation-comparison/testing/README.md) can supply intermediate floor samples between the original path corners. The bot still checks the entire route before staging. For a test with the matching Waypoints bundle, pass the same `-WaypointsNavmesh` and `-WaypointsDll` inputs to the populated run.

A `bot_trial_obstruction` event identifies the first rejected segment. Segment zero is the starting position. Segment one joins the first two points. The event reports the tested endpoints and distinguishes unsupported floor, danger zones, border bounds, mines and clearance. For a clearance hit, `at` is the point of contact. For a border or mine rejection, it is the start of the tested segment. An intersection with border bounds is a conservative rejection.

If interpolation over uneven ground fails the preflight, export the same verified walk with `--measured` for a separate experiment. This uses the recorded player positions in order. The observer still checks the full path and scores movement by the bot. Trials can fail even after the player reached the same exit.

If extraction starts without a verified arrival, `bot_trial_arrival` records the player's position, destination, bounds check, closest point on the live collider, height difference and grounded flag. A bot can finish every checkpoint and still fail this check. See the [measured cases](../../NAVIGATION-COMPARISON.md).

Prepared by OpenAI Codex.

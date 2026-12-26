# ORBIT 1.0.1-test.1 for solo SPT 5

OpenAI Codex adapted [MrFums' RC1](https://github.com/MrFums/ORBIT-for-SPT-5/tree/8ef881c7b6140817270b3966a3870e039840cd67), based on [Chazut's ORBIT](https://github.com/Chazut/ORBIT). This build targets SPT 5.0.0, EFT 1.3.5.1.48982 and BigBrain 2.0.0. Test on a disposable install. Keep a backup of your mod folders, presets, zones, configuration and profile.

## Install

For the [navigation comparison](NAVIGATION-COMPARISON.md), build [Waypoints for SPT 5](https://github.com/nanomoeamezao/SPT-Waypoints/blob/navigation-comparison/SPT5/README.md) and [Pathing Fixes](https://github.com/nanomoeamezao/PathingFixes-SPT5/tree/main). Copy only the `navmesh` directory from [DrakiaXYZ's 1.9.0 release](https://github.com/DrakiaXYZ/SPT-Waypoints/releases/tag/1.9.0) beside the SPT 5 DLL under `BepInEx/plugins/DrakiaXYZ-Waypoints`. Keep `EnableCustomNavmesh` enabled.

**Customs on EFT 48982** uses the game's mesh with the original 1.9.0 bundle. To try the [tested conversion](https://github.com/nanomoeamezao/PathingFixes-SPT5/blob/main/CUSTOMS-48982.md#try-the-conversion), generate the replacement locally and install it after copying the original bundles. Only `navmesh/bigmap-navmesh.bundle` changes alongside the matching Waypoints DLL. Keep the standard Pathing Fixes room package. The optional Mazuto stairs experiment failed bot movement tests.

The steps below describe the original packaged test build. The separate navigation source archive contains test tools and documentation only.

1. Close the game and server. Install BigBrain and the separate SPT 5 Pathing Fixes package. Disable Questing Bots, Looting Bots, Phobos and other bot controllers or sleep mods. Remove old ORBIT binaries, including any loose duplicate DLLs.
2. To use [SAIN 4.5.1 for SPT 5](https://github.com/nanomoeamezao/SAIN/tree/spt5-48982), install the matching client, server and Waypoints 1.9.0. Turn off **SAIN Extract Behavior** in the active preset and restart. Leave the SAIN combat and squad priorities at 20 and 22, above ORBIT at 19. Without SAIN, native combat remains available.
3. Extract both folders from this ZIP to the SPT root. The pair is `BepInEx/plugins/ORBIT/ORBIT.dll` and `SPT_Runtime/user/mods/ORBIT/Orbit.Server.dll`. The latter contains the Blazor editor and zone resources. Keep existing user settings. Verify the SHA-256 sidecar before installing.
4. Start the server and client. Check the ORBIT log version and the server's ORBIT page. Keep all scanner, driver, observer and test files outside your play install.

To roll back, close both processes, remove this pair and restore the previous matching client and server along with backed-up settings. Restore the prior SAIN extraction setting if you stop using ORBIT. Restore Pathing Fixes separately, accounting for other mods that require it.

## What changed

- SAIN combat and squad actions block conflicting movement and Ghost admission. ORBIT checks the current brain layer when notifications arrive late. Its personality lookup reads the assigned SAIN value, including Mixer choices.
- OpenAI Codex adapted [rootdarkarchon's PR 24](https://github.com/Chazut/ORBIT/pull/24) to check patrol connectivity, reset stale failures after 3 m of leader movement and expand the search once after three failed local Scav dispatches. RC1's neighbour search and forward-verified route stitching remain in use. When reverse sampling fails, ORBIT can continue from a partial endpoint after checking the forward leg. Door events invalidate in-progress stitching. A failed search retains the original partial path. No anchors means ordinary patrol remains available.
- The [SAIN PR 83](https://github.com/Chazut/SAIN/pull/83) transfer guard also applies to ORBIT shared exits. An unrelated departure must not reveal a secret exit by simulating an item transfer.
- The extraction approach limit remains 30 m. A path to an approach point alone cannot confirm an extraction.
- The server zone editor now uses the same JSON file picker as the home page. The client uses .NET 10's built-in interpolated string handler attribute.

## Verification scope

This is an experimental solo build. All 15 solo .NET 10 regression programs passed. In an invisible Factory raid, the Personality Mixer assigned Rat to all five PMCs and ORBIT resolved all three PMC leaders to Cautious. In a separate Interchange raid four bots woke from Ghost Mode. Across those two raids ORBIT was inactive for all 155 sampled SAIN combat-layer observations. The gifter logged magazine animation errors. Inventory gains alone do not identify their source.

The separate `ORBIT-navigation-SPT5-48982-source.zip` contains OpenAI Codex's scanner, walker and observers, the fork writeup and the map report. The reported tests used software rendering and isolated profiles. Normal GPU performance, Fika, every interaction and long-term stability remain unverified. Keep these tests separate from routine play.

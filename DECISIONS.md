# DECISIONS.md — Sky Bot

## Week 10 — Three Enemy Types

2026-11-9 Asked for a mouse/touch orbit camera and a fixed centre crosshair. Shots first went along the camera pitch into the ground; changed to "raycast from screen centre, bullet flies from muzzle to that point" + over-the-shoulder offset so the hero does not cover the crosshair.
2026-11-9 Lowered jump 6 → 5 (≈1.8 m → 1.27 m). Level steps were too high after that, so I re-heighted them (max rise ≤ 0.7 m). Also: ramp blocked jumping because the code required velocity.y ≤ 0.1 — replaced with a 0.25 s jump cooldown.
2026-11-10 Shooting while running bowed the head and raised the rifle (firing clip over a leaning run). Removed the firing clip, added an aim-walk blend tree (walk/back/strafe) and a chest aim correction toward the crosshair.
2026-11-10 Asked for three enemies with FSMs: Patroller (Patrol/Chase/Search/WindUp/Attack/Cooldown), Shooter (Guard/Aim/Fire/Cooldown/Retreat), Charger (Idle/Track/WindUp/Charge/Stunned/Recover). Shared EnemyBase only senses (distance + angle + Raycast); behaviour is separate per enemy. Attacks start only when the enemy is on screen.
2026-11-10 Changed the design myself: the first version had only one enemy that shoots. Now: Rifleman (Swat skin, walks, chases and shoots), Machine gun (cannot move, bursts of 8, turns slowly while firing so you can run sideways), Brawler (Swat skin + Boxing clip, runs 6.5 m/s vs Rifleman 2.8, punches up close). My hero is now Y Bot so enemies are easy to tell apart.

## Playtest (Android phone, 2 testers)

| Tester | Tries | What killed them most |
|---|---|---|
| Tester 1 (friend) | 3 | Brawler — the punch came too fast, no time to step back |
| Tester 2 (friend) | 4 | Machine gun — could not escape the burst by running sideways |

Changed numbers after playtest (old → new):
- Brawler windUp 0.45 s → 0.6 s — testers saw the red flash but could not react in time. Now stepping back works.
- Machine gun burstTurnSpeed 55°/s → 40°/s — the burst followed the player too well, so running sideways did not help. Now the dodge works.

Result: both testers finished the level on the next try and said the enemies felt fair.

## Week 11 — Data and Saves

2026-11-13 Asked the agent to move every balance number into ScriptableObjects. It made PlayerStats, one EnemyStats base + RiflemanStats / MachineGunStats / BrawlerStats, BossStats, ItemValues. The asset values are copied from the old prefab/scene values (MachineGun maxHp 4, view 16 m / 140°; Brawler maxHp 2), so the game plays the same as after the week-10 playtest.
2026-11-13 Boss phase 2 used to do `pause *= 0.5f` on its own field. With a ScriptableObject that would change the asset forever in Play Mode, so Boss copies the numbers in Start and changes only the copy.
2026-11-15 Levels: one LevelData asset per level (number, name, scene, goal, time, enemy spawn points with patrol points, hazard waves). The same LevelRunner script is in every level scene and builds the level from the asset; the platforms stay in the scene. The Outpost enemies and the Level1/Level 2 rock spawners were moved from the scenes into Level_01..03.
2026-11-17 Save: JsonUtility to persistentDataPath/save.json (no BinaryFormatter, no PlayerPrefs any more). Dictionary is skipped by JsonUtility, so best scores are a List<LevelRecord>. try/catch + Repair() → a broken or edited file gives defaults, never a crash. Saves after a level, on settings change (0.5 s delay so the slider does not write every frame), in OnApplicationPause(true) and on quit.
2026-11-17 Removed SurvivalTimer.cs and SpawnerRamp.cs — not used in any scene since week 9 and full of hard-coded numbers.

## Week 12 — Sound Pass

2026-11-20 Asked the agent for a sound layer. Before, the game had no level music, no UI / lose / wind-up sounds, and `ApplyAudio` set the volume of every looping AudioSource directly. Now one AudioMixer (Master → Music/SFX) is used, and every AudioSource is routed to a group by `SoundPassBuilder`.
2026-11-20 The first design exposed the volume of the same group that the Paused snapshot changes. An exposed parameter is no longer controlled by snapshots, so the pause would have stopped working after the player moved the slider. Split each branch into a slider group (Music / SFX) and a mix group (MusicBus / SfxBus) that the snapshots control.
2026-11-22 Volume slider is linear 0..1, but the mixer is in dB: `Log10(v) × 20` (0.5 → −6 dB). 0 is treated as −80 dB (Log10(0) = −infinity). The value is saved in save.json, and the smoke test reloads the file to check it.
2026-11-22 Pause used `AudioListener.pause`, which also stopped the music. Now the music sources ignore the listener pause and the Paused snapshot makes the music quieter (−16 dB + lowpass 700 Hz). The mixer runs on unscaled time, because `timeScale = 0` would freeze the snapshot fade.
2026-11-22 The first smoke test said "music restarted" between levels. The real cause was the test: it read the track time 2 frames after the scene load, while the crossfade was still running. The test now waits for the crossfade to finish. The wind-up sound plays with pitch 1 (not random) so the player learns it. Hits, jumps, coins and shots get pitch 0.92–1.08 and/or a second clip.

2026-11-24 Renamed the game from Sky Bot to Cloud Strike: the hero is now a soldier with a rifle fighting at outposts, so "Bot" did not fit. Changed productName, package id (com.kemel.cloudstrike), menu title, APK name and the Tools menu.
2026-11-24 Only the Outpost had enemies. Asked the agent to add enemies on the platforms in every level. Each level now gets a NavMesh baked only from the Ground layer, so Riflemen and Brawlers cannot walk off an island. Enemy positions are in LevelData (Level_02..04), and the smoke test checks that every enemy is on the NavMesh with ground below it.
2026-11-24 The Outpost was a walled yard on flat ground, which did not fit the name "Cloud Strike". It is now three floating islands joined by bridges, with a low parapet and a pale sky below the horizon. The zones, covers and enemy spots stayed the same, so Level_01 did not change. Scenes were renamed in play order (Level1_Outpost … Level4_BossArena) with MoveAsset, so the GUIDs and links stay.

## Week 13 — Juice Pass

2026-11-27 Asked the agent for particles on the important moments. It wanted to Instantiate a new particle prefab on every hit. Changed to one `Juice` manager with a small pool per effect (Hit, Muzzle, Pickup, Heal, Death, Land, Win, Hurt), made when the game starts — the first hit had a visible hitch because the pool was made on first use. Gameplay scripts only call `Juice.Play(kind, position)`.
2026-11-27 Hit flash is a Shader Graph (`CS_HitFlash`): base = lerp(texture × color, flash color, amount), emission = flash × amount × (fresnel + 0.4), so bloom catches it. The flash is set with a MaterialPropertyBlock, not by changing the material, so no new material per hit. The enemy wind-up (red) uses the same channel and stays on with FX OFF, because it is gameplay, not decoration.
2026-11-28 Hit stop first used `Time.timeScale = 0`. CameraFollow and the crosshair treat 0 as "paused" (cursor unlocked for a frame). Now hit stop uses 0.05, ends on the unscaled clock and never touches time while PauseMenu.IsPaused. The smoke test checks: after hit stop, after pause + hit stop, and after a scene reload in the middle of a 10 s hit stop → timeScale is always 1.
2026-11-28 The levels still had the URP template "Global Volume" (bloom 0.25, vignette, Neutral). Disabled it and made one `JuiceVolumeProfile`: bloom threshold 1.05 so only HDR sparks and the flash glow (the sky does not), bloom at ¼ resolution without high-quality filtering for the phone, vignette 0.24 (UI is an overlay, so the controls are never darker).
2026-11-29 Readability: particle size is capped at ¼ of the screen (`maxParticleSize`), death smoke at 0.2, landing dust at 0.15, so effects never cover an enemy or a button. Android runs at 30 FPS by default — `targetFrameRate = 60`. The FPS label (bottom centre) also toggles FX on/off for the before/after video (F1 on PC).
2026-11-29 In play the tops of the platforms were white. Cause: the sun (Directional Light) has intensity 2, so a lit platform is ~1.6 in HDR, above my bloom threshold 1.05 — bloom glowed the whole floor. Threshold 1.05 → 1.8, intensity 0.55 → 0.45, contrast 12 → 8, post exposure 0.05 → 0; sparks and the hit flash went from ×2 to ×3 HDR so they still bloom.

## Before the defense — clean-up and design

2026-12-06 Asked the agent to check weeks 8–13 against the assignment pages, make the code shorter and remove the comments. It moved the shared enemy parts (waypoint patrol, laser, firing a projectile, stop on the NavMesh) into EnemyBase; Rifleman, Machine gun and Brawler keep their own state machines. Field names stayed the same, so the prefabs, scenes and the data assets did not lose their links.
2026-12-06 Found a bug: "Hero color" in Settings did nothing, because PlayerProfile.colors was an empty list in every scene. The palette is now in the code (Sky, Green, Gold — the same order as the dropdown).
2026-12-06 Falling off the map used to reload the scene at once from Movement. Now only Health handles it: lose sound + "You lose!" + reload, the same as losing the last heart.
2026-12-06 Design: the menu screens were flat navy. Added a design pass (sky gradient with clouds, rounded buttons with a shadow, see-through panels, title shadow). The Outpost "Enemies: 0 / 6" text was cut off (plate 320 px) — plate is now 470 px. Lost hearts stay as dark hearts and the last one pulses, so the player sees the danger.

2026-12-06 Level look: every level was flat teal or green boxes. Added Tools → Cloud Strike → Dress Levels (LevelDressPass). Each level has its own theme: Outpost day, Sky Islands spring, Spike Bridge golden hour, Boss Arena dark stone with lava edges and a dusk sky. Platforms get a grass top, rock under the islands, small bushes, stones and flowers on the edges, and a sea of clouds below. Nothing new has a collider, so NavMesh, jumps and enemy sight do not change. Decorations stay 1.5 m away from enemy spawn and patrol points. The sky horizon turned yellow-green with Bloom, so the sky exposure went down to 1.05.
2026-12-07 Fixed the dressing on tilted platforms: the grass top used the world axes, so on the Sky Islands ramp (tilted 20°) it stuck out sideways. It now uses each platform's own rotation, and tilted platforms get no decorations on top.
2026-12-07 Outpost redesign: the start area is now its own small island joined by a bridge, so the player sees the sky from the first second. The grey parapets became wooden fences; they keep an invisible collider (1 m), so the player still cannot fall off during a fight. Walls are now warm stone and covers are wooden crates. Every level also got 14 small floating islets with trees around it, with no colliders. Enemy positions, patrol points, coins and the gate did not move, and the NavMesh was rebaked.
2026-12-07 Feedback: Outpost should look like Sky Islands and Spike Bridge. Removed the side fences, their invisible colliders and the bridge ropes. The islands are open now, like the other levels: falling off is possible and counts as a loss. Kept the fort walls and covers, because they block enemy sight (week 10).

## Weeks 14–15 — Release Sprint

2026-12-08 Asked the agent for AdMob with three ad types. It put the banner on the whole "Main menu" scene, so the banner would cover the BACK button in Settings and Level Select. Now a `BannerSpot` sits only on the main panel and the Win panel: the banner shows when that panel is open and hides in levels and under other panels. All ad unit ids and the app id are Google TEST ids, and the smoke test fails if any id is not from the test publisher.
2026-12-08 Rewarded ad: the bonus (+1 heart for the next level) is given only inside the user-earned-reward callback, never when the ad closes. The bonus is saved in save.json (`bonusHearts`, max 1), `Health` takes it in Awake, and the HUD got a 4th heart. Interstitial only in `LevelRunner.LoadNext` through `AdsManager.BetweenLevels(next)`, at least 180 s apart; if no ad is loaded the next level loads at once.
2026-12-08 Pooling: bullets and enemy projectiles used Instantiate/Destroy, and `EnemyProjectile` called `SphereCastAll` (a new array every frame). Now `Pools` (UnityEngine.Pool.ObjectPool, one pool per prefab), 24 bullets made at level start, release on hit or after the life time, and `SphereCastNonAlloc`. Smoke test: 120 shots = 1 new object with POOL ON, 120 with POOL OFF. The POOL button next to FPS (F2 on PC) switches it for the Profiler before/after.
2026-12-08 Languages: one table `Resources/Localization/strings.txt` (key = English text, columns en/ru/kk), `LocalizedText` on 54 scene texts, `Loc.F()` for texts made in code. The agent first put LocalizedText on the hero colour dropdown and the player name — that would overwrite the chosen colour and name, so they are excluded and the dropdown options are translated in `ProfileSettings`. The help text still said "boss in level 3" — fixed to level 4.
2026-12-08 Font: Noto Sans (OFL) SDF with ә ғ қ ң ө ұ ү һ і. The first font asset was saved with an empty glyph table because "Clear Dynamic Data On Build" was on; turned it off and the 187 needed letters are pre-made in the atlas. The enemy state labels (prefabs) also use it and are translated.
2026-12-08 Build: signed AAB (IL2CPP, ARM64, versionCode +1 per build) from Tools → Cloud Strike → Release. The upload keystore and its passwords are in %USERPROFILE%/Keystores, outside the repository; `.gitignore` blocks *.keystore, *.jks and the password file, and the build stops if the keystore is inside the project.

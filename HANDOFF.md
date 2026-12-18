# Valheim mod handoff • 2026-12-17

## Goal

Build a collection of Valheim mods in `C:\Users\conner\Desktop\valheim-chobani`. The first mod, **AllTheGunz**, adds low-poly, pixel-textured firearms and ammunition using BepInEx, Harmony, Jötunn and Unity. Current focus is polishing the user-selected **Ironwatch** carbine. The user tests builds in Valheim and shares MP4 clips for review.

**Preserve the current camera offset and pistol animations.** The user has repeated both preferences. Keep the current brass appearance, firing rate, muzzle flash and reload timing unless asked to change them.

## Current Progress

- **0.3.3 is built and installed.** Local DLL and bundle hashes matched the installed files at handoff. Startup logs confirmed all four items registered. The user tested this build in game.
- **Git baseline** — The 0.3.3 commit includes Ironwatch source, carbine art, packaging scripts and this handoff. The earlier pistol-only baseline was `cc34ce7` (0.1.7). Run `git status -sb` before editing and preserve any newer work.
- Hold right mouse to aim. Tap left mouse to fire or hold for Ironwatch automatic fire at a target 10 shots/sec. **Y** reloads. The pistol stays semi-automatic. The hotbar HUD shows loaded and reserve counts, flashes at three rounds and shows reload progress.
- `Pistol9mm` uses `Ammo9mm`, 15 rounds, 1.2 s reload. `Ironwatch` uses `Ammo556`, 30 rounds, 1.6 s reload. Both currently have 300 durability with one point of wear per shot. Inventory supplies each shot once. Reload resets a per-item spent-round counter.
- Latest review was of `C:\Users\conner\Videos\2026-12-17 21-45-27.mp4`. At **12.6 s** the HUD says “Ironwatch broke” and the character appears to punch. At **29.75–31.15 s** the new grip stays in place and smaller brass is visible tumbling right. At **34.3–35.1 s** the magazine exchange is clear, though fingers look open around the magazine. Grass obscures ground bounces. No gameplay edits followed this review.

### Source map

All C# files below live in [AllTheGunz/src](AllTheGunz/src). [README.md](README.md) covers the build, art pipeline, controls and manual tests.

| Files | Responsibility |
| --- | --- |
| `Plugin.cs`, `Items.cs`, `Visuals.cs`, `BundledModel.cs` | Version, item registration, recipes, shared durability setup, embedded icons, model attachment and shot cues |
| `Magazine.cs`, `IronwatchFire.cs`, `PistolAim.cs` | Shared input routing, cooldown, ammo and reload gates, rifle attack events and shared aim handling |
| `IronwatchPose.cs`, `IronwatchGrip.cs`, `ArmPose.cs` | Rifle pose, recoil, magazine motion, finger joints and shared two-bone arm solver |
| `IronwatchBrass.cs`, `IronwatchMuzzle.cs`, `ReloadFeedback.cs` | Local casing pool, flash, smoke, reload cues and casing pings |
| `IronwatchCamera.cs`, `PistolPose.cs`, `ReloadPose.cs` | Protected by current user preferences. Leave the camera and pistol behavior intact. |

## What Worked

- The dedicated rifle pose runs after locomotion. Wrist and finger rotations follow the actual player skeleton, blend out for the reload and restore on exit. The local left-hand Y axis follows the fingers and Z runs through the palm. `Magazine.ReloadProgress` synchronizes movement, HUD and sounds.
- Ironwatch uses a unique suppressed animation trigger and Valheim's validated `StartAttack`, then calls `OnAttackTrigger` once for ammo, wear and projectile creation. The rifle charges stamina explicitly because it bypasses the vanilla animation. Preserve the single-consumption path.
- A pool of 32 local casing meshes with gravity, scenery sweeps and a three-second lifetime made ejection visible. Version 0.3.3 shrank them by 35% and reduced emission by 80%. The latest clip supports keeping those values.
- Windows PowerShell builds work with the cached dependencies in `.deps`, .NET Framework 4.7.2 references and the older C# compiler. Keep syntax C# 5 compatible. Blender and the existing UnityPy packaging scripts produced the installed bundle. The user chose project/build scripts only for Unity. No Editor install is needed for C# changes.
- Previous temporary simulations covered held fire, release, capacity, reload timing, resume and pistol input. The harness was session-only. Startup checks and simulations do not verify poses in game. Multiplayer is unverified.

## What Didn't Work

- Reusing pistol poses and the vanilla Arbalest firing animation caused a full-body dip, leg movement and obscured reloads. The original particle brass was hard to see. The first mesh version was oversized and glowed too strongly.
- **G** conflicts with another menu and **R** holsters. Keep **Y**.
- The clip suggests holding attack through weapon break can pass input to unarmed combat. The clip cannot establish the exact input state. Verify the cause before implementing a fix.

## Next Steps

**These are recommendations from the last review, pending user direction.**

1. Reproduce the break while holding fire. Inspect `Magazine.FireInput` and the transition from Ironwatch to unarmed. If confirmed, block only residual held or queued attack input after a rifle break until release. Verify fresh clicks, normal unarmed combat, weapon switching, death and pistol use still work.
2. If approved, increase only Ironwatch durability to 1,500 (50 magazines). In `Items.RegisterPair(bool rifle)`, set both maximum and initial durability conditionally. Preserve the pistol's 300. Check existing saved rifles separately from fresh spawns.
3. Add a distinct magazine finger pose during the `grasp` phase, easing back into the current handguard grip. Fine-tune cheek contact using rifle pose adjustments only. Keep the shoulder camera and pistol files unchanged.
4. For any accepted implementation, update the plugin version and README, build, test and review another close-up clip. Keep review-only requests separate from implementation.

### Build and test on this PC

1. From the repo root run `.\AllTheGunz\build.ps1` and `git diff --check`. The build includes all `src\*.cs`. Outputs live in `AllTheGunz\bin\`.
2. For installation, check `Get-Process valheim -ErrorAction SilentlyContinue`. If running, let the user save and exit. Back up the installed DLL in a new versioned folder under `.deps` before replacing it. Previous backup `.deps\backup-0.3.2` contains the version before 0.3.3.
3. Game root is `F:\SteamLibrary\steamapps\common\Valheim`. Copy `AllTheGunz.dll` into `BepInEx\plugins\AllTheGunz\` and verify hashes. Keep the installed extensionless `allthegunz` bundle for code-only updates. Game-folder writes and Steam launch may require sandbox escalation.
4. Steam already has `-console` enabled. Launch Valheim (Steam app 892970) and check `BepInEx\LogOutput.log` for the expected version, item registrations, HUD initialization and Harmony errors. Leave world entry and gameplay testing to the user.
5. In single-player, use F5 and enter each command separately.

```text
devcommands
spawn Ironwatch
spawn Ammo556 90
spawn Pistol9mm
spawn Ammo9mm 60
```

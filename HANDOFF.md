# Valheim mod handoff • 2026-12-18

## Goal

Build a collection of Valheim mods in `C:\Users\conner\Desktop\valheim-chobani`. The first mod, **AllTheGunz**, adds low-poly, pixel-textured firearms and ammunition using BepInEx, Harmony, Jötunn and Unity. The **9mm pistol** animation pass is complete. The user tests builds in Valheim and shares MP4 clips for review.

**Preserve the Ironwatch camera offset and rifle behavior.** The user has moved on to the pistol. Keep the current brass appearance, firing rate, muzzle flash and reload timing unless asked to change them.

## Current Progress

- **0.5.3** adds a muzzle-down right-hip holster, a wraparound leather belt, higher and closer pockets, and movement-dependent clearance for the stowed Nightguard. The DLL and bundle from 0.5.2 are backed up in `.deps/backup-0.5.2`. The waist, holster and pockets share the updated NightguardPouch asset. Use `Art/Shields/pouch.py` before rebuilding the bundle if their geometry changes.

- **0.5.2** installs a two-slot hip pouch for Nightguard + pistol, a belt handoff, a paired hotbar prompt and small sprint, viewport and stow adjustments. The previous DLL and bundle are in `.deps/backup-0.5.1`. The new bundle contains six model streams for five items. Rebuild the accessory with `Art/Shields/pouch.py`. Check two successive reloads in profile, guarded fire and empty-magazine HUD timing in-world.

- **0.5.1** adds upright back carry, walking sway, a centered guard, a paired firing pose and belt reload. The previous build is in `.deps/backup-0.5.0`. No bundle change. `NightguardBlock.cs` scales the equipped shield's block power during the 0.35 seconds after each actual pistol shot. Test Left Alt + right mouse with left-click shots, then compare a frontal hit during recoil against a full block after recovery. Also check R holstering, Y reloading and standalone pistol behavior.

- **0.5.0** adds Nightguard from `AllTheGunz/Art/Shields`. The verified DLL and five-model bundle are installed. Startup logged the matching icon, model, all five items and HUD. The 0.4.4 DLL and bundle are backed up under `.deps/backup-0.4.4`.
- Test `spawn Nightguard` with the pistol. Right-click aims, left-click fires, Y reloads and Left Alt + right-click uses vanilla blocking. Check both equip orders, grip alignment, transitions and stamina against a hit. The visual pose and combat still need in-world confirmation.

- **0.4.4 is built and installed.** The final pistol magazine has an 89.7 mm gunmetal body with steel bevels, a lower support grip and a 12 mm seating press. Checked 2,402 reload timing samples. The in-game appearance remains unverified.
- **Git baseline** — The 0.3.3 commit includes Ironwatch source, carbine art, packaging scripts and this handoff. The earlier pistol-only baseline was `cc34ce7` (0.1.7). Run `git status -sb` before editing and preserve any newer work.
- Hold right mouse to aim. Tap left mouse to fire or hold for Ironwatch automatic fire at a target 10 shots/sec. **Y** reloads. The pistol stays semi-automatic. The hotbar HUD shows loaded and reserve counts, flashes at three rounds and shows reload progress.
- `Pistol9mm` uses `Ammo9mm`, 15 rounds, 1.2 s reload. `Ironwatch` uses `Ammo556`, 30 rounds, 1.6 s reload. The pistol has 300 durability and Ironwatch has 1,500 with one point of wear per shot at default settings. Inventory supplies each shot once. Reload resets a per-item spent-round counter.
- The previous Ironwatch review was of `C:\Users\conner\Videos\2026-12-17 21-45-27.mp4`. At **12.6 s** the HUD says “Ironwatch broke” and the character appears to punch. At **29.75–31.15 s** the new grip stays in place and smaller brass is visible tumbling right. At **34.3–35.1 s** the magazine exchange is clear, though fingers look open around the magazine. Grass obscures ground bounces. Version 0.3.4 addresses this review with a magazine grip, closer cheek alignment, increased rifle durability and an input guard.

### Source map

All C# files below live in [AllTheGunz/src](AllTheGunz/src). [README.md](README.md) covers the build, art pipeline, controls and manual tests.

| Files | Responsibility |
| --- | --- |
| `Plugin.cs`, `Items.cs`, `Visuals.cs`, `BundledModel.cs` | Version, item registration, recipes, shared durability setup, embedded icons, model attachment and shot cues |
| `Magazine.cs`, `IronwatchFire.cs`, `PistolAim.cs` | Shared input routing, cooldown, ammo and reload gates, rifle attack events and shared aim handling |
| `IronwatchPose.cs`, `IronwatchGrip.cs`, `ArmPose.cs` | Rifle pose, recoil, magazine motion, finger joints and shared two-bone arm solver |
| `IronwatchBrass.cs`, `IronwatchMuzzle.cs`, `ReloadFeedback.cs` | Local casing pool, flash, smoke, reload cues and casing pings |
| `IronwatchCamera.cs`, `PistolPose.cs`, `ReloadPose.cs` | The rifle camera stays separate. PistolCamera.cs and PistolGrip.cs handle the new pistol-only view and hand poses. The pistol uses a separate instance of the shared brass pool configured for 9mm. |

## What Worked

- The dedicated rifle pose runs after locomotion. Wrist and finger rotations follow the actual player skeleton, blend out for the reload and restore on exit. The local left-hand Y axis follows the fingers and Z runs through the palm. `Magazine.ReloadProgress` synchronizes movement, HUD and sounds.
- Ironwatch uses a unique suppressed animation trigger and Valheim's validated `StartAttack`, then calls `OnAttackTrigger` once for ammo, wear and projectile creation. The rifle charges stamina explicitly because it bypasses the vanilla animation. Preserve the single-consumption path.
- A pool of 32 local casing meshes with gravity, scenery sweeps and a three-second lifetime made ejection visible. Version 0.3.3 shrank them by 35% and reduced emission by 80%. The latest clip supports keeping those values.
- Windows PowerShell builds work with the cached dependencies in `.deps`, .NET Framework 4.7.2 references and the older C# compiler. Keep syntax C# 5 compatible. Blender and the existing UnityPy packaging scripts produced the installed bundle. The user chose project/build scripts only for Unity. No Editor install is needed for C# changes.
- Previous temporary simulations covered held fire, release, capacity, reload timing, resume and pistol input. The harness was session-only. Startup checks and simulations do not verify poses in game. Multiplayer is unverified.

## What Didn't Work

- Reusing pistol poses and the vanilla Arbalest firing animation caused a full-body dip, leg movement and obscured reloads. The original particle brass was hard to see. The first mesh version was oversized and glowed too strongly.
- **G** conflicts with another menu and **R** holsters. Keep **Y**.
- The clip suggests holding attack through weapon break can pass input to unarmed combat. The clip cannot establish the exact input state. The 0.3.4 guard watches Humanoid.DrainEquipedItemDurability and filters held primary input after the rifle breaks.

## Next Steps

1. Compare 0.5.3 with the 18-42-14 footage. Check holstered pistol placement with and without Nightguard, elbows and knees during a sprint, and the pouch on two consecutive reloads. Verify the empty-magazine prompt with the pair equipped. The clip showed a partial reload.
2. Verify newly spawned and repaired rifles have 1,500 durability. Existing rifles may retain their old saved durability until repaired.
3. Confirm a held trigger cannot cause a punch on breakage. Check fresh attacks after release, normal weapon swaps and pistol behavior.

### Build and test on this PC

1. From the repo root run `.\AllTheGunz\build.ps1` and `git diff --check`. The build includes all `src\*.cs`. Outputs live in `AllTheGunz\bin\`.
2. For installation, check `Get-Process valheim -ErrorAction SilentlyContinue`. If running, let the user save and exit. Back up the installed DLL in a new versioned folder under `.deps` before replacing it. The previous DLL is in `.deps\backup-0.4.3`.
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

# valheim-chobani

Each mod has its own build, plugin code, and art directory.

## AllTheGunz 0.6.2

AllTheGunz adds the 9mm pistol and the Ironwatch carbine. Each uses its own ammo and projectile prefab.
The pistol uses one equipment slot. The character carries it low, braces it with a free left hand when aiming and keeps a one-handed grip when the left hand is occupied. Each shot drives a short wrist kick, a muzzle flash and a moving slide.
All eight items use transparent inventory icons rendered in Blender.

![AllTheGunz Blender preview](AllTheGunz/Art/Preview.png)

### Project layout

| File | Purpose |
| --- | --- |
| [Plugin.cs](AllTheGunz/src/Plugin.cs) | BepInEx entry point, Jötunn dependency, config, patch lifetime |
| [Items.cs](AllTheGunz/src/Items.cs) | Item clones, ammo type, projectile and Forge recipes |
| [Magazine.cs](AllTheGunz/src/Magazine.cs) | Firearm input, shot counter, reload and cooldown |
| [Visuals.cs](AllTheGunz/src/Visuals.cs) | Optional AssetBundle models, animator triggers, sound and flash |
| [PistolGrip.cs](AllTheGunz/src/PistolGrip.cs) | Support hand, magazine grip and seating tap |
| [PistolCamera.cs](AllTheGunz/src/PistolCamera.cs) | Pistol-only shoulder view and collision checks |
| [PistolPose.cs](AllTheGunz/src/PistolPose.cs) | Pistol hand alignment and aiming |
| [ArmPose.cs](AllTheGunz/src/ArmPose.cs) | Shared arm geometry and easing functions |
| [IronwatchFire.cs](AllTheGunz/src/IronwatchFire.cs) | Automatic trigger, attack events and stamina |
| [IronwatchMuzzle.cs](AllTheGunz/src/IronwatchMuzzle.cs) | Local flash and smoke |
| [IronwatchBrass.cs](AllTheGunz/src/IronwatchBrass.cs) | Pooled casing meshes, scenery collisions and impact sounds |
| [IronwatchGrip.cs](AllTheGunz/src/IronwatchGrip.cs) | Support wrist and finger poses that blend out during magazine changes |
| [IronwatchPose.cs](AllTheGunz/src/IronwatchPose.cs) | Rifle carry, shoulder aim, recoil and magazine animation |
| [IronwatchCamera.cs](AllTheGunz/src/IronwatchCamera.cs) | Right shoulder view while aiming the rifle |
| [ReloadPose.cs](AllTheGunz/src/ReloadPose.cs) | Local reload animation, arm movement and model part tracks |
| [AmmoHud.cs](AllTheGunz/src/AmmoHud.cs) | Ready rounds, spare ammunition and reload progress under the equipped slot |
| [HudArt.cs](AllTheGunz/src/HudArt.cs) | Weathered metal panel and bright 24×24 reserve icon |
| [ReloadFeedback.cs](AllTheGunz/src/ReloadFeedback.cs) | Synthesized reload sound cues |
| [PistolAim.cs](AllTheGunz/src/PistolAim.cs) | Hold-to-aim input and camera-facing movement |
| [Art](AllTheGunz/Art) | Blender scenes, generation scripts, FBX exports and pixel textures |
| [Unity/Editor](AllTheGunz/Unity/Assets/Editor) | Optional Windows AssetBundle builder |

### Build and install on Windows

1. From the repository root run the command below in PowerShell. The default game directory is
   `F:\SteamLibrary\steamapps\common\Valheim`. Pass `-ValheimDir 'C:\path\to\Valheim'` to override it.

   ```powershell
   .\AllTheGunz\build.ps1
   ```

2. Install [BepInExPack Valheim](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/) and
   [Jötunn](https://thunderstore.io/c/valheim/p/ValheimModding/Jotunn/) in the same game profile.
   Copy `AllTheGunz\bin\AllTheGunz.dll` and the `allthegunz` AssetBundle into that profile's `BepInEx\plugins\AllTheGunz\`.
   Create the folder if needed. Without the bundle the game uses vanilla models with custom icons.
3. Add `-console` to the Steam launch options, start the modded profile, enter a single-player test world
   and press **F5**. See [Valheim's developer mode guide](https://valheim.com/support/how-to-enable-developer-mode/).
   Enter each line separately.

   ```text
   devcommands
   spawn NightguardHelmet
   spawn NightguardChest
   spawn NightguardLegs
   spawn Nightguard
   spawn Pistol9mm
   spawn Ammo9mm 60
   spawn Ironwatch
   spawn Ammo556 90
   ```

4. Equip either weapon. Hold **right mouse** to raise it and face the crosshair. Tap **left mouse** for one shot or hold it for automatic fire with Ironwatch. The pistol remains semi-automatic. Release right mouse to lower it. **Y** reloads and can be changed in
   `BepInEx\config\com.chobani.allthegunz.cfg`. Check `BepInEx\LogOutput.log` for
   `Registered Pistol9mm, Ammo9mm, Ironwatch, Ammo556 and Nightguard.` if the console cannot find the items.

### Nightguard riot armor

Equip each piece independently. Each provides 18 armor and 1,500 durability at quality 1.
The level 2 Forge recipes each use 2 Coal plus the materials below.

| Slot | Iron | Leather scraps | Movement |
| --- | ---: | ---: | ---: |
| Helmet | 8 | 3 | No change |
| Chest | 14 | 6 | −4% |
| Legs | 12 | 5 | −4% |

Test the stowed shield and pistol with R, guarded shots and the Y belt reload.
Switch to Ironwatch to check stock placement and the support hand during sustained fire.
The chest adjusts the harness and stock, and the legs lift the pistol belt.
Removing the relevant piece restores normal placement.

The selected [Nightguard models](AllTheGunz/Art/RiotArmor) use rigid joint attachments.
The chest supplies the black combat shirt and articulated glove texture. The legs
supply matching trousers and reinforced soles. These layers use the native body
material slots so changing either item clears its fabric independently.
Run `RiotArmor/icons.py` and then `Art/export_meshes.py` in Blender background mode.
Run `Art/pack_bundle.py` with UnityPy or use the Unity Editor builder after mesh export.
Rebuild the DLL to embed the icons. The two alternate styles remain design options only.

### Nightguard riot shield

Stowing the pistol puts it muzzle-down in a leather holster on the right hip, with or without Nightguard. The shield rides upright on the back and tilts away from the legs during movement. The belt, holster and magazine pockets share one mesh asset with separately visible parts.

With the pistol and Nightguard drawn, the right hip carries two leather pockets. Y deposits the magazine, lifts the pistol across to the second pocket and seats the replacement. The pockets alternate roles on the next reload. The accessory is cosmetic and uses no additional inventory slot. At zero loaded rounds the pistol hotbar displays the reload key or “No 9mm ammo”. Starting the reload replaces the prompt with progress.

Equip Nightguard and Pistol9mm in either order. Hold right mouse to aim and tap left mouse to fire. To guard, hold Left Alt before pressing right mouse. Keep both held and tap left mouse for a guarded shot. Release both to end a normal held block. Change `NightguardModifier` under Controls in the BepInEx config. Ironwatch needs both hands.

Each shot fired with the pair reduces Nightguard's block power to 65% for 0.35 seconds, even if you start blocking immediately after firing. Further shots restart that interval. The game handles damage, direction, stamina, durability and toggle-block. Aiming alone grants no block. Y performs a 1.2-second belt reload with the left hand on the shield. Use R to check vertical back carry and redraw.

Craft one Nightguard at a level 1 Forge with 10 Iron, 6 FineWood and 4 LeatherScraps. It uses iron tower shield stats at quality 1. [NightguardPose.cs](AllTheGunz/src/NightguardPose.cs) positions the grip after the pistol moves the torso. Only Nightguard and its pouch from [Shields](AllTheGunz/Art/Shields) ship in the bundle. Run its `build.py`, `pouch.py` and `icon.py` in Blender background mode to regenerate the designs and inventory icon.

### Build references

The PowerShell build uses the Windows .NET Framework compiler and caches its downloads in
`.deps`. It fetches NuGet packages `Microsoft.NETFramework.ReferenceAssemblies.net472` 1.0.3
and `JotunnLib` 2.30.3, plus BepInExPack Valheim 5.4.2333 for `BepInEx.dll` and `0Harmony.dll`.
The local game supplies `assembly_valheim.dll`, related game assemblies, `UnityEngine.dll`,
Unity modules, `SoftReferenceableAssets.dll` and the Unity-compatible `netstandard.dll`.
Build dependencies are separate from runtime installation.

For an IDE with a .NET SDK, [AllTheGunz.csproj](AllTheGunz/AllTheGunz.csproj) targets net472.
Run `dotnet build AllTheGunz -c Release` with the runtime dependencies installed.
Override `ValheimDir`, `CoreDir` and `JotunnDll` with MSBuild `-p:Name=Value` switches for a mod manager profile.
This build writes to `AllTheGunz/bin/Release/net472`.

### Ironwatch and 5.56×45mm

New rifles start at 1,500 durability, enough for 50 magazines at default wear. Existing rifles retain their saved wear and may need a repair to reach the new maximum. If the rifle breaks during automatic fire, release the attack button and press again to attack unarmed. The pistol retains 300 durability.

While aiming, check cheek contact with the raised stock. During reload the left hand rotates to wrap the magazine, releases it for the seating tap and returns to the handguard.

The rifle reload takes 1.6 seconds. Watch the support hand move to the waist, return to tap the magazine base and settle beneath the handguard. During sustained fire, the barrel rises by up to 1.65 additional degrees and settles after release. This affects only the animation. The pistol retains its 1.2-second reload.

Fire a burst near a flat floor to check the brass. Casings should spin to the right, bounce with a quiet metallic ping and disappear after three seconds. The shooter sees up to 32 local meshes. They never create inventory items.

![Ironwatch](AllTheGunz/Art/Carbines/Ironwatch.png) ![5.56×45mm rounds](AllTheGunz/Art/Carbines/Ammo556.png)

Ironwatch has a two-handed stance and a 30-round magazine. Holding left mouse targets 10 shots per second at 1 base stamina per shot. With enough stamina and ammo, hold for four seconds and check that exactly 30 rounds were spent. Release to stop early. Use Y to reload. Holding through the reload resumes fire when it finishes. At Forge level 1 it costs 14 Iron, 8 FineWood and 2 LeatherScraps. One Iron and 2 Coal produce 30 red-banded rounds, with a stack limit of 100. The carbine has 36 base pierce plus 16 from the ammo.

With 90 rounds, expect 30/30 ready and 60 in reserve. Switch to the pistol and check that its 9mm count is unchanged. Neither weapon should consume the other caliber.

To test the rifle pose, walk with the rifle across the chest, then hold right-click and fire a few shots. Check that the stock stays near the shoulder and the left hand stays on the fore-end. Reload with Y while holding aim and watch the hand follow the magazine and return. Try aiming beside a wall and switching to the pistol. The shoulder camera moves closer, shifts up to 72 cm and converges on the original sight line at 25 m, so check close-range impacts as well.

[Carbines](AllTheGunz/Art/Carbines) contains the selected rifle, the ammo pickup and two alternate concept models. Only Ironwatch and Ammo556 are used by the new items. Run `ammo.py` and then `icons.py` in Blender background mode to regenerate the ammo and both sprites. Rebuild the DLL and bundle afterward.

### Pistol balance and shared gameplay checks

With the left hand free, aim and watch the fingers wrap the firing hand below the slide. The shoulder view moves up to 74 cm right, 9.5 cm down and 1.5 m forward. It converges on the original sight line at 20 m. Check close-range impacts and aim beside a wall. Fire several times to check slide cycling, wrist recovery and short 9mm casings. During reload, look for the outward turn, magazine exchange, palm tap and return to the grip.

* Aim uses the keyboard/mouse Block binding, normally right mouse, while either firearm is equipped. Other items and gamepad blocking keep their normal behavior. Verify that right mouse alone consumes no rounds, turning moves the raised arm, and holding aim through multiple shots keeps it raised.
* Shooter pushback is 20% of the inherited value. Target knockback is unchanged. Test with a stationary character on level ground.
* Y should reload without opening the radial menu. G remains the game's radial shortcut. Older profiles that still bind reload to G can set `Reload = Y` in the config while Valheim is closed.
* After firing, press Y with the left hand empty. From behind the character, check the upper-body turn, raised right arm and left-hand reach. Listen for three short cues. A thin gold bar below the pistol's hotbar slot fills over 1.2 seconds and disappears. No reload label appears over the character. Items outside the hotbar use only the animation and sounds. Repeat while holding aim and verify it returns to the crosshair. Test switching items mid-reload to check that moving parts reset. The animation and cues are local to the player.
* Forge level 1 makes a pistol from 8 Iron, 4 FineWood and 2 LeatherScraps. One Iron and 2 Coal make 30 rounds. Stacks hold 100.
* Base pierce is 28 plus 12 per round. Each shot costs 3 stamina and 1 of 300 durability. Projectile speed is 160 game units/s with gravity 0.35.
* Hold attack to check that only one shot fires. The minimum delay after a shot is 0.18 seconds. After the fifteenth shot the slide should stay back until the reload seats the magazine. Compare a free left hand with an equipped shield and check that Nightguard stays in the left hand throughout firing and reloading.
* Starting with 60 rounds, fire 15 times. Verify 45 remain, the next click is blocked, and reloading takes 1.2 seconds with no additional ammo deduction. After one more shot expect 44 rounds.
* The HUD shows ready rounds out of 15, followed by the 9mm icon and the reserve. With 60 total, expect 15/15 and 45 spare. After two shots expect 13/15 and 45 spare. After a partial reload expect 15/15 and 43 spare. The ready count turns amber at three rounds and red at zero.
* Check the transition from four to three rounds. The magazine count should pulse once for 0.34 seconds and settle to amber. Equipping a pistol already at three rounds or reloading to three should not trigger the pulse. The brighter icon is exclusive to the HUD.
* Each pistol tracks its own shots. Inventory holds all rounds until Valheim consumes them. Ready rounds are capped by available ammo and excluded from the displayed reserve. Test multiple stacks, switching pistols and saving/rejoining.
* Verify that bolts cannot supply the pistol, no shot fires without ammo, and the vanilla Arbalest still reloads normally. Multiplayer behavior is unverified. Use matching mods on peers and server for networked items.

### Build the Blender assets

The installed test build uses a UnityFS bundle containing six binary TextAssets. [BundledModel.cs](AllTheGunz/src/BundledModel.cs) creates flat-shaded meshes and point-filtered materials from those assets at startup. The exporter preserves separate Magazine and Slide groups for procedural motion. Deploy both the DLL and bundle together. Use the Unity Editor path below for custom animation controllers.

To reproduce the bundle without Unity Editor, run the following from the repository root. The first command is only needed on a fresh checkout. It installs the build dependency into the project cache.

```powershell
& 'C:\Program Files\Blender Foundation\Blender 5.3\5.3\python\bin\python.exe' -m pip install --target .deps/pytools UnityPy==1.25.2
.\AllTheGunz\build-assets.ps1 -EditorFree
```

The packer reopens the bundle and compares the six embedded models against the exported streams. Both build methods write `AllTheGunz/bin/allthegunz`. Exit the game before replacing the installed files.

#### Unity Editor build

[Unity](AllTheGunz/Unity) is a Built-in Render Pipeline project pinned to [Unity 6000.0.85f2](https://unity.com/releases/editor/whats-new/6000.0.85f2), matching the installed Valheim player. The project reads six FBX files and their PNG textures from `AllTheGunz/Art`. No manual asset copying is required.

From the repository root, check the exports using Blender without opening Unity.

```powershell
.\AllTheGunz\build-assets.ps1 -CheckOnly
```

With a licensed matching Unity Editor installed, close this project in the Editor and run the full build.

```powershell
.\AllTheGunz\build-assets.ps1
```

For nonstandard installs, pass `-UnityEditor 'D:\path\Editor\Unity.exe'` or `-Blender 'D:\path\blender.exe'`. The script also accepts the environment variables `UNITY_EDITOR` and `BLENDER_EXE`. The full build can use the existing exports without Blender. To build interactively instead, open `AllTheGunz/Unity` and choose **Tools → AllTheGunz → Build Windows bundle**.

The [builder](AllTheGunz/Unity/Assets/Editor/BuildAllTheGunz.cs) syncs exports into `Assets/AllTheGunz/Generated/Source`, creates point-filtered materials, emissive runes and model prefabs, and builds a Windows x64 bundle. It reloads all six prefabs by their runtime names before copying the bundle beside the DLL. The PowerShell command also compares SHA-256 hashes. For batch build errors see `AllTheGunz/Unity/Logs/BuildAssets.log`.

Copy **both** `AllTheGunz/bin/AllTheGunz.dll` and the extensionless `AllTheGunz/bin/allthegunz` into your profile's `BepInEx/plugins/AllTheGunz/` and restart the game. Manifests and editor files stay in the project. If a build fails, any previously published bundle may still be present.

#### Optional overrides

Keep custom assets in `Unity/Assets/AllTheGunz/` outside the generated folder. A hand-authored `Pistol9mmModel.prefab` or `Ammo9mmModel.prefab` overrides the corresponding generated prefab. Keep a direct child named `Muzzle` on the pistol. To update the icons after changing the models, run [render_icons.py](AllTheGunz/Art/render_icons.py) in Blender background mode and rebuild the DLL. The icon PNGs are embedded in the plugin.

Optional assets in that same folder include `Gunshot9mm.wav`, a self-playing `MuzzleFlash9mm.prefab`, and `Pistol9mm.controller` with **Fire** and **Reload** triggers animating the **Slide** and **Magazine** nodes. Assign the controller yourself for a prefab override. These clips, audio and particle assets are placeholders in the code. Playback is local to the shooter.

The packed [Blender scene](AllTheGunz/Art/AllTheGunz.blend) is editable. Running `generate.py` from Blender regenerates and overwrites the scene, textures and exports. Preserve hand edits separately.

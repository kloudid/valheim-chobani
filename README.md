# valheim-chobani

Each mod has its own build, plugin code, and art directory.

## AllTheGunz 0.1.7

The first plugin adds `Pistol9mm`, `Ammo9mm`, and the network prefab `ATG_Projectile9mm`.
The pistol equips in the right hand with the one-handed stance. A procedural
arm adjustment raises the pistol while aiming and blends over the firing animation while preserving Valheim's attack events.
Both items use transparent inventory icons rendered from the Blender exports.

![AllTheGunz Blender preview](AllTheGunz/Art/Preview.png)

### Project layout

| File | Purpose |
| --- | --- |
| [Plugin.cs](AllTheGunz/src/Plugin.cs) | BepInEx entry point, Jötunn dependency, config, patch lifetime |
| [Items.cs](AllTheGunz/src/Items.cs) | Item clones, ammo type, projectile and Forge recipes |
| [Magazine.cs](AllTheGunz/src/Magazine.cs) | Semi-auto input, shot counter, reload and cooldown |
| [Visuals.cs](AllTheGunz/src/Visuals.cs) | Optional AssetBundle models, animator triggers, sound and flash |
| [PistolPose.cs](AllTheGunz/src/PistolPose.cs) | Equipped model alignment and one-handed attack pose |
| [ReloadPose.cs](AllTheGunz/src/ReloadPose.cs) | Local reload animation, arm movement and model part tracks |
| [AmmoHud.cs](AllTheGunz/src/AmmoHud.cs) | Ready rounds, spare ammunition and reload progress under the equipped slot |
| [HudArt.cs](AllTheGunz/src/HudArt.cs) | Weathered metal panel and bright 24×24 reserve icon |
| [ReloadFeedback.cs](AllTheGunz/src/ReloadFeedback.cs) | Synthesized reload sound cues |
| [PistolAim.cs](AllTheGunz/src/PistolAim.cs) | Hold-to-aim input and camera-facing movement |
| [Art](AllTheGunz/Art) | Packed Blender scene, generation scripts, two FBX exports and 16×16 PNGs |
| [Unity/Editor](AllTheGunz/Unity/Assets/Editor) | Optional Windows AssetBundle builder |

### Build and install on Windows

1. From the repository root run the command below in PowerShell. The default game directory is
   `F:\SteamLibrary\steamapps\common\Valheim`. Pass `-ValheimDir 'C:\path\to\Valheim'` to override it.

   ```powershell
   .\AllTheGunz\build.ps1
   ```

2. Install [BepInExPack Valheim](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/) and
   [Jötunn](https://thunderstore.io/c/valheim/p/ValheimModding/Jotunn/) in the same game profile.
   Copy only `AllTheGunz\bin\AllTheGunz.dll` into that profile's `BepInEx\plugins\AllTheGunz\`.
   Create the folder if needed. Without the bundle the game uses vanilla models with custom icons.
3. Add `-console` to the Steam launch options, start the modded profile, enter a single-player test world
   and press **F5**. See [Valheim's developer mode guide](https://valheim.com/support/how-to-enable-developer-mode/).
   Enter each line separately.

   ```text
   devcommands
   spawn Pistol9mm
   spawn Ammo9mm 60
   ```

4. Equip the pistol. Hold **right mouse** to raise it and face the crosshair. Click **left mouse** once per shot, with or without aiming. Release right mouse to lower it. **Y** reloads and can be changed in
   `BepInEx\config\com.chobani.allthegunz.cfg`. Check `BepInEx\LogOutput.log` for
   `Registered Pistol9mm and Ammo9mm.` if the console cannot find the items.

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

### Balance and in-game checks

* Aim uses the keyboard/mouse Block binding, normally right mouse, while the pistol is equipped. Other items and gamepad blocking keep their normal behavior. Verify that right mouse alone consumes no rounds, turning moves the raised arm, and holding aim through multiple shots keeps it raised.
* Shooter pushback is 20% of the inherited value. Target knockback is unchanged. Test with a stationary character on level ground.
* Y should reload without opening the radial menu. G remains the game's radial shortcut. Older profiles that still bind reload to G can set `Reload = Y` in the config while Valheim is closed.
* After firing, press Y with the left hand empty. From behind the character, check the upper-body turn, raised right arm and left-hand reach. Listen for three short cues. A thin gold bar below the pistol's hotbar slot fills over 1.2 seconds and disappears. No reload label appears over the character. Items outside the hotbar use only the animation and sounds. Repeat while holding aim and verify it returns to the crosshair. Test switching items mid-reload to check that moving parts reset. The animation and cues are local to the player.
* Forge level 1 makes a pistol from 8 Iron, 4 FineWood and 2 LeatherScraps. One Iron and 2 Coal make 30 rounds. Stacks hold 100.
* Base pierce is 28 plus 12 per round. Each shot costs 3 stamina and 1 of 300 durability. Projectile speed is 160 game units/s with gravity 0.35.
* Hold attack to check that only one shot fires. The minimum delay after a shot is 0.18 seconds. The vanilla animation can further limit firing speed.
* Starting with 60 rounds, fire 15 times. Verify 45 remain, the next click is blocked, and reloading takes 1.2 seconds with no additional ammo deduction. After one more shot expect 44 rounds.
* The HUD shows ready rounds out of 15, followed by the 9mm icon and the reserve. With 60 total, expect 15/15 and 45 spare. After two shots expect 13/15 and 45 spare. After a partial reload expect 15/15 and 43 spare. The ready count turns amber at three rounds and red at zero.
* Check the transition from four to three rounds. The magazine count should pulse once for 0.34 seconds and settle to amber. Equipping a pistol already at three rounds or reloading to three should not trigger the pulse. The brighter icon is exclusive to the HUD.
* Each pistol tracks its own shots. Inventory holds all rounds until Valheim consumes them. Ready rounds are capped by available ammo and excluded from the displayed reserve. Test multiple stacks, switching pistols and saving/rejoining.
* Verify that bolts cannot supply the pistol, no shot fires without ammo, and the vanilla Arbalest still reloads normally. Multiplayer behavior is unverified. Use matching mods on peers and server for networked items.

### Build the Blender assets

The installed test build uses a UnityFS bundle containing two binary TextAssets. [BundledModel.cs](AllTheGunz/src/BundledModel.cs) creates flat-shaded meshes and point-filtered materials from those assets at startup. The exporter preserves separate Magazine and Slide groups for procedural motion. Deploy both the DLL and bundle together. Use the Unity Editor path below for custom animation controllers.

To reproduce the bundle without Unity Editor, run the following from the repository root. The first command is only needed on a fresh checkout. It installs the build dependency into the project cache.

```powershell
& 'C:\Program Files\Blender Foundation\Blender 5.3\5.3\python\bin\python.exe' -m pip install --target .deps/pytools UnityPy==1.25.2
.\AllTheGunz\build-assets.ps1 -EditorFree
```

The packer reopens the bundle and compares the two embedded models against the exported streams. Both build methods write `AllTheGunz/bin/allthegunz`. Exit the game before replacing the installed files.

#### Unity Editor build

[Unity](AllTheGunz/Unity) is a Built-in Render Pipeline project pinned to [Unity 6000.0.85f2](https://unity.com/releases/editor/whats-new/6000.0.85f2), matching the installed Valheim player. The project reads the two FBX files and five PNG textures from `AllTheGunz/Art`. No manual asset copying is required.

From the repository root, check the exports using Blender without opening Unity.

```powershell
.\AllTheGunz\build-assets.ps1 -CheckOnly
```

With a licensed matching Unity Editor installed, close this project in the Editor and run the full build.

```powershell
.\AllTheGunz\build-assets.ps1
```

For nonstandard installs, pass `-UnityEditor 'D:\path\Editor\Unity.exe'` or `-Blender 'D:\path\blender.exe'`. The script also accepts the environment variables `UNITY_EDITOR` and `BLENDER_EXE`. The full build can use the existing exports without Blender. To build interactively instead, open `AllTheGunz/Unity` and choose **Tools → AllTheGunz → Build Windows bundle**.

The [builder](AllTheGunz/Unity/Assets/Editor/BuildAllTheGunz.cs) syncs exports into `Assets/AllTheGunz/Generated/Source`, creates point-filtered materials, emissive runes and model prefabs, and builds a Windows x64 bundle. It reloads both prefabs by their runtime names before copying the bundle beside the DLL. The PowerShell command also compares SHA-256 hashes. For batch build errors see `AllTheGunz/Unity/Logs/BuildAssets.log`.

Copy **both** `AllTheGunz/bin/AllTheGunz.dll` and the extensionless `AllTheGunz/bin/allthegunz` into your profile's `BepInEx/plugins/AllTheGunz/` and restart the game. Manifests and editor files stay in the project. If a build fails, any previously published bundle may still be present.

#### Optional overrides

Keep custom assets in `Unity/Assets/AllTheGunz/` outside the generated folder. A hand-authored `Pistol9mmModel.prefab` or `Ammo9mmModel.prefab` overrides the corresponding generated prefab. Keep a direct child named `Muzzle` on the pistol. To update the icons after changing the models, run [render_icons.py](AllTheGunz/Art/render_icons.py) in Blender background mode and rebuild the DLL. The icon PNGs are embedded in the plugin.

Optional assets in that same folder include `Gunshot9mm.wav`, a self-playing `MuzzleFlash9mm.prefab`, and `Pistol9mm.controller` with **Fire** and **Reload** triggers animating the **Slide** and **Magazine** nodes. Assign the controller yourself for a prefab override. These clips, audio and particle assets are placeholders in the code. Playback is local to the shooter.

The packed [Blender scene](AllTheGunz/Art/AllTheGunz.blend) is editable. Running `generate.py` from Blender regenerates and overwrites the scene, textures and exports. Preserve hand edits separately.

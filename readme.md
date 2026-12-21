# PropCannonTool for s&box

![PropCannonTool][ref-screen]

[![][ref-ws-view]][ref-workshop] [![][ref-ws-down]][ref-workshop] [![][ref-ws-date]][ref-ws-updt]

A port of [PropCannonTool](https://github.com/dvdvideo1234/PropCannonTool) (Garry's Mod, original by Lexi,
GM13 port by dvd_video) to the official **Sandbox** game mode of s&box.

It is a Sandbox *addon* (`"Type": "addon"`, `"ParentPackage": "facepunch.sandbox"`). Sandbox addons can't
ship a `Code/` folder, so the logic lives in `.csx` scripts under `Assets/`, the same way Facepunch's own
DecalTool and the "Sandbox Game Addon" template do it.

[![](http://img.youtube.com/vi/sQniybEw91I/1.jpg)](http://www.youtube.com/watch?v=sQniybEw91I "")
[![](http://img.youtube.com/vi/sQniybEw91I/2.jpg)](http://www.youtube.com/watch?v=sQniybEw91I "")
[![](http://img.youtube.com/vi/sQniybEw91I/3.jpg)](http://www.youtube.com/watch?v=sQniybEw91I "")

## Files

| File | GMod original | What it is |
|---|---|---|
| `Assets/propcannon/PropCannonTool.csx` | `stools/propcannon.lua` | The toolgun mode |
| `Assets/propcannon/PropCannonEntity.csx` | `entities/gmod_propcannon` | The cannon component |
| `Assets/propcannon/PropCannonBullet.csx` | `entities/cannon_prop` | The fired prop / explosive bullet |
| `Assets/propcannon/PropCannonConfig.csx` | `autorun/pcannonlib.lua` | Server limits (convars) and helpers |
| `Assets/propcannon/PropCannon.lang` | `resource/localization/*` | English, Bulgarian and Turkish text |

## Install / Test

1. Open the s&box editor, **Open Project** and pick `propcannon.sbproj`. It starts in
   `scenes/testing_scene.scene` (the test map from Facepunch's *Sandbox Game Addon* template).
   Or create a new project from that template and copy `Assets/propcannon` into it.
2. Play. The tool is under **Building → Prop Cannon** in the toolgun menu.
3. To publish, use the editor's publish window; the addon will target `facepunch.sandbox`.

## Controls

| Input | Action | GMod equivalent |
|---|---|---|
| Left click | Place a cannon (welded to a prop, frozen on the world). On an existing cannon: update its settings | Left click |
| Shift + left click | Place a new cannon even when looking at one | – |
| Right click on a cannon | Copy its settings into the tool | Right click on cannon |
| Right click on a prop | Use its model as ammo | Right click |
| Shift + right click on a prop | Use its model as the cannon model | SHIFT + right click |
| Right click on the world | Clear the ammo entity (back to plain prop ammo) | Right click world |
| R | Remove the cannon, or a bullet fired by a cannon | Reload |

The cannon's **Autofire toggle** and **Single shot** are `ClientInput` bindings (any key or key combo),
replacing the numpad keys. They work for the cannon's creator without a seat, and for a seated driver
when the cannon is part of a contraption with a chair.

## Settings

Everything from the GMod control panel is there: force, fire delay, recoil, fire direction (local vector),
spread X / Y, firing effect (any `.prefab`, default muzzle flash), ammo model (a `.vmdl` path or cloud ident typed in, or picked with right click),
ammo mass, bullet lifetime, explosive on/off, explosive power and radius, axis size.

New: **Ammo prefab** lets you fire any `.prefab` (for example a scripted entity's prefab) instead of a plain prop.

All cannon settings can also be edited later from the Inspector, since they are `ClientEditable`.

## Limits (replaces `propcannon_max*` convars)

Sandbox addon scripts can't declare ConVars (a script with `[ConVar]` stops every script loading),
so the limits are constants at the top of `PropCannonConfig.csx`: max cannons per player (10),
recoil (1), fire delay (50), bullet lifetime (30), explosive power (200) and radius (500),
bullet mass (50000), fire force (500000) and velocity alignment (0 = off). Edit them there.

## Wiring (replaces Wiremod ports)

Sandbox has its own wire system (signals). Ports on the cannon:

* Inputs: `FireOnce` (pulse), `AutoFire` (held on = keep firing), and number inputs `FireForce`,
  `FireDelay`, `FireMass`, `KillDelay`, `RecoilAmount`, `ExplosivePower`, `ExplosiveRadius`.
  A number input overrides the setting while it is above 0, like the GMod "valid value" rule.
* Outputs: `ReadyToFire` (on/off), `Fired` (pulse), `AutoFiring` (on/off).
* Each bullet has an `Explode` input.

Not ported, because Sandbox signals only carry on/off and numbers: the string inputs
(`FireEffect`, `FireModel`, `FireClass`), the `FireDirection` vector input and the `LastBullet` entity output.
In GMod a wire impulse on `AutoFire` toggled it; here it is on while the wire is on.

## Custom ammo (replaces `BULLET.Cannon*` keys)

Put a `PropCannonAmmoSettings` component on your entity's prefab:

| Property | GMod key |
|---|---|
| `AimAxis` | `BULLET.CannonAimAxis` |
| `EnableAlign` | `BULLET.CannonEnAlign` |
| `AlignOverride` | `BULLET.CannonVeAlign` |

`BULLET:Arm(...)`, `CannonNoArm` and `CannonArmArgs` are not ported: scripts can't declare their own
interfaces, so there is no arming hook. A prefab can arm itself in its own `OnStart`.

## Known differences / not yet tested in game

* Addon scripts are limited. Tested in the editor: `[ConVar]`, `[Alias]` and `Flags = ...` on `[AssetType]` stop **all** scripts loading,
  and `EntityPlacementTool<T>`, script interfaces, `IDamageable`, `ICollisionListener`, tuples, `Math.*`
  and `try/catch` make a script silently not load. None of these are used. Contact is detected by polling
  `Rigidbody.GetTouching`, damage through `Prop.OnPropTakeDamage` / `OnPropBreak`.
* Scripts must not be under `Assets/tools/`.
* Default models are s&box ones (oil drum cannon, watermelon ammo). HL2/GMod models can be used through
  mounts if the player has those games.
* The velocity alignment torque (`propcannon.bualgnvelcty`) is a direct port and may need re-tuning for
  s&box physics. It is off by default, as in GMod.
* No duplicator code is needed: the Sandbox duplicator and saves store the component's properties.
* `ResourceLibrary` is unavailable to scripts at run time, so prefabs are loaded with `GameObject.GetPrefab`.
* The Sandbox resource picker can't list models (its cloud search asks for `type:vmdl`, but cloud models are `type:model`), so model fields are plain text boxes. Pick models with right click / Shift + right click.

[ref-workshop]: https://steamcommunity.com/sharedfiles/filedetails/?id=3860402557
[ref-ws-view]: https://img.shields.io/steam/views/3860402557
[ref-ws-down]: https://img.shields.io/steam/downloads/3860402557
[ref-ws-date]: https://img.shields.io/steam/update-date/3860402557
[ref-ws-updt]: https://steamcommunity.com/sharedfiles/filedetails/changelog/3860402557
[ref-screen]: https://raw.githubusercontent.com/dvdvideo1234/PropCannonTool/refs/heads/S%26Box/tools/pictures/screenshot.jpg

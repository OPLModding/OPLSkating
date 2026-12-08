# OPLSkating

A port of Competitive Skating v1041 from Workshop item `3670938826`, with its skating equations, the OPL default preset, current Puck API support, and JSON physics configuration. Settings outside the OPL preset retain the Workshop defaults.

Built against the locally installed Puck Steam build `27199969`. The plugin targets `netstandard2.1`, matching the current Unity managed assemblies.

## Install and use

1. Build the project or copy `OPLSkating.dll` to `Puck/Plugins/OPLSkating/`.
2. Enable OPLSkating on the server/host and participating clients.
3. Disable the original Competitive Skating plugin. Running both applies conflicting physics and input patches.
4. Open **OPL SKATING** beside Settings in the main menu or pause menu to configure keybinds.

Default controls: **C** for carve, **Q** for left lateral skating, and **E** for right lateral skating. Keyboard/mouse combinations and the original keybind menu are retained. Existing Competitive Skating bindings are used as initial defaults; later OPLSkating bindings are saved separately.

Physics run on the server. Clients unlock custom inputs after an OPLSkating server responds to the version handshake. Goalies and replay bodies keep Puck physics. OPLSkating uses separate message names, so install OPLSkating on both sides rather than mixing it with the original plugin.

## Physics configuration

The plugin creates this file on enable if it is missing:

```text
C:\Program Files (x86)\Steam\steamapps\common\Puck\config\OPLSkating.json
```

A default template is included at [config/OPLSkating.json](config/OPLSkating.json). Normal builds also install that template if the game config does not exist; existing settings are preserved.

Edit the **server's** config, then disable/re-enable the plugin or restart the server to apply it. A client's physics config does not override the server. Runtime settings are never saved over the file when the plugin is disabled.

| Section | Settings | Purpose |
| --- | ---: | --- |
| `Physics` | 104 | All 72 original mod settings, 28 formerly inline coefficients, and four sprint-fatigue settings. |
| `MovementOverrides` | 18 | Puck acceleration, forward/backward speed caps, drag, braking and turning. |
| `PlayerBodyOverrides` | 27 | Puck stamina, jumping, balance, sliding, gravity and related body settings. |

Every `null` override preserves the current Puck prefab value. Set an override to a number to replace it. The four tackle parameters are configured in `Physics`, avoiding duplicate settings.

For example, change these existing entries:

```json
{
  "Physics": {
    "GlobalMaxGroundSpeed": 13.5,
    "ForwardLateralAcceleration": 25.0,
    "BaseStaminaDrain": 0.16,
    "SoftenBodyHits": true
  },
  "MovementOverrides": {
    "forwardsAcceleration": 2.2,
    "drag": null
  },
  "PlayerBodyOverrides": {
    "jumpVelocity": 6.0,
    "staminaRegenerationRate": null
  }
}
```

Partial config files are supported: omitted values use the OPL defaults and are added on load. Keep `SchemaVersion` at `1` if supplied. A preset wrapped in `"Settings"` is also accepted and converted to `"Physics"` on load; do not supply both sections.

The default preset increases stamina costs, sets directional braking to 1, uses forward/backward lateral speed caps of 8/10.5 and acceleration of 30/20, and removes the charged lateral speed bonus and lateral-to-forward transfer. The exact supplied values, including decimal precision, are recorded in [tests/Fixtures/default-settings.json](tests/Fixtures/default-settings.json).

Sprint fatigue builds while grounded and sprinting at or above `GlobalMaxGroundSpeed * SprintFatigueThreshold`, and recovers when that condition is no longer met. Build/recovery times are in seconds; the minimum speed fraction controls the sprint speed cap at full fatigue. The OPL default of `SprintFatigueMinSpeedFraction: 1.0` disables slowdown.

Settings names match the original tuning fields: sprint/overspeed, lateral charge, crossover timing, edgework, carve, stamina, tackle response, rear-bump transfer, first-mover burst, pressure escape, and ground/air speed limits. The additional fields expose timing gates, crossover stamina/rotation coefficients, momentum-restoration thresholds, carve damping, and rear-bump cooldown/impulse coefficients.

Invalid JSON, unknown settings, non-finite/negative values, zero divisor rates/speed caps and contradictory timing ranges are rejected. The file is preserved and an error is written to the Puck log.

## Build

Install a .NET SDK and Puck. From the project directory:

```powershell
dotnet build .\OPLSkating.csproj -c Release
```

The output is `bin/Release/netstandard2.1/OPLSkating.dll`. The default build copies it to `Puck/Plugins/OPLSkating/`; it copies no game DLLs and does not remove other plugin files.

For another Steam library:

```powershell
dotnet build .\OPLSkating.csproj -c Release -p:PuckGameDir="D:\SteamLibrary\steamapps\common\Puck"
```

Build without deploying:

```powershell
dotnet build .\OPLSkating.csproj -c Release -p:DeployOnBuild=false
```

`PuckManagedDir` and `PluginDeployDir` can also be overridden. For dedicated servers, build against their current managed assemblies by setting `PuckGameDir` to that installation.

## Verification

The console checks use .NET 9 and read assemblies as metadata without executing Unity:

```powershell
dotnet build .\OPLSkating.csproj -c Release -p:DeployOnBuild=false
dotnet run --project .\tests\OPLSkating.Tests.csproj -c Release -- .
```

Optional positional arguments are the project directory, Puck directory, and original Workshop DLL path.

Checks verify all 35 values in the requested preset, compare unspecified default initializers with the original DLL, exercise config creation/round-tripping/partial updates/error preservation and sprint fatigue, verify settings consumers, and resolve the Harmony targets/private fields/menu hooks against the installed game.

The port updates the original network-variable accesses, native dash hook, Unity entity IDs/contact IDs, and chat lookup. It also restores overridden fields/contact flags and removes runtime/UI objects when disabled.

Compilation and metadata/config checks do not replace an in-game test. Check carve/lateral controls, sprint/crossovers, stamina, tackles/rear bumps, goalie behavior, reconnects and disable/re-enable on a host plus client before competitive use.

## Source

The original implementation was recovered from the user-supplied `CompetitiveSkating.dll` in Steam Workshop item `3670938826`. Competitive Skating's original mechanics and design remain attributed to that mod; OPLSkating contains the compatibility port and configuration additions. Puck and Unity dependencies are referenced from the local installation and are not included in this repository.

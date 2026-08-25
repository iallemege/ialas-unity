# Skybolt plugin

IALAS applies aerodynamic **force and moment** to a Skybolt `dynamicBody` (Bullet). The engine still integrates the equations of motion.

Skybolt body axes: **X forward, Y right, Z down**. The plugin converts to IALAS internally (`+Z` forward, `+Y` up).

## Build

From a [Skybolt](https://github.com/Prograda/Skybolt) source tree, enable Bullet, then add:

```cmake
# src/Skybolt/SkyboltEnginePlugins/CMakeLists.txt
OPTION(BUILD_IALAS_PLUGIN "Build IALAS aero plugin")
if (BUILD_IALAS_PLUGIN)
	set(IALAS_NATIVE_DIR "${CMAKE_CURRENT_SOURCE_DIR}/../../../path/to/IALAS-Unity/native")
	add_subdirectory("${CMAKE_CURRENT_SOURCE_DIR}/../../../path/to/IALAS-Unity/skybolt" SkyboltIalas)
endif()
```

Adjust the two paths to this repo. Rebuild. Copy `SkyboltIalas` next to the other engine plugins (`SkyboltBullet`, …).

You can also copy `native/` + `skybolt/` into `SkyboltEnginePlugins/Ialas/` and `add_subdirectory(Ialas)`.

The native plant (no Skybolt) builds on its own:

```
cmake -S native -B native/build
cmake --build native/build
```

`ialas_smoke` checks that a jet and a rotor produce non-zero force.

## Entities

Copy `entities/IalasG39.json` and `entities/IalasHelo.json` into Skybolt `Assets/Movers/Entities/`. Point FlightSimApp (or a scenario) at that entity name.

Example jet:

```json
{ "ialasAircraft": {
    "analog": "g39",
    "kind": "gripen",
    "S": 30,
    "span": 8.4,
    "length": 14.1,
    "maxThrust": 95000
} }
```

Helicopter: `ialasMainRotor` + `ialasTailRotor` instead of stock `mainRotor` / `fuselage`. Disk `positionRelBody` / `orientationRelBody` match UH-60-style JSON.

Controls (same names as FlightSimApp): `stick`, `collective` / `throttle` (kept in sync), `pedal`. Stick aft (positive `stick.y`) is nose-up.

Analog codes: `t38` `a10` `b1` `g39` `su27` `ov10` `b2` `f35b` `av8b` `e2` `v22`.

Kinds: `jet` `prop` `gripen` `flanker` `aew` `wing` `warthog` `stovl` `bone`.

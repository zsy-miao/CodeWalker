# CodeWalker.VehicleExtractor

CLI tool that extracts **complete** vehicle data from GTA V game files. Designed for programmatic use by AI agents, scripts, and data pipelines.

Outputs structured JSON (game config metadata) + lossless YFT XML (full 3D model, physics, collision) + DDS textures. The extracted data is sufficient to fully reconstruct a vehicle in another engine or renderer.

Part of the CodeWalker solution. Depends only on `CodeWalker.Core` (no UI dependencies).

## Prerequisites

- .NET 6.0+ SDK
- A **GTA V PC installation** with `.rpf` archives (the tool reads directly from game files)

## Build

```bash
dotnet build CodeWalker.VehicleExtractor/CodeWalker.VehicleExtractor.csproj
```

## Quick Start

```bash
GTA="D:/SteamLibrary/steamapps/common/Grand Theft Auto V"

# List all available vehicles (TSV: name, type, class, make)
dotnet run --project CodeWalker.VehicleExtractor -- -g "$GTA" --list

# Extract vehicles (full format is the default when -o is set)
dotnet run --project CodeWalker.VehicleExtractor -- -g "$GTA" -o ./output adder zentorno

# Extract all vehicles (full format: JSON + YFT XML + DDS textures)
dotnet run --project CodeWalker.VehicleExtractor -- -g "$GTA" -o ./all --all

# Metadata-only JSON to stdout (for quick queries, pipe to jq)
dotnet run --project CodeWalker.VehicleExtractor -- -g "$GTA" -q adder
```

## CLI Reference

```
VehicleExtractor --gta <path> [options] [vehicle_names...]
```

| Flag | Short | Description |
|------|-------|-------------|
| `--gta <path>` | `-g` | **(Required)** GTA V installation folder |
| `--output <path>` | `-o` | Output folder (recommended). If omitted, writes JSON to stdout |
| `--format <full\|json>` | | `full` (default with `-o`): directory per vehicle (JSON + YFT XML + DDS). `json`: metadata-only, no 3D data (default to stdout) |
| `--no-textures` | | Skip DDS texture export in `full` mode |
| `--vehicle <name>` | `-v` | Vehicle to extract (repeatable) |
| `--all` | `-a` | Extract all vehicles |
| `--list` | `-l` | Print vehicle list (TSV) and exit |
| `--type <type>` | | Filter by type: `CAR`, `BIKE`, `HELI`, `BOAT`, `PLANE`, `TRAILER`, etc. |
| `--class <class>` | | Filter by class: `SUPER`, `MUSCLE`, `SUV`, `SEDAN`, `COMPACT`, etc. |
| `--quiet` | `-q` | Suppress progress to stderr |
| `--help` | `-h` | Show help |

Bare arguments (not starting with `-`) are treated as vehicle names.

### Exit Codes

| Code | Meaning |
|------|---------|
| `0` | Success |
| `1` | Bad arguments, missing GTA folder, or no vehicles found |
| `2` | Completed but some vehicles had extraction errors |

### I/O Convention

- **stdout** = data output (JSON or TSV list). Clean, parseable, no noise.
- **stderr** = progress messages and errors. Suppressed with `--quiet`.

## Output Formats

### `--format json` (default)

One JSON file per vehicle (or to stdout). Contains:
- Complete game config metadata (87 fields from `vehicles.meta`)
- Car color/mod variations (from `carvariations.ymt`)
- Fragment header (bounding sphere, gravity, buoyancy)
- Complete light attributes (37 fields per light)
- Texture index (names, dimensions, format)

### `--format full`

One directory per vehicle with maximum fidelity data:

```
output/
  adder/
    vehicle.json           # Structured metadata (same as json format)
    fragment.yft.xml       # Lossless YFT export (mesh, physics, collision - everything)
    textures/
      texture_name.dds     # DDS texture files (if embedded in YFT)
```

**`vehicle.json`** is for programmatic queries (jq, Python, etc.).

**`fragment.yft.xml`** is a lossless round-trip export of the entire `.yft` file via CodeWalker's battle-tested `YftXml` serializer. It contains the full 3D data needed for vehicle reconstruction:

| Data | Details |
|------|---------|
| Mesh geometry | All vertex channels (position, normal, UV, tangent, color, blend weights/indices), index buffers, per-LOD models |
| Skeleton | Bone hierarchy with bind-pose transforms, inverse bind matrices, bone flags, sibling indices |
| Shader parameters | Full material definitions: texture references + all Vector4 parameters (specular, fresnel, bumpiness, vehicle paint colors, etc.) |
| Physics | Breakable part groups (joint stiffness, soft angles, rotation speed, restoring strength, latch strength, damping vectors), per-child inertia tensors, articulated body joints |
| Collision | Actual vertex positions, polygon connectivity (triangle/sphere/capsule/box/cylinder), physics materials with flags, BVH acceleration structure |
| Glass | Vehicle glass window shatter maps (2D RLE fragment maps), UV projection matrices, thickness |
| Cloth | Verlet simulation data (vertex positions, constraints, tuning parameters) |

**`textures/*.dds`** are the texture files embedded in the YFT's `ShaderGroup.TextureDictionary`. Note: most vehicle textures live in external `.ytd` files and are not embedded in the YFT.

## JSON Schema (v2)

```jsonc
{
  "schemaVersion": 2,

  "gameConfig": {
    // --- Identity ---
    "modelName": "adder",          // internal model name
    "txdName": "adder",            // texture dictionary name
    "handlingId": "ADDER",         // references handling.meta
    "gameName": "ADDER",           // GXT2 display name label
    "vehicleMakeName": "TRUFFADE", // GXT2 manufacturer label

    // --- Classification ---
    "type": "VEHICLE_TYPE_CAR",    // CAR, BIKE, HELI, BOAT, PLANE, TRAILER, etc.
    "vehicleClass": "VC_SUPER",    // SUPER, MUSCLE, SUV, SEDAN, HELICOPTER, etc.
    "wheelType": "VWT_HIEND",
    "plateType": "VPT_BACK_PLATES",
    "dashboardType": "VDT_SUPERGT",
    "swankness": "SWANKNESS_5",
    "layout": "LAYOUT_LOW_RESTRICTED",

    // --- Flags ---
    "flags": ["FLAG_NO_BOOT", "FLAG_SPORTS", "..."],

    // --- Cameras ---
    "cameraName": "DEFAULT_FOLLOW_VEHICLE_CAMERA",
    "aimCameraName": "...",
    "bonnetCameraName": "...",
    "povCameraName": "...",
    "povCameraOffset": [0.0, -0.19, 0.63],      // float[3]
    "povPassengerCameraOffset": [0, 0, 0],
    "povRearPassengerCameraOffset": [0, 0, 0],

    // --- First-person IK offsets (all float[3]) ---
    "firstPersonDriveByIKOffset": [0.02, -0.065, -0.05],
    "firstPersonDriveByUnarmedIKOffset": [0, -0.1, 0],
    "firstPersonProjectileDriveByIKOffset": [0, -0.13, -0.05],
    "firstPersonProjectileDriveByPassengerIKOffset": [0, -0.1, 0],
    "firstPersonDriveByRightPassengerIKOffset": [-0.02, -0.065, -0.05],
    "firstPersonDriveByRightPassengerUnarmedIKOffset": [0, -0.1, 0],
    "firstPersonMobilePhoneOffset": [0.146, 0.22, 0.51],
    "firstPersonPassengerMobilePhoneOffset": [0.234, 0.169, 0.395],

    // --- Physics & rendering ---
    "wheelScale": 0.2648,
    "wheelScaleRear": 0.2648,
    "defaultBodyHealth": 1000.0,
    "frequency": 30.0,
    "lodDistances": [15, 30, 60, 120, 500, 500],
    "diffuseTint": {"r": 1, "g": 1, "b": 1, "a": 0},

    // --- Environment & damage ---
    "dirtLevelMin": 0.0,
    "dirtLevelMax": 0.3,
    "envEffScaleMin": 0.0,
    "envEffScaleMax": 1.0,
    "envEffScaleMin2": 0.0,
    "envEffScaleMax2": 1.0,
    "damageMapScale": 0.0,
    "damageOffsetScale": 0.1,

    // --- Driving ---
    "steerWheelMult": 0.8,
    "hdTextureDist": 5.0,
    "minSeatHeight": 0.844,

    // --- Spawning ---
    "identicalModelSpawnDistance": 20.0,
    "maxNumOfSameColor": 1,
    "maxNum": 10,
    "pretendOccupantsScale": 1.0,
    "visibleSpawnDistScale": 1.0,
    "trackerPathWidth": 2.0,
    "weaponForceMult": 1.0,

    // --- Booleans ---
    "shouldUseCinematicViewMode": true,
    "shouldCameraTransitionOnClimbUpDown": false,
    "shouldCameraIgnoreExiting": false,
    "allowPretendOccupants": true,
    "allowJoyriding": true,
    "allowSundayDriving": true,
    "allowBodyColorMapping": true,
    "bumpersNeedToCollideWithMap": false,
    "needsRopeTexture": false,

    // --- Animation & expression ---
    "expressionDictName": null,
    "expressionName": null,
    "animConvRoofDictName": null,   // convertible roof animation
    "animConvRoofName": null,
    "animConvRoofWindowsAffected": null,
    "ptfxAssetName": null,          // particle effects
    "vfxInfoName": "VFXVEHICLEINFO_CAR_GENERIC",

    // --- Misc refs ---
    "audioNameHash": "",
    "coverBoundOffsets": null,
    "explosionInfo": "EXPLOSION_INFO_DEFAULT",
    "scenarioLayout": null,
    "nmBraceOverrideSet": null,

    // --- Buoyancy ---
    "buoyancySphereOffset": [0, 0, 0],
    "buoyancySphereSizeScale": 1.0,

    // --- String arrays ---
    "trailers": [],
    "additionalTrailers": [],
    "drivers": null,                 // [{driverName, npcName}, ...]
    "extraIncludes": [],
    "doorsWithCollisionWhenClosed": [],
    "driveableDoors": [],
    "requiredExtras": [],
    "rewards": [],
    "cinematicPartCamera": [],
    "firstPersonDrivebyData": [],

    // --- Ragdoll override (nullable) ---
    "pOverrideRagdollThreshold": null  // or {minComponent, maxComponent, thresholdMult}
  },

  "carVariations": {
    // From carvariations.ymt - null if not found
    "lightSettings": 8,
    "sirenSettings": 0,
    "colors": [
      {"indices": [0, 0], "liveries": [true, false]}
    ],
    "kits": ["4013690464"],
    "windowsWithExposedEdges": null,
    "plateProbabilities": null       // or [{name, value}, ...]
  },

  "fragmentHeader": {
    "name": "pack:/adder_hi",
    "boundingSphereCenter": [0, 0.075, 0.049],
    "boundingSphereRadius": 2.439,
    "gravityFactor": 1.0,
    "buoyancyFactor": 1.0
  },

  "lights": [
    // Complete LightAttributes - all 37 fields per light
    {
      "position": [0.5, 1.8, 0.3],
      "direction": [0, 1, 0],
      "tangent": [1, 0, 0],
      "colorR": 255, "colorG": 240, "colorB": 200,
      "flashiness": 0,
      "intensity": 12.0,
      "flags": 16777216,
      "boneId": 0,
      "type": "Spot",
      "groupId": 0,
      "timeFlags": 4294967295,
      "falloff": 6.0,
      "falloffExponent": 32.0,
      "cullingPlaneNormal": [0, 0, 0],
      "cullingPlaneOffset": 0.0,
      "shadowBlur": 0,
      "volumeIntensity": 0.0,
      "volumeSizeScale": 1.0,
      "volumeOuterColorR": 0, "volumeOuterColorG": 0, "volumeOuterColorB": 0,
      "lightHash": 0,
      "volumeOuterIntensity": 0.0,
      "coronaSize": 0.4,
      "volumeOuterExponent": 1.0,
      "lightFadeDistance": 0,
      "shadowFadeDistance": 0,
      "specularFadeDistance": 0,
      "volumetricFadeDistance": 0,
      "shadowNearClip": 0.0,
      "coronaIntensity": 0.5,
      "coronaZBias": 0.1,
      "coneInnerAngle": 15.0,
      "coneOuterAngle": 30.0,
      "extent": [0, 0, 0],
      "projectedTextureHash": null    // or "0xABCDEF01"
    }
  ],

  "textures": [
    // Index of exported DDS files (only in --format full)
    {
      "name": "adder_sign_1",
      "width": 512,
      "height": 512,
      "format": "D3DFMT_DXT5",
      "mipLevels": 9,
      "relativePath": "textures/adder_sign_1.dds"
    }
  ]
}
```

## Typical AI Workflow

### 1. Discovery

```bash
# Full list
dotnet run --project CodeWalker.VehicleExtractor -- -g "$GTA" --list > vehicles.tsv

# Count by type
dotnet run --project CodeWalker.VehicleExtractor -- -g "$GTA" --list | cut -f2 | sort | uniq -c | sort -rn
```

### 2. Quick metadata query

```bash
# Get adder config, query with jq
dotnet run --project CodeWalker.VehicleExtractor -- -g "$GTA" -q adder | jq '.gameConfig.flags'

# All camera names
dotnet run --project CodeWalker.VehicleExtractor -- -g "$GTA" -q adder | jq '{cam: .gameConfig.cameraName, aim: .gameConfig.aimCameraName, pov: .gameConfig.povCameraName}'

# Color variations
dotnet run --project CodeWalker.VehicleExtractor -- -g "$GTA" -q adder | jq '.carVariations.colors'
```

### 3. Full extraction for reconstruction

```bash
# Extract a few vehicles with complete data
dotnet run --project CodeWalker.VehicleExtractor -- -g "$GTA" --format full -o ./vehicles adder zentorno t20

# Each vehicle directory contains:
#   vehicle.json         - metadata (87 game config fields, lights, textures index)
#   fragment.yft.xml     - complete 3D data (mesh vertices, skeleton, physics, collision)
#   textures/*.dds       - embedded texture files

# Parse the XML for mesh data (Python example)
import xml.etree.ElementTree as ET
tree = ET.parse('vehicles/adder/fragment.yft.xml')
# Navigate: Fragment > Drawable > ShaderGroup, Skeleton, DrawableModelsHigh, etc.
```

### 4. Batch operations

```bash
# Extract all super cars with full data
dotnet run --project CodeWalker.VehicleExtractor -- -g "$GTA" --format full -o ./supers --all --class SUPER

# Extract all vehicles as JSON only (fast, no mesh data)
dotnet run --project CodeWalker.VehicleExtractor -- -g "$GTA" -o ./metadata --all -q

# Find all vehicles with nitrous flag
for f in ./metadata/*.json; do
  if python -c "import json; d=json.load(open('$f','r',encoding='utf-8-sig')); exit(0 if 'FLAG_HAS_NITROUS_MOD' in (d.get('gameConfig',{}).get('flags') or []) else 1)" 2>/dev/null; then
    basename "$f" .json
  fi
done
```

## What Data Goes Where

| Question | Look in |
|----------|---------|
| What type/class is this vehicle? | `vehicle.json` > `gameConfig.type`, `gameConfig.vehicleClass` |
| What colors does it come in? | `vehicle.json` > `carVariations.colors` |
| What camera settings does it use? | `vehicle.json` > `gameConfig.cameraName`, `povCameraOffset`, etc. |
| What are the light positions/colors? | `vehicle.json` > `lights[]` |
| What are the mesh vertices? | `fragment.yft.xml` > `Drawable` > `DrawableModelsHigh` > `VertexBuffer` |
| What bones does the skeleton have? | `fragment.yft.xml` > `Drawable` > `Skeleton` > `Bones` |
| What materials/shaders are used? | `fragment.yft.xml` > `Drawable` > `ShaderGroup` > `Shaders` |
| What are the collision shapes? | `fragment.yft.xml` > `Physics` > `Archetype1` > `Bounds` |
| How do parts break off? | `fragment.yft.xml` > `Physics` > `Groups`, `Children` |
| What are the joint constraints? | `fragment.yft.xml` > `Physics` > groups' `JointStiffness`, `MinSoftAngle1`, etc. |

## Performance Notes

- **First run** scans all `.rpf` archives (30-60s with DLC).
- **Per-vehicle JSON** extraction: ~0.1-0.5s.
- **Per-vehicle full** extraction: ~1-3s (dominated by XML serialization).
- **Full extraction** (~700 vehicles, JSON only): several minutes.
- Memory usage: ~2GB peak (RPF index + loaded YFTs).

## Architecture

```
CodeWalker.VehicleExtractor (net6.0 console app)
  |
  +-- references --> CodeWalker.Core (netstandard2.0 library)
                       |
                       +-- RpfManager           : scans .rpf archives
                       +-- GameFileCache        : loads and caches game files
                       +-- VehicleInitData      : parses vehicles.meta (87 fields)
                       +-- CarVariationsFile    : parses carvariations.ymt
                       +-- YftFile / FragType   : parses .yft vehicle models
                       +-- YftXml               : lossless YFT <-> XML round-trip
                       +-- VehicleDataExtractor : metadata extraction + JSON serializer
                       +-- DDSIO               : texture export to DDS format
```

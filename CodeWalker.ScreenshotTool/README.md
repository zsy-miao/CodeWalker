# ScreenshotTool

CLI tool for rendering GTA V vehicle models and capturing screenshots via CodeWalker's DirectX 11 renderer. Designed for AI-driven CLI tools (e.g. Claude Code).

- **stdout**: JSON results only
- **stderr**: progress, status, errors (always verbose)
- **Fail fast**: clear error messages with actionable hints
- **Two-stage workflow**: `list` to discover vehicles, `screenshot` to capture

## Build

```bash
dotnet build CodeWalker.ScreenshotTool/CodeWalker.ScreenshotTool.csproj
```

**Note:** This project targets net48 and references both `CodeWalker.Core` and the main `CodeWalker` project (for the rendering pipeline). It requires a GPU — cannot run headless/CI.

## Usage

```
ScreenshotTool --gta <path> <command> [options]
```

### List available vehicles

```bash
# List all vehicle names (JSON)
ScreenshotTool -g "X:\gta5\build\dev_ng" list

# Filter by name substring
ScreenshotTool -g "X:\gta5\build\dev_ng" list --filter adder
```

### Capture screenshots

```bash
# One vehicle, all 5 angles (front/side/rear/top/quarter)
ScreenshotTool -g "X:\gta5\build\dev_ng" screenshot -o ./ref adder

# Multiple vehicles, specific angles
ScreenshotTool -g "X:\gta5\build\dev_ng" screenshot -o ./ref --angles front,quarter adder zentorno t20

# Custom resolution and FOV
ScreenshotTool -g "X:\gta5\build\dev_ng" screenshot -o ./ref --resolution 1920x1080 --fov 45 adder
```

## Options

### Global

| Option | Description |
|--------|-------------|
| `--gta, -g <path>` | **(required)** GTA V installation folder |
| `--help, -h` | Show help |

### `list`

| Option | Description |
|--------|-------------|
| `--filter <substring>` | Filter vehicle names by substring |

### `screenshot`

| Option | Description |
|--------|-------------|
| `--output, -o <dir>` | **(required)** Output directory for PNGs (auto-created) |
| `--angles <list>` | Comma-separated: front,side,rear,top,quarter,all (default: all) |
| `--resolution <WxH>` | Image resolution (default: 960x540) |
| `--fov <degrees>` | Field of view (default: 60) |
| positional args | Vehicle names (at least one required) |

## Output

### JSON result (stdout)

```json
{
  "vehicles": [
    {
      "name": "adder",
      "success": true,
      "screenshots": {
        "front": "C:\\ref\\adder_front.png",
        "side": "C:\\ref\\adder_side.png",
        "rear": "C:\\ref\\adder_rear.png",
        "top": "C:\\ref\\adder_top.png",
        "quarter": "C:\\ref\\adder_quarter.png"
      }
    }
  ],
  "total": 1,
  "succeeded": 1,
  "failed": 0
}
```

### File naming

Files are named `{vehicle}_{angle}.png` in the output directory.

## Camera Angles

| Angle | Description |
|-------|-------------|
| front | Front view (low elevation) |
| side | Left side profile |
| rear | Rear view |
| top | Top-down overhead |
| quarter | 3/4 front-left (most informative single angle) |

## Exit Codes

| Code | Meaning |
|------|---------|
| 0 | All vehicles captured successfully |
| 1 | Invalid arguments or vehicle not found |
| 2 | Completed with some vehicle capture failures |
| 3 | Infrastructure error (GPU, shaders, RPF loading) |

## Dependencies

References `CodeWalker.Core` and `CodeWalker` (main app, for Renderer/ShaderManager/DXManager). Requires DirectX 11 GPU at runtime. Uses compiled `.cso` shader bytecode from the `Shaders/` directory.

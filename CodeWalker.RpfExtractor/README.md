# RpfExtractor

CLI tool for extracting files from GTA V RPF archives. Designed for AI-driven CLI tools (e.g. Claude Code).

- **stdout**: data output only (list results)
- **stderr**: progress, status, errors (always verbose)
- **Fail fast**: clear error messages with actionable hints

## Build

```bash
dotnet build CodeWalker.RpfExtractor/CodeWalker.RpfExtractor.csproj
```

## Usage

```
RpfExtractor --gta <path> <command> [options]
```

### List files

```bash
# List all files (TSV)
RpfExtractor -g "C:\GTA V" list

# Filter by extension
RpfExtractor -g "C:\GTA V" list -p "*.ydr"

# Search by name
RpfExtractor -g "C:\GTA V" list -p "*adder*"

# JSON output for machine consumption
RpfExtractor -g "C:\GTA V" list -p "*.ydr" --json

# Restrict to a specific RPF
RpfExtractor -g "C:\GTA V" list --rpf common.rpf --json
```

### Extract files

```bash
# Extract by exact RPF path
RpfExtractor -g "C:\GTA V" extract -o ./out "common.rpf\data\handling.meta"

# Extract all files matching a pattern
RpfExtractor -g "C:\GTA V" extract -o ./ytypes -p "*.ytyp"

# Preview without writing (dry run)
RpfExtractor -g "C:\GTA V" extract -o ./out -p "*.ymap" --dry-run

# Extract raw decompressed data (no RSC7 header)
RpfExtractor -g "C:\GTA V" extract -o ./raw --uncompressed "x64a.rpf\model.ydr"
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
| `--pattern, -p <glob>` | Filter by filename glob |
| `--rpf <name>` | Restrict to RPF archive (repeatable) |
| `--json` | JSON array output (default: TSV) |

### `extract`

| Option | Description |
|--------|-------------|
| `--output, -o <dir>` | **(required)** Output directory (auto-created) |
| `--pattern, -p <glob>` | Match files by filename glob |
| `--rpf <name>` | Restrict to RPF archive (repeatable) |
| `--uncompressed` | Raw decompressed bytes, no RSC7 header |
| `--dry-run` | List matched files without extracting |
| positional args | Exact RPF entry paths |

## Extraction Modes

- **Default (raw)**: Resource files (.yft, .ydr, .ytd, etc.) are recompressed and include RSC7 headers. These files can be re-imported into RPF archives.
- **`--uncompressed`**: Pure decompressed data without headers. For inspection or processing only.

Binary files (.meta, .xml, etc.) are always written as-is regardless of mode.

## Exit Codes

| Code | Meaning |
|------|---------|
| 0 | Success |
| 1 | Argument error or fatal failure |
| 2 | Completed with partial errors |

## Output Structure

Files are extracted preserving the RPF directory structure:

```
./out/
  common.rpf/
    data/
      handling.meta
      ai/
        vehicleaispeeds.meta
  x64a.rpf/
    levels/
      ...
```

## Dependencies

References `CodeWalker.Core` only. No UI dependencies.

# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

CodeWalker is a GTA V game file viewer/editor written in C# targeting .NET Framework 4.8. It reads RPF archives from the PC version of GTA V and renders the game world using DirectX 11 via SharpDX. Originally by dexyfex.

## Build Commands

```bash
# Build entire solution (requires Visual Studio 2022 / MSBuild with .NET 4.8 targeting pack)
dotnet build CodeWalker.sln

# Build specific project
dotnet build CodeWalker/CodeWalker.csproj

# Build release
dotnet build CodeWalker.sln -c Release

# Build VehicleExtractor CLI (standalone, only depends on Core)
dotnet build CodeWalker.VehicleExtractor/CodeWalker.VehicleExtractor.csproj

# Build RpfExtractor CLI (standalone, only depends on Core)
dotnet build CodeWalker.RpfExtractor/CodeWalker.RpfExtractor.csproj

# Build ScreenshotTool CLI (depends on Core + main app for DX11 renderer)
dotnet build CodeWalker.ScreenshotTool/CodeWalker.ScreenshotTool.csproj
```

**Note:** `CodeWalker.Shaders` is a native C++ HLSL project (vcxproj, toolset v143). It compiles HLSL to `.cso` bytecode in the `Shaders/` directory. Building it requires the Visual Studio C++ workload and Windows SDK. The rest of the solution is C#.

There are no unit tests in this project.

## Architecture

### Solution Structure (Dependency Flow)

```
CodeWalker.Core          (netstandard2.0 class library - game file parsing, no UI)
CodeWalker.WinForms      (net48 library - shared UI controls, depends on Core)
CodeWalker               (net48 WinExe - main app with 3D renderer, depends on Core + WinForms)
CodeWalker.Shaders       (C++ vcxproj - HLSL source → compiled .cso in Shaders/)
```

Thin launcher executables (reference main CodeWalker project, just run a specific form):
- `CodeWalker.Peds` → PedsForm
- `CodeWalker.Vehicles` → VehicleForm
- `CodeWalker.RPFExplorer` → ExploreForm
- `CodeWalker.Gen9Converter` → ConvertAssetsForm

Standalone apps:
- `CodeWalker.ModManager` — mod installation/management tool (active WIP, references Core + WinForms)
- `CodeWalker.VehicleExtractor` — CLI tool for extracting vehicle data to JSON (net6.0, references Core only, no UI). See `CodeWalker.VehicleExtractor/README.md` for full docs.
- `CodeWalker.RpfExtractor` — CLI tool for listing/extracting files from RPF archives (net6.0, references Core only, no UI). AI-friendly: clean stdout/stderr separation, fail-fast errors. See `CodeWalker.RpfExtractor/README.md` for full docs.
- `CodeWalker.ScreenshotTool` — CLI tool for rendering vehicle models and capturing PNG screenshots (net48, references Core + main app for DX11 renderer). Two-stage workflow: `list` discovers vehicles, `screenshot` captures 5 angles. Requires GPU. See `CodeWalker.ScreenshotTool/README.md` for full docs.

### Core Data Pipeline

```
Disk (.rpf archives)
  → RpfManager (scans archives, builds entry/path dictionaries)
    → GameFileCache (LRU cache, demand-loads file types via request queue)
      → GameFile subclasses (YdrFile, YmapFile, YtypFile, YbnFile, ...)
        → Resource layer (Drawable, Texture, Bounds, Frag, ...)
          → RenderableCache (GPU-side LRU, converts to D3D vertex/index buffers)
            → ShaderManager → Shader wrappers (BasicShader, TerrainShader, ...) → .cso bytecode
```

### CodeWalker.Core Key Areas

- **GameFiles/FileTypes/** — One `.cs` per GTA file format (30+ formats): Ydr, Ydd, Yft (models), Ytd (textures), Ymap/Ytyp (world data), Ybn (collision), Ynd/Ynv (paths/navmesh), Ycd (animations), RelFile (audio), etc.
- **GameFiles/MetaTypes/** — GTA meta/binary serialization: Meta, PSO, RBF formats with builders and XML converters. `MetaNames.cs` contains hash-to-name mappings.
- **GameFiles/Resources/** — RSC resource deserialization: `Drawable.cs`, `Texture.cs`, `Bounds.cs`, `Frag.cs`, `Clip.cs`, `Nav.cs`, vertex types, shader params.
- **GameFiles/RpfFile.cs** + **RpfManager.cs** — RPF archive parsing and scanning.
- **GameFiles/GameFileCache.cs** — Central cache that owns all loaded game data; key entry point for any code needing game assets.
- **World/** — World-space domain objects: Space (spatial queries), Entity, Camera, Scenarios, Timecycle, Weather, Water, etc.
- **GameFiles/VehicleDataExtractor.cs** — Extracts complete vehicle data (metadata + fragment/drawable/physics/bounds/lights) into POCO models with built-in JSON serializer. Used by `CodeWalker.VehicleExtractor` CLI.
- **Utils/** — Math types (Vectors, Matrices, Quaternions, BoundingBoxes), TriangleBVH, GTACrypto, FBX conversion.

### Main App (CodeWalker/) Key Areas

- **Rendering/Renderer.cs** — Top-level render loop: world culling, entity lists, LOD selection, shadow dispatch.
- **Rendering/ShaderManager.cs** — Owns all shader instances and render buckets.
- **Rendering/DirectX/** — D3D11 device lifecycle (`DXManager.cs`, `DXForm.cs`), GPU buffers, shadowmaps.
- **Rendering/Shaders/** — Per-shader C# wrappers mapping to compiled HLSL (Basic, Terrain, Water, Sky, Shadow, Deferred, PostProcess, etc.).
- **Project/** — Map editing project system with undo. `ProjectForm.cs` + ~40 edit panels in `Panels/` for every GTA entity type.
- **Forms/** — Viewers for individual file types (ModelForm, YtdForm, MetaForm, RelForm, etc.).
- **World/** — MapSelection (selection state), Widget (3D transform gizmo), settings, search.

### HLSL Shaders (CodeWalker.Shaders/)

~80 HLSL files. Key families:
- `BasicVS_P*.hlsl` — ~25 vertex shader variants for different vertex layouts (PNCT, PNCCTT, PBBNCT, etc.)
- Shared includes in `.hlsli` files (Common, Shadowmap, LightPS, etc.)
- Deferred rendering: DeferredScene + DirLightPS
- Post-processing: Bloom, SSAO, tonemapping compute shaders

## Key Conventions

- **File format classes** inherit from `GameFile` (defined in `GameFiles/GameFile.cs`) and override `Load()`/`Save()` methods.
- **Resource types** use a binary reader pattern with `ResourceDataReader` / `ResourceDataWriter` for RSC7 format serialization.
- **Meta/XML round-tripping**: Most game formats support XML export/import via paired `MetaXml`/`XmlMeta`, `PsoXml`/`XmlPso` classes.
- **Jenkins hashing** (`Jenk.cs`) is used extensively throughout GTA V for name lookups. `MetaNames.cs` and `GameFileCache` maintain hash dictionaries.
- WinForms is the UI framework. Forms use the DockPanel Suite for docking. The 3D viewport uses SharpDX Direct3D 11.
- `GameFileCache` is the central singleton-like object passed to most components that need game data access.
- `ShadersGen9Conversion.xml` in Core maps shader names for Gen9/Enhanced Edition conversion.

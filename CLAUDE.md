# CLAUDE.md

本文件为 Claude Code (claude.ai/code) 在本仓库中工作时提供指导。

## 项目概述

CodeWalker 是一个 GTA V 游戏文件查看器/编辑器，使用 C# 编写，目标框架 .NET Framework 4.8。它读取 PC 版 GTA V 的 RPF 存档，通过 SharpDX 使用 DirectX 11 渲染游戏世界。原作者 dexyfex。

## 构建命令

```bash
# 构建整个解决方案（需要 Visual Studio 2022 / MSBuild 及 .NET 4.8 targeting pack）
dotnet build CodeWalker.sln

# 构建指定项目
dotnet build CodeWalker/CodeWalker.csproj

# Release 构建
dotnet build CodeWalker.sln -c Release

# 构建 VehicleExtractor CLI（独立，仅依赖 Core）
dotnet build CodeWalker.VehicleExtractor/CodeWalker.VehicleExtractor.csproj

# 构建 RpfExtractor CLI（独立，仅依赖 Core）
dotnet build CodeWalker.RpfExtractor/CodeWalker.RpfExtractor.csproj

# 构建 ScreenshotTool CLI（依赖 Core + 主应用的 DX11 渲染器）
dotnet build CodeWalker.ScreenshotTool/CodeWalker.ScreenshotTool.csproj
```

**注意：** `CodeWalker.Shaders` 是原生 C++ HLSL 项目（vcxproj，工具集 v143），将 HLSL 编译为 `Shaders/` 目录下的 `.cso` 字节码。构建需要 Visual Studio C++ 工作负载和 Windows SDK。其余项目均为 C#。

本项目没有单元测试。

## 架构

### 解决方案结构（依赖关系）

```
CodeWalker.Core          (netstandard2.0 类库 - 游戏文件解析，无 UI)
CodeWalker.WinForms      (net48 类库 - 共享 UI 控件，依赖 Core)
CodeWalker               (net48 WinExe - 主应用，含 3D 渲染器，依赖 Core + WinForms)
CodeWalker.Shaders       (C++ vcxproj - HLSL 源码 → 编译后的 .cso 在 Shaders/)
```

薄启动器（引用主 CodeWalker 项目，仅启动特定窗体）：
- `CodeWalker.Peds` → PedsForm
- `CodeWalker.Vehicles` → VehicleForm
- `CodeWalker.RPFExplorer` → ExploreForm
- `CodeWalker.Gen9Converter` → ConvertAssetsForm

独立应用：
- `CodeWalker.ModManager` — Mod 安装/管理工具（开发中，引用 Core + WinForms）
- `CodeWalker.VehicleExtractor` — 将载具数据导出为 JSON 的 CLI 工具（net6.0，仅引用 Core，无 UI）。详见 `CodeWalker.VehicleExtractor/README.md`。
- `CodeWalker.RpfExtractor` — 列出/提取 RPF 存档文件的 CLI 工具（net6.0，仅引用 Core，无 UI）。AI 友好：stdout/stderr 分离，快速失败。详见 `CodeWalker.RpfExtractor/README.md`。
- `CodeWalker.ScreenshotTool` — 渲染载具模型并截取 PNG 图片的 CLI 工具（net48，引用 Core + 主应用的 DX11 渲染器）。两阶段工作流：`list` 发现载具，`screenshot` 截取 5 个角度。需要 GPU。详见 `CodeWalker.ScreenshotTool/README.md`。

### 核心数据管线

```
磁盘 (.rpf 存档)
  → RpfManager（扫描存档，构建条目/路径字典）
    → GameFileCache（LRU 缓存，按需通过请求队列加载文件类型）
      → GameFile 子类（YdrFile, YmapFile, YtypFile, YbnFile, ...）
        → 资源层（Drawable, Texture, Bounds, Frag, ...）
          → RenderableCache（GPU 端 LRU，转换为 D3D 顶点/索引缓冲区）
            → ShaderManager → Shader 包装器（BasicShader, TerrainShader, ...）→ .cso 字节码
```

### CodeWalker.Core 关键区域

- **GameFiles/FileTypes/** — 每种 GTA 文件格式对应一个 `.cs`（30+ 种格式）：Ydr, Ydd, Yft（模型）, Ytd（贴图）, Ymap/Ytyp（世界数据）, Ybn（碰撞）, Ynd/Ynv（路径/导航网格）, Ycd（动画）, RelFile（音频）等。
- **GameFiles/MetaTypes/** — GTA meta/二进制序列化：Meta, PSO, RBF 格式及其构建器和 XML 转换器。`MetaNames.cs` 包含哈希到名称的映射。
- **GameFiles/Resources/** — RSC 资源反序列化：`Drawable.cs`, `Texture.cs`, `Bounds.cs`, `Frag.cs`, `Clip.cs`, `Nav.cs`，顶点类型，着色器参数。
- **GameFiles/RpfFile.cs** + **RpfManager.cs** — RPF 存档解析和扫描。
- **GameFiles/GameFileCache.cs** — 拥有所有已加载游戏数据的中央缓存；需要游戏资产的代码的主要入口点。
- **World/** — 世界空间领域对象：Space（空间查询）, Entity, Camera, Scenarios, Timecycle, Weather, Water 等。
- **GameFiles/VehicleDataExtractor.cs** — 将完整载具数据（元数据 + fragment/drawable/物理/碰撞/灯光）提取为 POCO 模型，内置 JSON 序列化器。供 `CodeWalker.VehicleExtractor` CLI 使用。
- **Utils/** — 数学类型（Vectors, Matrices, Quaternions, BoundingBoxes）, TriangleBVH, GTACrypto, FBX 转换。

### 主应用（CodeWalker/）关键区域

- **Rendering/Renderer.cs** — 顶层渲染循环：世界裁剪、实体列表、LOD 选择、阴影调度。
- **Rendering/ShaderManager.cs** — 拥有所有着色器实例和渲染桶。
- **Rendering/DirectX/** — D3D11 设备生命周期（`DXManager.cs`, `DXForm.cs`）、GPU 缓冲区、阴影贴图。
- **Rendering/Shaders/** — 逐着色器 C# 包装器，映射到已编译的 HLSL（Basic, Terrain, Water, Sky, Shadow, Deferred, PostProcess 等）。
- **Project/** — 地图编辑项目系统，含撤销功能。`ProjectForm.cs` + `Panels/` 下约 40 个编辑面板，覆盖每种 GTA 实体类型。
- **Forms/** — 单个文件类型的查看器（ModelForm, YtdForm, MetaForm, RelForm 等）。
- **World/** — MapSelection（选择状态）, Widget（3D 变换手柄）, 设置, 搜索。

### HLSL 着色器（CodeWalker.Shaders/）

约 80 个 HLSL 文件。主要系列：
- `BasicVS_P*.hlsl` — 约 25 个顶点着色器变体，对应不同顶点布局（PNCT, PNCCTT, PBBNCT 等）
- `.hlsli` 文件中的共享 include（Common, Shadowmap, LightPS 等）
- 延迟渲染：DeferredScene + DirLightPS
- 后处理：Bloom, SSAO, 色调映射计算着色器

## 代码所有权

仅 `CodeWalker.RpfExtractor` 和 `CodeWalker.ScreenshotTool` 是用户自行编写的。其余所有项目（Core、主应用、WinForms、VehicleExtractor 等）均从上游 fork 而来——除非明确需要修复 bug 或集成新功能，否则不要修改上游代码。

## 载具 `_hi` 后缀资产

`_hi` 后缀的载具文件（如 `adder_hi.yft`、`adder+hi.ytd`）是**次世代增强版叠加资产**，不是更高质量的完整模型。标准文件（如 `adder.yft`）包含完整的 4 级 LOD 层级（HIGH/MED/LOW/VLOW），是游戏正常渲染使用的模型。`_hi` 资产是仅在次世代平台上按需流式加载的近距离叠加增强。

- **VehicleExtractor**：必须使用标准（非 `_hi`）模型，以获取完整保真度的导出数据。
- **ScreenshotTool**：有意同时列出和接受 `_hi` 与标准模型——由调用者决定截图对象。
- **主应用 VehicleForm**：通过 `hidef=true` 默认加载 `_hi`——这是上游行为，不要修改。

## 关键约定

- **文件格式类**继承自 `GameFile`（定义在 `GameFiles/GameFile.cs`），重写 `Load()`/`Save()` 方法。
- **资源类型**使用二进制读取器模式，通过 `ResourceDataReader` / `ResourceDataWriter` 进行 RSC7 格式序列化。
- **Meta/XML 往返转换**：大多数游戏格式支持通过配对的 `MetaXml`/`XmlMeta`、`PsoXml`/`XmlPso` 类进行 XML 导出/导入。
- **Jenkins 哈希**（`Jenk.cs`）在整个 GTA V 中广泛用于名称查找。`MetaNames.cs` 和 `GameFileCache` 维护哈希字典。
- WinForms 是 UI 框架。窗体使用 DockPanel Suite 实现停靠。3D 视口使用 SharpDX Direct3D 11。
- `GameFileCache` 是传递给大多数需要游戏数据访问的组件的中央单例对象。
- Core 中的 `ShadersGen9Conversion.xml` 映射 Gen9/增强版着色器名称。

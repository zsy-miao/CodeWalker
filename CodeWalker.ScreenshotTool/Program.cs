using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Windows.Forms;
using CodeWalker.GameFiles;
using CodeWalker.Utils;

namespace CodeWalker.ScreenshotTool
{
    class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            if (args.Length == 0 || args.Contains("--help") || args.Contains("-h"))
            {
                PrintUsage();
                return 0;
            }

            // Parse global args and find subcommand
            string gtaFolder = null;
            string subcommand = null;
            int subcommandIndex = -1;

            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--gta":
                    case "-g":
                        if (i + 1 < args.Length) gtaFolder = args[++i];
                        break;
                    case "list":
                    case "screenshot":
                        subcommand = args[i];
                        subcommandIndex = i + 1;
                        i = args.Length; // stop global parsing
                        break;
                    default:
                        if (!args[i].StartsWith("-"))
                        {
                            Error($"Unknown command: {args[i]}. Use 'list' or 'screenshot'.");
                            return 1;
                        }
                        Error($"Unknown option: {args[i]}");
                        return 1;
                }
            }

            if (subcommand == null)
            {
                Error("No command specified. Use 'list' or 'screenshot'.");
                PrintUsage();
                return 1;
            }

            if (string.IsNullOrEmpty(gtaFolder))
            {
                Error("Missing required --gta argument.");
                Error("Usage: ScreenshotTool --gta <path> " + subcommand + " [options]");
                Error("  --gta   Path to GTA V build directory containing RPF archives (e.g., X:\\gta5\\build\\dev_ng)");
                return 1;
            }

            if (!Directory.Exists(gtaFolder))
            {
                Error($"GTA folder not found: {gtaFolder}");
                return 1;
            }

            var subArgs = subcommandIndex < args.Length
                ? args.Skip(subcommandIndex).ToArray()
                : Array.Empty<string>();

            // For list command, we don't need full GameFileCache, just RPF scanning
            if (subcommand == "list")
            {
                return RunList(gtaFolder, subArgs);
            }

            // For screenshot, we need the full rendering pipeline
            return RunScreenshot(gtaFolder, subArgs);
        }

        // ─── LIST ───────────────────────────────────────────────────────

        static int RunList(string gtaFolder, string[] args)
        {
            string filter = null;

            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--filter":
                        if (i + 1 < args.Length) filter = args[++i].ToLowerInvariant();
                        break;
                    default:
                        Error($"Unknown list option: {args[i]}");
                        return 1;
                }
            }

            // Load keys
            Info("Loading keys...");
            bool gen9 = IsGen9Folder(gtaFolder);
            try
            {
                GTA5Keys.LoadFromPath(gtaFolder, gen9);
            }
            catch (Exception ex)
            {
                Error($"Failed to load keys: {ex.Message}");
                return 3;
            }

            // Scan RPFs
            Info("Scanning RPF archives...");
            var rpfman = new RpfManager();
            rpfman.Init(gtaFolder, gen9,
                s => { if (s.StartsWith("Scanning ")) Info(s); },
                s => Info(s),
                rootOnly: false, buildIndex: false);

            // Collect all .yft short names
            var vehicles = new List<string>();
            foreach (var rpf in rpfman.AllRpfs)
            {
                if (rpf.AllEntries == null) continue;
                foreach (var entry in rpf.AllEntries)
                {
                    if (entry.NameLower == null || !entry.NameLower.EndsWith(".yft")) continue;
                    string shortName = entry.GetShortNameLower();
                    if (filter != null && !shortName.Contains(filter)) continue;
                    vehicles.Add(shortName);
                }
            }

            // Deduplicate (DLC overrides base) and sort
            vehicles = vehicles.Distinct().OrderBy(v => v).ToList();

            var result = new
            {
                gta_path = gtaFolder,
                vehicles = vehicles,
                total = vehicles.Count
            };

            var options = new JsonSerializerOptions { WriteIndented = true };
            Console.WriteLine(JsonSerializer.Serialize(result, options));
            return 0;
        }

        // ─── SCREENSHOT ─────────────────────────────────────────────────

        static int RunScreenshot(string gtaFolder, string[] args)
        {
            string outputDir = null;
            string anglesArg = null;
            string resolutionArg = null;
            string fovArg = null;
            var vehicleNames = new List<string>();

            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--output":
                    case "-o":
                        if (i + 1 < args.Length) outputDir = args[++i];
                        break;
                    case "--angles":
                        if (i + 1 < args.Length) anglesArg = args[++i];
                        break;
                    case "--resolution":
                        if (i + 1 < args.Length) resolutionArg = args[++i];
                        break;
                    case "--fov":
                        if (i + 1 < args.Length) fovArg = args[++i];
                        break;
                    default:
                        if (args[i].StartsWith("-"))
                        {
                            Error($"Unknown screenshot option: {args[i]}");
                            return 1;
                        }
                        vehicleNames.Add(args[i].ToLowerInvariant());
                        break;
                }
            }

            // Validate required args
            if (string.IsNullOrEmpty(outputDir))
            {
                Error("Missing required --output argument.");
                Error("Usage: ScreenshotTool --gta <path> screenshot --output <dir> <vehicle> [vehicle...]");
                Error("  --output   Directory for PNG output files (auto-created)");
                return 1;
            }

            if (vehicleNames.Count == 0)
            {
                Error("No vehicle names specified.");
                Error("Usage: ScreenshotTool --gta <path> screenshot --output <dir> <vehicle> [vehicle...]");
                Error("Use 'ScreenshotTool --gta <path> list' to see available vehicle names.");
                return 1;
            }

            // Parse angles
            string[] angles;
            try
            {
                angles = CameraAngles.ParseAngles(anglesArg);
            }
            catch (ArgumentException ex)
            {
                Error(ex.Message);
                return 1;
            }

            // Parse resolution
            int width = 960, height = 540;
            if (!string.IsNullOrEmpty(resolutionArg))
            {
                var parts = resolutionArg.Split('x', 'X');
                if (parts.Length != 2 || !int.TryParse(parts[0], out width) || !int.TryParse(parts[1], out height))
                {
                    Error($"Invalid resolution format: {resolutionArg}. Expected WxH (e.g., 960x540)");
                    return 1;
                }
            }

            // Parse FOV
            float fovDegrees = 60f;
            if (!string.IsNullOrEmpty(fovArg))
            {
                if (!float.TryParse(fovArg, out fovDegrees))
                {
                    Error($"Invalid FOV value: {fovArg}. Expected number in degrees (e.g., 60)");
                    return 1;
                }
            }

            // Create output directory
            outputDir = Path.GetFullPath(outputDir);
            try
            {
                if (!Directory.Exists(outputDir))
                    Directory.CreateDirectory(outputDir);
            }
            catch (Exception ex)
            {
                Error($"Cannot create output directory '{outputDir}': {ex.Message}");
                return 1;
            }

            // Set PathUtil.AppPath to CodeWalker root (for shaders)
            string exeDir = Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location);
            string cwRoot = Path.GetFullPath(Path.Combine(exeDir, ".."));
            // Check if Shaders directory exists relative to CW root
            if (!Directory.Exists(Path.Combine(cwRoot, "Shaders")))
            {
                // Try the exe directory itself
                if (Directory.Exists(Path.Combine(exeDir, "Shaders")))
                {
                    cwRoot = exeDir;
                }
                else
                {
                    // Try CodeWalker source tree layout
                    string srcRoot = Path.GetFullPath(Path.Combine(exeDir, "..", "..", "..", ".."));
                    if (Directory.Exists(Path.Combine(srcRoot, "Shaders")))
                    {
                        cwRoot = srcRoot;
                    }
                    else
                    {
                        Error("Cannot find Shaders/ directory. Ensure ScreenshotTool runs from the CodeWalker build output.");
                        Error($"Searched: {Path.Combine(cwRoot, "Shaders")}, {Path.Combine(exeDir, "Shaders")}, {Path.Combine(srcRoot, "Shaders")}");
                        return 3;
                    }
                }
            }
            PathUtil.AppPath = cwRoot;
            Info($"Using shader path: {cwRoot}");

            // Load keys
            Info("Loading keys...");
            bool gen9 = IsGen9Folder(gtaFolder);
            try
            {
                GTA5Keys.LoadFromPath(gtaFolder, gen9);
            }
            catch (Exception ex)
            {
                Error($"Failed to load keys: {ex.Message}");
                return 3;
            }

            // Init GameFileCache
            Info("Initializing game file cache...");
            var cache = new GameFileCache(2147483648, 10.0, gtaFolder, gen9, "DLC", false, "");
            cache.Init(s => Info(s), s => Error(s));

            if (!cache.IsInited)
            {
                Error("GameFileCache failed to initialize.");
                return 3;
            }
            Info($"Cache initialized. YftDict has {cache.YftDict.Count} entries.");

            // Init DirectX rendering
            ScreenshotForm form;
            try
            {
                form = new ScreenshotForm(cache, width, height);
                if (!form.InitRendering())
                {
                    Error("Failed to create DirectX 11 device. Ensure GPU is available (no headless/CI).");
                    return 3;
                }
            }
            catch (Exception ex)
            {
                Error($"Failed to create DirectX 11 device: {ex.Message}");
                Error(ex.ToString());
                return 3;
            }

            form.SetFieldOfView(fovDegrees);

            // Process each vehicle
            var results = new List<object>();
            int succeeded = 0;
            int failed = 0;

            foreach (var vehicleName in vehicleNames)
            {
                Info($"Processing: {vehicleName}");

                uint hash = JenkHash.GenHash(vehicleName);
                RpfFileEntry yftEntry;
                if (!cache.YftDict.TryGetValue(hash, out yftEntry))
                {
                    Error($"Vehicle '{vehicleName}' not found in game files.");
                    Error("Use 'ScreenshotTool --gta <path> list' to see available vehicle names.");
                    results.Add(new
                    {
                        name = vehicleName,
                        success = false,
                        error = $"Vehicle '{vehicleName}' not found in game files"
                    });
                    failed++;
                    continue;
                }

                // Load YFT
                YftFile yft = cache.GetYft(hash);
                if (yft == null)
                {
                    results.Add(new
                    {
                        name = vehicleName,
                        success = false,
                        error = $"Failed to load YFT for '{vehicleName}'"
                    });
                    failed++;
                    continue;
                }

                // Wait for YFT to load
                int loadTimeout = 30000; // 30 seconds
                int waited = 0;
                while (!yft.Loaded && waited < loadTimeout)
                {
                    cache.ContentThreadProc();
                    Thread.Sleep(10);
                    waited += 10;
                }

                if (!yft.Loaded)
                {
                    results.Add(new
                    {
                        name = vehicleName,
                        success = false,
                        error = $"Timeout loading YFT for '{vehicleName}'"
                    });
                    failed++;
                    continue;
                }

                if (yft.Fragment?.Drawable == null)
                {
                    results.Add(new
                    {
                        name = vehicleName,
                        success = false,
                        error = $"YFT '{vehicleName}' has no drawable fragment"
                    });
                    failed++;
                    continue;
                }

                form.SetVehicle(yft, hash);

                // Render-pump cycle: render queues renderables/textures, pump loads them
                // Need multiple cycles because dependencies are discovered progressively
                for (int cycle = 0; cycle < 5; cycle++)
                {
                    form.RenderFrames(2);
                    form.PumpContentThread();
                }

                // Capture screenshots for each angle
                var screenshots = new Dictionary<string, string>();
                bool vehicleSuccess = true;

                foreach (var angle in angles)
                {
                    try
                    {
                        form.SetCameraAngle(angle);

                        // Final render-pump-render to ensure everything is loaded
                        form.RenderFrames(2);
                        form.PumpContentThread();
                        form.RenderFrames(3);

                        string filename = $"{vehicleName}_{angle}.png";
                        string outputPath = Path.Combine(outputDir, filename);
                        form.SaveScreenshot(outputPath);

                        screenshots[angle] = outputPath;
                        Info($"  {angle}: {outputPath}");
                    }
                    catch (Exception ex)
                    {
                        Error($"  Failed to capture {angle} for {vehicleName}: {ex.Message}");
                        vehicleSuccess = false;
                    }
                }

                if (vehicleSuccess && screenshots.Count == angles.Length)
                {
                    results.Add(new
                    {
                        name = vehicleName,
                        success = true,
                        screenshots = screenshots
                    });
                    succeeded++;
                }
                else
                {
                    results.Add(new
                    {
                        name = vehicleName,
                        success = false,
                        error = $"Only captured {screenshots.Count}/{angles.Length} angles",
                        screenshots = screenshots
                    });
                    failed++;
                }

                Info($"  Done: {vehicleName} ({screenshots.Count}/{angles.Length} angles)");
            }

            // Output JSON result
            var jsonResult = new
            {
                vehicles = results,
                total = vehicleNames.Count,
                succeeded = succeeded,
                failed = failed
            };

            var jsonOptions = new JsonSerializerOptions { WriteIndented = true };
            Console.WriteLine(JsonSerializer.Serialize(jsonResult, jsonOptions));

            // Cleanup
            try
            {
                form.Shutdown();
                form.Dispose();
            }
            catch { }

            return failed > 0 ? 2 : 0;
        }

        // ─── Helpers ────────────────────────────────────────────────────

        static bool IsGen9Folder(string folder)
        {
            return File.Exists(Path.Combine(folder, "bink2w64_2.dll"));
        }

        static void Info(string msg) => Console.Error.WriteLine(msg);
        static void Error(string msg) => Console.Error.WriteLine("ERROR: " + msg);

        static void PrintUsage()
        {
            Console.Error.WriteLine(@"ScreenshotTool - GTA V Vehicle Screenshot CLI

Render GTA V vehicle models and capture screenshots. Designed for AI-driven CLI tools.
All progress/status output goes to stderr; JSON results go to stdout.

USAGE:
  ScreenshotTool --gta <path> <command> [options]

GLOBAL OPTIONS:
  --gta, -g <path>       (required) Path to GTA V build folder (e.g., X:\gta5\build\dev_ng)
  --help, -h             Show this help

COMMANDS:

  list                   List available vehicle names from RPF archives
    --filter <pattern>     Filter by name substring (e.g., ""super"", ""adder"")

  screenshot             Capture vehicle screenshots
    --output, -o <dir>     (required) Output directory for PNG files (auto-created)
    --angles <list>        Comma-separated: front,side,rear,top,quarter,all (default: all)
    --resolution <WxH>     Image resolution (default: 960x540)
    --fov <degrees>        Field of view (default: 60)

    Positional arguments are vehicle names (at least one required).

EXIT CODES:
  0  All vehicles captured successfully
  1  Invalid arguments or vehicle not found
  2  Completed with some vehicle capture failures
  3  Infrastructure error (GPU, shaders, RPF loading)

EXAMPLES:
  # List all available vehicles
  ScreenshotTool -g ""X:\gta5\build\dev_ng"" list

  # List vehicles matching a pattern
  ScreenshotTool -g ""X:\gta5\build\dev_ng"" list --filter super

  # Capture one vehicle, all angles
  ScreenshotTool -g ""X:\gta5\build\dev_ng"" screenshot -o ./ref adder

  # Capture multiple vehicles, specific angles
  ScreenshotTool -g ""X:\gta5\build\dev_ng"" screenshot -o ./ref --angles front,quarter adder zentorno t20");
        }
    }
}

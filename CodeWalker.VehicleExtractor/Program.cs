using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using CodeWalker.GameFiles;

namespace VehicleExtractor
{
    class Program
    {
        static int Main(string[] args)
        {
            if (args.Length == 0 || args.Contains("--help") || args.Contains("-h"))
            {
                PrintUsage();
                return 0;
            }

            string gtaFolder = null;
            string outputFolder = null;
            var vehicleNames = new List<string>();
            bool listOnly = false;
            bool all = false;
            string filterType = null;
            string filterClass = null;
            bool quiet = false;
            string format = null; // null = auto-detect, "json" or "full"
            bool noTextures = false;

            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--gta":
                    case "-g":
                        if (i + 1 < args.Length) gtaFolder = args[++i];
                        break;
                    case "--output":
                    case "-o":
                        if (i + 1 < args.Length) outputFolder = args[++i];
                        break;
                    case "--vehicle":
                    case "-v":
                        if (i + 1 < args.Length) vehicleNames.Add(args[++i]);
                        break;
                    case "--all":
                    case "-a":
                        all = true;
                        break;
                    case "--list":
                    case "-l":
                        listOnly = true;
                        break;
                    case "--type":
                        if (i + 1 < args.Length) filterType = args[++i];
                        break;
                    case "--class":
                        if (i + 1 < args.Length) filterClass = args[++i];
                        break;
                    case "--quiet":
                    case "-q":
                        quiet = true;
                        break;
                    case "--format":
                        if (i + 1 < args.Length) format = args[++i].ToLowerInvariant();
                        break;
                    case "--no-textures":
                        noTextures = true;
                        break;
                    default:
                        if (!args[i].StartsWith("-"))
                            vehicleNames.Add(args[i]);
                        else
                            Error($"Unknown option: {args[i]}");
                        break;
                }
            }

            // Auto-detect format: stdout defaults to json, file output defaults to full
            if (format == null)
            {
                format = string.IsNullOrEmpty(outputFolder) ? "json" : "full";
            }
            if (format != "json" && format != "full")
            {
                Error($"Unknown format: {format}. Use 'json' or 'full'.");
                return 1;
            }

            if (string.IsNullOrEmpty(gtaFolder))
            {
                Error("--gta <path> is required. Specify your GTA V installation folder.");
                return 1;
            }
            if (!Directory.Exists(gtaFolder))
            {
                Error($"GTA folder not found: {gtaFolder}");
                return 1;
            }

            // Load keys
            Log(quiet, "Loading keys...");
            try
            {
                bool isGen9 = IsGen9Folder(gtaFolder);
                GTA5Keys.LoadFromPath(gtaFolder, isGen9);
            }
            catch (Exception ex)
            {
                Error($"Failed to load keys: {ex.Message}");
                return 1;
            }

            // Init GameFileCache
            Log(quiet, "Initializing game file cache...");
            bool gen9 = IsGen9Folder(gtaFolder);
            var gfc = new GameFileCache(2147483648, 10, gtaFolder, gen9, "", false, "");
            gfc.EnableDlc = true;
            gfc.EnableMods = false;
            gfc.LoadPeds = false;
            gfc.LoadVehicles = true;
            gfc.LoadArchetypes = false;
            gfc.BuildExtendedJenkIndex = false;
            gfc.DoFullStringIndex = false;
            gfc.LoadAudio = false;
            gfc.Init(s => Log(quiet, s), s => { });

            if (gfc.VehiclesInitDict == null || gfc.VehiclesInitDict.Count == 0)
            {
                Error("No vehicles found in game files.");
                return 1;
            }

            Log(quiet, $"Found {gfc.VehiclesInitDict.Count} vehicles.");

            // Apply filters
            var allVehicles = gfc.VehiclesInitDict.Values.ToList();
            if (!string.IsNullOrEmpty(filterType))
            {
                allVehicles = allVehicles.Where(v =>
                    v.type != null && v.type.IndexOf(filterType, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            }
            if (!string.IsNullOrEmpty(filterClass))
            {
                allVehicles = allVehicles.Where(v =>
                    v.vehicleClass != null && v.vehicleClass.IndexOf(filterClass, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            }

            // --list mode
            if (listOnly)
            {
                foreach (var v in allVehicles.OrderBy(v => v.modelName))
                {
                    Console.WriteLine($"{v.modelName}\t{v.type}\t{v.vehicleClass}\t{v.vehicleMakeName}");
                }
                return 0;
            }

            // Determine vehicles to extract
            List<VehicleInitData> toExtract;
            if (all)
            {
                toExtract = allVehicles;
            }
            else if (vehicleNames.Count > 0)
            {
                toExtract = new List<VehicleInitData>();
                foreach (var name in vehicleNames)
                {
                    var hash = JenkHash.GenHash(name.ToLowerInvariant());
                    if (gfc.VehiclesInitDict.TryGetValue(hash, out var vid))
                    {
                        toExtract.Add(vid);
                    }
                    else
                    {
                        Error($"Vehicle not found: {name}");
                    }
                }
            }
            else
            {
                Error("Specify vehicles with --vehicle <name>, bare args, or --all.");
                return 1;
            }

            if (toExtract.Count == 0)
            {
                Error("No vehicles to extract.");
                return 1;
            }

            bool toStdout = string.IsNullOrEmpty(outputFolder);
            if (!toStdout && !Directory.Exists(outputFolder))
            {
                Directory.CreateDirectory(outputFolder);
            }

            // Extract
            int done = 0;
            int errors = 0;
            foreach (var vid in toExtract.OrderBy(v => v.modelName))
            {
                var name = vid.modelName;
                Log(quiet, $"[{done + 1}/{toExtract.Count}] Extracting {name}...");

                try
                {
                    var modelNameLower = name.ToLowerInvariant();
                    var modelHash = JenkHash.GenHash(modelNameLower);

                    // Use standard model (contains full LOD hierarchy).
                    // _hi variants are Enhanced Edition overlay assets without complete LODs.
                    var yft = gfc.GetYft(modelHash);

                    // Pump content thread to load the file
                    for (int i = 0; i < 5000 && (yft == null || !yft.Loaded); i++)
                    {
                        gfc.ContentThreadProc();
                        Thread.Sleep(1);
                        if (yft == null)
                        {
                            yft = gfc.GetYft(modelHash);
                        }
                    }

                    if (yft == null || !yft.Loaded)
                    {
                        throw new Exception("Failed to load YFT file (timeout)");
                    }

                    // Lookup CarVariation
                    CVehicleModelInfoVariation_418053801 carVar = null;
                    gfc.CarVariationsDict?.TryGetValue(modelHash, out carVar);

                    // Lookup handling data
                    CHandlingDataItem handlingData = null;
                    if (!string.IsNullOrEmpty(vid.handlingId))
                    {
                        gfc.HandlingDataDict?.TryGetValue(vid.handlingId.ToUpperInvariant(), out handlingData);
                    }
                    if (handlingData == null)
                    {
                        Log(quiet, $"  WARNING: No handling data for handlingId '{vid.handlingId}'");
                    }

                    // Lookup carcols light settings and siren settings
                    vehicleLightSettings carColsLights = null;
                    sirenSettings sirenData = null;
                    if (carVar != null)
                    {
                        gfc.CarColsLightsDict?.TryGetValue((byte)carVar.lightSettings, out carColsLights);
                        gfc.CarColsSirensDict?.TryGetValue((byte)carVar.sirenSettings, out sirenData);
                    }

                    // Extract data
                    var data = VehicleDataExtractor.Extract(vid, yft, carVar, handlingData, carColsLights, sirenData);

                    if (format == "full" && !toStdout)
                    {
                        // Full format: directory per vehicle
                        var vehicleDir = Path.Combine(outputFolder, name);
                        Directory.CreateDirectory(vehicleDir);

                        // Export textures (unless skipped)
                        if (!noTextures)
                        {
                            var txdName = vid.txdName?.ToLowerInvariant() ?? modelNameLower;
                            var txdHash = JenkHash.GenHash(txdName);
                            YtdFile externalYtd = gfc.GetYtd(txdHash);
                            for (int w = 0; w < 5000 && (externalYtd != null && !externalYtd.Loaded); w++)
                            {
                                gfc.ContentThreadProc();
                                Thread.Sleep(1);
                            }
                            if (externalYtd != null && !externalYtd.Loaded) externalYtd = null;

                            data.Textures = VehicleDataExtractor.ExportTextures(yft, vehicleDir, externalYtd, txdName + ".ytd");
                            Log(quiet, $"  Exported {data.Textures.Length} textures");

                            // Fill txdParentName
                            var parentHash = gfc.TryGetParentYtdHash(txdHash);
                            if (parentHash != 0 && data.GameConfig != null)
                            {
                                var parentName = JenkIndex.TryGetString(parentHash);
                                data.GameConfig.TxdParentName = string.IsNullOrEmpty(parentName) ? ("0x" + parentHash.ToString("X8")) : parentName;
                            }
                        }

                        // Write vehicle.json
                        var json = VehicleDataExtractor.ToJson(data);
                        File.WriteAllText(Path.Combine(vehicleDir, "vehicle.json"), json, System.Text.Encoding.UTF8);

                        // Write fragment.yft.xml
                        Log(quiet, $"  Writing YFT XML...");
                        var xml = VehicleDataExtractor.GetYftXml(yft);
                        File.WriteAllText(Path.Combine(vehicleDir, "fragment.yft.xml"), xml, System.Text.Encoding.UTF8);
                    }
                    else
                    {
                        // JSON mode: single file
                        var json = VehicleDataExtractor.ToJson(data);

                        if (toStdout)
                        {
                            Console.WriteLine(json);
                        }
                        else
                        {
                            var filePath = Path.Combine(outputFolder, name + ".json");
                            File.WriteAllText(filePath, json, System.Text.Encoding.UTF8);
                        }
                    }
                }
                catch (Exception ex)
                {
                    errors++;
                    Error($"  ERROR [{name}]: {ex.Message}");
                }

                done++;
            }

            Log(quiet, $"Done. {done} processed, {errors} errors.");
            return errors > 0 ? 2 : 0;
        }

        static bool IsGen9Folder(string folder)
        {
            return File.Exists(Path.Combine(folder, "bink2w64_2.dll"));
        }

        static void Log(bool quiet, string msg)
        {
            if (!quiet) Console.Error.WriteLine(msg);
        }

        static void Error(string msg)
        {
            Console.Error.WriteLine("ERROR: " + msg);
        }

        static void PrintUsage()
        {
            Console.WriteLine(@"VehicleExtractor - GTA V Vehicle Data Extraction CLI (v2)

Extract complete vehicle data from GTA V game files. Outputs structured
metadata (JSON) and full 3D model data (YFT XML + DDS textures) suitable
for vehicle reconstruction in external engines.

USAGE:
  VehicleExtractor --gta <path> -o <output> [options] [vehicle_names...]

REQUIRED:
  --gta, -g <path>       Path to GTA V installation folder

OUTPUT:
  --output, -o <path>    Output folder (recommended). If omitted, prints JSON to stdout
  --format <full|json>   Output format:
                           full : [DEFAULT when -o is set] one directory per vehicle with:
                                  vehicle.json     - structured metadata (87 config fields,
                                                     lights, textures, car variations)
                                  fragment.yft.xml - lossless 3D data (mesh, skeleton,
                                                     physics, collision, materials)
                                  textures/*.dds   - embedded texture files
                           json : metadata-only, one .json per vehicle (no 3D data).
                                  Use only when you specifically don't need mesh/physics.
                                  [DEFAULT when writing to stdout]
  --no-textures          Skip DDS texture export in full mode

VEHICLE SELECTION:
  --vehicle, -v <name>   Extract specific vehicle (repeatable)
  --all, -a              Extract all vehicles
  <name>                 Bare arguments treated as vehicle names

FILTERS:
  --type <type>          Filter by vehicle type (e.g. CAR, BIKE, HELI, BOAT)
  --class <class>        Filter by vehicle class (e.g. MUSCLE, SUPER, SUV)

MODES:
  --list, -l             List vehicles (tab-separated) and exit
  --quiet, -q            Suppress progress messages (stderr)
  --help, -h             Show this help

EXIT CODES:
  0  Success
  1  Invalid arguments or fatal error
  2  Completed with some extraction errors

EXAMPLES:
  # List all vehicles
  VehicleExtractor -g ""C:\GTA V"" --list

  # Extract vehicles with full data (default when -o is set)
  VehicleExtractor -g ""C:\GTA V"" -o ./output adder zentorno

  # Extract all vehicles (full format: JSON + YFT XML + textures)
  VehicleExtractor -g ""C:\GTA V"" -o ./all_vehicles --all

  # Metadata-only JSON to stdout (for quick queries, pipe to jq)
  VehicleExtractor -g ""C:\GTA V"" -q adder | jq '.gameConfig.flags'

  # Metadata-only JSON files (explicitly skip 3D data)
  VehicleExtractor -g ""C:\GTA V"" --format json -o ./metadata --all

  # Extract all SUVs
  VehicleExtractor -g ""C:\GTA V"" -o ./suvs --all --class SUV");
        }
    }
}

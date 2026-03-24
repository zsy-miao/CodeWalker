using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using CodeWalker.GameFiles;

namespace RpfExtractor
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
                    case "extract":
                    case "list-textures":
                        subcommand = args[i];
                        subcommandIndex = i + 1;
                        i = args.Length; // stop global parsing
                        break;
                    default:
                        if (!args[i].StartsWith("-"))
                        {
                            Error($"Unknown command: {args[i]}. Use 'list', 'extract', or 'list-textures'.");
                            return 1;
                        }
                        Error($"Unknown option: {args[i]}");
                        return 1;
                }
            }

            if (subcommand == null)
            {
                Error("No command specified. Use 'list', 'extract', or 'list-textures'.");
                PrintUsage();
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
            Info("Loading keys...");
            bool gen9 = IsGen9Folder(gtaFolder);
            try
            {
                GTA5Keys.LoadFromPath(gtaFolder, gen9);
            }
            catch (Exception ex)
            {
                Error($"Failed to load keys: {ex.Message}");
                return 1;
            }

            // Scan RPF archives
            int scanCount = 0;
            var rpfman = new RpfManager();
            rpfman.Init(gtaFolder, gen9,
                s => { if (s.StartsWith("Scanning ")) scanCount++; },
                s => Info(s),
                rootOnly: false, buildIndex: false);

            int totalEntries = 0;
            foreach (var rpf in rpfman.AllRpfs)
                totalEntries += rpf.AllEntries.Count;
            Info($"Scanned {scanCount} RPF archives, {totalEntries} entries.");

            // Parse subcommand args
            var subArgs = subcommandIndex < args.Length
                ? args.Skip(subcommandIndex).ToArray()
                : Array.Empty<string>();

            return subcommand switch
            {
                "list" => RunList(rpfman, subArgs),
                "extract" => RunExtract(rpfman, subArgs),
                "list-textures" => RunListTextures(rpfman, subArgs),
                _ => 1
            };
        }

        // ─── LIST ───────────────────────────────────────────────────────

        static int RunList(RpfManager rpfman, string[] args)
        {
            string pattern = null;
            var rpfFilters = new List<string>();
            bool json = false;

            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--pattern":
                    case "-p":
                        if (i + 1 < args.Length) pattern = args[++i];
                        break;
                    case "--rpf":
                        if (i + 1 < args.Length) rpfFilters.Add(args[++i].ToLowerInvariant());
                        break;
                    case "--json":
                        json = true;
                        break;
                    default:
                        Error($"Unknown list option: {args[i]}");
                        return 1;
                }
            }

            Regex globRegex = pattern != null ? GlobToRegex(pattern) : null;

            var entries = CollectEntries(rpfman, globRegex, rpfFilters);
            Info($"Listing {entries.Count} matching files...");

            if (json)
            {
                var items = entries.Select(e => new
                {
                    path = e.Path,
                    name = e.Name,
                    size = (e is RpfFileEntry fe) ? fe.GetFileSize() : 0,
                    type = e is RpfResourceFileEntry ? "resource" : "binary",
                    rpf = e.File?.Path ?? ""
                });
                var options = new JsonSerializerOptions { WriteIndented = true };
                Console.WriteLine(JsonSerializer.Serialize(items, options));
            }
            else
            {
                Console.WriteLine("path\tsize\ttype");
                foreach (var e in entries)
                {
                    var fe = e as RpfFileEntry;
                    long size = fe?.GetFileSize() ?? 0;
                    string type = e is RpfResourceFileEntry ? "resource" : "binary";
                    Console.WriteLine($"{e.Path}\t{size}\t{type}");
                }
            }

            return 0;
        }

        // ─── EXTRACT ────────────────────────────────────────────────────

        static int RunExtract(RpfManager rpfman, string[] args)
        {
            string outputDir = null;
            string pattern = null;
            var rpfFilters = new List<string>();
            var exactPaths = new List<string>();
            bool uncompressed = false;
            bool dryRun = false;

            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--output":
                    case "-o":
                        if (i + 1 < args.Length) outputDir = args[++i];
                        break;
                    case "--pattern":
                    case "-p":
                        if (i + 1 < args.Length) pattern = args[++i];
                        break;
                    case "--rpf":
                        if (i + 1 < args.Length) rpfFilters.Add(args[++i].ToLowerInvariant());
                        break;
                    case "--uncompressed":
                        uncompressed = true;
                        break;
                    case "--dry-run":
                        dryRun = true;
                        break;
                    default:
                        if (args[i].StartsWith("-"))
                        {
                            Error($"Unknown extract option: {args[i]}");
                            return 1;
                        }
                        exactPaths.Add(args[i]);
                        break;
                }
            }

            if (string.IsNullOrEmpty(outputDir))
            {
                Error("--output, -o <dir> is required for extract.");
                return 1;
            }

            if (exactPaths.Count == 0 && pattern == null)
            {
                Error("Specify files to extract: exact paths as positional args, or --pattern <glob>.");
                return 1;
            }

            // Resolve entries
            var entries = new List<RpfFileEntry>();
            int resolveErrors = 0;

            // Exact paths
            foreach (var path in exactPaths)
            {
                var entry = rpfman.GetEntry(path) as RpfFileEntry;
                if (entry == null)
                {
                    Error($"Not found: {path}");
                    resolveErrors++;
                }
                else
                {
                    entries.Add(entry);
                }
            }

            // Pattern matching
            if (pattern != null)
            {
                Regex globRegex = GlobToRegex(pattern);
                var matched = CollectEntries(rpfman, globRegex, rpfFilters);
                entries.AddRange(matched);
            }

            // Deduplicate by path
            entries = entries.GroupBy(e => e.Path).Select(g => g.First()).ToList();

            if (entries.Count == 0 && resolveErrors == 0)
            {
                Info("No files matched.");
                return 0;
            }

            Info($"Resolved {entries.Count} files to extract.");

            if (dryRun)
            {
                Info("Dry run — listing files without extracting:");
                foreach (var e in entries)
                {
                    var size = e.GetFileSize();
                    string type = e is RpfResourceFileEntry ? "resource" : "binary";
                    Info($"  {e.Path} ({size} bytes, {type})");
                }
                Info($"Total: {entries.Count} files.");
                return resolveErrors > 0 ? 2 : 0;
            }

            // Extract
            if (!Directory.Exists(outputDir))
                Directory.CreateDirectory(outputDir);

            int extracted = 0;
            int failed = resolveErrors;

            for (int i = 0; i < entries.Count; i++)
            {
                var fentry = entries[i];
                var counter = $"[{i + 1}/{entries.Count}]";
                try
                {
                    byte[] data = fentry.File.ExtractFile(fentry);
                    if (data == null)
                        throw new Exception("ExtractFile returned null");

                    if (!uncompressed)
                    {
                        // Raw mode: recompress + add RSC7 header for resource files
                        if (fentry is RpfResourceFileEntry rrfe)
                        {
                            data = ResourceBuilder.Compress(data);
                            data = ResourceBuilder.AddResourceHeader(rrfe, data);
                        }
                    }

                    string outPath = Path.Combine(outputDir, fentry.Path.Replace('\\', Path.DirectorySeparatorChar));
                    string outDir = Path.GetDirectoryName(outPath);
                    if (!string.IsNullOrEmpty(outDir) && !Directory.Exists(outDir))
                        Directory.CreateDirectory(outDir);

                    File.WriteAllBytes(outPath, data);
                    extracted++;
                    Info($"{counter} OK {fentry.Name} ({data.Length} bytes)");
                }
                catch (Exception ex)
                {
                    failed++;
                    Error($"{counter} FAIL {fentry.Path}: {ex.Message}");
                }
            }

            Info($"Done. {extracted} extracted, {failed} failed.");
            return failed > 0 ? 2 : 0;
        }

        // ─── LIST-TEXTURES ────────────────────────────────────────────────

        static int RunListTextures(RpfManager rpfman, string[] args)
        {
            string pattern = null;
            var rpfFilters = new List<string>();
            string outputPath = null;

            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--pattern":
                    case "-p":
                        if (i + 1 < args.Length) pattern = args[++i];
                        break;
                    case "--rpf":
                        if (i + 1 < args.Length) rpfFilters.Add(args[++i].ToLowerInvariant());
                        break;
                    case "--output":
                    case "-o":
                        if (i + 1 < args.Length) outputPath = args[++i];
                        break;
                    default:
                        Error($"Unknown list-textures option: {args[i]}");
                        return 1;
                }
            }

            // Collect all .ytd entries
            Regex globRegex = pattern != null ? GlobToRegex(pattern) : GlobToRegex("*.ytd");
            var entries = CollectEntries(rpfman, globRegex, rpfFilters);

            // Filter to only .ytd resource files
            var ytdEntries = entries
                .Where(e => e.NameLower.EndsWith(".ytd") && e is RpfResourceFileEntry)
                .ToList();

            Info($"Found {ytdEntries.Count} .ytd files to scan...");

            var index = new Dictionary<string, List<string>>();
            int scanned = 0;
            int failed = 0;

            foreach (var fentry in ytdEntries)
            {
                try
                {
                    byte[] data = fentry.File.ExtractFile(fentry);
                    if (data == null)
                    {
                        failed++;
                        Error($"ExtractFile returned null: {fentry.Path}");
                        continue;
                    }

                    var ytd = new CodeWalker.GameFiles.YtdFile();
                    ytd.Load(data, fentry);

                    var texNames = new List<string>();
                    if (ytd.TextureDict?.Textures?.data_items != null)
                    {
                        foreach (var tex in ytd.TextureDict.Textures.data_items)
                        {
                            if (!string.IsNullOrEmpty(tex.Name))
                                texNames.Add(tex.Name);
                        }
                    }

                    if (texNames.Count > 0)
                    {
                        texNames.Sort(StringComparer.OrdinalIgnoreCase);
                        index[fentry.Path] = texNames;
                    }

                    scanned++;
                    if (scanned % 100 == 0)
                        Info($"  Scanned {scanned}/{ytdEntries.Count}...");
                }
                catch (Exception ex)
                {
                    failed++;
                    Error($"Failed to parse {fentry.Path}: {ex.Message}");
                }
            }

            Info($"Scanned {scanned} YTD files ({index.Count} with textures, {failed} failed).");

            // Build JSON output
            var sortedKeys = index.Keys.OrderBy(k => k, StringComparer.OrdinalIgnoreCase).ToList();
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("{");
            sb.AppendLine("  \"version\": 1,");
            sb.AppendLine($"  \"ytdCount\": {index.Count},");
            sb.AppendLine($"  \"textureCount\": {index.Values.Sum(v => v.Count)},");
            sb.AppendLine("  \"entries\": {");

            for (int i = 0; i < sortedKeys.Count; i++)
            {
                var key = sortedKeys[i];
                var names = index[key];
                sb.Append($"    {JsonEscape(key)}: [");
                sb.Append(string.Join(", ", names.Select(n => JsonEscape(n))));
                sb.Append(i < sortedKeys.Count - 1 ? "]," : "]");
                sb.AppendLine();
            }

            sb.AppendLine("  }");
            sb.Append("}");

            string json = sb.ToString();

            if (outputPath != null)
            {
                string dir = Path.GetDirectoryName(outputPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
                File.WriteAllText(outputPath, json);
                Info($"Written to {outputPath}");
            }
            else
            {
                Console.WriteLine(json);
            }

            return failed > 0 ? 2 : 0;
        }

        static string JsonEscape(string s)
        {
            return "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        }

        // ─── Helpers ────────────────────────────────────────────────────

        static List<RpfFileEntry> CollectEntries(RpfManager rpfman, Regex globRegex, List<string> rpfFilters)
        {
            var results = new List<RpfFileEntry>();
            foreach (var rpf in rpfman.AllRpfs)
            {
                if (rpfFilters.Count > 0)
                {
                    bool match = false;
                    string rpfPathLower = rpf.Path.ToLowerInvariant();
                    foreach (var filter in rpfFilters)
                    {
                        if (rpfPathLower == filter || rpfPathLower.StartsWith(filter + "\\") ||
                            rpfPathLower.EndsWith("\\" + filter))
                        {
                            match = true;
                            break;
                        }
                    }
                    if (!match) continue;
                }

                foreach (var entry in rpf.AllEntries)
                {
                    var fentry = entry as RpfFileEntry;
                    if (fentry == null) continue;

                    if (globRegex != null && !globRegex.IsMatch(entry.NameLower))
                        continue;

                    results.Add(fentry);
                }
            }
            return results;
        }

        static Regex GlobToRegex(string glob)
        {
            string pattern = "^" + Regex.Escape(glob.ToLowerInvariant())
                .Replace("\\*", ".*")
                .Replace("\\?", ".") + "$";
            return new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.Compiled);
        }

        static bool IsGen9Folder(string folder)
        {
            return File.Exists(Path.Combine(folder, "bink2w64_2.dll"));
        }

        static void Info(string msg) => Console.Error.WriteLine(msg);
        static void Error(string msg) => Console.Error.WriteLine("ERROR: " + msg);

        static void PrintUsage()
        {
            Console.WriteLine(@"RpfExtractor - GTA V RPF Archive Extraction CLI

Extract files from GTA V RPF archives. Designed for AI-driven CLI tools.
All progress/status output goes to stderr; data output goes to stdout.

USAGE:
  RpfExtractor --gta <path> <command> [options]

GLOBAL OPTIONS:
  --gta, -g <path>       (required) Path to GTA V installation folder
  --help, -h             Show this help

COMMANDS:

  list                   List files inside RPF archives
    --pattern, -p <glob>   Filter by filename glob (e.g. *.ydr, *adder*)
    --rpf <name>           Restrict to specific RPF archive (repeatable)
    --json                 Output as JSON array (default: TSV)

  list-textures          List texture names inside .ytd files
    --pattern, -p <glob>   Filter YTD by filename glob (default: *.ytd)
    --rpf <name>           Restrict to specific RPF archive (repeatable)
    --output, -o <file>    Write JSON to file (default: stdout)

  extract                Extract files from RPF archives
    --output, -o <dir>     (required) Output directory (auto-created)
    --pattern, -p <glob>   Extract files matching filename glob
    --rpf <name>           Restrict to specific RPF archive (repeatable)
    --uncompressed         Extract raw decompressed data (no RSC7 header)
                           Default: re-importable format (compressed + header)
    --dry-run              List files that would be extracted, without writing

    Positional arguments are treated as exact RPF entry paths.

EXIT CODES:
  0  Success
  1  Invalid arguments or fatal error
  2  Completed with some extraction errors

EXAMPLES:
  # List all .ydr files
  RpfExtractor -g ""C:\GTA V"" list -p ""*.ydr""

  # List files in a specific RPF as JSON
  RpfExtractor -g ""C:\GTA V"" list --rpf common.rpf --json

  # Extract a single file by exact path
  RpfExtractor -g ""C:\GTA V"" extract -o ./out ""common.rpf\data\handling.meta""

  # Extract all .ytyp files
  RpfExtractor -g ""C:\GTA V"" extract -o ./ytypes -p ""*.ytyp""

  # Preview what would be extracted
  RpfExtractor -g ""C:\GTA V"" extract -o ./out -p ""*.ymap"" --dry-run

  # Extract without resource headers (for raw data inspection)
  RpfExtractor -g ""C:\GTA V"" extract -o ./raw --uncompressed ""x64a.rpf\model.ydr""

  # Build texture index for all vehicle YTDs
  RpfExtractor -g ""C:\GTA V"" list-textures -o texture-index.json

  # List textures only in vehicles.rpf
  RpfExtractor -g ""C:\GTA V"" list-textures --rpf vehicles.rpf");
        }
    }
}

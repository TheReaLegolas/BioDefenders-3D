using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PathogenCommander.EditorTools
{
    /// <summary>
    /// Builds the real game (the flu route) for the web, ready for itch.io or GitHub Pages.
    /// Menu: Pathogen Commander → Web build. From the command line (Unity closed):
    ///   Unity -batchmode -quit -projectPath game -executeMethod PathogenCommander.EditorTools.GameBuild.BuildFromCommandLine
    /// Output: game/Builds/Game (the site) and game/Builds/PathogenCommander-web.zip (upload this to itch.io).
    /// </summary>
    public static class GameBuild
    {
        const string ScenePath = "Assets/Game/Scenes/Flu.unity";
        const string BuildFolder = "Builds/Game";
        const string ZipPath = "Builds/PathogenCommander-web.zip";

        // itch.io's limits for HTML games (checked so the upload doesn't fail halfway).
        const int ItchMaxFiles = 1000;
        const long ItchMaxBytes = 500L * 1024 * 1024;

        [MenuItem("Pathogen Commander/Web build/Build the game for the web (itch.io zip)", priority = 1)]
        public static void BuildMenu() => Build(false);

        [MenuItem("Pathogen Commander/Web build/Build the game and play it in the browser", priority = 2)]
        public static void BuildAndPlayMenu() => Build(true);

        [MenuItem("Pathogen Commander/Web build/Show the last build in Finder", priority = 3)]
        public static void Reveal()
        {
            if (Directory.Exists(BuildFolder)) EditorUtility.RevealInFinder(BuildFolder);
            else Debug.LogWarning("[Build] No game build yet. Use Pathogen Commander → Web build first.");
        }

        /// <summary>For batch mode. Exits with code 1 if the build fails, so a script can notice.</summary>
        public static void BuildFromCommandLine()
        {
            bool ok = Build(false);
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        static bool Build(bool playAfter)
        {
            if (!File.Exists(ScenePath))
            {
                Fail("The flu scene doesn't exist yet. Run Pathogen Commander → Flu → Create flu route scene first.");
                return false;
            }
            if (EditorApplication.isPlaying)
            {
                Fail("Stop Play mode before building.");
                return false;
            }
            // The build reads scenes from disk, so unsaved changes would be left out.
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return false;

            foreach (var guid in AssetDatabase.FindAssets("t:GameConfig"))
            {
                var config = AssetDatabase.LoadAssetAtPath<GameConfig>(AssetDatabase.GUIDToAssetPath(guid));
                if (config != null && config.transparentMaterial == null)
                    Debug.LogWarning($"[Build] {config.name} has no See-through material, so mucus strands and clouds may look solid in the browser. " +
                                     "Run Pathogen Commander → Flu → Create flu route scene once to fill it in.");
            }

            // GitHub Pages and some itch.io setups can't send the headers Unity expects for Brotli files,
            // so the decompression fallback lets the page unpack them itself. Data caching means a
            // second visit (or the next lesson) loads from the browser's cache instead of downloading again.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;

            if (Directory.Exists(BuildFolder)) Directory.Delete(BuildFolder, true);   // no leftovers from older builds

            var options = new BuildPlayerOptions
            {
                // Only the game. The core test and engine test scenes stay out of the download.
                scenes = new[] { ScenePath },
                locationPathName = BuildFolder,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                options = playAfter ? BuildOptions.AutoRunPlayer : BuildOptions.None
            };

            var started = DateTime.Now;
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                Fail($"Web build failed: {report.summary.result} ({report.summary.totalErrors} errors, see the Console). " +
                     "Is \"Web Build Support\" installed for this Unity version in Unity Hub?");
                return false;
            }

            string summary = Summary(started);
            File.WriteAllText(Path.Combine(BuildFolder, "build_info.txt"), summary);

            Directory.CreateDirectory(Path.GetDirectoryName(ZipPath));
            if (File.Exists(ZipPath)) File.Delete(ZipPath);
            // index.html sits at the top of the zip, which is what itch.io looks for.
            ZipFile.CreateFromDirectory(BuildFolder, ZipPath, System.IO.Compression.CompressionLevel.Optimal, false);

            Debug.Log("[Build] Game web build done.\n" + summary +
                      $"\nUpload {ZipPath} to itch.io (Kind of project: HTML, tick \"This file will be played in the browser\").");
            if (!playAfter && !Application.isBatchMode) EditorUtility.RevealInFinder(ZipPath);
            return true;
        }

        static string Summary(DateTime started)
        {
            var files = new DirectoryInfo(BuildFolder).GetFiles("*", SearchOption.AllDirectories)
                .Where(f => f.Name != "build_info.txt")
                .OrderByDescending(f => f.Length)
                .ToArray();
            long total = files.Sum(f => f.Length);
            var sb = new StringBuilder();
            sb.AppendLine($"{PlayerSettings.productName}, built {DateTime.Now:yyyy-MM-dd HH:mm} " +
                          $"in {(DateTime.Now - started).TotalMinutes:0.0} min, commit {GitCommit()}");
            sb.AppendLine($"Total download: {total / 1048576.0:0.0} MB in {files.Length} files");
            foreach (var f in files.Take(8))
                sb.AppendLine($"  {f.Length / 1048576.0,6:0.00} MB  {Path.GetRelativePath(BuildFolder, f.FullName)}");
            if (files.Length > ItchMaxFiles || total > ItchMaxBytes)
                sb.AppendLine($"WARNING: itch.io takes at most {ItchMaxFiles} files and {ItchMaxBytes / 1048576} MB for an HTML game.");
            return sb.ToString();
        }

        /// <summary>The commit the build came from, read straight from .git (no git program needed).</summary>
        static string GitCommit()
        {
            try
            {
                string git = Path.GetFullPath(Path.Combine(Application.dataPath, "../../.git"));
                string head = File.ReadAllText(Path.Combine(git, "HEAD")).Trim();
                if (!head.StartsWith("ref: ")) return head.Substring(0, Math.Min(7, head.Length));
                string refName = head.Substring(5);
                string refFile = Path.Combine(git, refName);
                if (File.Exists(refFile)) return File.ReadAllText(refFile).Trim().Substring(0, 7);
                string packed = Path.Combine(git, "packed-refs");
                if (File.Exists(packed))
                    foreach (var line in File.ReadLines(packed))
                        if (line.EndsWith(" " + refName)) return line.Substring(0, 7);
            }
            catch (Exception) { }
            return "unknown";
        }

        static void Fail(string message)
        {
            Debug.LogError("[Build] " + message);
            if (!Application.isBatchMode) EditorUtility.DisplayDialog("Web build", message, "OK");
        }
    }
}

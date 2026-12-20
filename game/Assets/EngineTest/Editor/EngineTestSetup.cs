using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PathogenCommander.EngineTest.Editor
{
    /// <summary>
    /// Adds a "Pathogen Commander" menu to the Unity editor:
    /// 1. make the test scene and its materials, 2. build the web version for hosting,
    /// 3. build and open it in your browser right away.
    /// </summary>
    public static class EngineTestSetup
    {
        const string Root = "Assets/EngineTest";
        const string MaterialFolder = Root + "/Materials";
        const string ScenePath = Root + "/EngineTest.unity";
        const string BuildFolder = "Builds/Web";

        [MenuItem("Pathogen Commander/Engine test (old)/Create engine test scene", priority = 100)]
        public static void CreateScene()
        {
            if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder(Root, "Materials");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var boot = new GameObject("EngineTest").AddComponent<EngineTestBootstrap>();
            boot.tubeMaterial = MakeMaterial("Airway wall", new Color(0.86f, 0.46f, 0.5f), 0.35f);
            boot.mucusMaterial = MakeMaterial("Mucus", new Color(0.78f, 0.8f, 0.45f), 0.8f);
            boot.cellMaterial = MakeMaterial("Host cell", new Color(1f, 0.72f, 0.7f), 0.4f);
            boot.infectedCellMaterial = MakeMaterial("Infected cell", new Color(0.55f, 0.2f, 0.75f), 0.5f, new Color(0.35f, 0.05f, 0.5f));
            boot.unitMaterial = MakeMaterial("Virus", new Color(0.9f, 0.15f, 0.2f), 0.5f, new Color(0.4f, 0.02f, 0.05f));
            boot.macrophageMaterial = MakeMaterial("Macrophage", new Color(0.85f, 0.9f, 1f), 0.3f);
            AssetDatabase.SaveAssets();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log($"[EngineTest] Scene ready: {ScenePath}. Press Play to try it.");
        }

        [MenuItem("Pathogen Commander/Engine test (old)/Build engine test for the web", priority = 101)]
        public static void BuildWeb() => Build(false);

        [MenuItem("Pathogen Commander/Engine test (old)/Build engine test and open in browser", priority = 102)]
        public static void BuildAndRun() => Build(true);

        static void Build(bool runAfter)
        {
            if (!File.Exists(ScenePath)) CreateScene();

            // GitHub Pages can't send the headers Unity expects for Brotli files,
            // so the decompression fallback lets the page unpack them itself.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = BuildFolder,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                options = runAfter ? BuildOptions.AutoRunPlayer : BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[EngineTest] Web build failed: {report.summary.result}. " +
                               "Is \"Web Build Support\" installed for this Unity version in Unity Hub?");
                return;
            }

            string summary = SizeSummary(BuildFolder);
            File.WriteAllText(Path.Combine(BuildFolder, "build_size.txt"), summary);
            Debug.Log("[EngineTest] Web build done.\n" + summary);
            if (!runAfter) EditorUtility.RevealInFinder(BuildFolder);
        }

        static string SizeSummary(string folder)
        {
            var files = new DirectoryInfo(folder).GetFiles("*", SearchOption.AllDirectories)
                .Where(f => f.Name != "build_size.txt")
                .OrderByDescending(f => f.Length)
                .ToArray();
            long total = files.Sum(f => f.Length);
            var sb = new StringBuilder();
            sb.AppendLine($"Total download: {total / 1048576.0:0.0} MB in {files.Length} files");
            foreach (var f in files.Take(8))
                sb.AppendLine($"  {f.Length / 1048576.0,6:0.00} MB  {Path.GetRelativePath(folder, f.FullName)}");
            return sb.ToString();
        }

        static Material MakeMaterial(string name, Color color, float smoothness, Color? emission = null)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            mat.color = color;
            mat.enableInstancing = true;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}

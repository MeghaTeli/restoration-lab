// Assets/Scripts/Editor/RLMenu.cs
// Menu "Restoration Lab": one-click project setup, scene build, save reset and the Windows build.
// Target: Windows desktop and laptop, landscape (the guide's WebGL and Android builds are not used).
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;

namespace RL.EditorTools
{
    public static class RLMenu
    {
        public const string ScenePath = "Assets/Scenes/Hall_Egypt.unity";
        /// <summary>Day 28: the release version. Every build stamps it (Settings shows it, bug reports quote it).</summary>
        public const string Version = "1.0.0";
        /// <summary>Day 29: the game's icon (the canopic jar), made by Tools/art/make_store_art.py.</summary>
        public const string IconPath = "Assets/Art/Icon/app_icon.png";

        [MenuItem("Restoration Lab/1. Set Up Project", priority = 1)]
        public static void SetUpProject()
        {
            AddSortingLayers("Floor", "World", "Overlay");
            SetCustomAxisSorting();

            // Windows desktop and laptop, landscape. The company name also names the save's registry key.
            PlayerSettings.companyName = "Megha Teli";
            PlayerSettings.productName = "Restoration Lab";
            PlayerSettings.bundleVersion = Version;
            SetIcon();
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;   // borderless, at the screen's own resolution
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.defaultScreenWidth = 1920;                          // size used when the player switches to a window
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;                             // tickets keep counting while alt-tabbed
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            AssetDatabase.SaveAssets();
            Debug.Log("Restoration Lab: project set up (sorting layers, custom-axis sorting, Windows landscape player settings).");
        }

        static void AddSortingLayers(params string[] names)
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("m_SortingLayers");
            foreach (var n in names)
            {
                bool exists = false;
                for (int i = 0; i < layers.arraySize; i++)
                    if (layers.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue == n) exists = true;
                if (exists) continue;
                layers.InsertArrayElementAtIndex(layers.arraySize);
                var e = layers.GetArrayElementAtIndex(layers.arraySize - 1);
                e.FindPropertyRelative("name").stringValue = n;
                e.FindPropertyRelative("uniqueID").intValue = (int)(n.GetHashCode() & 0x7fffffff);
            }
            // Floor must be drawn first: move it to index 0 (before Default).
            for (int i = 0; i < layers.arraySize; i++)
                if (layers.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue == "Floor" && i != 0)
                    layers.MoveArrayElement(i, 0);
            tagManager.ApplyModifiedProperties();
        }

        /// <summary>Lower on screen = drawn in front. Set on the URP 2D Renderer asset AND the graphics settings.</summary>
        static void SetCustomAxisSorting()
        {
            GraphicsSettings.transparencySortMode = TransparencySortMode.CustomAxis;
            GraphicsSettings.transparencySortAxis = new Vector3(0f, 1f, 0f);
            foreach (var guid in AssetDatabase.FindAssets("t:Renderer2DData"))
            {
                var asset = AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                var so = new SerializedObject(asset);
                var mode = so.FindProperty("m_TransparencySortMode");
                var axis = so.FindProperty("m_TransparencySortAxis");
                if (mode != null) mode.intValue = (int)TransparencySortMode.CustomAxis;
                if (axis != null) axis.vector3Value = new Vector3(0f, 1f, 0f);
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(asset);
                Debug.Log("Custom axis sorting set on " + AssetDatabase.GUIDToAssetPath(guid));
            }
        }

        [MenuItem("Restoration Lab/2. Build Game Scene", priority = 2)]
        public static void BuildScene() => SceneBuilder.Build(ScenePath);

        [MenuItem("Restoration Lab/Delete Save (PlayerPrefs)", priority = 20)]
        public static void DeleteSave()
        {
            PlayerPrefs.DeleteKey("restoration_lab_save_v1");
            PlayerPrefs.Save();
            Debug.Log("Save deleted.");
        }

        [MenuItem("Restoration Lab/Preview Hall Layout In Console", priority = 21)]
        public static void PrintLayout()
        {
            var text = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/Halls/hall_egypt.txt").text;
            var h = RL.Core.HallLayout.Parse(text);
            Debug.Log($"Hall {h.Width}x{h.Height}, {h.Objects.Count} objects: " +
                      string.Join(", ", h.Objects.GroupBy(o => o.Entry.Role).Select(g => g.Key + " x" + g.Count())));
        }

        [MenuItem("Restoration Lab/Build Windows", priority = 42)]
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "Builds/Windows/RestorationLab.exe");

        /// <summary>Day 24: a Development build, so the F3 performance panel can read GC, batch and memory counters
        /// outside the Editor. Do not ship this one.</summary>
        [MenuItem("Restoration Lab/Build Windows (Development, for F3)", priority = 43)]
        public static void BuildWindowsDev() => Build(BuildTarget.StandaloneWindows64, "Builds/WindowsDev/RestorationLab.exe", BuildOptions.Development);

        static void Build(BuildTarget target, string path, BuildOptions options = BuildOptions.None)
        {
            if (!File.Exists(ScenePath)) { EditorUtility.DisplayDialog("Restoration Lab", "Build the game scene first (menu step 2).", "OK"); return; }
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)) ?? ".");
            AtlasBuilder.Build();   // pack sprites first (Day 18), so the build ships the atlases
            PlayerSettings.bundleVersion = Version;
            SetIcon();
            // Day 24: strip unused engine and library code (the game's own code is kept by Assets/link.xml)
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone, ManagedStrippingLevel.Medium);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath }, locationPathName = path, target = target, options = options
            });
            Debug.Log($"Build {target}: {report.summary.result}, {report.summary.totalSize / (1024 * 1024)} MB, {report.summary.totalErrors} errors -> {path}");
            WriteSizeReport(report, path);
            if (target == BuildTarget.StandaloneWindows64 && report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                // Day 27: double-click this for a blind playtest session (writes playtest_<date>.txt in the save folder)
                string exe = Path.GetFileName(path);
                File.WriteAllText(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path)) ?? ".", "Start playtest.bat"),
                    "@echo off\r\nrem Restoration Lab blind playtest: the game writes playtest_<date>.txt in its save folder.\r\n"
                    + $"start \"\" \"%~dp0{exe}\" -playtest\r\n");
                if ((options & BuildOptions.Development) == 0) Package(path);
            }
        }

        /// <summary>The .exe and window icon (Player Settings > Icon > Default Icon).</summary>
        static void SetIcon()
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (tex == null) { Debug.LogWarning("Icon missing: " + IconPath + " (Tools/art/make_store_art.py)"); return; }
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { tex }, IconKind.Any);
        }

        /// <summary>Day 29: Builds/RestorationLab-1.0.0-windows.zip for itch.io, the game only. Left out: Unity's
        /// "..._DoNotShip" debug folder, size_report.txt and the playtest launcher.</summary>
        static void Package(string exePath)
        {
            string dir = Path.GetDirectoryName(Path.GetFullPath(exePath));
            string zip = Path.GetFullPath($"Builds/RestorationLab-{Version}-windows.zip");
            try
            {
                if (File.Exists(zip)) File.Delete(zip);
                long bytes = 0; int files = 0;
                using (var archive = System.IO.Compression.ZipFile.Open(zip, System.IO.Compression.ZipArchiveMode.Create))
                    foreach (var f in Directory.GetFiles(dir, "*", SearchOption.AllDirectories))
                    {
                        string rel = f.Substring(dir.Length + 1).Replace('\\', '/');
                        if (rel.Contains("_DoNotShip") || rel == "size_report.txt" || rel == "Start playtest.bat") continue;
                        System.IO.Compression.ZipFileExtensions.CreateEntryFromFile(archive, f, "Restoration Lab/" + rel,
                            System.IO.Compression.CompressionLevel.Optimal);
                        bytes += new FileInfo(f).Length; files++;
                    }
                Debug.Log($"itch.io zip: {zip}  ({files} files, {bytes / (1024 * 1024)} MB unpacked, {new FileInfo(zip).Length / (1024 * 1024)} MB zipped)");
            }
            catch (System.Exception e) { Debug.LogError("Zip failed: " + e.Message); }
        }

        /// <summary>Day 24: size_report.txt next to the build: total size, the folder on disk, and the 40 biggest
        /// assets in it, so you fix the biggest item first.</summary>
        static void WriteSizeReport(UnityEditor.Build.Reporting.BuildReport report, string path)
        {
            try
            {
                var dir = Path.GetDirectoryName(Path.GetFullPath(path));
                long onDisk = Directory.GetFiles(dir, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length);
                var assets = report.packedAssets.SelectMany(p => p.contents)
                    .GroupBy(c => c.sourceAssetPath)
                    .Select(g => (path: g.Key, size: g.Sum(c => (long)c.packedSize)))
                    .OrderByDescending(a => a.size).Take(40);
                var lines = new System.Collections.Generic.List<string>
                {
                    $"Build {report.summary.platform} {report.summary.result} {System.DateTime.Now:yyyy-MM-dd HH:mm}",
                    $"Unity's total: {report.summary.totalSize / (1024f * 1024f):0.0} MB; folder on disk: {onDisk / (1024f * 1024f):0.0} MB",
                    "", "Biggest assets (packed size):"
                };
                lines.AddRange(assets.Select(a => $"{a.size / 1024f,9:0} KB  {a.path}"));
                File.WriteAllLines(Path.Combine(dir, "size_report.txt"), lines);
                Debug.Log("Size report: " + Path.Combine(dir, "size_report.txt"));
            }
            catch (System.Exception e) { Debug.LogWarning("Size report: " + e.Message); }
        }
    }
}

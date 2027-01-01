using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BukSim.EditorTools
{
    /// <summary>Правила імпорту: карти даних без гамми, звук і текстури з потрібними налаштуваннями.</summary>
    public sealed class BukImport : AssetPostprocessor
    {
        private const string Root = "Assets/BukSim/Resources/";
        public override uint GetVersion() => 3;

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root)) return;
            var t = (TextureImporter)assetImporter; string n = Path.GetFileNameWithoutExtension(assetPath);
            bool data = n == "grass_detail" || n == "soil_detail" || n == "noise" || n == "clouds" || n == "puffs" || n == "glow";
            t.sRGBTexture = !data; t.mipmapEnabled = true; t.anisoLevel = 8; t.maxTextureSize = 4096; t.filterMode = FilterMode.Trilinear;
            t.wrapMode = n == "trees" || n == "grass_blades" || n == "puffs" || n == "glow" ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            t.alphaIsTransparency = false;
            t.textureCompression = data ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
            if (n == "trees" || n == "grass_blades") { t.mipMapsPreserveCoverage = true; t.alphaTestReferenceValue = 0.42f; }
        }

        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Root)) return;
            var a = (AudioImporter)assetImporter; AudioImporterSampleSettings s = a.defaultSampleSettings;
            s.loadType = AudioClipLoadType.DecompressOnLoad; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = 0.8f; a.defaultSampleSettings = s; a.forceToMono = true;
        }
    }

    public static class BukMenu
    {
        [MenuItem("БУК/Зібрати для Windows")]
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "Builds/Windows/BukM1.exe");

        [MenuItem("БУК/Зібрати для Linux")]
        public static void BuildLinux() => Build(BuildTarget.StandaloneLinux64, "Builds/Linux/BukM1.x86_64");

        [MenuItem("БУК/Зібрати для macOS")]
        public static void BuildMac() => Build(BuildTarget.StandaloneOSX, "Builds/macOS/BukM1.app");

        private static void Build(BuildTarget target, string path)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
            {
                EditorUtility.DisplayDialog("БУК", "Модуль для цієї платформи не встановлено. Додай його в Unity Hub: Installs, Add modules.", "Зрозуміло");
                return;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            BuildReport r = BuildPipeline.BuildPlayer(new[] { "Assets/Scenes/Main.unity" }, path, target, BuildOptions.None);
            if (r.summary.result == BuildResult.Succeeded) EditorUtility.RevealInFinder(path);
            else Debug.LogError("БУК: збірка не вдалась, помилок " + r.summary.totalErrors);
        }

        [MenuItem("БУК/Скинути рекорди")]
        public static void Reset() { PlayerPrefs.DeleteAll(); Debug.Log("БУК: рекорди й налаштування скинуто"); }
    }
}

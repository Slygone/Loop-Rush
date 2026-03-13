using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using LoopRush.Data;

namespace LoopRush.Editor
{
    public class DataBuildProcessor : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        private static readonly string SourceDir = Path.Combine(Application.dataPath, "Data");
        private static readonly string DestDir = Path.Combine(Application.streamingAssetsPath, "Data");

        public void OnPreprocessBuild(BuildReport report)
        {
            Debug.Log("[DataBuildProcessor] Validating data files...");
            ValidateAll();
            CopyToStreamingAssets();
            Debug.Log("[DataBuildProcessor] Data validation and copy complete.");
        }

        [MenuItem("Loop Rush/Validate Data")]
        public static void ValidateFromMenu()
        {
            try
            {
                ValidateAll();
                Debug.Log("[DataBuildProcessor] All data files are valid.");
            }
            catch (Exception e)
            {
                Debug.LogError($"[DataBuildProcessor] Validation failed:\n{e}");
            }
        }

        private static void ValidateAll()
        {
            ValidateFile<List<CarData>>("cars.json");
            ValidateFile<List<TrackData>>("tracks.json");
            ValidateFile<List<DifficultyData>>("difficulty.json");
        }

        private static void ValidateFile<T>(string fileName)
        {
            string path = Path.Combine(SourceDir, fileName);

            if (!File.Exists(path))
                throw new FileNotFoundException($"[DataBuildProcessor] Missing data file: {path}");

            string json = File.ReadAllText(path);
            var settings = new JsonSerializerSettings
            {
                MissingMemberHandling = MissingMemberHandling.Error
            };

            T result = JsonConvert.DeserializeObject<T>(json, settings);

            if (result == null)
                throw new InvalidOperationException($"[DataBuildProcessor] '{fileName}' deserialized to null.");

            Debug.Log($"[DataBuildProcessor] '{fileName}' OK.");
        }

        private static void CopyToStreamingAssets()
        {
            if (!Directory.Exists(SourceDir))
                throw new DirectoryNotFoundException($"[DataBuildProcessor] Source directory not found: {SourceDir}");

            if (!Directory.Exists(DestDir))
                Directory.CreateDirectory(DestDir);

            foreach (string sourceFile in Directory.GetFiles(SourceDir, "*.json"))
            {
                string destFile = Path.Combine(DestDir, Path.GetFileName(sourceFile));
                File.Copy(sourceFile, destFile, overwrite: true);
                Debug.Log($"[DataBuildProcessor] Copied '{Path.GetFileName(sourceFile)}' to StreamingAssets.");
            }
        }
    }
}

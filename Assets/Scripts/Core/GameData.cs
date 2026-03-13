using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;
using LoopRush.Data;

namespace LoopRush.Core
{
    public static class GameData
    {
        private static Dictionary<string, CarData> _cars = new Dictionary<string, CarData>();
        private static Dictionary<string, TrackData> _tracks = new Dictionary<string, TrackData>();
        private static Dictionary<string, DifficultyData> _difficulties = new Dictionary<string, DifficultyData>();

        public static IReadOnlyDictionary<string, CarData> Cars => _cars;
        public static IReadOnlyDictionary<string, TrackData> Tracks => _tracks;
        public static IReadOnlyDictionary<string, DifficultyData> Difficulties => _difficulties;

        public static void LoadAll()
        {
            _cars = LoadDictionary<CarData>("cars.json", d => d.Id);
            _tracks = LoadDictionary<TrackData>("tracks.json", d => d.Id);
            _difficulties = LoadDictionary<DifficultyData>("difficulty.json", d => d.Id);

            Debug.Log($"[GameData] Loaded {_cars.Count} cars, {_tracks.Count} tracks, {_difficulties.Count} difficulties.");
        }

        public static void Reload()
        {
            Unload();
            LoadAll();
        }

        public static void Unload()
        {
            _cars.Clear();
            _tracks.Clear();
            _difficulties.Clear();
        }

        private static Dictionary<string, T> LoadDictionary<T>(string fileName, Func<T, string> keySelector)
        {
            string json = ReadJsonFile(fileName);
            var settings = new JsonSerializerSettings
            {
                MissingMemberHandling = MissingMemberHandling.Error
            };

            List<T> list = JsonConvert.DeserializeObject<List<T>>(json, settings);

            if (list == null)
                throw new InvalidOperationException($"[GameData] Failed to deserialize '{fileName}': result was null.");

            var dict = new Dictionary<string, T>();
            foreach (var item in list)
            {
                string key = keySelector(item);
                if (string.IsNullOrEmpty(key))
                    throw new InvalidOperationException($"[GameData] Entry in '{fileName}' has a null or empty id.");

                if (dict.ContainsKey(key))
                    throw new InvalidOperationException($"[GameData] Duplicate id '{key}' in '{fileName}'.");

                dict[key] = item;
            }

            return dict;
        }

        private static string ReadJsonFile(string fileName)
        {
            string path = GetDataPath(fileName);

            if (!File.Exists(path))
                throw new FileNotFoundException($"[GameData] Data file not found: {path}");

            return File.ReadAllText(path);
        }

        private static string GetDataPath(string fileName)
        {
#if UNITY_EDITOR
            return Path.Combine(Application.dataPath, "Data", fileName);
#else
            return Path.Combine(Application.streamingAssetsPath, "Data", fileName);
#endif
        }
    }
}

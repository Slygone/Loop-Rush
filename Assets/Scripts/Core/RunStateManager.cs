using System;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace LoopRush.Core
{
    [Serializable]
    public class RunState
    {
        [JsonProperty("selectedCarId", Required = Required.Always)]
        public string SelectedCarId;

        [JsonProperty("selectedTrackId", Required = Required.Always)]
        public string SelectedTrackId;

        [JsonProperty("selectedDifficultyId", Required = Required.Always)]
        public string SelectedDifficultyId;

        [JsonProperty("currentStage", Required = Required.Always)]
        public int CurrentStage;

        [JsonProperty("currentScore", Required = Required.Always)]
        public int CurrentScore;

        [JsonProperty("chosenPath")]
        public int[] ChosenPath;
    }

    public static class RunStateManager
    {
        private static readonly string SavePath =
            Path.Combine(Application.persistentDataPath, "run_save.json");

        private static RunState _current;

        public static RunState Current
        {
            get
            {
                if (_current == null)
                    throw new InvalidOperationException("[RunStateManager] No active run state. Load or create one first.");
                return _current;
            }
        }

        public static bool HasSave()
        {
            return File.Exists(SavePath);
        }

        public static RunState CreateNew(string carId, string trackId, string difficultyId)
        {
            _current = new RunState
            {
                SelectedCarId = carId,
                SelectedTrackId = trackId,
                SelectedDifficultyId = difficultyId,
                CurrentStage = 1,
                CurrentScore = 0,
                ChosenPath = Array.Empty<int>()
            };

            Save();
            Debug.Log($"[RunStateManager] New run created: car={carId}, track={trackId}, difficulty={difficultyId}");
            return _current;
        }

        public static RunState Load()
        {
            if (!HasSave())
                throw new FileNotFoundException($"[RunStateManager] No save file found at: {SavePath}");

            string json = File.ReadAllText(SavePath);
            _current = JsonConvert.DeserializeObject<RunState>(json);

            if (_current == null)
                throw new InvalidOperationException("[RunStateManager] Save file deserialized to null.");

            Debug.Log($"[RunStateManager] Run loaded: car={_current.SelectedCarId}, track={_current.SelectedTrackId}, stage={_current.CurrentStage}");
            return _current;
        }

        public static void Save()
        {
            if (_current == null)
                throw new InvalidOperationException("[RunStateManager] Cannot save — no active run state.");

            string json = JsonConvert.SerializeObject(_current, Formatting.Indented);
            File.WriteAllText(SavePath, json);
            Debug.Log("[RunStateManager] Run state saved.");
        }

        public static void DeleteSave()
        {
            _current = null;

            if (File.Exists(SavePath))
            {
                File.Delete(SavePath);
                Debug.Log("[RunStateManager] Save file deleted.");
            }
        }

        public static void ClearCurrent()
        {
            _current = null;
        }
    }
}

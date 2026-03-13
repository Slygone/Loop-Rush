using System.Collections.Generic;
using Newtonsoft.Json;

namespace LoopRush.Data
{
    public class CarData
    {
        [JsonProperty("id", Required = Required.Always)]
        public string Id;

        [JsonProperty("name", Required = Required.Always)]
        public string Name;

        [JsonProperty("description", Required = Required.Always)]
        public string Description;

        [JsonProperty("topSpeed", Required = Required.Always)]
        public float TopSpeed;

        [JsonProperty("acceleration", Required = Required.Always)]
        public float Acceleration;

        [JsonProperty("fuel", Required = Required.Always)]
        public float Fuel;

        [JsonProperty("fuelConsumption", Required = Required.Always)]
        public float FuelConsumption;
    }

    public class StageData
    {
        [JsonProperty("stage", Required = Required.Always)]
        public int Stage;

        [JsonProperty("requiredScore", Required = Required.Always)]
        public int RequiredScore;
    }

    public class TrackData
    {
        [JsonProperty("id", Required = Required.Always)]
        public string Id;

        [JsonProperty("name", Required = Required.Always)]
        public string Name;

        [JsonProperty("description", Required = Required.Always)]
        public string Description;

        [JsonProperty("pointsPerLoop", Required = Required.Always)]
        public int PointsPerLoop;

        [JsonProperty("stages", Required = Required.Always)]
        public List<StageData> Stages;
    }

    public class DifficultyData
    {
        [JsonProperty("id", Required = Required.Always)]
        public string Id;

        [JsonProperty("name", Required = Required.Always)]
        public string Name;

        [JsonProperty("description", Required = Required.Always)]
        public string Description;

        [JsonProperty("scoreMultiplier", Required = Required.Always)]
        public float ScoreMultiplier;

        [JsonProperty("fuelDrainMultiplier", Required = Required.Always)]
        public float FuelDrainMultiplier;

        [JsonProperty("speedMultiplier", Required = Required.Always)]
        public float SpeedMultiplier;
    }
}

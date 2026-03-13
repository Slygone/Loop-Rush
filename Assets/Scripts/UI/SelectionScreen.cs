using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using LoopRush.Core;
using LoopRush.Data;

namespace LoopRush.UI
{
    public class SelectionScreen : MonoBehaviour
    {
        [Header("Track UI")]
        [SerializeField] private TextMeshProUGUI trackNameText;
        [SerializeField] private TextMeshProUGUI trackDescriptionText;
        [SerializeField] private Button trackPrevButton;
        [SerializeField] private Button trackNextButton;

        [Header("Car UI")]
        [SerializeField] private TextMeshProUGUI carNameText;
        [SerializeField] private TextMeshProUGUI carDescriptionText;
        [SerializeField] private TextMeshProUGUI carTopSpeedText;
        [SerializeField] private TextMeshProUGUI carAccelerationText;
        [SerializeField] private TextMeshProUGUI carFuelText;
        [SerializeField] private TextMeshProUGUI carFuelConsumptionText;
        [SerializeField] private Button carPrevButton;
        [SerializeField] private Button carNextButton;

        [Header("Actions")]
        [SerializeField] private Button startRunButton;
        [SerializeField] private Button backButton;

        private List<TrackData> _tracks;
        private List<CarData> _cars;
        private int _trackIndex;
        private int _carIndex;

        private void Start()
        {
            _tracks = GameData.Tracks.Values.ToList();
            _cars = GameData.Cars.Values.ToList();

            if (_tracks.Count == 0)
            {
                Debug.LogError("[SelectionScreen] No tracks loaded in GameData.");
                return;
            }

            if (_cars.Count == 0)
            {
                Debug.LogError("[SelectionScreen] No cars loaded in GameData.");
                return;
            }

            _trackIndex = 0;
            _carIndex = 0;

            trackPrevButton.onClick.AddListener(() => CycleTrack(-1));
            trackNextButton.onClick.AddListener(() => CycleTrack(1));
            carPrevButton.onClick.AddListener(() => CycleCar(-1));
            carNextButton.onClick.AddListener(() => CycleCar(1));
            startRunButton.onClick.AddListener(OnStartRun);
            backButton.onClick.AddListener(OnBack);

            RefreshTrackUI();
            RefreshCarUI();
        }

        private void CycleTrack(int direction)
        {
            _trackIndex = (_trackIndex + direction + _tracks.Count) % _tracks.Count;
            RefreshTrackUI();
        }

        private void CycleCar(int direction)
        {
            _carIndex = (_carIndex + direction + _cars.Count) % _cars.Count;
            RefreshCarUI();
        }

        private void RefreshTrackUI()
        {
            TrackData track = _tracks[_trackIndex];
            trackNameText.text = track.Name;
            trackDescriptionText.text = track.Description;

            trackPrevButton.interactable = _tracks.Count > 1;
            trackNextButton.interactable = _tracks.Count > 1;
        }

        private void RefreshCarUI()
        {
            CarData car = _cars[_carIndex];
            carNameText.text = car.Name;
            carDescriptionText.text = car.Description;
            carTopSpeedText.text = $"Top Speed: {car.TopSpeed}";
            carAccelerationText.text = $"Acceleration: {car.Acceleration}";
            carFuelText.text = $"Fuel: {car.Fuel}";
            carFuelConsumptionText.text = $"Consumption: {car.FuelConsumption}/s";

            carPrevButton.interactable = _cars.Count > 1;
            carNextButton.interactable = _cars.Count > 1;
        }

        private void OnStartRun()
        {
            TrackData selectedTrack = _tracks[_trackIndex];
            CarData selectedCar = _cars[_carIndex];

            string difficultyId = GameData.Difficulties.Keys.First();

            RunStateManager.CreateNew(selectedCar.Id, selectedTrack.Id, difficultyId);

            Debug.Log($"[SelectionScreen] Starting run: car={selectedCar.Id}, track={selectedTrack.Id}");
            SceneManager.LoadScene(SceneNames.Map);
        }

        private void OnBack()
        {
            SceneManager.LoadScene(SceneNames.Main);
        }
    }
}

using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using LoopRush.Core;

namespace LoopRush.UI
{
    public class MainMenu : MonoBehaviour
    {
        [Header("Buttons")]
        [SerializeField] private Button continueRunButton;
        [SerializeField] private Button newRunButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button unlocksButton;
        [SerializeField] private Button leaderboardButton;
        [SerializeField] private Button achievementsButton;
        [SerializeField] private Button shopButton;

        private void Start()
        {
            continueRunButton.gameObject.SetActive(RunStateManager.HasSave());

            continueRunButton.onClick.AddListener(OnContinueRun);
            newRunButton.onClick.AddListener(OnNewRun);
            settingsButton.onClick.AddListener(OnSettings);
            unlocksButton.onClick.AddListener(OnUnlocks);
            leaderboardButton.onClick.AddListener(OnLeaderboard);
            achievementsButton.onClick.AddListener(OnAchievements);
            shopButton.onClick.AddListener(OnShop);
        }

        private void OnContinueRun()
        {
            RunStateManager.Load();
            SceneManager.LoadScene(SceneNames.Map);
        }

        private void OnNewRun()
        {
            RunStateManager.DeleteSave();
            SceneManager.LoadScene(SceneNames.Select);
        }

        private void OnSettings()
        {
            Debug.Log("[MainMenu] Settings — not implemented yet.");
        }

        private void OnUnlocks()
        {
            Debug.Log("[MainMenu] Unlocks — not implemented yet.");
        }

        private void OnLeaderboard()
        {
            Debug.Log("[MainMenu] Leaderboard — not implemented yet.");
        }

        private void OnAchievements()
        {
            Debug.Log("[MainMenu] Achievements — not implemented yet.");
        }

        private void OnShop()
        {
            Debug.Log("[MainMenu] Shop — not implemented yet.");
        }
    }
}

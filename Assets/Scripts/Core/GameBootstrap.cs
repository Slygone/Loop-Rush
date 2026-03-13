using UnityEngine;
using UnityEngine.SceneManagement;

namespace LoopRush.Core
{
    public class GameBootstrap : MonoBehaviour
    {
        private void Awake()
        {
            DontDestroyOnLoad(gameObject);

            try
            {
                GameData.LoadAll();
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[GameBootstrap] Data loading failed. Game cannot continue.\n{e}");
                return;
            }

            SceneManager.LoadScene(SceneNames.Main);
        }
    }
}

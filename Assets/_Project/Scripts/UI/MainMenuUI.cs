using ThePerfectLoser.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ThePerfectLoser.UI
{
    /// <summary>
    /// Controls the Noir Main Menu screen: Start Match, Rules toggle, and Quit.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        [Header("Navigation")]
        [SerializeField] private string battleSceneName = "BattleScene";

        [Header("Buttons & Panels")]
        [SerializeField] private Button startGameButton;
        [SerializeField] private Button rulesButton;
        [SerializeField] private Button closeRulesButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private GameObject rulesPanel;

        public void SetReferences(
            Button startBtn,
            Button rulesBtn,
            Button closeRulesBtn,
            Button quitBtn,
            GameObject rulesOverlay)
        {
            startGameButton = startBtn;
            rulesButton = rulesBtn;
            closeRulesButton = closeRulesBtn;
            quitButton = quitBtn;
            rulesPanel = rulesOverlay;
        }

        private void Awake()
        {
            EnsureInputSystemEventSystem();

            if (startGameButton != null)
            {
                startGameButton.onClick.RemoveAllListeners();
                startGameButton.onClick.AddListener(OnStartGameClicked);
            }

            if (rulesButton != null)
            {
                rulesButton.onClick.RemoveAllListeners();
                rulesButton.onClick.AddListener(() => SetRulesVisible(true));
            }

            if (closeRulesButton != null)
            {
                closeRulesButton.onClick.RemoveAllListeners();
                closeRulesButton.onClick.AddListener(() => SetRulesVisible(false));
            }

            if (quitButton != null)
            {
                quitButton.onClick.RemoveAllListeners();
                quitButton.onClick.AddListener(OnQuitClicked);
            }

            SetRulesVisible(false);
        }

        private void Start()
        {
            AudioManager.Instance.PlayMainMenuBGM();
        }

        private void EnsureInputSystemEventSystem()
        {
            EventSystem es = EventSystem.current != null ? EventSystem.current : FindFirstObjectByType<EventSystem>();
            if (es == null)
            {
                var esGo = new GameObject("EventSystem");
                es = esGo.AddComponent<EventSystem>();
            }

            var uiModule = es.GetComponent<InputSystemUIInputModule>();
            if (uiModule == null)
            {
                es.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        private void OnStartGameClicked()
        {
            AudioManager.Instance.PlayCardSelect();
            SceneManager.LoadScene(battleSceneName);
        }

        private void SetRulesVisible(bool visible)
        {
            if (rulesPanel != null)
            {
                rulesPanel.SetActive(visible);
            }
        }

        private void OnQuitClicked()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

using System.Collections;
using ThePerfectLoser.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ThePerfectLoser.UI
{
    /// <summary>
    /// Controls the Quiet Greed Main Menu screen: PLAY (loads BattleScene) and EXIT (quits application),
    /// with optional Rules overlay support and short click-feedback delay so SFX finishes cleanly.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        [Header("Navigation")]
        [SerializeField] private string battleSceneName = "BattleScene";
        [SerializeField] private float clickTransitionDelay = 0.14f;

        [Header("Buttons & Panels")]
        [SerializeField] private Button startGameButton;
        [SerializeField] private Button rulesButton;
        [SerializeField] private Button closeRulesButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private GameObject rulesPanel;

        private bool isTransitioning;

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

        public void OnStartGameClicked()
        {
            if (isTransitioning)
            {
                return;
            }

            if (startGameButton == null || startGameButton.GetComponent<MenuButtonEffect>() == null)
            {
                AudioManager.Instance.PlayCardSelect();
            }

            StartCoroutine(LoadBattleAfterDelay());
        }

        private void SetRulesVisible(bool visible)
        {
            if (rulesPanel != null)
            {
                rulesPanel.SetActive(visible);
            }
        }

        public void OnQuitClicked()
        {
            if (isTransitioning)
            {
                return;
            }

            if (quitButton == null || quitButton.GetComponent<MenuButtonEffect>() == null)
            {
                AudioManager.Instance.PlayCardSelect();
            }

            StartCoroutine(QuitAfterDelay());
        }

        private IEnumerator LoadBattleAfterDelay()
        {
            isTransitioning = true;
            if (clickTransitionDelay > 0f)
            {
                yield return new WaitForSecondsRealtime(clickTransitionDelay);
            }
            SceneManager.LoadScene(battleSceneName);
        }

        private IEnumerator QuitAfterDelay()
        {
            isTransitioning = true;
            if (clickTransitionDelay > 0f)
            {
                yield return new WaitForSecondsRealtime(clickTransitionDelay);
            }
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

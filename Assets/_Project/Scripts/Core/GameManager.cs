using System;
using System.Collections;
using System.Collections.Generic;
using ThePerfectLoser.Audio;
using ThePerfectLoser.Cards;
using ThePerfectLoser.Controllers;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ThePerfectLoser.Core
{
    /// <summary>
    /// Top-level offline match coordinator connecting the 4 seats, Stage/Round/Battle/Fame managers,
    /// UI events, and Ending evaluation.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Scene Navigation")]
        [SerializeField] private string mainMenuSceneName = "MainMenu";
        [SerializeField] private string battleSceneName = "BattleScene";
        [SerializeField] private float stageBannerPauseSeconds = 2.5f;

        [Header("Core Managers")]
        [SerializeField] private CardManager cardManager;
        [SerializeField] private StageManager stageManager;
        [SerializeField] private RoundManager roundManager;
        [SerializeField] private BattleManager battleManager;
        [SerializeField] private FameManager fameManager;

        [Header("Seat Controllers")]
        [SerializeField] private PlayerController playerController;
        [SerializeField] private AIController aiLeftController;
        [SerializeField] private AIController aiTopController;
        [SerializeField] private AIController aiRightController;

        private readonly Dictionary<SeatId, ParticipantState> participants = new Dictionary<SeatId, ParticipantState>(4);
        private readonly Dictionary<SeatId, AIController> aiControllers = new Dictionary<SeatId, AIController>(3);

        private Coroutine stageTransitionRoutine;

        public IReadOnlyDictionary<SeatId, ParticipantState> Participants => participants;
        public CardManager CardManager => cardManager;
        public StageManager StageManager => stageManager;
        public RoundManager RoundManager => roundManager;
        public BattleManager BattleManager => battleManager;
        public FameManager FameManager => fameManager;
        public PlayerController PlayerController => playerController;

        public EndingType ActiveEnding { get; private set; } = EndingType.None;
        private bool initialized;
        private EndingType pendingStageEnding = EndingType.None;
        private bool awaitingStageFinishNext;

        public event Action<IReadOnlyDictionary<SeatId, ParticipantState>> OnMatchInitialized;
        public event Action<int, StageOutcome, FameLevel, IReadOnlyDictionary<SeatId, ParticipantState>> OnStageFinishReady;
        public event Action<EndingType, FameLevel, int, int> OnMatchEnded;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            EnsureInitialized();
        }

        public void EnsureInitialized()
        {
            if (initialized)
            {
                return;
            }
            initialized = true;
            AutoResolveReferences();
            BuildParticipants();
        }

        private void Start()
        {
            EnsureInitialized();
            AudioManager.Instance.PlayBattleBGM();
            StartNewMatch();
        }

        private void AutoResolveReferences()
        {
            if (cardManager == null) cardManager = GetComponentInChildren<CardManager>(true);
            if (stageManager == null) stageManager = GetComponentInChildren<StageManager>(true);
            if (roundManager == null) roundManager = GetComponentInChildren<RoundManager>(true);
            if (battleManager == null) battleManager = GetComponentInChildren<BattleManager>(true);
            if (fameManager == null) fameManager = GetComponentInChildren<FameManager>(true);
            if (playerController == null) playerController = GetComponentInChildren<PlayerController>(true);

            if (aiLeftController == null || aiTopController == null || aiRightController == null)
            {
                var foundAIs = GetComponentsInChildren<AIController>(true);
                foreach (var ai in foundAIs)
                {
                    if (ai.SeatId == SeatId.AI_Left && aiLeftController == null) aiLeftController = ai;
                    else if (ai.SeatId == SeatId.AI_Top && aiTopController == null) aiTopController = ai;
                    else if (ai.SeatId == SeatId.AI_Right && aiRightController == null) aiRightController = ai;
                }
            }

            if (aiLeftController == null) aiLeftController = CreateAIHelper("AI_Left", SeatId.AI_Left, AIPersonality.Aggressive);
            if (aiTopController == null) aiTopController = CreateAIHelper("AI_Top", SeatId.AI_Top, AIPersonality.Defensive);
            if (aiRightController == null) aiRightController = CreateAIHelper("AI_Right", SeatId.AI_Right, AIPersonality.Trickster);
        }

        private AIController CreateAIHelper(string objName, SeatId seat, AIPersonality personality)
        {
            var go = new GameObject(objName);
            go.transform.SetParent(transform, false);
            var ai = go.AddComponent<AIController>();
            ai.Configure(seat, personality);
            return ai;
        }

        private void BuildParticipants()
        {
            participants.Clear();
            participants[SeatId.Player] = new ParticipantState(SeatId.Player, "You", true);
            participants[SeatId.AI_Left] = new ParticipantState(SeatId.AI_Left, "AI_Left", false);
            participants[SeatId.AI_Top] = new ParticipantState(SeatId.AI_Top, "AI_Top", false);
            participants[SeatId.AI_Right] = new ParticipantState(SeatId.AI_Right, "AI_Right", false);

            aiControllers.Clear();
            aiLeftController.Configure(SeatId.AI_Left, AIPersonality.Aggressive);
            aiTopController.Configure(SeatId.AI_Top, AIPersonality.Defensive);
            aiRightController.Configure(SeatId.AI_Right, AIPersonality.Trickster);

            aiControllers[SeatId.AI_Left] = aiLeftController;
            aiControllers[SeatId.AI_Top] = aiTopController;
            aiControllers[SeatId.AI_Right] = aiRightController;

            battleManager.Initialize(cardManager);
            roundManager.Initialize(cardManager, battleManager, participants, aiControllers);
            stageManager.Initialize(cardManager, roundManager, participants);
            playerController.Initialize(cardManager, roundManager, participants[SeatId.Player]);
        }

        public void StartNewMatch()
        {
            if (stageTransitionRoutine != null)
            {
                StopCoroutine(stageTransitionRoutine);
                stageTransitionRoutine = null;
            }
            stageManager.StopActiveRoutine();
            roundManager.StopActiveRoutine();
            battleManager.StopActiveRoutine();

            ActiveEnding = EndingType.None;
            pendingStageEnding = EndingType.None;
            awaitingStageFinishNext = false;
            foreach (var kvp in participants)
            {
                kvp.Value.ResetForMatch();
            }

            fameManager.ResetForNewMatch();
            OnMatchInitialized?.Invoke(participants);
            stageManager.BeginMatchStages(HandleStageEvaluated);
            playerController.NotifyPreviewState();
        }

        private void HandleStageEvaluated(StageOutcome outcome, int completedStage)
        {
            pendingStageEnding = fameManager.ProcessStageResult(outcome, completedStage, StageManager.TotalStages);

            if (OnStageFinishReady != null)
            {
                awaitingStageFinishNext = true;
                OnStageFinishReady.Invoke(completedStage, outcome, fameManager.CurrentFame, participants);
                return;
            }

            // Fallback when no StageFinishPanelUI is subscribed
            awaitingStageFinishNext = true;
            ProceedAfterStageFinish();
        }

        /// <summary>
        /// Invoked by the NEXT button on StageFinishPanelUI after viewing Stage rankings & Fame.
        /// </summary>
        public void ProceedAfterStageFinish()
        {
            if (!awaitingStageFinishNext)
            {
                return;
            }

            awaitingStageFinishNext = false;

            if (pendingStageEnding != EndingType.None)
            {
                EndingType endingToTrigger = pendingStageEnding;
                pendingStageEnding = EndingType.None;
                TriggerEnding(endingToTrigger);
                return;
            }

            stageManager.StartNextStage();
            playerController.NotifyPreviewState();
        }

        private void TriggerEnding(EndingType ending)
        {
            ActiveEnding = ending;
            roundManager.SetMatchEndedPhase();

            if (ending == EndingType.Escaped)
            {
                AudioManager.Instance.PlayVictory();
            }
            else
            {
                AudioManager.Instance.PlayGameOver();
            }

            int playerTotalWins = participants[SeatId.Player].TotalMatchRoundWins;
            OnMatchEnded?.Invoke(ending, fameManager.CurrentFame, fameManager.WinStreak, playerTotalWins);
        }

        public void RestartMatch()
        {
            SceneManager.LoadScene(battleSceneName);
        }

        public void ReturnToMainMenu()
        {
            SceneManager.LoadScene(mainMenuSceneName);
        }
    }
}

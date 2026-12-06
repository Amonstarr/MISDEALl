using System.Collections;
using System.Collections.Generic;
using ThePerfectLoser.Audio;
using ThePerfectLoser.Cards;
using ThePerfectLoser.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace ThePerfectLoser.UI
{
    /// <summary>
    /// Subscribes to core gameplay managers via C# events and updates the 4-seat tabletop,
    /// corner HUDs, center battle log toast, confirm button, and ending overlay.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private CardVisual cardPrefab;

        [Header("4 Table Seats")]
        [SerializeField] private TableSeatUI playerSeatUI;
        [SerializeField] private TableSeatUI aiLeftSeatUI;
        [SerializeField] private TableSeatUI aiTopSeatUI;
        [SerializeField] private TableSeatUI aiRightSeatUI;

        [Header("Top-Left HUD")]
        [SerializeField] private Text stageText;
        [SerializeField] private Text roundText;
        [SerializeField] private Text playerRoundWinsText;

        [Header("Top-Right HUD")]
        [SerializeField] private FameUI fameUI;

        [Header("Center Overlay & Battle Log")]
        [SerializeField] private GameObject resultBannerRoot;
        [SerializeField] private Text resultBannerText;
        [SerializeField] private Text battleLogText;

        [Header("Bottom-Right Action")]
        [SerializeField] private Button confirmPlayButton;
        [SerializeField] private Text confirmButtonLabel;

        [Header("Stage Finish & Ending Screens")]
        [SerializeField] private StageFinishPanelUI stageFinishPanelUI;
        [SerializeField] private EndingScreenUI endingScreenUI;

        [Header("Deal Animation")]
        [SerializeField] private float dealCardStaggerSeconds = 0.03f;
        [SerializeField] private float dealCardFlightSeconds = 0.24f;

        private readonly Dictionary<SeatId, TableSeatUI> seatLookup = new Dictionary<SeatId, TableSeatUI>(4);
        private readonly Dictionary<SeatId, List<CardInstance>> lastCommittedRoundCards = new Dictionary<SeatId, List<CardInstance>>(4);
        private Coroutine dealAnimationRoutine;
        private GameObject cardInfoPreviewOverlay;
        private Image cardInfoPreviewImage;
        private Text cardInfoFallbackText;

        private GameObject stageFamePanelRoot;
        private Text stageFameTitleText;
        private Text stageFameLevelText;
        private Text stageFameWinStreakText;
        private Text stageFameLoseStreakText;
        private Text stageFameWarningText;
        private FameLevel cachedFame = FameLevel.Low;
        private int cachedWinStreak;
        private int cachedLoseStreak;
        private bool cachedInterpolWarning;

        public void SetReferences(
            GameManager gm,
            CardVisual prefab,
            TableSeatUI playerSeat,
            TableSeatUI leftSeat,
            TableSeatUI topSeat,
            TableSeatUI rightSeat,
            Text stageTxt,
            Text roundTxt,
            Text winsTxt,
            FameUI fame,
            GameObject bannerRoot,
            Text bannerTxt,
            Text logTxt,
            Button confirmBtn,
            Text confirmLbl,
            EndingScreenUI endingUI)
        {
            gameManager = gm;
            cardPrefab = prefab;
            playerSeatUI = playerSeat;
            aiLeftSeatUI = leftSeat;
            aiTopSeatUI = topSeat;
            aiRightSeatUI = rightSeat;
            stageText = stageTxt;
            roundText = roundTxt;
            playerRoundWinsText = winsTxt;
            fameUI = fame;
            resultBannerRoot = bannerRoot;
            resultBannerText = bannerTxt;
            battleLogText = logTxt;
            confirmPlayButton = confirmBtn;
            confirmButtonLabel = confirmLbl;
            endingScreenUI = endingUI;
        }

        private void Awake()
        {
            EnsureInputSystemEventSystem();

            if (gameManager == null)
            {
                gameManager = FindFirstObjectByType<GameManager>();
            }

            BuildSeatLookup();

            if (confirmPlayButton != null)
            {
                confirmPlayButton.onClick.RemoveAllListeners();
                confirmPlayButton.onClick.AddListener(HandleConfirmClicked);
            }

            if (stageFinishPanelUI != null)
            {
                stageFinishPanelUI.Hide();
                stageFinishPanelUI.BindNextButton(() => gameManager?.ProceedAfterStageFinish());
            }

            if (endingScreenUI != null)
            {
                endingScreenUI.Hide();
                endingScreenUI.BindButtons(
                    () => gameManager?.RestartMatch(),
                    () => gameManager?.ReturnToMainMenu());
            }

            HideCenterBattleLog();
            SetFamePanelVisible(false);
        }

        private void HideCenterBattleLog()
        {
            Transform centerLog = transform.Find("CenterOverlay/BattleLogBox");
            if (centerLog != null)
            {
                centerLog.gameObject.SetActive(false);
            }

            if (battleLogText == null)
            {
                return;
            }

            if (battleLogText.transform.parent != null && battleLogText.transform.parent.name == "BattleLogBox")
            {
                battleLogText.transform.parent.gameObject.SetActive(false);
            }
            else
            {
                battleLogText.gameObject.SetActive(false);
            }
        }

        private void OnEnable()
        {
            if (gameManager == null)
            {
                gameManager = FindFirstObjectByType<GameManager>();
            }
            if (gameManager == null)
            {
                return;
            }

            gameManager.EnsureInitialized();

            gameManager.OnMatchInitialized += HandleMatchInitialized;
            gameManager.OnStageFinishReady += HandleStageFinishReady;
            gameManager.OnMatchEnded += HandleMatchEnded;

            if (gameManager.StageManager != null)
            {
                gameManager.StageManager.OnStageStarted += HandleStageStarted;
                gameManager.StageManager.OnStageCompleted += HandleStageCompleted;
            }

            if (gameManager.RoundManager != null)
            {
                gameManager.RoundManager.OnRoundStarted += HandleRoundStarted;
                gameManager.RoundManager.OnPhaseChanged += HandlePhaseChanged;
            }

            if (gameManager.CardManager != null)
            {
                gameManager.CardManager.OnHandUpdated += HandleHandUpdated;
                gameManager.CardManager.OnStagedCardsChanged += HandleStagedCardsChanged;
            }

            if (gameManager.BattleManager != null)
            {
                gameManager.BattleManager.OnSeatCardsCommitted += HandleSeatCardsCommitted;
                gameManager.BattleManager.OnSeatCardsRevealed += HandleSeatCardsRevealed;
                gameManager.BattleManager.OnRoundResolved += HandleRoundResolved;
                gameManager.BattleManager.OnAwaitingContinue += HandleAwaitingContinue;
                gameManager.BattleManager.OnReadyForNextRound += HandleReadyForNextRound;
            }

            if (gameManager.FameManager != null)
            {
                gameManager.FameManager.OnFameStateChanged += HandleFameChanged;
            }

            if (gameManager.PlayerController != null)
            {
                gameManager.PlayerController.OnSelectionReadyChanged += HandleSelectionReadyChanged;
                gameManager.PlayerController.OnPlayerPreviewPowerChanged += HandlePlayerPreviewPowerChanged;
            }

            CardHoverHandler.OnCardDoubleClicked += HandleCardDoubleClicked;
        }

        private void OnDisable()
        {
            CardHoverHandler.OnCardDoubleClicked -= HandleCardDoubleClicked;

            if (gameManager == null)
            {
                return;
            }

            gameManager.OnMatchInitialized -= HandleMatchInitialized;
            gameManager.OnStageFinishReady -= HandleStageFinishReady;
            gameManager.OnMatchEnded -= HandleMatchEnded;

            if (gameManager.StageManager != null)
            {
                gameManager.StageManager.OnStageStarted -= HandleStageStarted;
                gameManager.StageManager.OnStageCompleted -= HandleStageCompleted;
            }

            if (gameManager.RoundManager != null)
            {
                gameManager.RoundManager.OnRoundStarted -= HandleRoundStarted;
                gameManager.RoundManager.OnPhaseChanged -= HandlePhaseChanged;
            }

            if (gameManager.CardManager != null)
            {
                gameManager.CardManager.OnHandUpdated -= HandleHandUpdated;
                gameManager.CardManager.OnStagedCardsChanged -= HandleStagedCardsChanged;
            }

            if (gameManager.BattleManager != null)
            {
                gameManager.BattleManager.OnSeatCardsCommitted -= HandleSeatCardsCommitted;
                gameManager.BattleManager.OnSeatCardsRevealed -= HandleSeatCardsRevealed;
                gameManager.BattleManager.OnRoundResolved -= HandleRoundResolved;
                gameManager.BattleManager.OnAwaitingContinue -= HandleAwaitingContinue;
                gameManager.BattleManager.OnReadyForNextRound -= HandleReadyForNextRound;
            }

            if (gameManager.FameManager != null)
            {
                gameManager.FameManager.OnFameStateChanged -= HandleFameChanged;
            }

            if (gameManager.PlayerController != null)
            {
                gameManager.PlayerController.OnSelectionReadyChanged -= HandleSelectionReadyChanged;
                gameManager.PlayerController.OnPlayerPreviewPowerChanged -= HandlePlayerPreviewPowerChanged;
            }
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

        private void BuildSeatLookup()
        {
            seatLookup.Clear();
            if (playerSeatUI != null) seatLookup[SeatId.Player] = playerSeatUI;
            if (aiLeftSeatUI != null) seatLookup[SeatId.AI_Left] = aiLeftSeatUI;
            if (aiTopSeatUI != null) seatLookup[SeatId.AI_Top] = aiTopSeatUI;
            if (aiRightSeatUI != null) seatLookup[SeatId.AI_Right] = aiRightSeatUI;
        }

        private void HandleMatchInitialized(IReadOnlyDictionary<SeatId, ParticipantState> participants)
        {
            if (dealAnimationRoutine != null)
            {
                StopCoroutine(dealAnimationRoutine);
                dealAnimationRoutine = null;
            }
            endingScreenUI?.Hide();
            HideCardInfoPreview();
            HideStageFamePanel();
            SetFamePanelVisible(false);
            lastCommittedRoundCards.Clear();
            SetBanner(false, "");
            HideCenterBattleLog();
            RefreshAllSeatStatuses();
        }

        private void HandleStageStarted(int currentStage, int totalStages)
        {
            HideCardInfoPreview();
            HideStageFamePanel();
            SetFamePanelVisible(false);

            if (stageText != null)
            {
                stageText.text = $"STAGE {currentStage}/{totalStages}";
            }

            SetBanner(true, $"STAGE {currentStage} — DEALING CARDS");
            HideCenterBattleLog();
            RefreshAllSeatStatuses();

            if (dealAnimationRoutine != null)
            {
                StopCoroutine(dealAnimationRoutine);
            }
            dealAnimationRoutine = StartCoroutine(PlayStageDealAnimationRoutine());
        }

        private IEnumerator PlayStageDealAnimationRoutine()
        {
            if (gameManager == null || gameManager.Participants == null)
            {
                dealAnimationRoutine = null;
                yield break;
            }

            Vector3 deckOriginWorldPos = (transform as RectTransform) != null
                ? (transform as RectTransform).position
                : Vector3.zero;

            SeatId[] dealOrder = { SeatId.Player, SeatId.AI_Left, SeatId.AI_Top, SeatId.AI_Right };
            for (int s = 0; s < dealOrder.Length; s++)
            {
                SeatId seat = dealOrder[s];
                if (seatLookup.TryGetValue(seat, out TableSeatUI seatUI) &&
                    gameManager.Participants.TryGetValue(seat, out ParticipantState state))
                {
                    seatUI.ClearTray();
                    seatUI.PrepareHandForDeal(state.Hand, cardPrefab, deckOriginWorldPos);
                }
            }

            for (int cardIdx = 0; cardIdx < CardManager.CardsPerStageHand; cardIdx++)
            {
                for (int s = 0; s < dealOrder.Length; s++)
                {
                    SeatId seat = dealOrder[s];
                    if (seatLookup.TryGetValue(seat, out TableSeatUI seatUI) && cardIdx < seatUI.HandVisualCount)
                    {
                        seatUI.PlayDealCard(cardIdx, dealCardFlightSeconds);
                        AudioManager.Instance?.PlayCardHover();
                        if (dealCardStaggerSeconds > 0f)
                        {
                            yield return new WaitForSeconds(dealCardStaggerSeconds);
                        }
                    }
                }
            }

            if (dealCardFlightSeconds > 0f)
            {
                yield return new WaitForSeconds(dealCardFlightSeconds);
            }

            dealAnimationRoutine = null;
        }

        private void HandleRoundStarted(int currentRound, int roundsPerStage)
        {
            if (roundText != null)
            {
                roundText.text = $"ROUND {currentRound}/{roundsPerStage}";
            }

            lastCommittedRoundCards.Clear();
            SetBanner(false, "");

            foreach (var kvp in seatLookup)
            {
                if (kvp.Key != SeatId.Player)
                {
                    kvp.Value.PowerBadge?.SetHidden("?");
                }
            }

            RefreshAllHandsAndTrays(isPlayerInteractive: true);
            RefreshAllSeatStatuses();
            gameManager.PlayerController?.NotifyPreviewState();
        }

        private void HandlePhaseChanged(RoundPhase phase)
        {
            bool playerTurn = phase == RoundPhase.PlayerSelection;
            if (!playerTurn && playerSeatUI != null && gameManager.Participants.TryGetValue(SeatId.Player, out ParticipantState playerState))
            {
                // Disable hand hover/click during resolution.
                playerSeatUI.RefreshHand(playerState.Hand, cardPrefab, false, null);
            }

            if (confirmPlayButton != null && !playerTurn)
            {
                confirmPlayButton.interactable = false;
            }
        }

        private void HandleHandUpdated(SeatId seat)
        {
            if (gameManager.StageManager != null && gameManager.StageManager.IsDealing)
            {
                return;
            }
            if (!seatLookup.TryGetValue(seat, out TableSeatUI seatUI))
            {
                return;
            }
            if (!gameManager.Participants.TryGetValue(seat, out ParticipantState state))
            {
                return;
            }

            bool interactive = seat == SeatId.Player &&
                               gameManager.RoundManager != null &&
                               gameManager.RoundManager.CurrentPhase == RoundPhase.PlayerSelection;

            seatUI.RefreshHand(state.Hand, cardPrefab, interactive, HandlePlayerCardClicked);
        }

        private void HandleStagedCardsChanged(SeatId seat)
        {
            if (!seatLookup.TryGetValue(seat, out TableSeatUI seatUI))
            {
                return;
            }
            if (!gameManager.Participants.TryGetValue(seat, out ParticipantState state))
            {
                return;
            }

            // While staging: Player sees own tray face-up & clickable; AI trays stay face-down.
            bool isPlayer = seat == SeatId.Player;
            bool interactive = isPlayer &&
                               gameManager.RoundManager != null &&
                               gameManager.RoundManager.CurrentPhase == RoundPhase.PlayerSelection;

            if (state.StagedCards.Count > 0 || !lastCommittedRoundCards.ContainsKey(seat))
            {
                seatUI.RefreshTray(
                    state.StagedCards,
                    cardPrefab,
                    showFaceUp: isPlayer,
                    allowClickToReturn: interactive,
                    onTrayCardClicked: HandlePlayerCardClicked);
            }
        }

        private void HandleSeatCardsCommitted(SeatId seat, IReadOnlyList<CardInstance> committedCards)
        {
            lastCommittedRoundCards[seat] = new List<CardInstance>(committedCards);

            if (!seatLookup.TryGetValue(seat, out TableSeatUI seatUI))
            {
                return;
            }

            bool isPlayer = seat == SeatId.Player;
            seatUI.RefreshTray(
                committedCards,
                cardPrefab,
                showFaceUp: isPlayer,
                allowClickToReturn: false,
                onTrayCardClicked: null);

            if (isPlayer)
            {
                SetBanner(false, "");
                if (battleLogText != null)
                {
                    battleLogText.text = "Revealing opponent hands...";
                }
            }
        }

        private void HandleSeatCardsRevealed(SeatId seat, IReadOnlyList<CardInstance> revealedCards)
        {
            if (!seatLookup.TryGetValue(seat, out TableSeatUI seatUI))
            {
                return;
            }

            seatUI.RevealTrayCards(revealedCards);

            int rawSum = 0;
            for (int i = 0; i < revealedCards.Count; i++)
            {
                rawSum += revealedCards[i].Data.BasePower;
            }
            seatUI.PowerBadge?.SetPower(rawSum, false);
        }

        private void HandleRoundResolved(RoundResolutionResult result)
        {
            foreach (var kvp in seatLookup)
            {
                SeatId seat = kvp.Key;
                TableSeatUI seatUI = kvp.Value;

                if (result.FinalCardPowers.TryGetValue(seat, out List<int> slotPowers) &&
                    lastCommittedRoundCards.TryGetValue(seat, out List<CardInstance> committed))
                {
                    seatUI.RefreshResolvedCardPowers(slotPowers, committed);
                }

                bool isWinner = result.FinalWinner.HasValue && result.FinalWinner.Value == seat;
                if (result.FinalPower.TryGetValue(seat, out int finalPow))
                {
                    seatUI.PowerBadge?.SetPower(finalPow, isWinner);
                }
            }

            RefreshAllSeatStatuses();

            string bannerText;
            if (!result.FinalWinner.HasValue)
            {
                bannerText = "ROUND DRAW — NO WINNER";
            }
            else
            {
                string winnerName = gameManager.Participants[result.FinalWinner.Value].DisplayName.ToUpperInvariant();
                bannerText = result.WasReversalSteal
                    ? $"REVERSAL STEAL! {winnerName} WINS THE ROUND!"
                    : $"{winnerName} WINS THE ROUND!";
            }

            SetBanner(true, bannerText);
            HideCenterBattleLog();
        }

        private void HandleReadyForNextRound()
        {
            foreach (var kvp in seatLookup)
            {
                kvp.Value.ClearTray();
            }
            lastCommittedRoundCards.Clear();
        }

        private void HandleStageCompleted(int stageNumber, StageOutcome outcome)
        {
            string outcomeLabel = outcome switch
            {
                StageOutcome.Win => "STAGE VICTORY!",
                StageOutcome.Draw => "STAGE DRAW!",
                _ => "STAGE DEFEAT!"
            };

            SetBanner(false, "");
            SetFamePanelVisible(false);
            ShowStageFamePanel($"STAGE {stageNumber} COMPLETE — {outcomeLabel}");
        }

        private void SetFamePanelVisible(bool visible)
        {
            if (fameUI != null)
            {
                // Keep top-right HUD hidden during gameplay; Fame is shown as a centered panel after stage completion.
                fameUI.gameObject.SetActive(false);
            }
        }

        private void ShowStageFamePanel(string headerTitle)
        {
            EnsureStageFamePanel();
            if (stageFamePanelRoot == null)
            {
                return;
            }

            if (stageFameTitleText != null)
            {
                stageFameTitleText.text = headerTitle;
            }
            RefreshStageFamePanelContent();
            stageFamePanelRoot.transform.SetAsLastSibling();
            stageFamePanelRoot.SetActive(true);
        }

        private void HideStageFamePanel()
        {
            if (stageFamePanelRoot != null)
            {
                stageFamePanelRoot.SetActive(false);
            }
        }

        private void RefreshStageFamePanelContent()
        {
            if (stageFameLevelText != null)
            {
                stageFameLevelText.text = $"FAME: {cachedFame.ToString().ToUpperInvariant()}";
                stageFameLevelText.color = cachedFame switch
                {
                    FameLevel.High => new Color(0.92f, 0.30f, 0.24f, 1f),
                    FameLevel.Medium => new Color(0.79f, 0.64f, 0.16f, 1f),
                    _ => new Color(0.75f, 0.72f, 0.65f, 1f)
                };
            }

            if (stageFameWinStreakText != null)
            {
                stageFameWinStreakText.text = $"WIN STREAK: {cachedWinStreak}/{FameManager.InterpolTriggerWinStreak}";
            }

            if (stageFameLoseStreakText != null)
            {
                stageFameLoseStreakText.text = $"LOSE STREAK: {cachedLoseStreak}/{FameManager.DebtCollectorTriggerLoseStreak}";
            }

            if (stageFameWarningText != null)
            {
                stageFameWarningText.gameObject.SetActive(cachedInterpolWarning);
                if (cachedInterpolWarning)
                {
                    stageFameWarningText.text = "INTERPOL WARNING: 1 MORE WIN = ARREST!";
                }
            }
        }

        private void EnsureStageFamePanel()
        {
            if (stageFamePanelRoot != null)
            {
                return;
            }

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var overlayGo = new GameObject("StageFamePanelOverlay", typeof(RectTransform));
            overlayGo.transform.SetParent(transform, false);
            var overlayRt = overlayGo.GetComponent<RectTransform>();
            overlayRt.anchorMin = Vector2.zero;
            overlayRt.anchorMax = Vector2.one;
            overlayRt.offsetMin = Vector2.zero;
            overlayRt.offsetMax = Vector2.zero;

            var backdrop = overlayGo.AddComponent<Image>();
            backdrop.color = new Color(0.02f, 0.02f, 0.02f, 0.68f);
            backdrop.raycastTarget = false;

            var panelGo = new GameObject("StageFamePanel", typeof(RectTransform));
            panelGo.transform.SetParent(overlayGo.transform, false);
            var panelRt = panelGo.GetComponent<RectTransform>();
            panelRt.anchoredPosition = Vector2.zero;
            panelRt.sizeDelta = new Vector2(540f, 300f);

            var panelImg = panelGo.AddComponent<Image>();
            panelImg.color = new Color(0.09f, 0.05f, 0.04f, 0.96f);
            panelImg.raycastTarget = false;

            stageFameTitleText = CreatePanelText("StageFameTitle", panelGo.transform, new Vector2(0f, 96f), new Vector2(500f, 44f), font, 24, FontStyle.Bold, new Color(0.86f, 0.72f, 0.28f, 1f));
            stageFameLevelText = CreatePanelText("StageFameLevel", panelGo.transform, new Vector2(0f, 34f), new Vector2(460f, 38f), font, 28, FontStyle.Bold, Color.white);
            stageFameWinStreakText = CreatePanelText("StageFameWinStreak", panelGo.transform, new Vector2(0f, -14f), new Vector2(460f, 30f), font, 20, FontStyle.Normal, new Color(0.92f, 0.88f, 0.78f, 1f));
            stageFameLoseStreakText = CreatePanelText("StageFameLoseStreak", panelGo.transform, new Vector2(0f, -50f), new Vector2(460f, 30f), font, 20, FontStyle.Normal, new Color(0.92f, 0.88f, 0.78f, 1f));
            stageFameWarningText = CreatePanelText("StageFameWarning", panelGo.transform, new Vector2(0f, -98f), new Vector2(480f, 32f), font, 17, FontStyle.Bold, new Color(0.95f, 0.30f, 0.26f, 1f));
            stageFameWarningText.gameObject.SetActive(false);

            overlayGo.SetActive(false);
            stageFamePanelRoot = overlayGo;
        }

        private static Text CreatePanelText(string name, Transform parent, Vector2 anchoredPos, Vector2 size, Font font, int fontSize, FontStyle style, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            var txt = go.AddComponent<Text>();
            txt.font = font;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = color;
            txt.raycastTarget = false;
            return txt;
        }

        private void HandleCardDoubleClicked(CardInstance card)
        {
            if (card == null || card.Data == null)
            {
                return;
            }
            ShowCardInfoPreview(card.Data);
        }

        private void ShowCardInfoPreview(CardData data)
        {
            EnsureCardInfoPreviewOverlay();
            if (cardInfoPreviewOverlay == null)
            {
                return;
            }

            Sprite previewSprite = data.InfoArtwork != null ? data.InfoArtwork : data.Artwork;
            if (cardInfoPreviewImage != null)
            {
                cardInfoPreviewImage.sprite = previewSprite;
                cardInfoPreviewImage.enabled = previewSprite != null;
            }

            if (cardInfoFallbackText != null)
            {
                cardInfoFallbackText.gameObject.SetActive(previewSprite == null);
                cardInfoFallbackText.text = $"{data.CardName} (Power {data.BasePower})\n\n{data.Description}";
            }

            cardInfoPreviewOverlay.transform.SetAsLastSibling();
            cardInfoPreviewOverlay.SetActive(true);
            AudioManager.Instance?.PlayCardSelect();
        }

        private void HideCardInfoPreview()
        {
            if (cardInfoPreviewOverlay != null)
            {
                cardInfoPreviewOverlay.SetActive(false);
            }
        }

        private void EnsureCardInfoPreviewOverlay()
        {
            if (cardInfoPreviewOverlay != null)
            {
                return;
            }

            var overlayGo = new GameObject("CardInfoPreviewOverlay", typeof(RectTransform));
            overlayGo.transform.SetParent(transform, false);
            var overlayRt = overlayGo.GetComponent<RectTransform>();
            overlayRt.anchorMin = Vector2.zero;
            overlayRt.anchorMax = Vector2.one;
            overlayRt.offsetMin = Vector2.zero;
            overlayRt.offsetMax = Vector2.zero;

            var backdrop = overlayGo.AddComponent<Image>();
            backdrop.color = new Color(0.02f, 0.02f, 0.02f, 0.78f);
            backdrop.raycastTarget = true;

            var closeBtn = overlayGo.AddComponent<Button>();
            closeBtn.transition = Selectable.Transition.None;
            closeBtn.onClick.AddListener(HideCardInfoPreview);

            var previewGo = new GameObject("CardInfoImage", typeof(RectTransform));
            previewGo.transform.SetParent(overlayGo.transform, false);
            var previewRt = previewGo.GetComponent<RectTransform>();
            previewRt.anchoredPosition = new Vector2(0f, 16f);
            previewRt.sizeDelta = new Vector2(460f, 650f);

            cardInfoPreviewImage = previewGo.AddComponent<Image>();
            cardInfoPreviewImage.preserveAspect = true;
            cardInfoPreviewImage.raycastTarget = false;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var fallbackGo = new GameObject("CardInfoFallbackText", typeof(RectTransform));
            fallbackGo.transform.SetParent(overlayGo.transform, false);
            var fallbackRt = fallbackGo.GetComponent<RectTransform>();
            fallbackRt.anchoredPosition = new Vector2(0f, 16f);
            fallbackRt.sizeDelta = new Vector2(420f, 260f);
            cardInfoFallbackText = fallbackGo.AddComponent<Text>();
            cardInfoFallbackText.font = font;
            cardInfoFallbackText.fontSize = 24;
            cardInfoFallbackText.alignment = TextAnchor.MiddleCenter;
            cardInfoFallbackText.color = Color.white;
            cardInfoFallbackText.raycastTarget = false;
            fallbackGo.SetActive(false);

            var hintGo = new GameObject("CloseHintText", typeof(RectTransform));
            hintGo.transform.SetParent(overlayGo.transform, false);
            var hintRt = hintGo.GetComponent<RectTransform>();
            hintRt.anchoredPosition = new Vector2(0f, -345f);
            hintRt.sizeDelta = new Vector2(460f, 40f);
            var hintTxt = hintGo.AddComponent<Text>();
            hintTxt.font = font;
            hintTxt.fontSize = 18;
            hintTxt.alignment = TextAnchor.MiddleCenter;
            hintTxt.color = new Color(0.88f, 0.84f, 0.74f, 0.9f);
            hintTxt.text = "Click anywhere to close";
            hintTxt.raycastTarget = false;

            overlayGo.SetActive(false);
            cardInfoPreviewOverlay = overlayGo;
        }

        private void HandleFameChanged(FameLevel fame, int winStreak, int loseStreak, bool interpolWarning)
        {
            cachedFame = fame;
            cachedWinStreak = winStreak;
            cachedLoseStreak = loseStreak;
            cachedInterpolWarning = interpolWarning;

            fameUI?.UpdateDisplay(fame, winStreak, loseStreak, interpolWarning);
            if (stageFamePanelRoot != null && stageFamePanelRoot.activeSelf)
            {
                RefreshStageFamePanelContent();
            }
        }

        private void HandleSelectionReadyChanged(bool ready)
        {
            if (confirmPlayButton != null)
            {
                confirmPlayButton.interactable = ready;
            }

            if (confirmButtonLabel != null && gameManager.Participants.TryGetValue(SeatId.Player, out ParticipantState player))
            {
                int count = player.StagedCards.Count;
                confirmButtonLabel.text = ready
                    ? "CONFIRM"
                    : $"SELECT CARDS ({count}/3)";
            }
        }

        private void HandlePlayerPreviewPowerChanged(int previewPower)
        {
            playerSeatUI?.PowerBadge?.SetPower(previewPower, false);
        }

        private void HandleMatchEnded(EndingType ending, FameLevel fame, int winStreak, int totalRoundWins)
        {
            SetBanner(false, "");
            HideStageFamePanel();
            stageFinishPanelUI?.Hide();
            HideCardInfoPreview();
            endingScreenUI?.Show(ending, fame, winStreak, totalRoundWins);
        }

        private void HandleAwaitingContinue()
        {
            if (confirmPlayButton != null)
            {
                confirmPlayButton.interactable = true;
            }
            if (confirmButtonLabel != null)
            {
                confirmButtonLabel.text = "CONFIRM";
            }
        }

        private void HandleStageFinishReady(
            int completedStage,
            StageOutcome outcome,
            FameLevel currentFame,
            IReadOnlyDictionary<SeatId, ParticipantState> participants)
        {
            SetBanner(false, "");
            HideStageFamePanel();
            HideCardInfoPreview();

            if (stageFinishPanelUI != null)
            {
                stageFinishPanelUI.Show(participants, currentFame);
            }
            else
            {
                gameManager?.ProceedAfterStageFinish();
            }
        }

        private void HandlePlayerCardClicked(CardInstance card)
        {
            gameManager?.PlayerController?.HandleCardClicked(card);
        }

        private void HandleConfirmClicked()
        {
            if (gameManager != null && gameManager.BattleManager != null && gameManager.BattleManager.IsAwaitingContinue)
            {
                if (confirmPlayButton != null)
                {
                    confirmPlayButton.interactable = false;
                }
                gameManager.BattleManager.ConfirmContinueAfterCompare();
                return;
            }

            gameManager?.PlayerController?.ConfirmPlayThreeCards();
        }

        private void RefreshAllHandsAndTrays(bool isPlayerInteractive)
        {
            foreach (var kvp in seatLookup)
            {
                SeatId seat = kvp.Key;
                TableSeatUI seatUI = kvp.Value;
                if (!gameManager.Participants.TryGetValue(seat, out ParticipantState state))
                {
                    continue;
                }

                bool isHuman = seat == SeatId.Player;
                seatUI.RefreshHand(state.Hand, cardPrefab, isHuman && isPlayerInteractive, HandlePlayerCardClicked);
                seatUI.RefreshTray(state.StagedCards, cardPrefab, isHuman, isHuman && isPlayerInteractive, HandlePlayerCardClicked);
            }
        }

        private void RefreshAllSeatStatuses()
        {
            if (gameManager == null)
            {
                return;
            }

            foreach (var kvp in seatLookup)
            {
                if (gameManager.Participants.TryGetValue(kvp.Key, out ParticipantState state))
                {
                    kvp.Value.UpdateSeatStatus(state);
                }
            }

            if (playerRoundWinsText != null && gameManager.Participants.TryGetValue(SeatId.Player, out ParticipantState player))
            {
                playerRoundWinsText.text = $"YOUR ROUND WINS: {player.RoundWins}";
            }
        }

        private void SetBanner(bool visible, string message)
        {
            if (resultBannerRoot != null)
            {
                resultBannerRoot.SetActive(visible);
            }
            if (resultBannerText != null)
            {
                resultBannerText.text = message;
            }
        }
    }
}

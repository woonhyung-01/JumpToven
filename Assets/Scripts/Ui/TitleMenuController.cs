using JumpToven.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace JumpToven.UI
{
    public sealed class TitleMenuController : MonoBehaviour
    {
        [Header("Menu Panels (SetActive)")]
        [SerializeField] private GameObject titleBackgroundObject;
        [SerializeField] private GameObject titleRootPanel;
        [SerializeField] private GameObject gameplaySubPanel;
        [SerializeField] private GameObject multiplayerSubPanel;
        [SerializeField] private GameObject optionsSubPanel;

        [Header("Buttons")]
        [SerializeField] private Button continueButton;
        [SerializeField] private Button hostContinueButton;

        [Header("Quick Phase Switch (Build -> Play)")]
        [SerializeField] private KeyCode startPlayPhaseKey = KeyCode.Return;

        private bool inGameplaySession;

        private void OnEnable()
        {
            RefreshContinueButtons();
        }

        private void Update()
        {
            if (!inGameplaySession || GameRoundManager.Instance == null) return;

            if (GameRoundManager.Instance.CurrentPhase == MatchPhase.Build &&
                Input.GetKeyDown(startPlayPhaseKey))
            {
                GameRoundManager.Instance.StartPlayPhase();
            }
        }

        public void RefreshContinueButtons()
        {
            bool hasSave = SaveLoadManager.Instance != null &&
                           SaveLoadManager.Instance.TryLoadGame(out _);

            if (continueButton != null) continueButton.interactable = hasSave;
            if (hostContinueButton != null) hostContinueButton.interactable = hasSave;
        }

        public void OnClickGameplayMenu()
        {
            ShowPanel(gameplaySubPanel);
            RefreshContinueButtons();
        }

        public void OnClickMultiplayerMenu()
        {
            ShowPanel(multiplayerSubPanel);
            RefreshContinueButtons();
        }

        public void OnClickOptionsMenu()
        {
            ShowPanel(optionsSubPanel);
        }

        public void OnClickBackToTitle()
        {
            inGameplaySession = false;
            if (titleBackgroundObject != null) titleBackgroundObject.SetActive(true);
            ShowPanel(titleRootPanel);
        }

        public void OnClickQuitGame()
        {
            SaveBeforeQuitIfNeeded();

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnApplicationQuit()
        {
            SaveBeforeQuitIfNeeded();
        }

        private void SaveBeforeQuitIfNeeded()
        {
            if (!inGameplaySession || SaveLoadManager.Instance == null || GameRoundManager.Instance == null)
            {
                return;
            }

            MatchPhase phase = GameRoundManager.Instance.CurrentPhase;
            if (phase != MatchPhase.Build && phase != MatchPhase.Play)
            {
                return;
            }

            SaveLoadManager.Instance.SaveGame(
                GameRoundManager.Instance.CurrentRound,
                phase,
                GameRoundManager.Instance.Players,
                GameRoundManager.Instance.ExportPlacedItemsSaveData()
            );
        }

        public void OnClickNewGame()
        {
            SaveLoadManager.Instance?.DeleteSave();
            EnterGameplay(isContinue: false, asHost: false);
        }

        public void OnClickContinueGame()
        {
            EnterGameplay(isContinue: true, asHost: false);
        }

        public void OnClickHostNewMultiplayer()
        {
            SaveLoadManager.Instance?.DeleteSave();
            EnterGameplay(isContinue: false, asHost: true);
        }

        public void OnClickHostContinueMultiplayer()
        {
            EnterGameplay(isContinue: true, asHost: true);
        }

        private void EnterGameplay(bool isContinue, bool asHost)
        {
            inGameplaySession = true;

            if (titleBackgroundObject != null) titleBackgroundObject.SetActive(false);
            if (titleRootPanel != null) titleRootPanel.SetActive(false);
            if (gameplaySubPanel != null) gameplaySubPanel.SetActive(false);
            if (multiplayerSubPanel != null) multiplayerSubPanel.SetActive(false);
            if (optionsSubPanel != null) optionsSubPanel.SetActive(false);

            if (isContinue && SaveLoadManager.Instance != null && SaveLoadManager.Instance.TryLoadGame(out JumpTovenSaveData data))
            {
                Debug.Log($"[JumpToven][Menu] 이어하기 시작 (Host={asHost}) -> Round {data.currentRound}");
                GameRoundManager.Instance?.ApplyLoadedSaveData(data);
            }
            else
            {
                Debug.Log($"[JumpToven][Menu] 새로하기 시작 (Host={asHost})");
                GameRoundManager.Instance?.EnterBuildPhase(clearExistingPlacements: true);
            }
        }

        private void ShowPanel(GameObject targetPanel)
        {
            if (titleRootPanel != null) titleRootPanel.SetActive(targetPanel == titleRootPanel);
            if (gameplaySubPanel != null) gameplaySubPanel.SetActive(targetPanel == gameplaySubPanel);
            if (multiplayerSubPanel != null) multiplayerSubPanel.SetActive(targetPanel == multiplayerSubPanel);
            if (optionsSubPanel != null) optionsSubPanel.SetActive(targetPanel == optionsSubPanel);
        }
    }
}
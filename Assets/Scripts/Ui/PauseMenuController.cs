using System.Collections.Generic;
using JumpToven.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace JumpToven.UI
{
    public sealed class PauseMenuController : MonoBehaviour
    {
        [Header("UI Panels")]
        [SerializeField] private GameObject pauseMenuPanel;
        [SerializeField] private GameObject titleRootPanel;
        [SerializeField] private GameObject titleBackgroundObject;

        [Header("Optional Feedback")]
        [SerializeField] private Text statusText;

        [Header("Input")]
        [SerializeField] private KeyCode toggleKey = KeyCode.Escape;
        [SerializeField] private KeyCode fallbackToggleKey = KeyCode.F1;

        [Header("Pre-Game Menu Panels")]
        [SerializeField] private GameObject gameplaySubPanel;
        [SerializeField] private GameObject multiplayerSubPanel;
        [SerializeField] private GameObject optionsSubPanel;


        public bool IsPaused => pauseMenuPanel != null && pauseMenuPanel.activeSelf;

        private void Start()
        {
            if (pauseMenuPanel != null)
            {
                pauseMenuPanel.SetActive(false);
            }
        }

        private bool IsAnyPreGameMenuOpen()
        {
            return (titleRootPanel != null && titleRootPanel.activeSelf) ||
                   (gameplaySubPanel != null && gameplaySubPanel.activeSelf) ||
                   (multiplayerSubPanel != null && multiplayerSubPanel.activeSelf) ||
                   (optionsSubPanel != null && optionsSubPanel.activeSelf);
        }

        private void Update()
        {
            if (IsAnyPreGameMenuOpen())
            {
                return;
            }

            if (GameRoundManager.Instance == null || GameRoundManager.Instance.CurrentPhase == MatchPhase.RoundEnd)
            {
                return;
            }

            if (Input.GetKeyDown(toggleKey) || Input.GetKeyDown(fallbackToggleKey))
            {
                if (IsPaused)
                {
                    OnClickResume();
                }
                else
                {
                    OpenPauseMenu();
                }
            }
        }

        public void OpenPauseMenu()
        {
            if (pauseMenuPanel != null)
            {
                pauseMenuPanel.SetActive(true);
                pauseMenuPanel.transform.SetAsLastSibling();
            }

            SetStatusMessage("일시정지됨");
        }

        // Resume 버튼용: 메뉴 닫고 계속하기
        public void OnClickResume()
        {
            if (pauseMenuPanel != null)
            {
                pauseMenuPanel.SetActive(false);
            }

            SetStatusMessage(string.Empty);
        }

        // Save or Quit 버튼용: 현재 라운드·점수·설치물 저장 후 타이틀로 복귀
        public void OnClickSaveAndExitToTitle()
        {
            SaveCurrentProgress();

            if (pauseMenuPanel != null)
            {
                pauseMenuPanel.SetActive(false);
            }

            if (titleBackgroundObject != null)
            {
                titleBackgroundObject.SetActive(true);
            }

            if (titleRootPanel != null)
            {
                titleRootPanel.SetActive(true);
            }

            SetStatusMessage(string.Empty);
        }

        public void SaveCurrentProgress()
        {
            if (SaveLoadManager.Instance == null || GameRoundManager.Instance == null)
            {
                Debug.LogWarning("[JumpToven][Pause] SaveLoadManager 또는 GameRoundManager가 없습니다.");
                return;
            }

            int round = GameRoundManager.Instance.CurrentRound;
            MatchPhase phase = GameRoundManager.Instance.CurrentPhase;
            List<PlayerRoundAgent> players = GameRoundManager.Instance.Players;
            List<PlacedItemSaveData> placedItems = GameRoundManager.Instance.ExportPlacedItemsSaveData();

            SaveLoadManager.Instance.SaveGame(round, phase, players, placedItems);
            SetStatusMessage($"저장 완료 (Round {round}, 설치물 {placedItems.Count}개)");
        }

        private void SetStatusMessage(string message)
        {
            if (statusText != null)
            {
                statusText.text = message;
            }
        }
    }
}
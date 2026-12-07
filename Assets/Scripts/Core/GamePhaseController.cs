using System;
using UnityEngine;

namespace JumpToven.Core
{
    public enum GamePhase
    {
        Lobby = 0,
        Build,
        Play,
        Score,
        RoundTransition,
        GameOver
    }

    public sealed class GamePhaseController : MonoBehaviour
    {
        [Header("Round Settings")]
        [SerializeField] private int targetWinScore = 30;
        [SerializeField] private int maxRounds = 10;
        [SerializeField] private float buildDuration = 20f;
        [SerializeField] private float playDuration = 45f;
        [SerializeField] private float scoreDisplayDuration = 4f;

        public GamePhase CurrentPhase { get; private set; } = GamePhase.Lobby;
        public int CurrentRound { get; private set; }
        public float PhaseRemainingTime { get; private set; }

        public event Action<GamePhase, GamePhase> OnPhaseChanged;
        public event Action<int> OnRoundStarted;
        public event Action OnMatchEnded;

        private void Update()
        {
            if (CurrentPhase == GamePhase.Lobby || CurrentPhase == GamePhase.GameOver)
            {
                return;
            }

            if (PhaseRemainingTime > 0f)
            {
                PhaseRemainingTime -= Time.deltaTime;
                if (PhaseRemainingTime <= 0f)
                {
                    PhaseRemainingTime = 0f;
                    AdvancePhase();
                }
            }
        }

        public void StartMatch()
        {
            CurrentRound = 1;
            OnRoundStarted?.Invoke(CurrentRound);
            SetPhase(GamePhase.Build, buildDuration);
        }

        public void AdvancePhase()
        {
            switch (CurrentPhase)
            {
                case GamePhase.Lobby:
                    StartMatch();
                    break;

                case GamePhase.Build:
                    SetPhase(GamePhase.Play, playDuration);
                    break;

                case GamePhase.Play:
                    SetPhase(GamePhase.Score, scoreDisplayDuration);
                    break;

                case GamePhase.Score:
                    SetPhase(GamePhase.RoundTransition, 1f);
                    break;

                case GamePhase.RoundTransition:
                    if (CurrentRound >= maxRounds)
                    {
                        SetPhase(GamePhase.GameOver, 0f);
                        OnMatchEnded?.Invoke();
                    }
                    else
                    {
                        CurrentRound++;
                        OnRoundStarted?.Invoke(CurrentRound);
                        SetPhase(GamePhase.Build, buildDuration);
                    }
                    break;

                case GamePhase.GameOver:
                    break;
            }
        }

        public void EvaluateWinCondition(int highestPlayerScore)
        {
            if (highestPlayerScore >= targetWinScore && CurrentPhase != GamePhase.GameOver)
            {
                PhaseRemainingTime = 0f;
                SetPhase(GamePhase.GameOver, 0f);
                OnMatchEnded?.Invoke();
            }
        }

        public void ReturnToLobby()
        {
            CurrentRound = 0;
            PhaseRemainingTime = 0f;
            SetPhase(GamePhase.Lobby, 0f);
        }

        private void SetPhase(GamePhase nextPhase, float duration)
        {
            if (CurrentPhase == nextPhase && Mathf.Approximately(PhaseRemainingTime, duration))
            {
                return;
            }

            GamePhase previousPhase = CurrentPhase;
            CurrentPhase = nextPhase;
            PhaseRemainingTime = Mathf.Max(0f, duration);
            OnPhaseChanged?.Invoke(previousPhase, CurrentPhase);
        }
    }
}
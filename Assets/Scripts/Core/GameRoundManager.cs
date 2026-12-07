using System;
using System.Collections.Generic;
using JumpToven.Placement;
using UnityEngine;

namespace JumpToven.Gameplay
{
    public enum MatchPhase
    {
        Build,
        Play,
        RoundEnd
    }

    [Serializable]
    public struct SavedPrefabEntry
    {
        public string itemId;
        public GameObject prefab;
        public bool isTrap;
    }

    public sealed class GameRoundManager : MonoBehaviour
    {
        public static GameRoundManager Instance { get; private set; }

        [Header("Round & Phase")]
        [SerializeField] private MatchPhase currentPhase = MatchPhase.Build;
        [SerializeField] private int currentRound = 1;
        [SerializeField] private int keepTrapsFromRound = 4;
        [SerializeField] private int targetWinScore = 15;

        [Header("Scoring")]
        [SerializeField] private int firstGoalScore = 3;
        [SerializeField] private int normalGoalScore = 1;
        [SerializeField] private int trapEliminationScore = 1;

        [Header("Players & Spawn")]
        [SerializeField] private List<PlayerRoundAgent> players = new List<PlayerRoundAgent>();
        [SerializeField] private Transform defaultSpawnPoint;

        [Header("Placed Objects Tracking")]
        [SerializeField] private Transform placedContainer;

        [Header("Save / Load Prefab Mapping")]
        [SerializeField] private float cellSize = 1f;
        [SerializeField] private List<SavedPrefabEntry> savedPrefabCatalog = new List<SavedPrefabEntry>();

        private PlacementValidator validator;
        private readonly List<GameObject> placedObjects = new List<GameObject>();
        private readonly Dictionary<GameObject, Vector2Int> objectToCell = new Dictionary<GameObject, Vector2Int>();
        private int goalCountThisRound;
        private bool roundResolved;

        public MatchPhase CurrentPhase => currentPhase;
        public int CurrentRound => currentRound;
        public List<PlayerRoundAgent> Players => players;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            currentPhase = MatchPhase.RoundEnd; // 메뉴에서 시작 누르기 전까지 Build 차단
        }

        private void Start()
        {
            // 타이틀 메뉴에서 '새로하기 / 이어하기'를 누르기 전까지 대기
            foreach (PlayerRoundAgent p in players)
            {
                if (p == null) continue;
                p.SetControlEnabled(false);
            }
        }

        public void BindValidator(PlacementValidator validator)
        {
            this.validator = validator;
        }

        public void RegisterPlacedObject(GameObject placedObj, Vector2Int cell, int ownerPlayerId, bool isTrap)
        {
            if (placedObj == null) return;

            TrapOwner owner = placedObj.GetComponent<TrapOwner>();
            if (owner == null)
            {
                owner = placedObj.AddComponent<TrapOwner>();
            }
            owner.Initialize(ownerPlayerId, isTrap);

            if (placedContainer != null)
            {
                placedObj.transform.SetParent(placedContainer, true);
            }

            placedObjects.Add(placedObj);
            objectToCell[placedObj] = cell;
        }

        public bool TryRemovePlacedObjectAtCell(Vector2Int cell)
        {
            GameObject target = null;
            foreach (var pair in objectToCell)
            {
                if (pair.Value == cell)
                {
                    target = pair.Key;
                    break;
                }
            }

            if (target == null) return false;

            objectToCell.Remove(target);
            placedObjects.Remove(target);
            validator?.ReleaseCell(cell);
            Destroy(target);
            return true;
        }

        public void EnterBuildPhase(bool clearExistingPlacements)
        {
            currentPhase = MatchPhase.Build;
            roundResolved = false;
            goalCountThisRound = 0;

            if (clearExistingPlacements)
            {
                ClearAllPlacedObjects();
            }

            foreach (PlayerRoundAgent p in players)
            {
                if (p == null) continue;
                p.ResetForNewRun(defaultSpawnPoint != null ? defaultSpawnPoint.position : null);
                p.SetControlEnabled(false);
            }

            Debug.Log($"[JumpToven][Phase] Round {currentRound} -> BUILD (기존 설치물 유지: {!clearExistingPlacements})");
        }

        public void StartPlayPhase()
        {
            if (currentPhase == MatchPhase.Play) return;

            currentPhase = MatchPhase.Play;
            roundResolved = false;
            goalCountThisRound = 0;

            foreach (PlayerRoundAgent p in players)
            {
                if (p == null) continue;
                p.ResetForNewRun(defaultSpawnPoint != null ? defaultSpawnPoint.position : null);
                p.SetControlEnabled(true);
            }

            Debug.Log($"[JumpToven][Phase] Round {currentRound} -> PLAY");
        }

        public void NotifyPlayerReachedGoal(PlayerRoundAgent player)
        {
            if (currentPhase != MatchPhase.Play || roundResolved || player == null) return;
            if (player.HasReachedGoal || player.IsEliminated) return;

            player.MarkGoalReached();
            goalCountThisRound++;

            int gain = (goalCountThisRound == 1) ? firstGoalScore : normalGoalScore;
            player.AddScore(gain);
            player.SetControlEnabled(false);

            CheckWinCondition(player);
            EvaluateRoundCompletion();
        }

        public void NotifyPlayerEliminated(PlayerRoundAgent victim, int trapOwnerPlayerId, bool eliminateForRound)
        {
            if (currentPhase != MatchPhase.Play || roundResolved || victim == null) return;
            if (victim.IsEliminated || victim.HasReachedGoal) return;

            if (trapOwnerPlayerId >= 0 && trapOwnerPlayerId != victim.PlayerId)
            {
                PlayerRoundAgent trapSetter = FindPlayerById(trapOwnerPlayerId);
                if (trapSetter != null)
                {
                    trapSetter.AddScore(trapEliminationScore);
                    CheckWinCondition(trapSetter);
                }
            }

            if (eliminateForRound)
            {
                victim.SetControlEnabled(false);
                victim.EliminateAndRespawn(defaultSpawnPoint != null ? defaultSpawnPoint.position : null);
            }
            else
            {
                victim.ResetForNewRun(defaultSpawnPoint != null ? defaultSpawnPoint.position : null);
            }

            EvaluateRoundCompletion();
        }

        private void EvaluateRoundCompletion()
        {
            if (roundResolved) return;

            int activeCount = 0;
            int finishedOrEliminatedCount = 0;

            foreach (PlayerRoundAgent p in players)
            {
                if (p == null) continue;
                activeCount++;
                if (p.HasReachedGoal || p.IsEliminated)
                {
                    finishedOrEliminatedCount++;
                }
            }

            if (activeCount == 0 || finishedOrEliminatedCount < activeCount) return;

            roundResolved = true;
            currentPhase = MatchPhase.RoundEnd;

            bool everyoneFailed = (goalCountThisRound == 0);
            bool keepTraps = everyoneFailed && (currentRound >= keepTrapsFromRound);

            currentRound++;
            Debug.Log($"[JumpToven][RoundEnd] 골인: {goalCountThisRound}/{activeCount}, 전원실패: {everyoneFailed}, 함정유지: {keepTraps}, 다음 라운드: {currentRound}");

            EnterBuildPhase(clearExistingPlacements: !keepTraps);
        }

        private void CheckWinCondition(PlayerRoundAgent candidate)
        {
            if (candidate != null && candidate.Score >= targetWinScore)
            {
                Debug.Log($"[JumpToven][MatchOver] Player {candidate.PlayerId} 승리! (총점: {candidate.Score})");
            }
        }

        private PlayerRoundAgent FindPlayerById(int id)
        {
            foreach (PlayerRoundAgent p in players)
            {
                if (p != null && p.PlayerId == id) return p;
            }
            return null;
        }

        private void ClearAllPlacedObjects()
        {
            foreach (GameObject go in placedObjects)
            {
                if (go == null) continue;
                if (objectToCell.TryGetValue(go, out Vector2Int cell))
                {
                    validator?.ReleaseCell(cell);
                }
                Destroy(go);
            }

            placedObjects.Clear();
            objectToCell.Clear();
        }

        public List<PlacedItemSaveData> ExportPlacedItemsSaveData()
        {
            List<PlacedItemSaveData> result = new List<PlacedItemSaveData>();

            foreach (var pair in objectToCell)
            {
                GameObject obj = pair.Key;
                Vector2Int cell = pair.Value;
                if (obj == null) continue;

                TrapOwner owner = obj.GetComponent<TrapOwner>();
                result.Add(new PlacedItemSaveData
                {
                    itemId = obj.name,
                    cellX = cell.x,
                    cellY = cell.y,
                    ownerPlayerId = owner != null ? owner.OwnerPlayerId : -1,
                    isTrap = owner != null && owner.IsTrap
                });
            }

            return result;
        }

        private GameObject FindPrefabByItemId(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return null;

            foreach (SavedPrefabEntry entry in savedPrefabCatalog)
            {
                if (entry.prefab != null && (entry.itemId == itemId || entry.prefab.name == itemId))
                {
                    return entry.prefab;
                }
            }

            foreach (SavedPrefabEntry entry in savedPrefabCatalog)
            {
                if (entry.prefab != null && itemId.StartsWith(entry.prefab.name))
                {
                    return entry.prefab;
                }
            }

            return null;
        }

        public void ApplyLoadedSaveData(JumpTovenSaveData data)
        {
            if (data == null) return;

            ClearAllPlacedObjects();

            currentRound = Mathf.Max(1, data.currentRound);
            currentPhase = data.currentPhase;
            roundResolved = false;
            goalCountThisRound = 0;

            foreach (PlayerScoreSaveData savedPlayer in data.players)
            {
                PlayerRoundAgent target = FindPlayerById(savedPlayer.playerId);
                if (target != null)
                {
                    target.SetScore(savedPlayer.score);
                }
            }

            foreach (PlayerRoundAgent p in players)
            {
                if (p == null) continue;
                p.ResetForNewRun(defaultSpawnPoint != null ? defaultSpawnPoint.position : null);
                p.SetControlEnabled(currentPhase == MatchPhase.Play);
            }

            int restoredCount = 0;
            foreach (PlacedItemSaveData item in data.placedItems)
            {
                Vector2Int cell = new Vector2Int(item.cellX, item.cellY);
                GameObject prefab = FindPrefabByItemId(item.itemId);

                if (prefab == null)
                {
                    Debug.LogWarning($"[JumpToven][Load] 프리팹을 찾지 못해 건너뜀: itemId={item.itemId}, cell={cell}");
                    continue;
                }

                if (validator != null && !validator.TryReserveCell(cell, out PlacementInvalidReason reason))
                {
                    Debug.LogWarning($"[JumpToven][Load] 셀 점유 실패로 건너뜀: cell={cell}, reason={reason}");
                    continue;
                }

                Vector3 worldPos = new Vector3((cell.x + 0.5f) * cellSize, (cell.y + 0.5f) * cellSize, 0f);
                GameObject spawned = Instantiate(prefab, worldPos, Quaternion.identity);
                spawned.name = string.IsNullOrEmpty(item.itemId) ? $"{prefab.name}_{cell.x}_{cell.y}" : item.itemId;

                RegisterPlacedObject(spawned, cell, item.ownerPlayerId, item.isTrap);
                restoredCount++;
            }

            Debug.Log($"[JumpToven][Load] 상태 복원 완료 -> Round {currentRound}, Phase {currentPhase}, 설치물 {restoredCount}개");
        }
    }
}
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace JumpToven.Gameplay
{
    [Serializable]
    public sealed class PlacedItemSaveData
    {
        public string itemId;
        public int cellX;
        public int cellY;
        public int ownerPlayerId;
        public bool isTrap;
    }

    [Serializable]
    public sealed class PlayerScoreSaveData
    {
        public int playerId;
        public int score;
    }

    [Serializable]
    public sealed class JumpTovenSaveData
    {
        public int currentRound = 1;
        public MatchPhase currentPhase = MatchPhase.Build;
        public List<PlayerScoreSaveData> players = new List<PlayerScoreSaveData>();
        public List<PlacedItemSaveData> placedItems = new List<PlacedItemSaveData>();
    }

    public sealed class SaveLoadManager : MonoBehaviour
    {
        public static SaveLoadManager Instance { get; private set; }

        [SerializeField] private string fileName = "jumptoven_save.json";

        private string SaveFilePath => Path.Combine(Application.persistentDataPath, fileName);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void SaveGame(int currentRound, MatchPhase phase, List<PlayerRoundAgent> players, IEnumerable<PlacedItemSaveData> placedItems)
        {
            JumpTovenSaveData data = new JumpTovenSaveData
            {
                currentRound = currentRound,
                currentPhase = phase
            };

            if (players != null)
            {
                foreach (PlayerRoundAgent p in players)
                {
                    if (p == null) continue;
                    data.players.Add(new PlayerScoreSaveData
                    {
                        playerId = p.PlayerId,
                        score = p.Score
                    });
                }
            }

            if (placedItems != null)
            {
                data.placedItems.AddRange(placedItems);
            }

            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(SaveFilePath, json);
            Debug.Log($"[JumpToven][Save] 저장 완료: {SaveFilePath}");
        }

        public bool TryLoadGame(out JumpTovenSaveData data)
        {
            data = null;
            if (!File.Exists(SaveFilePath))
            {
                Debug.LogWarning($"[JumpToven][Load] 저장 파일이 없습니다: {SaveFilePath}");
                return false;
            }

            string json = File.ReadAllText(SaveFilePath);
            data = JsonUtility.FromJson<JumpTovenSaveData>(json);
            Debug.Log($"[JumpToven][Load] 불러오기 완료: Round {data.currentRound}, 설치물 {data.placedItems.Count}개");
            return data != null;
        }

        public void DeleteSave()
        {
            if (File.Exists(SaveFilePath))
            {
                File.Delete(SaveFilePath);
                Debug.Log("[JumpToven][Save] 저장 파일 삭제 완료");
            }
        }
    }
}
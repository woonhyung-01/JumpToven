using System.Collections.Generic;
using JumpToven.Placement;
using UnityEngine;

namespace JumpToven.Gameplay
{
    public sealed class MultiplayerSyncBridge : MonoBehaviour
    {
        [System.Serializable]
        public struct PlaceableEntry
        {
            public string itemId;
            public GameObject prefab;
            public bool isTrap;
        }

        [Header("Host / Local Authority")]
        [SerializeField] private bool isHostOrServer = true;
        [SerializeField] private int localPlayerId = 0;

        [Header("Catalog & Grid")]
        [SerializeField] private List<PlaceableEntry> catalog = new List<PlaceableEntry>();
        [SerializeField] private float cellSize = 1f;

        private PlacementValidator _validator;

        public int LocalPlayerId => localPlayerId;

        private void Awake()
        {
            _validator = new PlacementValidator(
                new Vector2Int(-10, -5),
                new Vector2Int(10, 5),
                new[] { new Vector2Int(-7, 0) },
                new[] { new Vector2Int(7, 0) },
                null,
                1
            );
            GameRoundManager.Instance?.BindValidator(_validator);
        }

        public void RequestPlaceItem(int requesterPlayerId, string itemId, Vector2Int cell)
        {
            if (GameRoundManager.Instance == null || GameRoundManager.Instance.CurrentPhase != MatchPhase.Build)
            {
                Debug.LogWarning("[JumpToven][Multiplayer] Build 페이즈가 아닐 때는 배치할 수 없습니다.");
                return;
            }

            if (!isHostOrServer)
            {
                Debug.Log($"[JumpToven][Client -> Host] 배치 요청: Player={requesterPlayerId}, Item={itemId}, Cell={cell}");
                return;
            }

            HostExecutePlaceItem(requesterPlayerId, itemId, cell);
        }

        public void HostExecutePlaceItem(int ownerPlayerId, string itemId, Vector2Int cell)
        {
            if (!_validator.TryReserveCell(cell, out PlacementInvalidReason reason))
            {
                Debug.LogWarning($"[JumpToven][Host] 배치 거절: Cell={cell}, Reason={reason}");
                return;
            }

            PlaceableEntry entry = catalog.Find(x => x.itemId == itemId);
            if (entry.prefab == null)
            {
                _validator.ReleaseCell(cell);
                return;
            }

            Vector3 worldPos = new Vector3((cell.x + 0.5f) * cellSize, (cell.y + 0.5f) * cellSize, 0f);
            GameObject spawned = Instantiate(entry.prefab, worldPos, Quaternion.identity);
            GameRoundManager.Instance.RegisterPlacedObject(spawned, cell, ownerPlayerId, entry.isTrap);

            Debug.Log($"[JumpToven][Host -> All] 설치 완료: Owner={ownerPlayerId}, Item={itemId}, Cell={cell}");
        }
    }
}
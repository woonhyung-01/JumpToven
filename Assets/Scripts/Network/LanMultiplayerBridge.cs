using System.Collections.Generic;
using JumpToven.Placement;
using JumpToven.Gameplay;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace JumpToven.Network
{
    public sealed class LanMultiplayerBridge : NetworkBehaviour
    {
        [System.Serializable]
        public struct PlaceableEntry
        {
            public string itemId;
            public GameObject prefab;
            public bool isTrap;
        }

        [Header("LAN Connection")]
        [SerializeField] private string hostIpAddress = "127.0.0.1";
        [SerializeField] private ushort port = 7777;

        [Header("Catalog & Grid")]
        [SerializeField] private List<PlaceableEntry> catalog = new List<PlaceableEntry>();
        [SerializeField] private float cellSize = 1f;

        private PlacementValidator validator;

        private void Awake()
        {
            validator = new PlacementValidator(
                new Vector2Int(-10, -5),
                new Vector2Int(10, 5),
                new[] { new Vector2Int(-7, 0) },
                new[] { new Vector2Int(7, 0) },
                null,
                1
            );
            GameRoundManager.Instance?.BindValidator(validator);
        }

        public void ConfigureTransport(string ip, ushort targetPort)
        {
            hostIpAddress = string.IsNullOrWhiteSpace(ip) ? "127.0.0.1" : ip.Trim();
            port = targetPort;

            if (NetworkManager.Singleton != null &&
                NetworkManager.Singleton.NetworkConfig.NetworkTransport is UnityTransport transport)
            {
                transport.SetConnectionData(hostIpAddress, port);
            }
        }

        // 호스트(방장) 시작: 학원 LAN에서 다른 PC들이 접속할 기준이 됨
        public void StartLanHost(ushort targetPort = 7777)
        {
            if (NetworkManager.Singleton == null) return;

            ConfigureTransport("0.0.0.0", targetPort);
            bool started = NetworkManager.Singleton.StartHost();
            Debug.Log($"[JumpToven][LAN] 호스트 시작 결과={started}, Port={targetPort}");
        }

        // 클라이언트 접속: 학원 LAN 호스트의 IPv4 주소와 포트로 연결
        public void JoinLanHost(string targetHostIp, ushort targetPort = 7777)
        {
            if (NetworkManager.Singleton == null) return;

            ConfigureTransport(targetHostIp, targetPort);
            bool started = NetworkManager.Singleton.StartClient();
            Debug.Log($"[JumpToven][LAN] 클라이언트 접속 시도={started}, Target={hostIpAddress}:{port}");
        }

        public void RequestPlaceItem(string itemId, Vector2Int cell)
        {
            if (GameRoundManager.Instance == null || GameRoundManager.Instance.CurrentPhase != MatchPhase.Build)
            {
                Debug.LogWarning("[JumpToven][LAN] Build 페이즈가 아닐 때는 배치할 수 없습니다.");
                return;
            }

            int senderId = NetworkManager.Singleton != null ? (int)NetworkManager.Singleton.LocalClientId : 0;

            if (IsServer)
            {
                ExecuteAndBroadcastPlace(senderId, itemId, cell);
            }
            else
            {
                SubmitPlaceItemServerRpc(senderId, itemId, cell);
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void SubmitPlaceItemServerRpc(int requesterPlayerId, string itemId, Vector2Int cell)
        {
            if (!IsServer) return;
            ExecuteAndBroadcastPlace(requesterPlayerId, itemId, cell);
        }

        private void ExecuteAndBroadcastPlace(int ownerPlayerId, string itemId, Vector2Int cell)
        {
            if (!validator.TryReserveCell(cell, out PlacementInvalidReason reason))
            {
                Debug.LogWarning($"[JumpToven][Host] 배치 거절: Cell={cell}, Reason={reason}");
                return;
            }

            PlaceableEntry entry = catalog.Find(x => x.itemId == itemId);
            if (entry.prefab == null)
            {
                validator.ReleaseCell(cell);
                return;
            }

            SpawnPlacedObjectClientRpc(ownerPlayerId, itemId, cell, entry.isTrap);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void SpawnPlacedObjectClientRpc(int ownerPlayerId, string itemId, Vector2Int cell, bool isTrap)
        {
            PlaceableEntry entry = catalog.Find(x => x.itemId == itemId);
            if (entry.prefab == null) return;

            Vector3 worldPos = new Vector3((cell.x + 0.5f) * cellSize, (cell.y + 0.5f) * cellSize, 0f);
            GameObject spawned = Instantiate(entry.prefab, worldPos, Quaternion.identity);
            spawned.name = $"{entry.prefab.name}_{cell.x}_{cell.y}";

            GameRoundManager.Instance?.RegisterPlacedObject(spawned, cell, ownerPlayerId, isTrap);
        }
    }
}
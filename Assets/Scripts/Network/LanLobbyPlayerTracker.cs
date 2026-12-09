using System.Text;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace JumpToven.Network
{
    public sealed class LanLobbyPlayerTracker : MonoBehaviour
    {
        [Header("UI (Optional)")]
        [SerializeField] private Text playerCountText;
        [SerializeField] private Text playerListText;

        [Header("Room Settings")]
        [SerializeField] private int maxPlayers = 4;

        private bool isSubscribed;

        private void Update()
        {
            if (!isSubscribed && NetworkManager.Singleton != null)
            {
                NetworkManager.Singleton.OnClientConnectedCallback += OnClientChanged;
                NetworkManager.Singleton.OnClientDisconnectCallback += OnClientChanged;
                NetworkManager.Singleton.OnServerStarted += RefreshPlayerCountUI;
                isSubscribed = true;
                RefreshPlayerCountUI();
            }
        }

        private void OnDestroy()
        {
            if (isSubscribed && NetworkManager.Singleton != null)
            {
                NetworkManager.Singleton.OnClientConnectedCallback -= OnClientChanged;
                NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientChanged;
                NetworkManager.Singleton.OnServerStarted -= RefreshPlayerCountUI;
            }
        }

        private void OnClientChanged(ulong clientId)
        {
            RefreshPlayerCountUI();
        }

        public int GetCurrentPlayerCount()
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening)
            {
                return 0;
            }

            // 호스트(서버)에서는 ConnectedClientsIds.Count가 전체 접속자 수(호스트 포함)를 정확히 반환
            if (NetworkManager.Singleton.IsServer)
            {
                return NetworkManager.Singleton.ConnectedClientsIds.Count;
            }

            // 클라이언트에서는 최소 본인 연결 상태 표시
            return NetworkManager.Singleton.IsConnectedClient ? 1 : 0;
        }

        public void RefreshPlayerCountUI()
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening)
            {
                if (playerCountText != null) playerCountText.text = $"접속 인원: 0 / {maxPlayers}";
                if (playerListText != null) playerListText.text = "대기 중";
                return;
            }

            if (NetworkManager.Singleton.IsServer)
            {
                var ids = NetworkManager.Singleton.ConnectedClientsIds;
                int count = ids.Count;

                Debug.Log($"[JumpToven][Lobby] 현재 방 접속 인원: {count} / {maxPlayers}명");

                if (playerCountText != null)
                {
                    playerCountText.text = $"접속 인원: {count} / {maxPlayers}";
                }

                if (playerListText != null)
                {
                    StringBuilder sb = new StringBuilder();
                    for (int i = 0; i < ids.Count; i++)
                    {
                        string role = (ids[i] == NetworkManager.ServerClientId) ? "호스트" : "참가자";
                        sb.AppendLine($"Player {ids[i]} ({role})");
                    }
                    playerListText.text = sb.ToString();
                }
            }
            else
            {
                Debug.Log("[JumpToven][Lobby] 호스트 방에 연결됨 (클라이언트)");
                if (playerCountText != null) playerCountText.text = "방 연결 완료";
                if (playerListText != null) playerListText.text = $"내 Client ID: {NetworkManager.Singleton.LocalClientId}";
            }
        }
    }
}
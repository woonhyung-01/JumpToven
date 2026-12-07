using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace JumpToven.Network
{
    public sealed class RoomCodeLanConnector : MonoBehaviour
    {
        [SerializeField] private ushort basePort = 10000;
        [SerializeField] private ushort portSpan = 40000;

        public ushort RoomCodeToPort(int roomCode)
        {
            int safeRoom = Mathf.Abs(roomCode) % portSpan;
            return (ushort)(basePort + safeRoom);
        }

        public bool StartHostWithRoomCode(int roomCode)
        {
            if (NetworkManager.Singleton == null) return false;

            if (NetworkManager.Singleton.NetworkConfig.NetworkTransport is UnityTransport transport)
            {
                ushort port = RoomCodeToPort(roomCode);
                transport.SetConnectionData("0.0.0.0", port);
                bool ok = NetworkManager.Singleton.StartHost();
                Debug.Log($"[JumpToven][Room] 호스트 생성: 방번호={roomCode}, Port={port}, 결과={ok}");
                return ok;
            }

            return false;
        }

        public bool JoinHostWithRoomCode(string hostIp, int roomCode)
        {
            if (NetworkManager.Singleton == null) return false;

            if (NetworkManager.Singleton.NetworkConfig.NetworkTransport is UnityTransport transport)
            {
                string ip = string.IsNullOrWhiteSpace(hostIp) ? "127.0.0.1" : hostIp.Trim();
                ushort port = RoomCodeToPort(roomCode);
                transport.SetConnectionData(ip, port);
                bool ok = NetworkManager.Singleton.StartClient();
                Debug.Log($"[JumpToven][Room] 방 참가 시도: IP={ip}, 방번호={roomCode}, Port={port}, 결과={ok}");
                return ok;
            }

            return false;
        }
    }
}
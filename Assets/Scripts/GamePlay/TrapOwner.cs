using UnityEngine;

public sealed class TrapOwner : MonoBehaviour
{
    [SerializeField] private int ownerPlayerId = -1;
    [SerializeField] private bool isTrap = true;

    public int OwnerPlayerId => ownerPlayerId;
    public bool IsTrap => isTrap;

    public void Initialize(int playerId, bool trapFlag = true)
    {
        ownerPlayerId = playerId;
        isTrap = trapFlag;
    }
}
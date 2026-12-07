using JumpToven.Gameplay;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public sealed class HazardTrigger : MonoBehaviour
{
    [SerializeField] private bool instantEliminateInRound = true;

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerRoundAgent player = other.GetComponentInParent<PlayerRoundAgent>();
        if (player == null || player.IsEliminated || player.HasReachedGoal) return;

        TrapOwner trapOwner = GetComponentInParent<TrapOwner>();
        int attackerId = (trapOwner != null && trapOwner.IsTrap) ? trapOwner.OwnerPlayerId : -1;

        GameRoundManager.Instance?.NotifyPlayerEliminated(player, attackerId, instantEliminateInRound);
    }
}
using JumpToven.Gameplay;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public sealed class GoalTrigger : MonoBehaviour
{
    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerRoundAgent player = other.GetComponentInParent<PlayerRoundAgent>();
        if (player == null) return;

        GameRoundManager.Instance?.NotifyPlayerReachedGoal(player);
    }
}
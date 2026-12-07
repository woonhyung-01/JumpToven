using JumpToven.Player;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public sealed class PlayerRoundAgent : MonoBehaviour
{
    [SerializeField] private int playerId = 0;
    [SerializeField] private Transform spawnPoint;

    private Rigidbody2D _rb;
    private PlatformerMotor _motor;
    private Vector3 _defaultSpawnPos;

    public int PlayerId => playerId;
    public bool HasReachedGoal { get; private set; }
    public bool IsEliminated { get; private set; }
    public int Score { get; private set; }

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _motor = GetComponent<PlatformerMotor>();
        _defaultSpawnPos = spawnPoint != null ? spawnPoint.position : transform.position;
    }

    public void SetPlayerId(int id)
    {
        playerId = id;
    }

    public void SetSpawnPoint(Transform point)
    {
        spawnPoint = point;
        if (spawnPoint != null) _defaultSpawnPos = spawnPoint.position;
    }

    public void AddScore(int amount)
    {
        Score += amount;
        Debug.Log($"[Score] Player {playerId} 점수 +{amount} -> 총점: {Score}");
    }

    public void SetScore(int value)
    {
        Score = Mathf.Max(0, value);
        Debug.Log($"[JumpToven][Score] Player {playerId} 점수 복원 -> 총점: {Score}");
    }

    public void SetControlEnabled(bool canMove)
    {
        if (_motor != null)
        {
            _motor.enabled = canMove;
        }

        if (!canMove && _rb != null)
        {
            _rb.linearVelocity = Vector2.zero;
        }
    }

    public void ResetForNewRun(Vector3? overrideSpawn = null)
    {
        HasReachedGoal = false;
        IsEliminated = false;

        Vector3 targetPos = overrideSpawn ?? (spawnPoint != null ? spawnPoint.position : _defaultSpawnPos);
        transform.position = targetPos;

        if (_rb != null)
        {
            _rb.linearVelocity = Vector2.zero;
            _rb.angularVelocity = 0f;
        }

        gameObject.SetActive(true);
    }

    public void MarkGoalReached()
    {
        if (HasReachedGoal || IsEliminated) return;
        HasReachedGoal = true;
    }

    public void EliminateAndRespawn(Vector3? respawnPos = null)
    {
        if (IsEliminated || HasReachedGoal) return;
        IsEliminated = true;

        // 라운드 내 탈락 상태 유지가 필요하면 비활성화하거나 스폰 대기
        Vector3 targetPos = respawnPos ?? (spawnPoint != null ? spawnPoint.position : _defaultSpawnPos);
        transform.position = targetPos;
        if (_rb != null)
        {
            _rb.linearVelocity = Vector2.zero;
        }
        gameObject.SetActive(false);
    }
}
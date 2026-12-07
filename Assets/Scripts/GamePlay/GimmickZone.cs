using JumpToven.Player;
using UnityEngine;

namespace JumpToven.Gameplay
{
    public enum GimmickType
    {
        Hazard,
        BouncePad,
        WindPush
    }

    public sealed class GimmickZone : MonoBehaviour
    {
        [SerializeField] private GimmickType gimmickType = GimmickType.BouncePad;
        [SerializeField] private float bounceVelocityY = 13f;
        [SerializeField] private Vector2 windForce = new Vector2(18f, 0f);

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (gimmickType != GimmickType.BouncePad) return;

            Rigidbody2D rb = other.GetComponentInParent<Rigidbody2D>();
            if (rb == null) return;

            // 이미 점프패드 속도 이상으로 상승 중이면 중복 적용 방지
            if (rb.linearVelocity.y >= bounceVelocityY * 0.9f) return;

            rb.linearVelocity = new Vector2(rb.linearVelocity.x, bounceVelocityY);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (gimmickType != GimmickType.WindPush) return;

            Rigidbody2D rb = other.GetComponentInParent<Rigidbody2D>();
            if (rb == null) return;

            rb.AddForce(windForce, ForceMode2D.Force);
        }
    }
}
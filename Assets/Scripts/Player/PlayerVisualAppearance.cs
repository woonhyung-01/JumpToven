using UnityEngine;

namespace JumpToven.Gameplay
{
    public sealed class PlayerVisualAppearance : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer targetRenderer;
        [SerializeField] private Color[] slotColors = new Color[]
        {
            new Color(0.25f, 0.75f, 1.0f, 1f), // 0번: 하늘색
            new Color(1.0f, 0.45f, 0.45f, 1f), // 1번: 빨강
            new Color(0.45f, 0.95f, 0.55f, 1f), // 2번: 초록
            new Color(1.0f, 0.85f, 0.25f, 1f)  // 3번: 노랑
        };
        [SerializeField] private Sprite[] slotSprites;

        public void ApplyAppearance(int playerId)
        {
            if (targetRenderer == null)
            {
                targetRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (targetRenderer == null) return;

            int safeIndex = Mathf.Abs(playerId);

            if (slotSprites != null && slotSprites.Length > 0)
            {
                targetRenderer.sprite = slotSprites[safeIndex % slotSprites.Length];
            }

            if (slotColors != null && slotColors.Length > 0)
            {
                targetRenderer.color = slotColors[safeIndex % slotColors.Length];
            }
        }
    }
}
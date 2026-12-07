using System.Collections.Generic;
using JumpToven.Placement;
using UnityEngine;
using UnityEngine.EventSystems;

namespace JumpToven.Gameplay
{
    public class PlacementTestController : MonoBehaviour
    {
        [Header("Grid Settings")]
        [SerializeField] private float cellSize = 1f;
        [SerializeField] private Vector2Int gridMin = new Vector2Int(-10, -5);
        [SerializeField] private Vector2Int gridMax = new Vector2Int(10, 5);
        [SerializeField] private int protectedRadius = 1;

        [Header("Zones & Initial Occupied Cells")]
        [SerializeField] private List<Vector2Int> spawnCells = new List<Vector2Int> { new Vector2Int(-7, 0) };
        [SerializeField] private List<Vector2Int> goalCells = new List<Vector2Int> { new Vector2Int(7, 0) };
        [SerializeField] private List<Vector2Int> initialOccupiedCells = new List<Vector2Int>();

        [Header("Test Prefab & Input")]
        [SerializeField] private GameObject testBlockPrefab;
        [SerializeField] private KeyCode placeKey = KeyCode.Mouse0;
        [SerializeField] private KeyCode removeKey = KeyCode.Mouse1;

        private Camera mainCam;
        private PlacementValidator validator;
        private readonly Dictionary<Vector2Int, GameObject> spawnedBlocks = new Dictionary<Vector2Int, GameObject>();

        private Vector2Int hoveredCell;
        private bool hasHoveredCell;
        private PlacementValidationResult hoveredResult;

        private void Awake()
        {
            mainCam = Camera.main;
            RebuildValidator();
        }

        public void RebuildValidator()
        {
            validator = new PlacementValidator(
                gridMin,
                gridMax,
                spawnCells,
                goalCells,
                initialOccupiedCells,
                protectedRadius
            );
        }

        private void Update()
        {
            if (mainCam == null)
            {
                mainCam = Camera.main;
                if (mainCam == null) return;
            }

            if (validator == null)
            {
                RebuildValidator();
            }

            // 1. Build 페이즈가 아니면 배치 차단
            if (GameRoundManager.Instance == null || GameRoundManager.Instance.CurrentPhase != MatchPhase.Build)
            {
                hasHoveredCell = false;
                return;
            }

            // 2. UI(버튼, 메뉴 패널 등) 위를 클릭 중이면 월드 배치 차단
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                hasHoveredCell = false;
                return;
            }

            Vector3 worldPos = mainCam.ScreenToWorldPoint(Input.mousePosition);
            worldPos.z = 0f;

            hoveredCell = WorldToCell(worldPos);
            hasHoveredCell = true;
            hoveredResult = validator.Validate(hoveredCell);

            if (Input.GetKeyDown(placeKey))
            {
                TryPlaceAt(hoveredCell);
            }
            else if (Input.GetKeyDown(removeKey))
            {
                TryRemoveAt(hoveredCell);
            }
        }

        public Vector2Int WorldToCell(Vector3 worldPos)
        {
            int x = Mathf.FloorToInt(worldPos.x / cellSize);
            int y = Mathf.FloorToInt(worldPos.y / cellSize);
            return new Vector2Int(x, y);
        }

        public Vector3 CellToWorldCenter(Vector2Int cell)
        {
            return new Vector3(
                (cell.x + 0.5f) * cellSize,
                (cell.y + 0.5f) * cellSize,
                0f
            );
        }

        private void TryPlaceAt(Vector2Int cell)
        {
            Vector3 center = CellToWorldCenter(cell);

            if (!validator.TryReserveCell(cell, out PlacementInvalidReason reason))
            {
                Debug.LogWarning($"[PlacementTest] 배치 불가 -> Cell: {cell}, Reason: {reason}");
                return;
            }

            Debug.Log($"[PlacementTest] 배치 성공 -> Cell: {cell}, World: {center}");

            if (testBlockPrefab != null && !spawnedBlocks.ContainsKey(cell))
            {
                GameObject obj = Instantiate(testBlockPrefab, center, Quaternion.identity);
                // Catalog의 Item Id("Square" 등)와 매칭되도록 프리팹 이름을 앞에 유지
                obj.name = $"{testBlockPrefab.name}_{cell.x}_{cell.y}";
                spawnedBlocks[cell] = obj;

                // GameRoundManager에 등록해야 SaveLoadManager가 설치물 목록을 저장할 수 있음
                GameRoundManager.Instance?.RegisterPlacedObject(obj, cell, ownerPlayerId: 0, isTrap: false);
            }
        }

        private void TryRemoveAt(Vector2Int cell)
        {
            bool released = validator.ReleaseCell(cell);
            if (spawnedBlocks.TryGetValue(cell, out GameObject obj))
            {
                if (obj != null) Destroy(obj);
                spawnedBlocks.Remove(cell);
            }

            GameRoundManager.Instance?.TryRemovePlacedObjectAtCell(cell);
            Debug.Log($"[PlacementTest] 셀 해제 -> Cell: {cell}, Released: {released}");
        }

        private void OnDrawGizmos()
        {
            // 그리드 외곽 및 셀 선 표시
            Gizmos.color = new Color(1f, 1f, 1f, 0.16f);
            for (int x = gridMin.x; x <= gridMax.x + 1; x++)
            {
                Gizmos.DrawLine(
                    new Vector3(x * cellSize, gridMin.y * cellSize, 0f),
                    new Vector3(x * cellSize, (gridMax.y + 1) * cellSize, 0f)
                );
            }
            for (int y = gridMin.y; y <= gridMax.y + 1; y++)
            {
                Gizmos.DrawLine(
                    new Vector3(gridMin.x * cellSize, y * cellSize, 0f),
                    new Vector3((gridMax.x + 1) * cellSize, y * cellSize, 0f)
                );
            }

            // 스폰/골인 보호 구역 표시
            DrawZoneGizmos(spawnCells, new Color(0.2f, 0.6f, 1f, 0.25f));
            DrawZoneGizmos(goalCells, new Color(1f, 0.85f, 0.15f, 0.25f));

            // 현재 마우스 셀 상태: 가능(초록) / 불가(빨강)
            if (hasHoveredCell)
            {
                bool valid = Application.isPlaying && validator != null
                    ? hoveredResult.IsValid
                    : IsInsideEditorGrid(hoveredCell);

                Gizmos.color = valid
                    ? new Color(0.2f, 0.9f, 0.4f, 0.45f)
                    : new Color(0.95f, 0.25f, 0.25f, 0.5f);

                Gizmos.DrawCube(CellToWorldCenter(hoveredCell), Vector3.one * (cellSize * 0.9f));
            }
        }

        private void DrawZoneGizmos(List<Vector2Int> centers, Color color)
        {
            if (centers == null) return;
            Gizmos.color = color;
            int r = Mathf.Max(0, protectedRadius);

            foreach (Vector2Int c in centers)
            {
                for (int dx = -r; dx <= r; dx++)
                {
                    for (int dy = -r; dy <= r; dy++)
                    {
                        Vector2Int cell = new Vector2Int(c.x + dx, c.y + dy);
                        Gizmos.DrawCube(CellToWorldCenter(cell), Vector3.one * (cellSize * 0.85f));
                    }
                }
            }
        }

        private bool IsInsideEditorGrid(Vector2Int cell)
        {
            return cell.x >= gridMin.x && cell.x <= gridMax.x &&
                   cell.y >= gridMin.y && cell.y <= gridMax.y;
        }
    }
}
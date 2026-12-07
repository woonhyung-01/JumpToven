using System.Collections.Generic;
using UnityEngine;

namespace JumpToven.Placement
{
    public enum PlacementInvalidReason
    {
        None = 0,
        OutOfBounds,
        OccupiedByObstacle,
        OverlapsSpawnZone,
        OverlapsGoalZone
    }

    public readonly struct PlacementValidationResult
    {
        public bool IsValid { get; }
        public PlacementInvalidReason Reason { get; }

        private PlacementValidationResult(bool isValid, PlacementInvalidReason reason)
        {
            IsValid = isValid;
            Reason = reason;
        }

        public static PlacementValidationResult Valid() =>
            new PlacementValidationResult(true, PlacementInvalidReason.None);

        public static PlacementValidationResult Invalid(PlacementInvalidReason reason) =>
            new PlacementValidationResult(false, reason);
    }

    public interface IPlacementValidator
    {
        PlacementValidationResult Validate(Vector2Int cell);
    }

    /// <summary>
    /// 그리드 셀 기준 배치 가능 여부를 판정합니다.
    /// 호스트 검증과 클라이언트 고스트 미리보기에서 동일한 규칙을 공유할 수 있습니다.
    /// </summary>
    public sealed class PlacementValidator : IPlacementValidator
    {
        private readonly Vector2Int minCell;
        private readonly Vector2Int maxCell;
        private readonly int protectedRadius;
        private readonly HashSet<Vector2Int> spawnCells;
        private readonly HashSet<Vector2Int> goalCells;
        private readonly HashSet<Vector2Int> occupiedCells;

        public PlacementValidator(
            Vector2Int minCell,
            Vector2Int maxCell,
            IEnumerable<Vector2Int> spawnCells,
            IEnumerable<Vector2Int> goalCells,
            IEnumerable<Vector2Int> occupiedCells = null,
            int protectedRadius = 1)
        {
            this.minCell = minCell;
            this.maxCell = maxCell;
            this.protectedRadius = Mathf.Max(0, protectedRadius);
            this.spawnCells = spawnCells != null ? new HashSet<Vector2Int>(spawnCells) : new HashSet<Vector2Int>();
            this.goalCells = goalCells != null ? new HashSet<Vector2Int>(goalCells) : new HashSet<Vector2Int>();
            this.occupiedCells = occupiedCells != null ? new HashSet<Vector2Int>(occupiedCells) : new HashSet<Vector2Int>();
        }

        public PlacementValidationResult Validate(Vector2Int cell)
        {
            if (cell.x < minCell.x || cell.x > maxCell.x ||
                cell.y < minCell.y || cell.y > maxCell.y)
            {
                return PlacementValidationResult.Invalid(PlacementInvalidReason.OutOfBounds);
            }

            if (IsWithinProtectedZone(cell, spawnCells))
            {
                return PlacementValidationResult.Invalid(PlacementInvalidReason.OverlapsSpawnZone);
            }

            if (IsWithinProtectedZone(cell, goalCells))
            {
                return PlacementValidationResult.Invalid(PlacementInvalidReason.OverlapsGoalZone);
            }

            if (occupiedCells.Contains(cell))
            {
                return PlacementValidationResult.Invalid(PlacementInvalidReason.OccupiedByObstacle);
            }

            return PlacementValidationResult.Valid();
        }

        public bool TryReserveCell(Vector2Int cell, out PlacementInvalidReason reason)
        {
            PlacementValidationResult result = Validate(cell);
            if (!result.IsValid)
            {
                reason = result.Reason;
                return false;
            }

            occupiedCells.Add(cell);
            reason = PlacementInvalidReason.None;
            return true;
        }

        public bool ReleaseCell(Vector2Int cell)
        {
            return occupiedCells.Remove(cell);
        }

        private bool IsWithinProtectedZone(Vector2Int targetCell, HashSet<Vector2Int> protectedCenters)
        {
            foreach (Vector2Int center in protectedCenters)
            {
                int dx = Mathf.Abs(targetCell.x - center.x);
                int dy = Mathf.Abs(targetCell.y - center.y);
                if (dx <= protectedRadius && dy <= protectedRadius)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
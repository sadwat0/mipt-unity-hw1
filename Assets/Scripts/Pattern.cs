using UnityEngine;

[CreateAssetMenu(menuName = "Game of Life/Pattern")]
public class Pattern: ScriptableObject {
    public Vector2Int[] cells;

    public Vector2Int GetCenter() {
        if (cells == null || cells.Length == 0)
            return Vector2Int.zero;

        Vector2Int min = cells[0];
        Vector2Int max = cells[0];

        foreach(var cell in cells) {
            min.x = Mathf.Min(min.x, cell.x);
            min.y = Mathf.Min(min.y, cell.y);
            max.x = Mathf.Max(max.x, cell.x);
            max.y = Mathf.Max(max.y, cell.y);
        }

        return (min + max) / 2;
    }
}
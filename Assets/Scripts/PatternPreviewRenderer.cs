using UnityEngine;
using UnityEngine.Tilemaps;

public class PatternPreviewRenderer {
    private static Mesh quadMesh;
    private static Material previewMaterial;

    private static void Initialize() {
        if (quadMesh != null) return;
        
        quadMesh = new Mesh();
        quadMesh.vertices = new[] {
            new Vector3(0, 0, 0), new Vector3(1, 0, 0),
            new Vector3(1, 1, 0), new Vector3(0, 1, 0)
        };
        quadMesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        quadMesh.uv = new[] {
            new Vector2(0, 0), new Vector2(1, 0),
            new Vector2(1, 1), new Vector2(0, 1)
        };

        previewMaterial = new Material(Shader.Find("Sprites/Default"));
    }

    public static void DrawPatternPreview(Pattern pattern, Vector2 worldPosition, Color color, float cellSize = 1f, bool isTransparent = false) {
        if (pattern?.cells == null || pattern.cells.Length == 0) return;
        Initialize();

        Vector2Int center = pattern.GetCenter();
        Color drawColor = color;
        if (isTransparent) drawColor.a = 0.5f;
        previewMaterial.SetColor("_Color", drawColor);

        foreach (var offset in pattern.cells) {
            Vector2Int cellPos = offset - center;
            var matrix = Matrix4x4.TRS(
                new Vector3(worldPosition.x + cellPos.x * cellSize, worldPosition.y + cellPos.y * cellSize, 0),
                Quaternion.identity,
                Vector3.one * cellSize
            );
            Graphics.DrawMesh(quadMesh, matrix, previewMaterial, 0);
        }
    }

    public static Texture2D RenderPatternToTexture(Pattern pattern, int textureSize = 64, Color? cellColor = null) {
        if (pattern?.cells == null || pattern.cells.Length == 0) return null;

        Color col = cellColor ?? Color.white;
        Vector2Int min = pattern.cells[0], max = pattern.cells[0];

        foreach (var cell in pattern.cells) {
            min = new Vector2Int(Mathf.Min(min.x, cell.x), Mathf.Min(min.y, cell.y));
            max = new Vector2Int(Mathf.Max(max.x, cell.x), Mathf.Max(max.y, cell.y));
        }

        int patternWidth = max.x - min.x + 1;
        int patternHeight = max.y - min.y + 1;
        Texture2D texture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[textureSize * textureSize];

        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.clear;
        texture.SetPixels(pixels);

        float cellPixelWidth = textureSize / (float)patternWidth;
        float cellPixelHeight = textureSize / (float)patternHeight;

        foreach (var cell in pattern.cells) {
            Vector2Int relativePos = cell - min;
            int startX = Mathf.RoundToInt(relativePos.x * cellPixelWidth);
            int startY = Mathf.RoundToInt(relativePos.y * cellPixelHeight);
            int endX = Mathf.RoundToInt((relativePos.x + 1) * cellPixelWidth);
            int endY = Mathf.RoundToInt((relativePos.y + 1) * cellPixelHeight);

            for (int x = startX; x < endX; x++)
                for (int y = startY; y < endY; y++)
                    if (x >= 0 && x < textureSize && y >= 0 && y < textureSize)
                        pixels[y * textureSize + x] = col;
        }

        texture.SetPixels(pixels);
        texture.Apply();
        return texture;
    }
}
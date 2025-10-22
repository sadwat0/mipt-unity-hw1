using UnityEngine;

public class PatternPreviewOverlay: MonoBehaviour {
    [SerializeField] private GameBoard gameBoard;
    [SerializeField] private Color player1PreviewColor = new Color(0.2f, 0.8f, 1f, 1f);
    [SerializeField] private Color player2PreviewColor = new Color(1f, 0.2f, 0.2f, 1f);

    private Camera mainCamera;

    private void Start() {
        if (gameBoard == null)
            gameBoard = Object.FindFirstObjectByType<GameBoard>();
        mainCamera = Camera.main;
    }

    private void LateUpdate() {
        RenderPreview();
    }

    private void RenderPreview() {
        if (!gameBoard.IsInPatternMode())
            return;

        Pattern selectedPattern = gameBoard.GetSelectedPattern();
        if (selectedPattern == null)
            return;

        Vector3 mouseWorldPos = mainCamera.ScreenToWorldPoint(Input.mousePosition);
        Vector2 worldPos = new Vector2(mouseWorldPos.x, mouseWorldPos.y);

        if (UIHelper.IsPointerOverUI())
            return;

        Color previewColor = gameBoard.IsPlayer1Active() ? player1PreviewColor : player2PreviewColor;

        PatternPreviewRenderer.DrawPatternPreview(
            selectedPattern,
            worldPos,
            previewColor,
            cellSize: 1f,
            isTransparent: true
        );
    }
}
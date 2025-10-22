using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class GameBoard: MonoBehaviour {
    [Header("Tilemaps")]
    [SerializeField] private Tilemap currentState;
    [SerializeField] private Tilemap nextState;

    [Header("Tiles")]
    [SerializeField] private TileBase player1Tile;
    [SerializeField] private TileBase player2Tile;

    [Header("Settings")]
    [SerializeField] private Pattern initialPattern;
    [SerializeField] private float updateInterval = 0.25f;

    private HashSet<Vector2Int>aliveCells = new HashSet<Vector2Int>();
    private bool isPaused = true;
    private int currentStep = 0;
    private Grid grid;
    private Camera mainCamera;

    private enum PlayerType {
        Player1,
        Player2,
        Neutral
    }
    private PlayerType currentPlayer = PlayerType.Player1;
    private Dictionary<Vector2Int, PlayerType>cellOwners = new Dictionary<Vector2Int, PlayerType>();

    private float[] speedMultipliers = {
        0.1f,
        0.25f,
        0.5f,
        0.75f,
        1f,
        1.25f,
        1.5f,
        2f,
        3f,
        5f,
        10f,
        25f,
        100f
    };
    private int currentSpeedIndex = 4; // default speed

    private const int MAX_STEPS = 250;
    private bool isGameOver = false;
    private int player1FinalCount = 0;
    private int player2FinalCount = 0;
    private string winner = "";
    private bool isSinglePlayerMode = false;

    private void Awake() {
        grid = GetComponent<Grid>();
        mainCamera = Camera.main;
    }

    private void Start() {
        if (initialPattern != null) {
            LoadPattern(initialPattern);
        }
    }

    private void Update() {
        HandleUserInput();
    }

    public void TogglePause() {
        if (isPaused && !isSinglePlayerMode && (currentStep == 0)) {
            int player1Count = GetPlayer1CellCount();
            int player2Count = GetPlayer2CellCount();

            if (player1Count != player2Count) {
                return;
            }
        }

        isPaused = !isPaused;
        if (!isPaused) {
            StartCoroutine(Simulate());
        } else {
            StopAllCoroutines();
        }
    }

    public bool GetIsPaused() {
        return isPaused;
    }

    public int GetCurrentStep() {
        return currentStep;
    }

    public bool IsPlayer1Active() {
        return currentPlayer == PlayerType.Player1;
    }

    public bool IsPlayer2Active() {
        return currentPlayer == PlayerType.Player2;
    }

    public void TogglePlayer() {
        currentPlayer = (currentPlayer == PlayerType.Player1) ? PlayerType.Player2 : PlayerType.Player1;
    }

    public float GetCurrentSpeedMultiplier() {
        return speedMultipliers[currentSpeedIndex];
    }

    public void IncreaseSpeed() {
        if (currentSpeedIndex<speedMultipliers.Length - 1) {
            currentSpeedIndex++;
            Debug.Log("Speed increased to x" + GetCurrentSpeedMultiplier().ToString("F2"));
        }
    }

    public void DecreaseSpeed() {
        if (currentSpeedIndex>0) {
            currentSpeedIndex--;
            Debug.Log("Speed decreased to x" + GetCurrentSpeedMultiplier().ToString("F2"));
        }
    }

    public int GetPlayer1CellCount() => CountCellsByOwner(PlayerType.Player1);
    public int GetPlayer2CellCount() => CountCellsByOwner(PlayerType.Player2);

    private int CountCellsByOwner(PlayerType player) {
        int count = 0;
        foreach(var owner in cellOwners.Values) {
            if (owner == player)
                count++;
        }
        return count;
    }

    // ===== GAME OVER LOGIC =====
    public bool IsGameOver() {
        return isGameOver;
    }

    public string GetWinner() {
        return winner;
    }

    public int GetPlayer1FinalCount() {
        return player1FinalCount;
    }

    public int GetPlayer2FinalCount() {
        return player2FinalCount;
    }

    public void RestartGame() {
        Clear();
        currentStep = 0;
        isGameOver = false;
        winner = "";
        player1FinalCount = 0;
        player2FinalCount = 0;
        isPaused = true;

        if (initialPattern != null) {
            LoadPattern(initialPattern);
        }

        StopAllCoroutines();
        Debug.Log("Game restarted!");
    }

    private void HandleUserInput() {
        if (Input.GetKeyDown(KeyCode.P)) {
            isSinglePlayerMode = !isSinglePlayerMode;
            if (isSinglePlayerMode) {
                currentPlayer = PlayerType.Player1;
            }
            Debug.Log("Mode changed to: " + (isSinglePlayerMode ? "Single Player" : "Multi Player"));
        }

        if (Input.GetKeyDown(KeyCode.X)) {
            ResetGame();
            return;
        }

        if (isPaused && Input.GetMouseButtonDown(0)) {
            if (UIHelper.IsPointerOverUI()) {
                return;
            }

            Vector3 mouseWorldPos = mainCamera.ScreenToWorldPoint(Input.mousePosition);
            Vector3Int cellPos = grid.WorldToCell(mouseWorldPos);
            Vector2Int cell = (Vector2Int) cellPos;

            if (isInPatternMode && selectedPattern != null) {
                Pattern patternToPlace = GetSelectedPattern();
                PlacePatternAtPosition(patternToPlace, new Vector2(mouseWorldPos.x, mouseWorldPos.y));
                return;
            }

            if (aliveCells.Contains(cell)) {
                aliveCells.Remove(cell);
                cellOwners.Remove(cell);
                currentState.SetTile(cellPos, null);
            } else {
                aliveCells.Add(cell);
                cellOwners[cell] = currentPlayer;
                TileBase tileToUse = (currentPlayer == PlayerType.Player1) ? player1Tile : player2Tile;
                currentState.SetTile(cellPos, tileToUse);
            }
        }

        if (Input.GetKeyDown(KeyCode.Space)) {
            TogglePause();
        }

        if (isPaused && !isSinglePlayerMode && Input.GetKeyDown(KeyCode.K)) {
            TogglePlayer();
        }

        if (isInPatternMode && Input.GetKeyDown(KeyCode.R)) {
            RotateSelectedPattern();
        }

        if (Input.GetKeyDown(KeyCode.RightArrow)) {
            IncreaseSpeed();
        }

        if (Input.GetKeyDown(KeyCode.LeftArrow)) {
            DecreaseSpeed();
        }

        if (isPaused && Input.GetKeyDown(KeyCode.O)) {
            FillRandomSquare();
        }
    }

    private void ReturnToMenu() {
        Debug.Log("Returning to menu...");
        Clear();
        isPaused = true;
        isGameOver = false;
        currentStep = 0;
        StopAllCoroutines();

        UnityEngine.SceneManagement.SceneManager.LoadScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }

    private void LoadPattern(Pattern pattern) {
        Clear();
        Vector2Int center = pattern.GetCenter();
        foreach(var offset in pattern.cells) {
            Vector2Int pos = offset - center;
            aliveCells.Add(pos);
            cellOwners[pos] = PlayerType.Player1;
            currentState.SetTile((Vector3Int) pos, player1Tile);
        }
    }

    public void PlacePatternAtPosition(Pattern pattern, Vector2 worldPosition) {
        if (pattern == null || isPaused == false)
            return;

        Vector3Int gridPos = grid.WorldToCell(new Vector3(worldPosition.x, worldPosition.y, 0));
        Vector2Int centerPos = (Vector2Int) gridPos;
        Vector2Int center = pattern.GetCenter();

        foreach(var offset in pattern.cells) {
            Vector2Int pos = centerPos + (offset - center);

            if (!aliveCells.Contains(pos)) {
                aliveCells.Add(pos);
                cellOwners[pos] = currentPlayer;
                TileBase tileToUse = (currentPlayer == PlayerType.Player1) ? player1Tile : player2Tile;
                currentState.SetTile((Vector3Int) pos, tileToUse);
            }
        }
    }

    private void Clear() {
        aliveCells.Clear();
        cellOwners.Clear();
        currentState.ClearAllTiles();
        nextState.ClearAllTiles();
    }

    private IEnumerator Simulate() {
        while (!isPaused) {
            float actualInterval = updateInterval / GetCurrentSpeedMultiplier();
            yield return new WaitForSeconds(actualInterval);

            UpdateState();
        }
    }

    private void UpdateState() {
        HashSet<Vector2Int> nextAliveCells = new HashSet<Vector2Int>();
        Dictionary<Vector2Int, PlayerType> nextCellOwners = new Dictionary<Vector2Int, PlayerType>();

        HashSet<Vector2Int> cellsToCheck = new HashSet<Vector2Int>();
        foreach(var cell in aliveCells) {
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                    cellsToCheck.Add(cell + new Vector2Int(x, y));
        }

        foreach(var cell in cellsToCheck) {
            int neighbors = CountNeighbors(cell);
            bool isAlive = aliveCells.Contains(cell);

            if (isAlive && (neighbors == 2 || neighbors == 3)) {
                nextAliveCells.Add(cell);
                
                PlayerType cellOwner = cellOwners[cell];
                CountNeighborsByPlayer(cell, out int player1Count, out int player2Count);
                
                if (cellOwner == PlayerType.Player1 && player2Count >= 2) {
                    nextCellOwners[cell] = PlayerType.Player2;
                } else if (cellOwner == PlayerType.Player2 && player1Count >= 2) {
                    nextCellOwners[cell] = PlayerType.Player1;
                } else {
                    nextCellOwners[cell] = cellOwner;
                }
            } else if (!isAlive && neighbors == 3) {
                PlayerType newOwner = DetermineNewCellOwner(cell);
                if (newOwner != PlayerType.Neutral) {
                    nextAliveCells.Add(cell);
                    nextCellOwners[cell] = newOwner;
                }
            }
        }

        aliveCells = nextAliveCells;
        cellOwners = nextCellOwners;

        currentState.ClearAllTiles();
        foreach(var cell in aliveCells) {
            TileBase tileToUse = cellOwners[cell] switch {
                PlayerType.Player1 => player1Tile,
                PlayerType.Player2 => player2Tile,
                _ => player1Tile
            };
            currentState.SetTile((Vector3Int) cell, tileToUse);
        }

        currentStep++;
        CheckGameOverConditions();
    }

    private void CheckGameOverConditions() {
        if (isSinglePlayerMode) {
            return;
        }

        int player1Count = GetPlayer1CellCount();
        int player2Count = GetPlayer2CellCount();

        if (player1Count == 0 || player2Count == 0 || currentStep >= MAX_STEPS) {
            EndGame(player1Count, player2Count);
            return;
        }
    }

    private void EndGame(int player1Count, int player2Count) {
        isGameOver = true;
        player1FinalCount = player1Count;
        player2FinalCount = player2Count;
        isPaused = true;
        StopAllCoroutines();

        if (player1Count>player2Count) {
            winner = "Player1";
        } else if (player2Count>player1Count) {
            winner = "Player2";
        } else {
            winner = "Draw";
        }

        Debug.Log("GAME OVER! Winner: " + winner);
    }

    private int CountNeighbors(Vector2Int cell) {
        int count = 0;
        for (int x = -1; x <= 1; x++) {
            for (int y = -1; y <= 1; y++) {
                if (x == 0 && y == 0) continue;

                Vector2Int neighbor = cell + new Vector2Int(x, y);
                if (aliveCells.Contains(neighbor)) {
                    count++;
                }
            }
        }
        return count;
    }

    private void CountNeighborsByPlayer(Vector2Int cell, out int player1Count, out int player2Count) {
        player1Count = 0;
        player2Count = 0;

        for (int x = -1; x <= 1; x++) {
            for (int y = -1; y <= 1; y++) {
                if (x == 0 && y == 0) continue;

                Vector2Int neighbor = cell + new Vector2Int(x, y);
                if (aliveCells.Contains(neighbor)) {
                    if (cellOwners.TryGetValue(neighbor, out PlayerType owner)) {
                        if (owner == PlayerType.Player1)
                            player1Count++;
                        else if (owner == PlayerType.Player2)
                            player2Count++;
                    }
                }
            }
        }
    }

    private PlayerType DetermineNewCellOwner(Vector2Int cell) {
        CountNeighborsByPlayer(cell, out int player1Count, out int player2Count);

        if (player1Count>player2Count) {
            return PlayerType.Player1;
        } else if (player2Count>player1Count) {
            return PlayerType.Player2;
        } else {
            return PlayerType.Neutral;
        }
    }

    // ===== PATTERN PREVIEW SUPPORT =====
    private Pattern selectedPattern = null;
    private Vector2Int[] currentPatternCells = null;
    private bool isInPatternMode = false;
    private int patternRotation = 0;

    public void SelectPattern(Pattern pattern) {
        selectedPattern = pattern;
        isInPatternMode = (pattern != null);
        patternRotation = 0;

        // Копируем клетки паттерна
        if (pattern != null) {
            currentPatternCells = new Vector2Int[pattern.cells.Length];
            System.Array.Copy(pattern.cells, currentPatternCells, pattern.cells.Length);
        } else {
            currentPatternCells = null;
        }
    }

    public Pattern GetSelectedPattern() {
        if (selectedPattern == null || currentPatternCells == null) {
            return null;
        }

        Pattern rotatedPattern = ScriptableObject.CreateInstance<Pattern>();
        rotatedPattern.cells = new Vector2Int[currentPatternCells.Length];
        System.Array.Copy(currentPatternCells, rotatedPattern.cells, currentPatternCells.Length);
        return rotatedPattern;
    }

    public bool IsInPatternMode() {
        return isInPatternMode;
    }

    public void CancelPatternMode() {
        selectedPattern = null;
        currentPatternCells = null;
        isInPatternMode = false;
        patternRotation = 0;
    }

    public Grid GetGrid() {
        return grid;
    }

    public Camera GetMainCamera() {
        return mainCamera;
    }

    public HashSet<Vector2Int>GetAliveCells() {
        return aliveCells;
    }

    private void RotateSelectedPattern() {
        if (selectedPattern != null && currentPatternCells != null) {
            currentPatternCells = RotateCells(currentPatternCells);
            patternRotation = (patternRotation + 1) % 4;
        }
    }

    private Vector2Int[] RotateCells(Vector2Int[] cells) {
        if (cells == null || cells.Length == 0)
            return cells;

        Vector2Int min = GetBoundsMin(cells);
        int width = GetBoundsMax(cells).x - min.x;

        Vector2Int[] rotated = new Vector2Int[cells.Length];
        for (int i = 0; i<cells.Length; i++) {
            int relX = cells[i].x - min.x;
            int relY = cells[i].y - min.y;
            rotated[i] = new Vector2Int(relY, width - relX);
        }

        return rotated;
    }

    private Vector2Int GetBoundsMin(Vector2Int[] cells) {
        Vector2Int min = cells[0];
        for (int i = 1; i<cells.Length; i++) {
            min.x = Mathf.Min(min.x, cells[i].x);
            min.y = Mathf.Min(min.y, cells[i].y);
        }
        return min;
    }

    private Vector2Int GetBoundsMax(Vector2Int[] cells) {
        Vector2Int max = cells[0];
        for (int i = 1; i<cells.Length; i++) {
            max.x = Mathf.Max(max.x, cells[i].x);
            max.y = Mathf.Max(max.y, cells[i].y);
        }
        return max;
    }

    public bool IsSinglePlayerMode() {
        return isSinglePlayerMode;
    }

    private void ResetGame() {
        Debug.Log("Game reset to initial state");
        Clear();
        currentStep = 0;
        isGameOver = false;
        winner = "";
        player1FinalCount = 0;
        player2FinalCount = 0;
        isPaused = true;
        currentPlayer = PlayerType.Player1;
        isSinglePlayerMode = false;

        if (initialPattern != null) {
            LoadPattern(initialPattern);
        }

        StopAllCoroutines();
    }

    private void FillRandomSquare() {
        if (currentStep != 0) {
            Debug.Log("Can only fill random square at step 0!");
            return;
        }

        if (isPaused == false) {
            Debug.Log("Cannot fill random square while simulation is running.");
            return;
        }

        Clear();

        int rangeMin = -10;
        int rangeMax = 10;

        List<Vector2Int>cellPositions = new List<Vector2Int>();
        for (int x = rangeMin; x <= rangeMax; x++) {
            for (int y = rangeMin; y <= rangeMax; y++) {
                cellPositions.Add(new Vector2Int(x, y));
            }
        }

        int totalCells = cellPositions.Count;
        int cellsToFill = totalCells / 3;

        if (isSinglePlayerMode) {
            for (int i = 0; i<cellsToFill && i<cellPositions.Count; i++) {
                int randomIndex = Random.Range(i, cellPositions.Count);
                Vector2Int temp = cellPositions[i];
                cellPositions[i] = cellPositions[randomIndex];
                cellPositions[randomIndex] = temp;

                Vector2Int newCell = cellPositions[i];
                aliveCells.Add(newCell);
                cellOwners[newCell] = PlayerType.Player1;
                currentState.SetTile((Vector3Int) newCell, player1Tile);
            }
        } else {
            for (int i = cellPositions.Count - 1; i>0; i--) {
                int randomIndex = Random.Range(0, i + 1);
                Vector2Int temp = cellPositions[i];
                cellPositions[i] = cellPositions[randomIndex];
                cellPositions[randomIndex] = temp;
            }

            int player1Count = 0;
            int player2Count = 0;
            int targetsPerPlayer = cellsToFill / 2;

            foreach(var newCell in cellPositions) {
                if (player1Count<targetsPerPlayer) {
                    aliveCells.Add(newCell);
                    cellOwners[newCell] = PlayerType.Player1;
                    currentState.SetTile((Vector3Int) newCell, player1Tile);
                    player1Count++;
                } else if (player2Count<targetsPerPlayer) {
                    aliveCells.Add(newCell);
                    cellOwners[newCell] = PlayerType.Player2;
                    currentState.SetTile((Vector3Int) newCell, player2Tile);
                    player2Count++;
                } else {
                    break;
                }
            }
        }
    }
}
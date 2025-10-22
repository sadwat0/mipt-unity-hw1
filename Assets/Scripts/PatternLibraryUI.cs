using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Linq;

public class PatternLibraryUI : MonoBehaviour {
    [SerializeField] private GameBoard gameBoard;
    [SerializeField] private Transform patternButtonContainer;
    [SerializeField] private Pattern[] availablePatterns;

    [Header("UI Settings")]
    [SerializeField] private float patternButtonSize = 80f;
    [SerializeField] private float patternPreviewSize = 64f;
    [SerializeField] private Color selectedButtonColor = new Color(0.2f, 0.8f, 1f, 1f);
    [SerializeField] private Color normalButtonColor = new Color(0.3f, 0.3f, 0.3f, 1f);
    [SerializeField] private Color hoverButtonColor = new Color(0.5f, 0.5f, 0.5f, 1f);
    [SerializeField] private Color player2ButtonColor = new Color(1f, 0.2f, 0.2f, 1f);

    private Button selectedButton;
    private System.Collections.Generic.Dictionary<Button, Pattern> buttonToPattern = new System.Collections.Generic.Dictionary<Button, Pattern>();

    private void Start() {
        if (gameBoard == null) gameBoard = Object.FindFirstObjectByType<GameBoard>();
        CreatePatternButtons();
    }

    private void CreatePatternButtons() {
        if (availablePatterns == null || availablePatterns.Length == 0) {
            Debug.LogWarning("No available patterns!");
            return;
        }

        foreach (var pattern in availablePatterns) {
            if (pattern == null) continue;

            GameObject buttonObj = new GameObject(pattern.name);
            var buttonRect = buttonObj.AddComponent<RectTransform>();
            var buttonImage = buttonObj.AddComponent<Image>();
            var button = buttonObj.AddComponent<Button>();

            buttonRect.SetParent(patternButtonContainer);
            buttonRect.sizeDelta = new Vector2(patternButtonSize, patternButtonSize);
            buttonImage.raycastTarget = true;
            buttonImage.color = normalButtonColor;

            GameObject previewObj = new GameObject("Preview");
            var previewRect = previewObj.AddComponent<RectTransform>();
            var previewImage = previewObj.AddComponent<Image>();

            previewRect.SetParent(buttonRect);
            previewRect.anchoredPosition = Vector2.zero;
            previewRect.sizeDelta = new Vector2(patternPreviewSize, patternPreviewSize);

            Texture2D previewTexture = PatternPreviewRenderer.RenderPatternToTexture(pattern, (int)patternPreviewSize, Color.white);
            if (previewTexture != null) {
                previewImage.sprite = Sprite.Create(previewTexture, new Rect(0, 0, patternPreviewSize, patternPreviewSize), Vector2.one * 0.5f);
            }

            Pattern patternRef = pattern;
            button.onClick.AddListener(() => SelectPattern(button, patternRef));

            EventTrigger trigger = buttonObj.AddComponent<EventTrigger>();
            AddTriggerEntry(trigger, EventTriggerType.PointerEnter, (_) => OnPatternButtonHoverEnter(button));
            AddTriggerEntry(trigger, EventTriggerType.PointerExit, (_) => OnPatternButtonHoverExit(button));

            buttonToPattern[button] = pattern;
        }
    }

    private void AddTriggerEntry(EventTrigger trigger, EventTriggerType eventType, UnityEngine.Events.UnityAction<BaseEventData> callback) {
        var entry = new EventTrigger.Entry { eventID = eventType };
        entry.callback.AddListener(callback);
        trigger.triggers.Add(entry);
    }

    private void SelectPattern(Button button, Pattern pattern) {
        if (selectedButton != null)
            selectedButton.GetComponent<Image>().color = normalButtonColor;

        selectedButton = button;
        button.GetComponent<Image>().color = GetButtonColor(gameBoard.IsPlayer1Active());
        gameBoard.SelectPattern(pattern);
    }

    private Color GetButtonColor(bool isPlayer1) => isPlayer1 ? selectedButtonColor : player2ButtonColor;

    private void OnPatternButtonHoverEnter(Button button) {
        if (button != selectedButton)
            button.GetComponent<Image>().color = hoverButtonColor;
    }

    private void OnPatternButtonHoverExit(Button button) {
        if (button != selectedButton)
            button.GetComponent<Image>().color = normalButtonColor;
    }

    private void Update() {
        if (selectedButton != null)
            selectedButton.GetComponent<Image>().color = GetButtonColor(gameBoard.IsPlayer1Active());

        HandleKeyboardShortcuts();

        if (Input.GetKeyDown(KeyCode.Escape))
            CancelPatternSelection();

        if (gameBoard.IsInPatternMode() && Input.GetMouseButtonDown(0) && !UIHelper.IsPointerOverUI()) {
            Vector3 mouseWorldPos = gameBoard.GetMainCamera().ScreenToWorldPoint(Input.mousePosition);
            gameBoard.PlacePatternAtPosition(gameBoard.GetSelectedPattern(), new Vector2(mouseWorldPos.x, mouseWorldPos.y));
        }
    }

    private void HandleKeyboardShortcuts() {
        for (int i = 0; i < 9; i++) {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i)) {
                SelectPatternByIndex(i);
                break;
            }
        }
    }

    private void SelectPatternByIndex(int index) {
        if (index < 0 || index >= availablePatterns.Length || availablePatterns[index] == null)
            return;

        Pattern pattern = availablePatterns[index];
        Button targetButton = buttonToPattern.FirstOrDefault(x => x.Value == pattern).Key;

        if (targetButton == null) return;
        if (selectedButton == targetButton) {
            CancelPatternSelection();
            return;
        }

        SelectPattern(targetButton, pattern);
    }

    private void CancelPatternSelection() {
        if (selectedButton != null) {
            selectedButton.GetComponent<Image>().color = normalButtonColor;
            selectedButton = null;
        }
        gameBoard.CancelPatternMode();
    }
}
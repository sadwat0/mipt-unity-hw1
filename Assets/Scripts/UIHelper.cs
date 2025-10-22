using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public static class UIHelper {
    public static bool IsPointerOverUI() {
        EventSystem eventSystem = EventSystem.current ?? Object.FindFirstObjectByType<EventSystem>();

        if (eventSystem == null) {
            eventSystem = CreateEventSystem();
            if (eventSystem == null)
                return false;
        }

        if (!eventSystem.IsPointerOverGameObject())
            return false;

        PointerEventData pointerData = new PointerEventData(eventSystem) {
            position = Input.mousePosition
        };
        List<RaycastResult> results = new List<RaycastResult>();
        eventSystem.RaycastAll(pointerData, results);

        foreach(var result in results) {
            if (!result.gameObject.name.Contains("Pattern") && result.gameObject.GetComponentInParent<Canvas>() != null)
                return true;
        }

        return false;
    }

    private static EventSystem CreateEventSystem() {
        GameObject eventSystemObj = new GameObject("EventSystem");
        EventSystem eventSystem = eventSystemObj.AddComponent<EventSystem>();
        eventSystemObj.AddComponent<StandaloneInputModule>();
        return eventSystem;
    }
}
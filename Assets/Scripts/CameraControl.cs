using UnityEngine;

public class CameraControl: MonoBehaviour {
    public float zoomSpeed = 3000f;
    public float minZoom = 5f;
    public float maxZoom = 100f;

    private Camera cam;
    private Vector3 dragOrigin;

    void Awake() {
        cam = GetComponent<Camera>();
    }

    void Update() {
        HandlePan();
        HandleZoom();
    }

    private void HandlePan() {
        if (Input.GetMouseButtonDown(1)) {
            dragOrigin = cam.ScreenToWorldPoint(Input.mousePosition);
        }

        if (Input.GetMouseButton(1)) {
            Vector3 difference = dragOrigin - cam.ScreenToWorldPoint(Input.mousePosition);
            cam.transform.position += difference;
        }
    }

    private void HandleZoom() {
        float scroll = Input.GetAxis("Mouse ScrollWheel");

        if (scroll != 0f) {
            cam.orthographicSize -= scroll * zoomSpeed * Time.deltaTime;
            cam.orthographicSize = Mathf.Clamp(cam.orthographicSize, minZoom, maxZoom);
        }
    }
}
using UnityEngine;

public class ISPUIndicatorUI : MonoBehaviour
{
    [Header("UI yang dibuat manual")]
    [Tooltip("RectTransform bar warna ISPU.")]
    [SerializeField] private RectTransform colorBar;
    [Tooltip("RectTransform marker. Boleh menjadi child atau sibling bar.")]
    [SerializeField] private RectTransform marker;

    private void OnEnable()
    {
        NormalizeMarkerAnchor();
        ISPUManager.OnISPUChanged += HandleISPUChanged;

        if (ISPUManager.Instance != null)
            HandleISPUChanged(ISPUManager.Instance.CurrentISPU, ISPUManager.Instance.GetStatusText(ISPUManager.Instance.CurrentISPU));
    }

    private void OnDisable()
    {
        ISPUManager.OnISPUChanged -= HandleISPUChanged;
    }

    private void HandleISPUChanged(float value, string statusText)
    {
        if (colorBar == null || marker == null || marker.parent == null)
            return;

        Transform markerParent = marker.parent;
        GetLocalXBounds(colorBar, markerParent, out float barMinX, out float barMaxX);

        float normalizedValue = Mathf.Clamp01(value / 500f);
        Vector3 markerPosition = marker.localPosition;
        markerPosition.x = Mathf.Lerp(barMinX, barMaxX, normalizedValue);
        marker.localPosition = markerPosition;
    }

    private void NormalizeMarkerAnchor()
    {
        if (marker == null || marker.parent == null)
            return;

        Transform markerParent = marker.parent;
        GetLocalXBounds(marker, markerParent, out float markerMinX, out float markerMaxX);
        float markerWidth = markerMaxX - markerMinX;
        Vector3 worldPosition = marker.position;

        Vector2 anchorMin = marker.anchorMin;
        Vector2 anchorMax = marker.anchorMax;
        anchorMin.x = 0.5f;
        anchorMax.x = 0.5f;
        marker.anchorMin = anchorMin;
        marker.anchorMax = anchorMax;

        Vector2 pivot = marker.pivot;
        pivot.x = 0.5f;
        marker.pivot = pivot;
        marker.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, markerWidth);
        marker.position = worldPosition;
    }

    private static void GetLocalXBounds(RectTransform rectTransform, Transform relativeTo, out float minX, out float maxX)
    {
        Vector3[] corners = new Vector3[4];
        rectTransform.GetWorldCorners(corners);
        minX = float.PositiveInfinity;
        maxX = float.NegativeInfinity;

        foreach (Vector3 corner in corners)
        {
            float localX = relativeTo.InverseTransformPoint(corner).x;
            minX = Mathf.Min(minX, localX);
            maxX = Mathf.Max(maxX, localX);
        }
    }
}
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class PoliceMarker : MonoBehaviour
{
    [SerializeField] private Transform police;
    [SerializeField] private Camera gameplayCamera;
    [SerializeField] private float heightOffset = 2.2f;

    private Image markerImage;
    private RectTransform markerRect;
    private RectTransform parentRect;
    private Canvas rootCanvas;

    private void Awake()
    {
        markerImage = GetComponent<Image>();
        markerRect = markerImage.rectTransform;
        parentRect = (RectTransform)markerRect.parent;
        rootCanvas = GetComponentInParent<Canvas>().rootCanvas;
    }

    private void LateUpdate()
    {
        if (police == null || gameplayCamera == null)
        {
            markerImage.enabled = false;
            return;
        }

        Vector3 markerWorldPosition = police.position + Vector3.up * heightOffset;
        Vector3 screenPosition = gameplayCamera.WorldToScreenPoint(markerWorldPosition);

        // カメラの背後や画面外ではバッジを隠す
        if (screenPosition.z <= 0f ||
            !gameplayCamera.pixelRect.Contains((Vector2)screenPosition))
        {
            markerImage.enabled = false;
            return;
        }

        Camera canvasCamera = rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : rootCanvas.worldCamera;

        markerImage.enabled = RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parentRect, screenPosition, canvasCamera, out Vector2 localPosition);

        if (markerImage.enabled)
        {
            markerRect.localPosition = localPosition;
        }
    }
}
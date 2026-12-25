using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 監視カメラにノイズとクモのハプニングを表示する。
/// </summary>
public class CameraHappeningController : MonoBehaviour
{
    [Header("ハプニング発生間隔")]
    [SerializeField, Min(0.1f)] private float minHappeningInterval = 15.0f;
    [SerializeField, Min(0.1f)] private float maxHappeningInterval = 30.0f;

    [Header("ノイズ")]
    [SerializeField] private GameObject noiseObject;
    [SerializeField] private Image noiseImage;
    [SerializeField] private Sprite[] noiseSprites;
    [SerializeField, Min(0.1f)] private float noiseDuration = 2.0f;
    [SerializeField, Min(0.02f)] private float noiseChangeInterval = 0.05f;
    [SerializeField] private TMP_FontAsset warningFont;
    [Header("クモ")]
    [SerializeField] private GameObject spiderObject;
    [SerializeField] private RectTransform spiderRect;
    [SerializeField, Min(0.1f)] private float spiderMoveDuration = 3.0f;
    [SerializeField, Range(0.0f, 15.0f)] private float spiderSwingAngle = 9.0f;

    private bool isHappening;
    private RectTransform noiseWarning;

    private bool CanPlayNoise =>
        noiseObject != null && noiseImage != null &&
        (noiseImage.sprite != null ||
         (noiseSprites != null && System.Array.Exists(noiseSprites, sprite => sprite != null)));

    private bool CanPlaySpider => spiderObject != null && spiderRect != null;

    private void OnEnable()
    {
        HideEffects();
        StartCoroutine(HappeningLoop());
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        isHappening = false;
        HideEffects();
    }

    private void HideEffects()
    {
        if (noiseObject != null)
        {
            noiseObject.SetActive(false);
        }

        if (spiderObject != null)
        {
            spiderObject.SetActive(false);
        }
    }

    private IEnumerator HappeningLoop()
    {
        while (true)
        {
            float minInterval = Mathf.Max(0.1f, minHappeningInterval);
            float maxInterval = Mathf.Max(minInterval, maxHappeningInterval);
            yield return new WaitForSeconds(Random.Range(minInterval, maxInterval));

            if (isHappening)
            {
                continue;
            }

            bool canPlayNoise = CanPlayNoise;
            bool canPlaySpider = CanPlaySpider;
            if (canPlayNoise && (!canPlaySpider || Random.Range(0, 2) == 0))
            {
                yield return StartCoroutine(NoiseHappening());
            }
            else if (canPlaySpider)
            {
                yield return StartCoroutine(SpiderHappening());
            }
        }
    }

    public void PlayNoise()
    {
        if (isActiveAndEnabled && !isHappening && CanPlayNoise)
        {
            StartCoroutine(NoiseHappening());
        }
    }

    public void PlaySpider()
    {
        if (isActiveAndEnabled && !isHappening && CanPlaySpider)
        {
            StartCoroutine(SpiderHappening());
        }
    }

    private IEnumerator NoiseHappening()
    {
        isHappening = true;
        EnsureNoiseWarning();
        noiseWarning.SetAsLastSibling();

        Sprite originalSprite = noiseImage.sprite;
        Sprite firstSprite = noiseSprites == null
            ? null
            : System.Array.Find(noiseSprites, sprite => sprite != null);
        noiseImage.sprite = firstSprite != null ? firstSprite : originalSprite;
        noiseObject.SetActive(true);

        float duration = Mathf.Max(0.1f, noiseDuration);
        float changeInterval = Mathf.Max(0.02f, noiseChangeInterval);
        float nextChange = changeInterval;

        for (float elapsed = 0.0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            if (firstSprite != null && noiseSprites.Length > 1 && elapsed >= nextChange)
            {
                Sprite nextSprite = noiseSprites[Random.Range(0, noiseSprites.Length)];
                if (nextSprite != null)
                {
                    noiseImage.sprite = nextSprite;
                }

                nextChange = elapsed + changeInterval;
            }

            yield return null;
        }

        noiseObject.SetActive(false);
        isHappening = false;
    }

    private void EnsureNoiseWarning()
    {
        if (noiseWarning != null)
        {
            return;
        }

        GameObject panel = new GameObject("Signal Warning", typeof(RectTransform), typeof(Image));
        noiseWarning = (RectTransform)panel.transform;
        SetAnchors(noiseWarning, noiseObject.transform, new Vector2(0.22f, 0.38f), new Vector2(0.78f, 0.62f));

        Image background = panel.GetComponent<Image>();
        background.color = new Color(0.0f, 0.0f, 0.0f, 0.88f);
        background.raycastTarget = false;

        CreateWarningLabel("NO SIGNAL", 0.40f, 0.96f, 112.0f);
        CreateWarningLabel("PleaseWait", 0.05f, 0.42f, 58.0f);
    }

    private void CreateWarningLabel(string message, float bottom, float top, float maxFontSize)
    {
        GameObject label = new GameObject(message, typeof(RectTransform), typeof(TextMeshProUGUI));
        TextMeshProUGUI text = label.GetComponent<TextMeshProUGUI>();
        SetAnchors(text.rectTransform, noiseWarning, new Vector2(0.04f, bottom), new Vector2(0.96f, top));
        if (warningFont != null)
        {
            text.font = warningFont;
        }
        text.text = message;
        text.color = new Color32(255, 66, 66, 255);
        text.alignment = TextAlignmentOptions.Center;
        text.fontStyle = FontStyles.Bold;
        text.enableAutoSizing = true;
        text.fontSizeMin = 1.0f;
        text.fontSizeMax = maxFontSize;
        text.raycastTarget = false;
    }

    private static void SetAnchors(RectTransform rect, Transform parent, Vector2 min, Vector2 max)
    {
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private IEnumerator SpiderHappening()
    {
        isHappening = true;

        // 親の表示領域の上端を基準にし、クモの糸の上端を回転の支点にする。
        Vector2 anchor = new Vector2(Random.Range(0.30f, 0.70f), 1.0f);
        spiderRect.anchorMin = anchor;
        spiderRect.anchorMax = anchor;
        spiderRect.pivot = new Vector2(0.45f, 1.0f);

        float height = spiderRect.rect.height * Mathf.Abs(spiderRect.localScale.y);
        float hiddenY = height + 8.0f;
        float hangingY = height * 0.12f;
        float duration = Mathf.Max(0.1f, spiderMoveDuration);
        const float dropEnd = 0.22f;
        const float swingEnd = 0.78f;

        spiderRect.anchoredPosition = new Vector2(0.0f, hiddenY);
        spiderRect.localRotation = Quaternion.identity;
        spiderObject.SetActive(true);

        for (float elapsed = 0.0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            float progress = elapsed / duration;
            float y;
            float angle = 0.0f;

            if (progress < dropEnd)
            {
                // 一度だけ少し伸びてから、ぶら下がる位置に戻る。
                float drop = progress / dropEnd;
                float remaining = 1.0f - drop;
                float ease = 1.0f - remaining * remaining * (1.0f - 2.6f * drop);
                y = Mathf.LerpUnclamped(hiddenY, hangingY, ease);
            }
            else if (progress < swingEnd)
            {
                float swing = Mathf.InverseLerp(dropEnd, swingEnd, progress);
                float fade = Mathf.Sin(swing * Mathf.PI);
                y = hangingY;
                angle = Mathf.Sin(swing * Mathf.PI * 4.0f) * fade * spiderSwingAngle;
            }
            else
            {
                float rise = Mathf.InverseLerp(swingEnd, 1.0f, progress);
                y = Mathf.Lerp(hangingY, hiddenY, rise * rise);
            }

            spiderRect.anchoredPosition = new Vector2(0.0f, y);
            spiderRect.localRotation = Quaternion.Euler(0.0f, 0.0f, angle);
            yield return null;
        }

        spiderObject.SetActive(false);
        isHappening = false;
    }
}

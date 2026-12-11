using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// 音声入力の案内と、一定時間だけ表示する認識結果を管理する。
/// </summary>
internal sealed class VoiceRecognitionFeedback
{
    private readonly MonoBehaviour coroutineHost;
    private readonly TextMeshProUGUI promptText;
    private readonly GameObject recognizedBanner;
    private readonly TextMeshProUGUI recognizedText;
    private readonly float displayTime;
    private Coroutine displayCoroutine;

    /// <summary>
    /// 案内と認識結果のUI、表示時間、コルーチンを実行するコンポーネントを受け取る。
    /// </summary>
    public VoiceRecognitionFeedback(
        MonoBehaviour coroutineHost,
        TextMeshProUGUI promptText,
        GameObject recognizedBanner,
        TextMeshProUGUI recognizedText,
        float displayTime)
    {
        this.coroutineHost = coroutineHost;
        this.promptText = promptText;
        this.recognizedBanner = recognizedBanner;
        this.recognizedText = recognizedText;
        this.displayTime = displayTime;
    }

    /// <summary>
    /// マイクに話しかけるときの案内テキストを更新する。
    /// </summary>
    public void SetPrompt(string message)
    {
        if (promptText != null)
        {
            promptText.text = message;
        }
    }

    /// <summary>
    /// 認識結果を表示する。前回の表示が続いていれば、表示時間を最初から数え直す。
    /// </summary>
    public void Show(string message)
    {
        if (recognizedText == null && recognizedBanner == null)
        {
            return;
        }

        StopDisplayCoroutine();
        displayCoroutine = coroutineHost.StartCoroutine(ShowForDuration(message));
    }

    /// <summary>
    /// 表示中の処理を止め、認識テキストとバナーをすぐに隠す。
    /// </summary>
    public void Hide()
    {
        StopDisplayCoroutine();
        SetVisible(false);
    }

    /// <summary>
    /// 認識結果を表示し、指定された表示時間が経過したら隠す。
    /// </summary>
    private IEnumerator ShowForDuration(string message)
    {
        if (recognizedText != null)
        {
            recognizedText.text = message;
        }

        SetVisible(true);
        yield return new WaitForSeconds(displayTime);
        SetVisible(false);
        displayCoroutine = null;
    }

    /// <summary>
    /// 実行中の表示コルーチンを停止し、その参照を解除する。
    /// </summary>
    private void StopDisplayCoroutine()
    {
        if (displayCoroutine != null)
        {
            coroutineHost.StopCoroutine(displayCoroutine);
            displayCoroutine = null;
        }
    }

    /// <summary>
    /// 設定されている認識テキストとバナーの表示状態を切り替える。
    /// </summary>
    private void SetVisible(bool visible)
    {
        if (recognizedText != null)
        {
            recognizedText.gameObject.SetActive(visible);
        }

        if (recognizedBanner != null)
        {
            recognizedBanner.SetActive(visible);
        }
    }
}

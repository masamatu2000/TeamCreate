#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using System;
using UnityEngine;
using UnityEngine.Windows.Speech;

/// <summary>
/// Windowsの音声認識を開始・終了し、認識文をVoiceRecognizerに渡す。
/// </summary>
internal sealed class WindowsVoiceRecognition : IDisposable
{
    private readonly string[] keywords;
    private readonly Func<bool> canAcceptResult;
    private readonly Action<string> onRecognized;

    private DictationRecognizer dictationRecognizer;
    private KeywordRecognizer keywordRecognizer;

    /// <summary>
    /// 認識用のキーワードと、入力の受付判定・認識結果の通知を行う処理を受け取る。
    /// </summary>
    public WindowsVoiceRecognition(
        string[] keywords,
        Func<bool> canAcceptResult,
        Action<string> onRecognized)
    {
        this.keywords = keywords;
        this.canAcceptResult = canAcceptResult;
        this.onRecognized = onRecognized;
    }

    /// <summary>
    /// Windowsの音声認識を開始する。通常は文章認識を試し、固定モードではキーワード認識を使う。
    /// </summary>
    public void Start(bool forceKeywordRecognizer)
    {
        if (forceKeywordRecognizer)
        {
            Debug.Log("KeywordRecognizer固定モードで開始します");
            SwitchToKeywordRecognizer();
            return;
        }

        Debug.Log("DictationRecognizerを試します");
        try
        {
            dictationRecognizer = new DictationRecognizer();
            dictationRecognizer.DictationResult += OnDictationResult;
            dictationRecognizer.DictationError += OnDictationError;
            dictationRecognizer.Start();

            Debug.Log("DictationRecognizerを開始しました。スペースを押して話してください");
        }
        catch (Exception exception)
        {
            Debug.LogWarning("DictationRecognizerを開始できませんでした：" + exception.Message);
            SwitchToKeywordRecognizer();
        }
    }

    /// <summary>
    /// 認識イベントの登録を解除し、使用中の音声認識を停止・破棄する。
    /// </summary>
    public void Dispose()
    {
        if (dictationRecognizer != null)
        {
            dictationRecognizer.DictationResult -= OnDictationResult;
            dictationRecognizer.DictationError -= OnDictationError;
            if (dictationRecognizer.Status == SpeechSystemStatus.Running)
            {
                dictationRecognizer.Stop();
            }

            dictationRecognizer.Dispose();
            dictationRecognizer = null;
        }

        if (keywordRecognizer != null)
        {
            keywordRecognizer.OnPhraseRecognized -= OnPhraseRecognized;
            if (keywordRecognizer.IsRunning)
            {
                keywordRecognizer.Stop();
            }

            keywordRecognizer.Dispose();
            keywordRecognizer = null;
        }
    }

    /// <summary>
    /// 文章認識の結果を受け取り、音声入力を受け付けている間だけ認識文を通知する。
    /// </summary>
    private void OnDictationResult(string text, ConfidenceLevel confidence)
    {
        if (!canAcceptResult())
        {
            return;
        }

        Debug.Log("音声認識結果：" + text);
        onRecognized(text);
    }

    /// <summary>
    /// 文章認識でエラーが発生したとき、ログを出してキーワード認識に切り替える。
    /// </summary>
    private void OnDictationError(string error, int hresult)
    {
        Debug.LogWarning("DictationRecognizerエラー：" + error + " / " + hresult);
        SwitchToKeywordRecognizer();
    }

    /// <summary>
    /// 文章認識を停止して、登録済みの語句を使うキーワード認識に切り替える。
    /// </summary>
    private void SwitchToKeywordRecognizer()
    {
        try
        {
            if (dictationRecognizer != null &&
                dictationRecognizer.Status == SpeechSystemStatus.Running)
            {
                dictationRecognizer.Stop();
            }
        }
        catch (Exception exception)
        {
            Debug.LogWarning("DictationRecognizer停止時エラー：" + exception.Message);
        }

        if (keywordRecognizer != null)
        {
            if (keywordRecognizer.IsRunning)
            {
                return;
            }

            DisposeKeywordRecognizer();
        }

        try
        {
            keywordRecognizer = new KeywordRecognizer(keywords, ConfidenceLevel.Low);
            keywordRecognizer.OnPhraseRecognized += OnPhraseRecognized;
            keywordRecognizer.Start();

            Debug.Log("KeywordRecognizerに切り替えました。スペースを押して話してください");
        }
        catch (Exception exception)
        {
            Debug.LogError("KeywordRecognizerを開始できませんでした：" + exception.Message);
        }
    }

    /// <summary>
    /// 停止済みのキーワード認識を作り直す前に、イベント登録を解除して破棄する。
    /// </summary>
    private void DisposeKeywordRecognizer()
    {
        keywordRecognizer.OnPhraseRecognized -= OnPhraseRecognized;
        keywordRecognizer.Dispose();
        keywordRecognizer = null;
    }

    /// <summary>
    /// キーワード認識の結果を受け取り、音声入力を受け付けている間だけ認識語句を通知する。
    /// </summary>
    private void OnPhraseRecognized(PhraseRecognizedEventArgs args)
    {
        if (!canAcceptResult())
        {
            return;
        }

        Debug.Log("キーワード認識結果：" + args.text);
        onRecognized(args.text);
    }
}
#endif

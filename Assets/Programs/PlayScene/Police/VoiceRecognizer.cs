using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

/// <summary>
/// 音声入力を受け付け、解析した命令や捕獲確認の結果を通知する。
/// </summary>
public class VoiceRecognizer : MonoBehaviour
{
    public event Action<VoiceCommand> OnCommandRecognized;

    // true は「はい」、false は「いいえ」。
    public event Action<bool> OnConfirmationRecognized;

    [SerializeField] private bool forceKeywordRecognizer = false;

    [Header("キーワードCSV")]
    [SerializeField] private TextAsset keywordCsv;

    [Header("スペースを離した後も結果を受け付ける秒数")]
    [SerializeField] private float releaseGraceTime = 1.0f;

    [Header("UI")]
    [SerializeField] private TextMeshProUGUI BottonText;

    [Header("音声認識結果UI")]
    [SerializeField] private GameObject recognizedBanner;
    [SerializeField] private TextMeshProUGUI recognizedText;
    [SerializeField] private float recognizedTextDisplayTime = 2.0f;

    [SerializeField] private PlaySceneManager playSceneManager;

    private readonly VoiceCommandParser parser = new VoiceCommandParser();
    private VoiceRecognitionFeedback feedback;
    private bool isRadioPressed;
    private bool hasSentCaptureCommand;
    private float radioReleasedTime = -999f;

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    private WindowsVoiceRecognition windowsRecognition;
#endif

    /// <summary>
    /// Inspectorで設定した参照を使って、音声入力の案内と認識結果を表示するUIを準備する。
    /// </summary>
    private void Awake()
    {
        feedback = new VoiceRecognitionFeedback(
            this, BottonText, recognizedBanner, recognizedText, recognizedTextDisplayTime);
    }

    /// <summary>
    /// 認識結果の表示を隠し、CSVを読み込んでから実行環境に応じた音声認識を初期化する。
    /// </summary>
    private void Start()
    {
        feedback.Hide();

        if (!parser.LoadKeywordsFromCsv(keywordCsv))
        {
            Debug.LogError(
                "音声認識用のキーワードが1つもありません。" +
                "VoiceRecognizerのkeywordCsvを確認してください。");
            return;
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        windowsRecognition = new WindowsVoiceRecognition(
            parser.GetKeywords(), CanAcceptVoiceResult, ProcessRecognizedText);
        windowsRecognition.Start(forceKeywordRecognizer);
#else
        Debug.LogWarning("この環境ではWindows用の音声認識は使えません。");
#endif

#if UNITY_WEBGL && !UNITY_EDITOR
        WebVoice_Init(gameObject.name);
#endif
    }

    /// <summary>
    /// 音声入力キーの押し始めと離した瞬間を検出し、案内表示と受付状態を更新する。
    /// </summary>
    private void Update()
    {
        if (playSceneManager != null && !playSceneManager.IsGameStarted())
        {
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        bool isAnyRadioKeyPressed =
            keyboard.spaceKey.isPressed ||
            keyboard.aKey.isPressed ||
            keyboard.bKey.isPressed ||
            keyboard.cKey.isPressed;

        if (isAnyRadioKeyPressed && !isRadioPressed)
        {
            isRadioPressed = true;
            hasSentCaptureCommand = false;
            feedback.SetPrompt("押したままマイクに話しかけてください");
            Debug.Log("音声入力開始");
        }
        else if (!isAnyRadioKeyPressed && isRadioPressed)
        {
            isRadioPressed = false;
            radioReleasedTime = Time.time;
            feedback.SetPrompt("押しながら話す");
            Debug.Log("音声入力終了");
        }
    }

    /// <summary>
    /// キーを押している間、またはキーを離してから猶予時間内なら認識結果を受け付ける。
    /// </summary>
    private bool CanAcceptVoiceResult()
    {
        return isRadioPressed || Time.time - radioReleasedTime <= releaseGraceTime;
    }

    /// <summary>
    /// 認識した文を解析し、「はい」「いいえ」の確認結果または警備員への命令として通知する。
    /// </summary>
    private void ProcessRecognizedText(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        if (parser.TryGetConfirmation(text, out bool confirmed))
        {
            Debug.Log(confirmed ? "確認音声：はい" : "確認音声：いいえ");
            ShowRecognizedText(text);
            OnConfirmationRecognized?.Invoke(confirmed);
            return;
        }

        VoiceCommand command = parser.CreateCommand(text);

        // キーを離した後の猶予時間も含め、1回の入力につき確保指示は1件だけ送る。
        if (command.isCaptureCommand && !command.isStopCommand)
        {
            if (hasSentCaptureCommand)
            {
                return;
            }

            hasSentCaptureCommand = true;
        }

        ShowRecognizedText(text);
        OnCommandRecognized?.Invoke(command);
    }

    /// <summary>
    /// 認識した文に「認識しました」の案内を添えて画面に表示する。
    /// </summary>
    private void ShowRecognizedText(string text)
    {
        ShowCommandFeedback("認識しました\n「" + text + "」");
    }

    /// <summary>
    /// このコンポーネントが有効な間、呼び出し元から渡されたメッセージを表示する。
    /// </summary>
    public void ShowCommandFeedback(string message)
    {
        if (isActiveAndEnabled)
        {
            feedback?.Show(message);
        }
    }

    /// <summary>
    /// コンポーネントが無効になったとき、認識結果の表示を消す。
    /// </summary>
    private void OnDisable()
    {
        feedback?.Hide();
    }

    /// <summary>
    /// コンポーネントの破棄時に、実行環境に応じた音声認識の終了処理を呼ぶ。
    /// </summary>
    private void OnDestroy()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        WebVoice_Dispose();
#endif
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        windowsRecognition?.Dispose();
#endif
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    /// <summary>
    /// WebGLの音声認識を初期化し、結果を受け取るGameObject名をJavaScript側に渡す。
    /// </summary>
    [DllImport("__Internal")]
    private static extern void WebVoice_Init(string objectName);

    /// <summary>
    /// JavaScript側で管理しているWebGLの音声認識を終了する。
    /// </summary>
    [DllImport("__Internal")]
    private static extern void WebVoice_Dispose();
#endif

    // JavaScriptから呼ばれるため、メソッド名と引数は維持する。
    /// <summary>
    /// JavaScriptから受け取った認識文を、ゲーム進行と入力の受付条件を確認してから解析に渡す。
    /// </summary>
    public void OnWebVoiceResult(string text)
    {
        if (!isActiveAndEnabled)
        {
            return;
        }

        if (playSceneManager != null && !playSceneManager.IsGameStarted())
        {
            return;
        }

        if (!CanAcceptVoiceResult())
        {
            return;
        }

        Debug.Log("Web音声認識結果：" + text);
        ProcessRecognizedText(text);
    }

    /// <summary>
    /// JavaScriptから受け取った音声認識エラーをログと入力案内に表示する。
    /// </summary>
    public void OnWebVoiceError(string message)
    {
        Debug.LogWarning(message);
        feedback?.SetPrompt(message);
    }
}

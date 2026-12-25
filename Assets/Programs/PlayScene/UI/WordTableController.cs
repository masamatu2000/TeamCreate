using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Mキーでワード表の表示を切り替える。
/// 表示中はゲーム内時間を停止する。
/// </summary>
public class WordTableController : MonoBehaviour
{
    [Header("ワード表のUI")]
    [SerializeField]
    private Image wordTableImage;

    [Header("表の不透明度（小さいほど透ける）")]
    [SerializeField, Range(0f, 1f)]
    private float tableAlpha = 0.75f;
    [Header("ワード表の表示中に隠すUI")]
    [SerializeField]
    private GameObject[] hideWhileOpen;

    private bool[] previousActiveStates;
    // ほかのスクリプトから表示中か確認できる
    public static bool IsOpen { get; private set; }

    private float previousTimeScale;
    private bool isOpen;

    private void Awake()
    {
        IsOpen = false;

        if (wordTableImage == null)
        {
            Debug.LogError("ワード表のImageを設定してください。", this);
            enabled = false;
            return;
        }

        Color color = wordTableImage.color;
        color.a = tableAlpha;
        wordTableImage.color = color;

        wordTableImage.gameObject.SetActive(false);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
        {
            return;
        }

        if (keyboard.mKey.wasPressedThisFrame)
        {
            if (isOpen)
            {
                Close();
            }
            else
            {
                Open();
            }
        }
    }

    private void Open()
    {
        previousTimeScale = Time.timeScale;

        isOpen = true;
        IsOpen = true;

        wordTableImage.gameObject.SetActive(true);

        Time.timeScale = 0f;
        // UIの表示状態を保存してから隠す
        previousActiveStates = new bool[hideWhileOpen.Length];

        for (int i = 0; i < hideWhileOpen.Length; i++)
        {
            GameObject ui = hideWhileOpen[i];

            if (ui == null)
            {
                continue;
            }

            previousActiveStates[i] = ui.activeSelf;
            ui.SetActive(false);
        }
    }

    private void Close()
    {
        if (!isOpen)
        {
            return;
        }

        isOpen = false;
        IsOpen = false;

        if (wordTableImage != null)
        {
            wordTableImage.gameObject.SetActive(false);
        }

        Time.timeScale = previousTimeScale;
        // 隠したUIを元の表示状態に戻す
        if (previousActiveStates != null)
        {
            for (int i = 0; i < hideWhileOpen.Length; i++)
            {
                GameObject ui = hideWhileOpen[i];

                if (ui != null)
                {
                    ui.SetActive(previousActiveStates[i]);
                }
            }

            previousActiveStates = null;
        }
    }

    private void OnDisable()
    {
        // シーン移動などで無効になった場合も時間を戻す
        Close();
    }
}
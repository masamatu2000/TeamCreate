using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// CSVの音声キーワードを読み込み、認識文を確認回答や警備員への命令に変換する。
/// </summary>
internal sealed class VoiceCommandParser
{
    private readonly List<string> allKeywords = new List<string>();
    private readonly Dictionary<string, CornerType> cornerKeywords =
        new Dictionary<string, CornerType>();
    private readonly Dictionary<string, CustomerColor> colorKeywords =
        new Dictionary<string, CustomerColor>();
    private readonly Dictionary<string, CustomerColor> hatColorKeywords =
        new Dictionary<string, CustomerColor>();

    private readonly List<string> captureKeywords = new List<string>();
    private readonly List<string> hatKeywords = new List<string>();
    private readonly List<string> glassesKeywords = new List<string>();
    private readonly List<string> bagKeywords = new List<string>();
    private readonly List<string> yesKeywords = new List<string>();
    private readonly List<string> noKeywords = new List<string>();
    private readonly List<string> stopKeywords = new List<string>();

    /// <summary>
    /// CSVからキーワードを読み込み、照合用に登録できた語句があれば true を返す。
    /// </summary>
    public bool LoadKeywordsFromCsv(TextAsset keywordCsv)
    {
        if (keywordCsv == null)
        {
            Debug.LogError("VoiceRecognizerにCSVが設定されていません。");
            return false;
        }

        allKeywords.Clear();
        cornerKeywords.Clear();
        colorKeywords.Clear();
        hatColorKeywords.Clear();
        captureKeywords.Clear();
        hatKeywords.Clear();
        glassesKeywords.Clear();
        bagKeywords.Clear();
        yesKeywords.Clear();
        noKeywords.Clear();
        stopKeywords.Clear();

        string[] lines = keywordCsv.text.Split(
            new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();

            // CSV先頭の Type,Keyword,Value を読み飛ばす。
            if (line.Length == 0 || (i == 0 && line.StartsWith("Type")))
            {
                continue;
            }

            string[] columns = line.Split(',');
            if (columns.Length < 3)
            {
                Debug.LogWarning("CSVの形式が正しくありません：" + line);
                continue;
            }

            string type = columns[0].Trim();
            string keyword = columns[1].Trim();
            string value = columns[2].Trim();
            if (keyword.Length == 0)
            {
                continue;
            }

            AddUnique(allKeywords, keyword);
            RegisterKeyword(type, keyword, value);
        }

        Debug.Log("CSV読み込み完了：" + allKeywords.Count + "個の音声キーワードを登録しました。");
        if (allKeywords.Count == 0)
        {
            return false;
        }

        AddCaptureKeyword("捕まえて");
        AddCaptureKeyword("つかまえて");
        return true;
    }

    /// <summary>
    /// キーワード認識に渡す語句の一覧を配列として返す。
    /// </summary>
    public string[] GetKeywords()
    {
        return allKeywords.ToArray();
    }

    /// <summary>
    /// 確認の語句があれば true を返し、confirmed に「はい」なら true、「いいえ」なら false を設定する。
    /// </summary>
    public bool TryGetConfirmation(string text, out bool confirmed)
    {
        // 両方が含まれる場合は「はい」を先に判定する。
        confirmed = ContainsAny(text, yesKeywords);
        return confirmed || ContainsAny(text, noKeywords);
    }

    /// <summary>
    /// 認識文から売り場や服装、持ち物、捕獲・停止の指示を読み取り、警備員への命令を作る。
    /// </summary>
    public VoiceCommand CreateCommand(string text)
    {
        VoiceCommand command = new VoiceCommand();

        if (TryMatch(text, cornerKeywords, out CornerType corner))
        {
            command.corner = corner;
        }

        if (TryMatch(text, hatColorKeywords, out CustomerColor hatColor))
        {
            command.requiresHat = true;
            command.hatColor = hatColor;
        }

        bool hasHatKeyword = ContainsAny(text, hatKeywords) ||
            command.hatColor != CustomerColor.None;
        if (hasHatKeyword)
        {
            command.requiresHat = true;
        }

        // ColorHatによる指定がなければ、通常の色を帽子または服に割り当てる。
        if (command.hatColor == CustomerColor.None &&
            TryMatch(text, colorKeywords, out CustomerColor color))
        {
            if (hasHatKeyword)
            {
                command.hatColor = color;
            }
            else
            {
                command.clothesColor = color;
            }
        }

        if (ContainsAny(text, glassesKeywords))
        {
            command.requiresGlasses = true;
        }

        if (ContainsAny(text, bagKeywords))
        {
            command.requiresBag = true;
        }

        if (ContainsAny(text, stopKeywords))
        {
            command.isStopCommand = true;
        }

        // 色や持ち物の指定だけでも捕獲命令になる。
        bool hasTargetFeature =
            command.clothesColor != CustomerColor.None ||
            command.hatColor != CustomerColor.None ||
            command.requiresHat ||
            command.requiresGlasses ||
            command.requiresBag;

        if (ContainsAny(text, captureKeywords) || hasTargetFeature)
        {
            command.isCaptureCommand = true;
        }

        Debug.Log(
            "命令解析完了：" +
            " Corner=" + command.corner +
            " Color=" + command.clothesColor +
            " Hat=" + command.requiresHat +
            " Glasses=" + command.requiresGlasses +
            " Bag=" + command.requiresBag +
            " Capture=" + command.isCaptureCommand);

        return command;
    }

    /// <summary>
    /// CSVの Type に応じて、キーワードを対応する一覧や辞書に登録する。
    /// </summary>
    private void RegisterKeyword(string type, string keyword, string value)
    {
        switch (type)
        {
            case "Corner":
                AddEnumKeyword(cornerKeywords, keyword, value);
                break;
            case "Color":
                AddEnumKeyword(colorKeywords, keyword, value);
                break;
            case "ColorHat":
                AddEnumKeyword(hatColorKeywords, keyword, value);
                break;
            case "Capture":
                AddCaptureKeyword(keyword);
                break;
            case "Feature":
                AddFeatureKeyword(keyword, value);
                break;
            case "Confirmation":
                AddConfirmationKeyword(keyword, value);
                break;
            case "Stop":
                AddUnique(stopKeywords, keyword);
                break;
            default:
                Debug.LogWarning("不明なTypeがあります：" + type);
                break;
        }
    }

    /// <summary>
    /// 帽子、メガネ、バッグを判定するための語句を登録する。
    /// </summary>
    private void AddFeatureKeyword(string keyword, string value)
    {
        switch (value)
        {
            case "Hat":
                AddUnique(hatKeywords, keyword);
                break;
            case "Glasses":
                AddUnique(glassesKeywords, keyword);
                break;
            case "Bag":
                AddUnique(bagKeywords, keyword);
                break;
            default:
                Debug.LogWarning("不明なFeatureです：" + value);
                break;
        }
    }

    /// <summary>
    /// 「はい」または「いいえ」として扱う語句を登録する。
    /// </summary>
    private void AddConfirmationKeyword(string keyword, string value)
    {
        switch (value)
        {
            case "Yes":
                AddUnique(yesKeywords, keyword);
                break;
            case "No":
                AddUnique(noKeywords, keyword);
                break;
            default:
                Debug.LogWarning("不明なConfirmationです：" + value);
                break;
        }
    }

    /// <summary>
    /// 捕獲の判定とキーワード認識の両方で使えるように語句を登録する。
    /// </summary>
    private void AddCaptureKeyword(string keyword)
    {
        AddUnique(captureKeywords, keyword);
        AddUnique(allKeywords, keyword);
    }

    /// <summary>
    /// 同じ語句がまだ含まれていない場合だけ一覧に追加する。
    /// </summary>
    private static void AddUnique(List<string> keywords, string keyword)
    {
        if (!keywords.Contains(keyword))
        {
            keywords.Add(keyword);
        }
    }

    /// <summary>
    /// CSVの値を列挙値に変換し、未登録のキーワードに対応付ける。
    /// </summary>
    private static void AddEnumKeyword<T>(Dictionary<string, T> keywords, string keyword, string value)
        where T : struct
    {
        if (!Enum.TryParse(value, true, out T parsedValue))
        {
            Debug.LogWarning(typeof(T).Name + "に存在しない値です：" + value);
            return;
        }

        if (!keywords.ContainsKey(keyword))
        {
            keywords.Add(keyword, parsedValue);
        }
    }

    /// <summary>
    /// 認識文に一覧の語句が一つでも含まれていれば true を返す。
    /// </summary>
    private static bool ContainsAny(string text, List<string> keywords)
    {
        foreach (string keyword in keywords)
        {
            if (text.Contains(keyword))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// 認識文に含まれる語句を辞書から探し、最初に一致した語句の値を取り出す。
    /// </summary>
    private static bool TryMatch<T>(string text, Dictionary<string, T> keywords, out T value)
    {
        foreach (KeyValuePair<string, T> entry in keywords)
        {
            if (text.Contains(entry.Key))
            {
                value = entry.Value;
                return true;
            }
        }

        value = default(T);
        return false;
    }
}

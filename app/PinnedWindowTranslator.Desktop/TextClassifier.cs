using System.Text.RegularExpressions;

namespace PinnedWindowTranslator.Desktop;

public enum TranslationMode
{
    Auto,
    EnglishDictionary,
    ChineseDictionary,
    SentenceTranslation
}

public sealed record Classification(TranslationMode Mode, string DisplayName);

public static partial class TextClassifier
{
    [GeneratedRegex("^[A-Za-z]+(?:[-'][A-Za-z]+)*$")]
    private static partial Regex EnglishWordRegex();

    [GeneratedRegex("^[\\u3400-\\u9fff]{1,4}$")]
    private static partial Regex ChineseWordRegex();

    public static Classification Resolve(string text, TranslationMode requested)
    {
        if (requested != TranslationMode.Auto)
        {
            return requested switch
            {
                TranslationMode.EnglishDictionary => new(requested, "英文词典"),
                TranslationMode.ChineseDictionary => new(requested, "中文词典"),
                _ => new(TranslationMode.SentenceTranslation, "整句翻译")
            };
        }

        if (EnglishWordRegex().IsMatch(text))
        {
            return new(TranslationMode.EnglishDictionary, "英文词典");
        }

        if (ChineseWordRegex().IsMatch(text))
        {
            return new(TranslationMode.ChineseDictionary, "中文词典");
        }

        return new(TranslationMode.SentenceTranslation, "整句翻译");
    }
}

namespace PinnedWindowTranslator.Desktop;

public sealed class AppSettings
{
    public string BaseUrl { get; set; } = "https://api.openai.com/v1";
    public string Model { get; set; } = "gpt-4o-mini";
    public string TargetLanguage { get; set; } = "自动";
    public int TimeoutSeconds { get; set; } = 60;

    public AppSettings Clone() => new()
    {
        BaseUrl = BaseUrl,
        Model = Model,
        TargetLanguage = TargetLanguage,
        TimeoutSeconds = TimeoutSeconds
    };
}

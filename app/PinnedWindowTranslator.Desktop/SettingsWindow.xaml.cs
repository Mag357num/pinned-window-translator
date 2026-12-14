using System.Windows;
using System.Windows.Input;

namespace PinnedWindowTranslator.Desktop;

public partial class SettingsWindow : Window
{
    public AppSettings EditedSettings { get; private set; }
    public string? ApiKey { get; private set; }
    public bool ClearApiKey { get; private set; }

    public SettingsWindow(AppSettings settings, string? currentApiKey)
    {
        InitializeComponent();
        EditedSettings = settings.Clone();
        BaseUrlTextBox.Text = EditedSettings.BaseUrl;
        ModelTextBox.Text = EditedSettings.Model;
        ApiKeyBox.ToolTip = string.IsNullOrWhiteSpace(currentApiKey) ? "尚未保存 API Key" : "已保存 API Key。留空以保留。";
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        var baseUrl = BaseUrlTextBox.Text.Trim();
        var model = ModelTextBox.Text.Trim();
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https"))
        {
            MessageBox.Show(this, "API 地址必须是 http 或 https 地址。", "设置无效", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(model))
        {
            MessageBox.Show(this, "请填写模型 ID。", "设置无效", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        EditedSettings.BaseUrl = baseUrl;
        EditedSettings.Model = model;
        ApiKey = ApiKeyBox.Password.Trim();
        ClearApiKey = ClearApiKeyCheckBox.IsChecked == true;
        DialogResult = true;
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private void CloseButton_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
        {
            DragMove();
        }
    }
}

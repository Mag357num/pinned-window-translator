using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Runtime.InteropServices;

namespace PinnedWindowTranslator.Desktop;

public partial class MainWindow : Window
{
    private readonly SettingsStore _settingsStore = new();
    private readonly CredentialStore _credentialStore = new();
    private AppSettings _settings;
    private TranslationClient _translationClient;
    private CancellationTokenSource? _translationCancellation;
    private bool _isBusy;

    public MainWindow()
    {
        InitializeComponent();
        _settings = _settingsStore.Load();
        _translationClient = new TranslationClient(_settings, _credentialStore);
        InputTextBox.Focus();
        UpdateModeText();
        StatusText.Text = string.IsNullOrWhiteSpace(_credentialStore.Read()) ? "请先配置 API Key" : "就绪";
    }

    private async void TranslateButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isBusy)
        {
            return;
        }

        var input = InputTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(input))
        {
            SetOutput("先输入一个单词或段落。", "等待输入");
            InputTextBox.Focus();
            return;
        }

        var classification = TextClassifier.Resolve(input, GetSelectedMode());
        ModeText.Text = classification.DisplayName;
        SetBusy(true);
        _translationCancellation = new CancellationTokenSource();

        try
        {
            SetOutput("正在请求翻译服务…", "请求中");
            var result = await _translationClient.TranslateAsync(input, classification.Mode, _translationCancellation.Token);
            SetOutput(result, "已完成");
        }
        catch (OperationCanceledException)
        {
            SetOutput("请求已取消。", "已取消");
        }
        catch (Exception ex)
        {
            SetOutput(ex.Message, "请求失败");
        }
        finally
        {
            _translationCancellation.Dispose();
            _translationCancellation = null;
            SetBusy(false);
        }
    }

    private void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isBusy)
        {
            _translationCancellation?.Cancel();
            StatusText.Text = "正在取消";
            return;
        }

        _translationCancellation?.Cancel();
        InputTextBox.Clear();
        OutputTextBox.Clear();
        ModeText.Text = "自动识别";
        StatusText.Text = "就绪";
        InputTextBox.Focus();
    }

    private async void CopyButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(OutputTextBox.Text))
        {
            return;
        }

        try
        {
            Clipboard.SetText(OutputTextBox.Text);
            CopyButton.Content = "✓ 已复制";
            await Task.Delay(1200);
            CopyButton.Content = "▣ 复制";
        }
        catch (ExternalException)
        {
            StatusText.Text = "复制失败";
        }
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SettingsWindow(_settings, _credentialStore.Read())
        {
            Owner = this
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        _settings = dialog.EditedSettings;
        _settingsStore.Save(_settings);
        if (dialog.ClearApiKey)
        {
            _credentialStore.Delete();
        }
        else if (!string.IsNullOrWhiteSpace(dialog.ApiKey))
        {
            _credentialStore.Save(dialog.ApiKey);
        }

        _translationClient = new TranslationClient(_settings, _credentialStore);
        StatusText.Text = "设置已保存";
    }

    private void PinToggleButton_Checked(object sender, RoutedEventArgs e)
    {
        Topmost = true;
        PinToggleButton.ToolTip = "取消置顶";
        StatusText.Text = "已置顶";
    }

    private void PinToggleButton_Unchecked(object sender, RoutedEventArgs e)
    {
        Topmost = false;
        PinToggleButton.ToolTip = "置顶窗口";
        StatusText.Text = "未置顶";
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
        {
            DragMove();
        }
    }

    private void ModeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (IsInitialized)
        {
            UpdateModeText();
        }
    }

    private void InputTextBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.Control)
        {
            TranslateButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            e.Handled = true;
        }
    }

    private TranslationMode GetSelectedMode()
    {
        return (ModeComboBox.SelectedItem as ComboBoxItem)?.Tag?.ToString() switch
        {
            nameof(TranslationMode.EnglishDictionary) => TranslationMode.EnglishDictionary,
            nameof(TranslationMode.ChineseDictionary) => TranslationMode.ChineseDictionary,
            nameof(TranslationMode.SentenceTranslation) => TranslationMode.SentenceTranslation,
            _ => TranslationMode.Auto
        };
    }

    private void UpdateModeText()
    {
        ModeText.Text = GetSelectedMode() switch
        {
            TranslationMode.EnglishDictionary => "英文词典",
            TranslationMode.ChineseDictionary => "中文词典",
            TranslationMode.SentenceTranslation => "整句翻译",
            _ => "自动识别"
        };
    }

    private void SetOutput(string text, string status)
    {
        OutputTextBox.Text = text;
        StatusText.Text = status;
        OutputTextBox.ScrollToHome();
    }

    private void SetBusy(bool busy)
    {
        _isBusy = busy;
        TranslateButton.IsEnabled = !busy;
        ClearButton.IsEnabled = true;
        SettingsButton.IsEnabled = !busy;
        InputTextBox.IsReadOnly = busy;
        ClearButton.Content = busy ? "取消" : "清空";
        TranslateButton.Content = busy ? "翻译中…" : "翻译  ↗";
    }
}

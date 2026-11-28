using System.IO;
using System.Windows;
using System.Windows.Threading;
using FinanveManager.Data.Localization;

namespace FinanveManager.WpfClient.Localization;

/// <summary>Хранит выбранный язык между запусками и обновляет открытые окна.</summary>
public static class LocalizationManager
{
    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "FinanveManager",
        "language.txt");

    private static DispatcherTimer? _timer;

    /// <summary>Срабатывает после смены языка, чтобы модели представления обновили вычисляемые подписи.</summary>
    public static event Action? LanguageChanged;

    public static AppLanguage Current => Loc.Current;

    public static void Initialize()
    {
        Loc.Default = Load();

        if (_timer is not null)
        {
            return;
        }

        _timer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(600)
        };
        _timer.Tick += (_, _) =>
        {
            if (Loc.IsBy)
            {
                RefreshAll();
            }
        };
        _timer.Start();
    }

    public static void SetLanguage(AppLanguage language)
    {
        if (Loc.Current == language)
        {
            RefreshAll();
            return;
        }

        Loc.Default = language;
        Save(language);
        LanguageChanged?.Invoke();
        RefreshAll();
    }

    public static void RefreshAll()
    {
        var app = System.Windows.Application.Current;
        if (app is null)
        {
            return;
        }

        foreach (Window window in app.Windows)
        {
            if (window.IsVisible)
            {
                WpfLocalizer.Apply(window);
            }
        }
    }

    private static AppLanguage Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                return Loc.Parse(File.ReadAllText(SettingsPath).Trim());
            }
        }
        catch
        {
            // Повреждённый файл настроек не должен мешать запуску.
        }

        return AppLanguage.Ru;
    }

    private static void Save(AppLanguage language)
    {
        try
        {
            var directory = Path.GetDirectoryName(SettingsPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(SettingsPath, language == AppLanguage.By ? "be" : "ru");
        }
        catch
        {
            // Настройка языка не критична для работы приложения.
        }
    }
}

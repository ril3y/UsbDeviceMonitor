using System.IO;
using System.Windows;

namespace UsbDeviceMonitor.Wpf.Services;

/// <summary>
/// Manages application themes (light/dark mode).
/// </summary>
public class ThemeManager
{
    private const string LightThemePath = "Resources/LightTheme.xaml";
    private const string DarkThemePath = "Resources/DarkTheme.xaml";
    private const string SettingsKey = "Theme";

    private static ThemeManager? _instance;
    public static ThemeManager Instance => _instance ??= new ThemeManager();

    private ResourceDictionary? _currentTheme;

    public bool IsDarkMode { get; private set; }

    public event EventHandler? ThemeChanged;

    private ThemeManager()
    {
        // Load saved preference
        IsDarkMode = LoadThemePreference();
    }

    /// <summary>
    /// Initializes the theme on application startup.
    /// </summary>
    public void Initialize()
    {
        ApplyTheme(IsDarkMode);
    }

    /// <summary>
    /// Toggles between light and dark mode.
    /// </summary>
    public void ToggleTheme()
    {
        SetTheme(!IsDarkMode);
    }

    /// <summary>
    /// Sets the theme to light or dark mode.
    /// </summary>
    public void SetTheme(bool isDarkMode)
    {
        IsDarkMode = isDarkMode;
        ApplyTheme(isDarkMode);
        SaveThemePreference(isDarkMode);
        ThemeChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ApplyTheme(bool isDarkMode)
    {
        var app = System.Windows.Application.Current;
        if (app == null) return;

        // Find and remove existing theme dictionary
        ResourceDictionary? existingTheme = null;
        foreach (var dict in app.Resources.MergedDictionaries)
        {
            if (dict.Source != null &&
                (dict.Source.OriginalString.Contains("LightTheme.xaml") ||
                 dict.Source.OriginalString.Contains("DarkTheme.xaml")))
            {
                existingTheme = dict;
                break;
            }
        }

        if (existingTheme != null)
        {
            app.Resources.MergedDictionaries.Remove(existingTheme);
        }
        else if (_currentTheme != null)
        {
            app.Resources.MergedDictionaries.Remove(_currentTheme);
        }

        // Load new theme
        var themePath = isDarkMode ? DarkThemePath : LightThemePath;
        _currentTheme = new ResourceDictionary
        {
            Source = new Uri(themePath, UriKind.Relative)
        };

        // Insert theme at the beginning so Icons.xaml can override if needed
        app.Resources.MergedDictionaries.Insert(0, _currentTheme);
    }

    private bool LoadThemePreference()
    {
        try
        {
            var settingsPath = GetSettingsPath();
            if (File.Exists(settingsPath))
            {
                var content = File.ReadAllText(settingsPath);
                return content.Trim().Equals("dark", StringComparison.OrdinalIgnoreCase);
            }
        }
        catch
        {
            // Ignore errors loading preferences
        }
        return false; // Default to light mode
    }

    private void SaveThemePreference(bool isDarkMode)
    {
        try
        {
            var settingsPath = GetSettingsPath();
            var directory = Path.GetDirectoryName(settingsPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }
            File.WriteAllText(settingsPath, isDarkMode ? "dark" : "light");
        }
        catch
        {
            // Ignore errors saving preferences
        }
    }

    private string GetSettingsPath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(appData, "UsbDeviceMonitor", "theme.txt");
    }
}

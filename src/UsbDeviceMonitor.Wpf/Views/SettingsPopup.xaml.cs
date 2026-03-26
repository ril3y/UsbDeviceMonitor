using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using UsbDeviceMonitor.Wpf.Services;

namespace UsbDeviceMonitor.Wpf.Views;

public partial class SettingsPopup : UserControl
{
    public SettingsPopup()
    {
        InitializeComponent();
        UpdateThemeUI();
        ThemeManager.Instance.ThemeChanged += (s, e) => UpdateThemeUI();
    }

    private void UpdateThemeUI()
    {
        var isDark = ThemeManager.Instance.IsDarkMode;
        ThemeToggle.IsChecked = isDark;
        ThemeLabel.Text = isDark ? "Dark Mode" : "Light Mode";

        var iconKey = isDark ? "MoonIcon" : "SunIcon";
        if (System.Windows.Application.Current.TryFindResource(iconKey) is System.Windows.Media.DrawingImage icon)
        {
            ThemeIcon.Source = icon;
        }
    }

    private void ThemeToggle_Click(object sender, RoutedEventArgs e)
    {
        ThemeManager.Instance.ToggleTheme();
    }
}

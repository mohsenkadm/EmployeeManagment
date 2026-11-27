using System.IO;
using System.Windows;
using MaterialDesignThemes.Wpf;

namespace EmployeeManagment.Services;

public static class ThemeService
{
    private static readonly string ThemeFilePath =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "EmployeeManagment", "theme.txt");

    public static bool IsDark { get; private set; }

    public static void Initialize()
    {
        try
        {
            if (File.Exists(ThemeFilePath))
            {
                var value = File.ReadAllText(ThemeFilePath).Trim();
                IsDark = value.Equals("dark", StringComparison.OrdinalIgnoreCase);
            }
        }
        catch
        {
            IsDark = false;
        }

        Apply(IsDark);
    }

    public static void Toggle()
    {
        Apply(!IsDark);
    }

    public static void Apply(bool dark)
    {
        IsDark = dark;
        var app = Application.Current;
        if (app == null) return;

        ApplyMaterialBaseTheme(dark);
        ApplyCustomThemeDictionary(app, dark);
        RefreshOpenWindows(app);

        try
        {
            var dir = Path.GetDirectoryName(ThemeFilePath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(ThemeFilePath, dark ? "dark" : "light");
        }
        catch
        {
            // ignore persistence failures
        }
    }

    private static void RefreshOpenWindows(Application app)
    {
        foreach (Window window in app.Windows)
        {
            if (window.TryFindResource("BgBrush") is System.Windows.Media.Brush bg)
                window.Background = bg;
        }
    }

    private static void ApplyMaterialBaseTheme(bool dark)
    {
        try
        {
            var paletteHelper = new PaletteHelper();
            var theme = paletteHelper.GetTheme();
            theme.SetBaseTheme(dark ? BaseTheme.Dark : BaseTheme.Light);
            theme.SetPrimaryColor((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#2563EB")!);
            theme.SetSecondaryColor((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#6366F1")!);
            paletteHelper.SetTheme(theme);
        }
        catch
        {
            // Material theme may not be ready during early startup
        }
    }

    private static void ApplyCustomThemeDictionary(Application app, bool dark)
    {
        var dicts = app.Resources.MergedDictionaries;
        ResourceDictionary? themeDict = null;
        foreach (var d in dicts)
        {
            if (d.Source != null &&
                (d.Source.OriginalString.Contains("LightTheme.xaml", StringComparison.OrdinalIgnoreCase) ||
                 d.Source.OriginalString.Contains("DarkTheme.xaml", StringComparison.OrdinalIgnoreCase) ||
                 d.Source.OriginalString.Contains("Themes/", StringComparison.OrdinalIgnoreCase)))
            {
                // Prefer exact theme files over any other Themes path
                if (d.Source.OriginalString.Contains("LightTheme.xaml", StringComparison.OrdinalIgnoreCase) ||
                    d.Source.OriginalString.Contains("DarkTheme.xaml", StringComparison.OrdinalIgnoreCase))
                {
                    themeDict = d;
                    break;
                }

                themeDict ??= d;
            }
        }

        var uri = new Uri(
            dark
                ? "pack://application:,,,/Styles/Themes/DarkTheme.xaml"
                : "pack://application:,,,/Styles/Themes/LightTheme.xaml",
            UriKind.Absolute);

        var newDict = new ResourceDictionary { Source = uri };
        if (themeDict != null)
        {
            var index = dicts.IndexOf(themeDict);
            dicts.RemoveAt(index);
            dicts.Insert(index, newDict);
        }
        else
        {
            // Insert after Material defaults so brushes override consistently
            dicts.Add(newDict);
        }
    }
}

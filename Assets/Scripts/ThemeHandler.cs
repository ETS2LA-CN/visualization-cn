using UnityEngine;

public class ThemeHandler : MonoBehaviour
{
    public Theme darkTheme;
    public Theme lightTheme;
    public Theme currentTheme; // This is gotten by other scripts.

    private static ThemeHandler _instance;
    public static ThemeHandler Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<ThemeHandler>();
            }
            return _instance;
        }
    }

    void Start()
    {
        _instance = this; // Cache on start

        // Extract theme parameter from URL
        string themeParam = Application.absoluteURL.Contains("theme=") ? Application.absoluteURL.Split(new[] { "theme=" }, System.StringSplitOptions.None)[1] : "dark";

        if (themeParam == "light")
        {
            currentTheme = lightTheme;
        }
        else
        {
            currentTheme = darkTheme;
        }
    }

    void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
        }
    }
}

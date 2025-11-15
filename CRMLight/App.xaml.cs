using System.Globalization;
using System.Resources;

namespace CRMLight
{
    public partial class App : Application
    {
        public App()
        {
            var cultureName = Preferences.Default.Get("Culture", "en-US");
            var culture = CultureInfo.GetCultureInfo(cultureName);
            CultureInfo.DefaultThreadCurrentCulture = culture;
            CultureInfo.DefaultThreadCurrentUICulture = culture;
            InitializeComponent();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            var window = new Window(new MainPage())
            {
                Title = GetLocalizedTitle()
            };

#if WINDOWS
            // Restore saved window state or use defaults
            var savedWidth = Preferences.Default.Get("WindowWidth", 1200.0);
            var savedHeight = Preferences.Default.Get("WindowHeight", 900.0);
            var wasMaximized = Preferences.Default.Get("WindowMaximized", true);

            window.Width = savedWidth;
            window.Height = savedHeight;
            window.MinimumWidth = 800;
            window.MinimumHeight = 700;

            // Subscribe to window events to save state
            window.Created += (s, e) =>
            {
                if (wasMaximized)
                {
                    // Maximize window on first creation
                    MaximizeWindow(window);
                }
            };

            window.SizeChanged += (s, e) =>
            {
                // Save window size when changed
                if (window.Width > 0 && window.Height > 0)
                {
                    Preferences.Default.Set("WindowWidth", window.Width);
                    Preferences.Default.Set("WindowHeight", window.Height);
                }
            };

            window.Destroying += (s, e) =>
            {
                // Save maximized state when window is closing
                var isMaximized = IsWindowMaximized(window);
                Preferences.Default.Set("WindowMaximized", isMaximized);
            };
#endif

            return window;
        }

#if WINDOWS

        private static void MaximizeWindow(Window window)
        {
            var nativeWindow = window.Handler?.PlatformView as Microsoft.UI.Xaml.Window;
            if (nativeWindow != null)
            {
                var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(nativeWindow);
                var windowId = Microsoft.UI.Win32Interop.GetWindowIdFromWindow(hwnd);
                var appWindow = Microsoft.UI.Windowing.AppWindow.GetFromWindowId(windowId);
                if (appWindow != null)
                {
                    var presenter = appWindow.Presenter as Microsoft.UI.Windowing.OverlappedPresenter;
                    presenter?.Maximize();
                }
            }
        }

        private static bool IsWindowMaximized(Window window)
        {
            var nativeWindow = window.Handler?.PlatformView as Microsoft.UI.Xaml.Window;
            if (nativeWindow != null)
            {
                var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(nativeWindow);
                var windowId = Microsoft.UI.Win32Interop.GetWindowIdFromWindow(hwnd);
                var appWindow = Microsoft.UI.Windowing.AppWindow.GetFromWindowId(windowId);
                if (appWindow != null)
                {
                    var presenter = appWindow.Presenter as Microsoft.UI.Windowing.OverlappedPresenter;
                    return presenter?.State == Microsoft.UI.Windowing.OverlappedPresenterState.Maximized;
                }
            }
            return false;
        }

#endif

        private static string GetLocalizedTitle()
        {
            try
            {
                var rm = new ResourceManager("CRMLight.Resources.Strings", typeof(Resources.Strings).Assembly);
                var culture = CultureInfo.CurrentUICulture;
                var title = rm.GetString("AppWindowTitle", culture);
                return string.IsNullOrWhiteSpace(title) ? "CRMLight" : title;
            }
            catch
            {
                return "CRMLight";
            }
        }
    }
}

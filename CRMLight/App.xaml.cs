using Microsoft.Maui.Storage;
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
            // Set window properties for Windows
            window.Width = 1200;
            window.Height = 800;
            window.MinimumWidth = 800;
            window.MinimumHeight = 600;
#endif

            return window;
        }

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

namespace CRMLight
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            var window = new Window(new MainPage())
            {
                Title = "Cool Runners Loulé - CRM System"
            };

#if WINDOWS
            // Set window icon for Windows
            window.Width = 1200;
            window.Height = 800;
            window.MinimumWidth = 800;
            window.MinimumHeight = 600;
#endif

            return window;
        }
    }
}

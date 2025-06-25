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
#if WINDOWS
            return new Window(new MainPage()) { Title = "CRMLight" };
#else
            throw new PlatformNotSupportedException("This application only supports Windows platform.");
#endif
        }
    }
}

namespace TodoApp
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();

            // Donker thema, zodat open taken wit zijn.
            UserAppTheme = AppTheme.Dark;
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(new AppShell());
        }
    }
}
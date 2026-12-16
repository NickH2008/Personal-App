namespace TodoApp
{
    public partial class HomePage : ContentPage
    {
        public HomePage()
        {
            InitializeComponent();
        }

        // Vraagt bij de eerste keer om toestemming voor meldingen.
        protected override void OnAppearing()
        {
            base.OnAppearing();
            _ = NotificationService.StartAsync();
        }

        private async void OnToDoClicked(object? sender, EventArgs e)
        {
            await Shell.Current.GoToAsync("//ToDoPage");
        }
    }
}

namespace TodoApp
{
    public partial class HomePage : ContentPage
    {
        public HomePage()
        {
            InitializeComponent();
        }

        private async void OnTodoClicked(object? sender, EventArgs e)
        {
            await Shell.Current.GoToAsync("//TodoPage");
        }
    }
}
using TodoApp.Views;

namespace TodoApp
{
    public partial class GroupPage : ContentPage
    {
        public GroupPage(TaskGroup group)
        {
            InitializeComponent();
            BindingContext = group;
        }

        private async void OnTaskTapped(object? sender, TappedEventArgs e)
        {
            if (sender is BindableObject { BindingContext: TaskItem item })
                await Navigation.PushAsync(new TaskPage(item));
        }
    }
}
namespace TodoApp
{
    public partial class TasksViewPage : ContentPage
    {
        public TasksViewPage(TaskGroup group)
        {
            InitializeComponent();
            BindingContext = group;
        }

        private async void OnTaskTapped(object? sender, TappedEventArgs e)
        {
            if (sender is BindableObject { BindingContext: TaskItem item })
                await Navigation.PushAsync(new EditTaskPage(item));
        }
    }
}

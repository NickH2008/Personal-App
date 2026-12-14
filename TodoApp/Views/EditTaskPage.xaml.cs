namespace TodoApp
{
    public partial class TaskPage : ContentPage
    {
        private readonly TaskItem item;

        public TaskPage(TaskItem item)
        {
            InitializeComponent();

            this.item = item;
            BindingContext = item;
        }

        private async void OnSetDeadlineClicked(object? sender, EventArgs e)
        {
            int months = Read(MonthsEntry);
            int days = Read(DaysEntry);
            int hours = Read(HoursEntry);
            int minutes = Read(MinutesEntry);

            if (months + days + hours + minutes == 0)
            {
                await DisplayAlertAsync("Geen tijd", "Vul in hoeveel tijd je hebt.", "OK");
                return;
            }

            item.SetDeadline(months, days, hours, minutes);
            TaskManager.Save();

            MonthsEntry.Text = DaysEntry.Text = HoursEntry.Text = MinutesEntry.Text = string.Empty;
        }

        private void OnClearDeadlineClicked(object? sender, EventArgs e)
        {
            item.ClearDeadline();
            TaskManager.Save();
        }

        // Leeg of ongeldig telt als 0.
        private static int Read(Entry entry) =>
            int.TryParse(entry.Text, out int value) && value > 0 ? value : 0;

        private void OnAddSubTaskClicked(object? sender, EventArgs e)
        {
            string? title = SubTaskEntry.Text?.Trim();

            if (string.IsNullOrEmpty(title))
                return;

            TaskManager.AddSubTask(item, new SubTask { Title = title });
            SubTaskEntry.Text = string.Empty;
        }

        private void OnDeleteSubTaskClicked(object? sender, EventArgs e)
        {
            if (sender is Button { BindingContext: SubTask sub })
                TaskManager.RemoveSubTask(item, sub);
        }
    }
}
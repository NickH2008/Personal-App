namespace TodoApp
{
    public partial class EditTaskPage : ContentPage
    {
        private readonly TaskItem item;

        public EditTaskPage(TaskItem item)
        {
            InitializeComponent();

            this.item = item;
            BindingContext = item;

            // Begin bij de huidige deadline, of anders over een uur.
            DateTime start = item.Deadline is { } deadline && !item.Expired
                ? deadline.ToLocalTime()
                : DateTime.Now.AddHours(1);

            DeadlineDatePicker.MinimumDate = start.Date < DateTime.Today ? start.Date : DateTime.Today;
            DeadlineDatePicker.Date = start.Date;
            DeadlineTimePicker.Time = new TimeSpan(start.Hour, start.Minute, 0);
        }

        // De pickers geven in nieuwere MAUI-versies een nullable waarde, vandaar deze omweg.
        private static DateTime ReadDate(DatePicker picker)
        {
            object? value = picker.Date;
            return value is DateTime date ? date.Date : DateTime.Today;
        }

        private static TimeSpan ReadTime(TimePicker picker)
        {
            object? value = picker.Time;
            return value is TimeSpan time ? time : TimeSpan.Zero;
        }

        private async void OnSetDeadlineClicked(object? sender, EventArgs e)
        {
            // Datum en tijd van het apparaat, daarna omgezet naar UTC voor het opslaan.
            DateTime chosen = ReadDate(DeadlineDatePicker) + ReadTime(DeadlineTimePicker);

            if (chosen <= DateTime.Now)
            {
                await DisplayAlertAsync("Te vroeg", "Kies een moment in de toekomst.", "OK");
                return;
            }

            TaskManager.SetDeadline(item, chosen.ToUniversalTime());
        }

        private void OnClearDeadlineClicked(object? sender, EventArgs e)
        {
            TaskManager.ClearDeadline(item);
        }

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

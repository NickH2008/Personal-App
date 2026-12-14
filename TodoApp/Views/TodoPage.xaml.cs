using TodoApp.Views;

namespace TodoApp
{
    public partial class TodoPage : ContentPage
    {
        // Wat er nu gesleept wordt: een taak of een groep.
        private object? dragged;

        public TodoPage()
        {
            InitializeComponent();

            BindableLayout.SetItemsSource(GroupsLayout, TaskManager.Groups);
            GroupPicker.ItemsSource = TaskManager.Groups;
            GroupPicker.SelectedIndex = 0;
        }

        // ----- Toevoegen -----

        private async void OnNewGroupClicked(object? sender, EventArgs e)
        {
            string? result = await DisplayPromptAsync(
                "Nieuwe groep", "Naam van de groep:", "Maken", "Annuleren");

            string? name = result?.Trim();

            if (string.IsNullOrEmpty(name))
                return;

            // Bestaat de groep al, dan kiezen we die.
            TaskGroup? group = TaskManager.Groups.FirstOrDefault(
                g => g.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

            if (group == null)
            {
                group = new TaskGroup { Name = name };
                TaskManager.AddGroup(group);
            }

            GroupPicker.SelectedItem = group;
        }

        private async void OnAddClicked(object? sender, EventArgs e)
        {
            string? title = NewTodoEntry.Text?.Trim();

            if (string.IsNullOrEmpty(title))
                return;

            if (GroupPicker.SelectedItem is not TaskGroup group)
            {
                await DisplayAlertAsync("Geen groep", "Kies eerst een groep.", "OK");
                return;
            }

            TaskManager.AddTask(group, new TaskItem { Title = title });

            NewTodoEntry.Text = string.Empty;
            SemanticScreenReader.Announce($"{title} toegevoegd aan {group.Name}");
        }

        // Bij gebaren is de afzender soms het gebaar zelf en soms het element.
        private static object? ContextOf(object? sender) =>
            sender is GestureRecognizer gesture
                ? (gesture.Parent as BindableObject)?.BindingContext
                : (sender as BindableObject)?.BindingContext;

        // ----- Openen -----

        private async void OnGroupTapped(object? sender, TappedEventArgs e)
        {
            if (ContextOf(sender) is TaskGroup group)
                await Navigation.PushAsync(new GroupPage(group));
        }

        private async void OnTaskTapped(object? sender, TappedEventArgs e)
        {
            if (ContextOf(sender) is TaskItem item)
                await Navigation.PushAsync(new TaskPage(item));
        }

        private void OnToggleDoneClicked(object? sender, EventArgs e)
        {
            if (sender is Button { BindingContext: TaskGroup group })
                group.ToggleExpanded();
        }

        // ----- Verwijderen -----

        private void OnDeleteClicked(object? sender, EventArgs e)
        {
            if (sender is Button { BindingContext: TaskItem item })
                TaskManager.RemoveTask(item);
        }

        private async void OnDeleteGroupClicked(object? sender, EventArgs e)
        {
            if (sender is not Button { BindingContext: TaskGroup group })
                return;

            // Eerst vragen, want de taken in de groep gaan ook weg.
            bool confirmed = await DisplayAlertAsync(
                "Groep verwijderen",
                $"\"{group.Name}\" en alle taken erin verwijderen?",
                "Verwijderen", "Annuleren");

            if (!confirmed)
                return;

            var selected = GroupPicker.SelectedItem as TaskGroup;
            TaskManager.RemoveGroup(group);
            GroupPicker.SelectedItem = selected == group ? TaskManager.Groups.FirstOrDefault() : selected;
        }

        // ----- Pijltjes -----

        private void OnGroupUpClicked(object? sender, EventArgs e) => StepGroup(sender, -1);

        private void OnGroupDownClicked(object? sender, EventArgs e) => StepGroup(sender, 1);

        private void OnTaskUpClicked(object? sender, EventArgs e)
        {
            if (sender is Button { BindingContext: TaskItem item })
                TaskManager.StepTask(item, -1);
        }

        private void OnTaskDownClicked(object? sender, EventArgs e)
        {
            if (sender is Button { BindingContext: TaskItem item })
                TaskManager.StepTask(item, 1);
        }

        private void StepGroup(object? sender, int direction)
        {
            if (sender is Button { BindingContext: TaskGroup group })
                MoveGroup(group, TaskManager.Groups.IndexOf(group) + direction);
        }

        private void MoveGroup(TaskGroup group, int to)
        {
            // Onthoud welke groep in de keuzelijst stond.
            object? selected = GroupPicker.SelectedItem;
            TaskManager.MoveGroup(group, to);
            GroupPicker.SelectedItem = selected;
        }

        // ----- Slepen -----

        private void OnDragStarting(object? sender, DragStartingEventArgs e)
        {
            dragged = ContextOf(sender);
        }

        // Losgelaten op een taak: de gesleepte taak komt op die plek.
        private void OnDropOnTask(object? sender, DropEventArgs e)
        {
            if (ContextOf(sender) is not TaskItem target)
                return;

            TaskGroup? group = TaskManager.GroupOf(target);

            if (group != null)
                Drop(group, target);
        }

        // Losgelaten op een groep: de taak komt onderaan in die groep.
        private void OnDropOnGroup(object? sender, DropEventArgs e)
        {
            if (ContextOf(sender) is TaskGroup group)
                Drop(group, null);
        }

        private void Drop(TaskGroup group, TaskItem? target)
        {
            object? source = dragged;

            // Meteen leegmaken, zodat een drop maar één keer wordt verwerkt.
            dragged = null;

            if (source == null || source == target)
                return;

            // Pas verplaatsen als het slepen helemaal klaar is.
            Dispatcher.Dispatch(() =>
            {
                if (source is TaskGroup moved)
                {
                    MoveGroup(moved, TaskManager.Groups.IndexOf(group));
                }
                else if (source is TaskItem item)
                {
                    int index = target == null ? group.Tasks.Count : group.Tasks.IndexOf(target);
                    TaskManager.MoveTask(item, group, index);
                }
            });
        }
    }
}
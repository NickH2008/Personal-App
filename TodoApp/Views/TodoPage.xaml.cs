namespace TodoApp
{
    public partial class ToDoPage : ContentPage
    {
        // Wat er nu gesleept wordt: een taak of een groep.
        private object? dragged;

        public ToDoPage()
        {
            InitializeComponent();

            BindableLayout.SetItemsSource(GroupsLayout, TaskManager.Groups);
            GroupPicker.ItemsSource = TaskManager.Groups;
            GroupPicker.SelectedIndex = 0;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            _ = NotificationService.StartAsync();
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
            string? title = NewTaskEntry.Text?.Trim();

            if (string.IsNullOrEmpty(title))
                return;

            if (GroupPicker.SelectedItem is not TaskGroup group)
            {
                await DisplayAlertAsync("Geen groep", "Kies eerst een groep.", "OK");
                return;
            }

            TaskManager.AddTask(group, new TaskItem { Title = title });

            NewTaskEntry.Text = string.Empty;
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
                await Navigation.PushAsync(new TasksViewPage(group));
        }

        private async void OnTaskTapped(object? sender, TappedEventArgs e)
        {
            if (ContextOf(sender) is TaskItem item)
                await Navigation.PushAsync(new EditTaskPage(item));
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

        private void MoveGroup(TaskGroup group, int to)
        {
            // Onthoud welke groep in de keuzelijst stond.
            object? selected = GroupPicker.SelectedItem;
            TaskManager.MoveGroup(group, to);
            GroupPicker.SelectedItem = selected;
        }

        // ----- Slepen -----

        private VisualElement? draggedView;

        private void OnDragStarting(object? sender, DragStartingEventArgs e)
        {
            dragged = ContextOf(sender);

            // Het element dat je vasthoudt wordt doorzichtig, zodat je ziet wat je verplaatst.
            draggedView = (sender as GestureRecognizer)?.Parent as VisualElement;

            if (draggedView != null)
                draggedView.Opacity = 0.4;
        }

        // Klaar met slepen (ook als je loslaat op een plek waar het niet mag).
        private void OnDropCompleted(object? sender, DropCompletedEventArgs e)
        {
            if (draggedView != null)
                draggedView.Opacity = 1;

            draggedView = null;
        }

        // Boven een groep: licht de groep op als je hier kunt loslaten.
        private void OnDragOverGroup(object? sender, DragEventArgs e)
        {
            if (ContextOf(sender) is TaskGroup target && CanDropOn(target))
                Highlight(sender, true);
        }

        private void OnDragLeaveGroup(object? sender, DragEventArgs e)
        {
            Highlight(sender, false);
        }

        // Een taak mag naar een andere groep, een groep mag naar de plek van een andere groep.
        private bool CanDropOn(TaskGroup target) => dragged switch
        {
            TaskGroup group => group != target,
            TaskItem item => TaskManager.GroupOf(item) != target,
            _ => false
        };

        private static void Highlight(object? sender, bool on)
        {
            if ((sender as GestureRecognizer)?.Parent is VisualElement view)
                view.BackgroundColor = on ? Colors.DodgerBlue.WithAlpha(0.25f) : Colors.Transparent;
        }

        private void OnDropOnGroup(object? sender, DropEventArgs e)
        {
            Highlight(sender, false);

            if (ContextOf(sender) is not TaskGroup group)
                return;

            object? source = dragged;

            // Meteen leegmaken, zodat een drop maar één keer wordt verwerkt.
            dragged = null;

            if (source == null)
                return;

            // Pas verplaatsen als het slepen helemaal klaar is.
            Dispatcher.Dispatch(() =>
            {
                if (source is TaskGroup moved)
                    MoveGroup(moved, TaskManager.Groups.IndexOf(group));
                else if (source is TaskItem item)
                    TaskManager.MoveTask(item, group);
            });
        }
    }
}

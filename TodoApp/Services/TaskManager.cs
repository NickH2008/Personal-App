using System.Collections.ObjectModel;
using System.ComponentModel;
using Microsoft.Maui.Dispatching;

namespace TodoApp
{
    // Eén gedeelde lijst voor alle pagina's. Elke wijziging wordt hier opgeslagen.
    public static class TaskManager
    {
        public static ObservableCollection<TaskGroup> Groups { get; }

        private static readonly IDispatcherTimer Timer;

        static TaskManager()
        {
            Groups = new ObservableCollection<TaskGroup>(JsonStorage.Load());

            // Zorg dat er altijd minstens één groep is.
            if (Groups.Count == 0)
                Groups.Add(new TaskGroup { Name = "Algemeen" });

            foreach (TaskItem item in Groups.SelectMany(g => g.Tasks))
                Watch(item);

            UpdateGroupArrows();

            // Elke paar seconden de aftelteksten en deadlines bijwerken.
            Timer = Application.Current!.Dispatcher.CreateTimer();
            Timer.Interval = TimeSpan.FromSeconds(5);
            Timer.Tick += (s, e) => CheckDeadlines();
            Timer.Start();

            Application.Current.Dispatcher.Dispatch(CheckDeadlines);
        }

        public static void Save() => JsonStorage.Save(Groups);

        public static TaskGroup? GroupOf(TaskItem item) =>
            Groups.FirstOrDefault(g => g.Tasks.Contains(item));

        public static void CheckDeadlines()
        {
            foreach (TaskItem item in Groups.SelectMany(g => g.Tasks).ToList())
            {
                item.CheckDeadline();
                item.RefreshTime();
            }
        }

        // ----- Groepen -----

        public static void AddGroup(TaskGroup group)
        {
            Groups.Add(group);
            UpdateGroupArrows();
            Save();
        }

        public static void RemoveGroup(TaskGroup group)
        {
            foreach (TaskItem item in group.Tasks)
                Unwatch(item);

            Groups.Remove(group);
            UpdateGroupArrows();
            Save();
        }

        public static void MoveGroup(TaskGroup group, int to)
        {
            int from = Groups.IndexOf(group);

            if (from < 0 || to < 0 || to >= Groups.Count || from == to)
                return;

            Groups.Move(from, to);
            UpdateGroupArrows();
            Save();
        }

        private static void UpdateGroupArrows()
        {
            for (int i = 0; i < Groups.Count; i++)
                Groups[i].SetPosition(i, Groups.Count);
        }

        // ----- Taken -----

        public static void AddTask(TaskGroup group, TaskItem item)
        {
            Watch(item);
            group.Tasks.Add(item);
            group.Refresh();
            Save();
        }

        public static void RemoveTask(TaskItem item)
        {
            TaskGroup? group = GroupOf(item);

            if (group == null)
                return;

            Unwatch(item);
            group.Tasks.Remove(item);
            group.Refresh();
            Save();
        }

        // Eén stap omhoog (-1) of omlaag (1) binnen open of afgeronde taken.
        public static void StepTask(TaskItem item, int direction)
        {
            TaskGroup? group = GroupOf(item);

            if (group == null)
                return;

            List<TaskItem> visible = item.IsDone ? group.DoneTasks : group.OpenTasks;
            int to = visible.IndexOf(item) + direction;

            if (to >= 0 && to < visible.Count)
                MoveTask(item, group, group.Tasks.IndexOf(visible[to]));
        }

        // Verplaatst een taak naar een plek in dezelfde of een andere groep.
        public static void MoveTask(TaskItem item, TaskGroup target, int index)
        {
            TaskGroup? source = GroupOf(item);

            if (source == null)
                return;

            source.Tasks.Remove(item);
            target.Tasks.Insert(Math.Clamp(index, 0, target.Tasks.Count), item);

            source.Refresh();

            if (source != target)
                target.Refresh();

            Save();
        }

        // ----- Sub-opdrachten -----

        public static void AddSubTask(TaskItem item, SubTask sub)
        {
            sub.PropertyChanged += OnSubTaskChanged;
            item.SubTasks.Add(sub);
            item.RefreshSubTasks();
            Save();
        }

        public static void RemoveSubTask(TaskItem item, SubTask sub)
        {
            sub.PropertyChanged -= OnSubTaskChanged;
            item.SubTasks.Remove(sub);
            item.RefreshSubTasks();
            Save();
        }

        // ----- Wijzigingen volgen -----

        private static void Watch(TaskItem item)
        {
            item.PropertyChanged += OnTaskChanged;

            foreach (SubTask sub in item.SubTasks)
                sub.PropertyChanged += OnSubTaskChanged;
        }

        private static void Unwatch(TaskItem item)
        {
            item.PropertyChanged -= OnTaskChanged;

            foreach (SubTask sub in item.SubTasks)
                sub.PropertyChanged -= OnSubTaskChanged;
        }

        private static void OnTaskChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(TaskItem.IsDone) || sender is not TaskItem item)
                return;

            Save();

            // Even wachten tot de checkbox klaar is, daarna de taak verplaatsen.
            Application.Current!.Dispatcher.Dispatch(() => GroupOf(item)?.Refresh());
        }

        private static void OnSubTaskChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(SubTask.IsDone) || sender is not SubTask sub)
                return;

            Groups.SelectMany(g => g.Tasks)
                  .FirstOrDefault(t => t.SubTasks.Contains(sub))?
                  .RefreshSubTasks();

            Save();
        }
    }
}
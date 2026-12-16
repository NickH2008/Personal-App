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

        // Volgend vrij taaknummer (nodig voor de meldingen).
        private static int nextId;

        static TaskManager()
        {
            Groups = new ObservableCollection<TaskGroup>(JsonStorage.Load());

            // Zorg dat er altijd minstens één groep is.
            if (Groups.Count == 0)
                Groups.Add(new TaskGroup { Name = "Algemeen" });

            // Taken uit een ouder bestand hebben nog geen nummer.
            nextId = Groups.SelectMany(g => g.Tasks).Select(t => t.Id).DefaultIfEmpty(0).Max() + 1;

            bool assigned = false;

            foreach (TaskItem item in Groups.SelectMany(g => g.Tasks))
            {
                if (item.Id == 0)
                {
                    item.Id = nextId++;
                    assigned = true;
                }

                Watch(item);
            }

            if (assigned)
                Save();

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
            Save();
        }

        public static void RemoveGroup(TaskGroup group)
        {
            NotificationService.Cancel(group.Tasks);

            foreach (TaskItem item in group.Tasks)
                Unwatch(item);

            Groups.Remove(group);
            Save();
        }

        public static void MoveGroup(TaskGroup group, int to)
        {
            int from = Groups.IndexOf(group);

            if (from < 0 || to < 0 || to >= Groups.Count || from == to)
                return;

            Groups.Move(from, to);
            Save();
        }

        // ----- Taken -----

        public static void AddTask(TaskGroup group, TaskItem item)
        {
            item.Id = nextId++;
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

            NotificationService.Cancel(new[] { item });

            Unwatch(item);
            group.Tasks.Remove(item);
            group.Refresh();
            Save();
        }

        // Verplaatst een taak naar een andere groep. De plek bepaalt de deadline zelf.
        public static void MoveTask(TaskItem item, TaskGroup target)
        {
            TaskGroup? source = GroupOf(item);

            if (source == null || source == target)
                return;

            source.Tasks.Remove(item);
            target.Tasks.Add(item);

            source.Refresh();
            target.Refresh();
            Save();
        }

        // ----- Deadlines -----

        public static void SetDeadline(TaskItem item, DateTime deadlineUtc)
        {
            item.SetDeadline(deadlineUtc);
            GroupOf(item)?.Refresh();
            Save();
            NotificationService.Sync();
        }

        public static void ClearDeadline(TaskItem item)
        {
            item.ClearDeadline();
            GroupOf(item)?.Refresh();
            Save();
            NotificationService.Sync();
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
            NotificationService.Sync();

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

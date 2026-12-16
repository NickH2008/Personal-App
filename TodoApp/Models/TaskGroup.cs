using System.Text.Json.Serialization;

namespace TodoApp
{
    // Een groep (categorie) met taken.
    public class TaskGroup : Observable
    {
        public string Name { get; set; } = string.Empty;

        public List<TaskItem> Tasks { get; set; } = new();

        // Alles hieronder is alleen voor het scherm en komt niet in de JSON.
        [JsonIgnore]
        public List<TaskItem> AllTasks => OpenTasks.Concat(DoneTasks).ToList();

        [JsonIgnore]
        public List<TaskItem> OpenTasks => Sorted(false);

        [JsonIgnore]
        public List<TaskItem> DoneTasks => Sorted(true);

        [JsonIgnore]
        public bool HasDoneTasks => Tasks.Any(t => t.IsDone);

        [JsonIgnore]
        public bool IsExpanded { get; private set; }

        [JsonIgnore]
        public string DoneHeader => $"{(IsExpanded ? "▼" : "▶")} Afgerond ({Tasks.Count(t => t.IsDone)})";

        // Op resterende tijd: de dichtstbijzijnde deadline bovenaan, zonder deadline onderaan.
        private List<TaskItem> Sorted(bool done) =>
            Tasks.Where(t => t.IsDone == done)
                 .OrderBy(t => t.Deadline ?? DateTime.MaxValue)
                 .ToList();

        // Klapt het blokje met afgeronde taken open of dicht.
        public void ToggleExpanded()
        {
            IsExpanded = !IsExpanded;
            Notify(nameof(IsExpanded));
            Notify(nameof(DoneHeader));
        }

        // Aanroepen als er een taak is toegevoegd, verwijderd, verplaatst, afgevinkt of een deadline kreeg.
        public void Refresh()
        {
            Notify(nameof(AllTasks));
            Notify(nameof(OpenTasks));
            Notify(nameof(DoneTasks));
            Notify(nameof(HasDoneTasks));
            Notify(nameof(DoneHeader));
        }
    }
}

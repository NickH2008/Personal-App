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
        public List<TaskItem> AllTasks => Tasks.ToList();

        [JsonIgnore]
        public List<TaskItem> OpenTasks => Arrange(false);

        [JsonIgnore]
        public List<TaskItem> DoneTasks => Arrange(true);

        [JsonIgnore]
        public bool HasDoneTasks => Tasks.Any(t => t.IsDone);

        [JsonIgnore]
        public bool IsExpanded { get; private set; }

        [JsonIgnore]
        public string DoneHeader => $"{(IsExpanded ? "▼" : "▶")} Afgerond ({Tasks.Count(t => t.IsDone)})";

        [JsonIgnore]
        public bool CanMoveUp { get; private set; }

        [JsonIgnore]
        public bool CanMoveDown { get; private set; }

        // Maakt de lijst met open of afgeronde taken en zet meteen de pijltjes goed.
        private List<TaskItem> Arrange(bool done)
        {
            List<TaskItem> list = Tasks.Where(t => t.IsDone == done).ToList();

            for (int i = 0; i < list.Count; i++)
            {
                list[i].CanMoveUp = i > 0;
                list[i].CanMoveDown = i < list.Count - 1;
                list[i].RefreshArrows();
            }

            return list;
        }

        public void SetPosition(int index, int count)
        {
            CanMoveUp = index > 0;
            CanMoveDown = index < count - 1;
            Notify(nameof(CanMoveUp));
            Notify(nameof(CanMoveDown));
        }

        // Klapt het blokje met afgeronde taken open of dicht.
        public void ToggleExpanded()
        {
            IsExpanded = !IsExpanded;
            Notify(nameof(IsExpanded));
            Notify(nameof(DoneHeader));
        }

        // Aanroepen als er een taak is toegevoegd, verwijderd, verplaatst of afgevinkt.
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
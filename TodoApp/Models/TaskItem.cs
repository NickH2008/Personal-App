using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace TodoApp
{
    // Basis voor objecten die het scherm laten weten dat er iets veranderd is.
    public abstract class Observable : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        protected void Notify([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }

    // Een sub-opdracht van een taak.
    public class SubTask : Observable
    {
        private bool isDone;

        public string Title { get; set; } = string.Empty;

        public bool IsDone
        {
            get => isDone;
            set
            {
                if (isDone == value)
                    return;

                isDone = value;
                Notify();
                Notify(nameof(TitleColor));
                Notify(nameof(Decorations));
            }
        }

        [JsonIgnore]
        public Color TitleColor => IsDone ? Colors.LimeGreen : Colors.White;

        [JsonIgnore]
        public TextDecorations Decorations => IsDone ? TextDecorations.Strikethrough : TextDecorations.None;
    }

    // Eén opdracht. Zo wordt hij ook in het JSON-bestand gezet.
    public class TaskItem : Observable
    {
        private bool isDone;

        public string Title { get; set; } = string.Empty;

        public bool IsDone
        {
            get => isDone;
            set
            {
                if (isDone == value)
                    return;

                isDone = value;

                // Vink je een verlopen taak weer uit, dan vervalt de oude deadline.
                if (!value && Expired)
                {
                    Expired = false;
                    Deadline = null;
                    DeadlineStart = null;
                }

                Notify();
                RefreshLook();
            }
        }

        public List<SubTask> SubTasks { get; set; } = new();

        // Tijden staan in UTC, zodat zomer- en wintertijd niets verschuiven.
        public DateTime? DeadlineStart { get; set; }

        public DateTime? Deadline { get; set; }

        // True als de taak is afgevinkt omdat de deadline voorbij was.
        public bool Expired { get; set; }

        // Alles hieronder is alleen voor het scherm en komt niet in de JSON.
        [JsonIgnore]
        public Color TitleColor => Expired ? Colors.Red : IsDone ? Colors.LimeGreen : Colors.White;

        [JsonIgnore]
        public TextDecorations Decorations => IsDone ? TextDecorations.Strikethrough : TextDecorations.None;

        [JsonIgnore]
        public bool ShowDeadline => Expired || (Deadline != null && !IsDone);

        [JsonIgnore]
        public string DeadlineText
        {
            get
            {
                if (Expired)
                    return "Deadline verlopen";

                if (Deadline == null)
                    return "Geen deadline";

                TimeSpan left = Deadline.Value - DateTime.UtcNow;
                int minutes = Math.Max(0, (int)Math.Ceiling(left.TotalMinutes));

                return $"Nog {minutes / 1440}d {minutes / 60 % 24}u {minutes % 60}m";
            }
        }

        // Meer dan 2/3 van de tijd over: groen. Meer dan 1/3: oranje. Anders rood.
        [JsonIgnore]
        public Color DeadlineColor
        {
            get
            {
                if (Expired || Deadline == null || DeadlineStart == null)
                    return Colors.Red;

                double total = (Deadline.Value - DeadlineStart.Value).TotalSeconds;
                double left = (Deadline.Value - DateTime.UtcNow).TotalSeconds;
                double part = total > 0 ? left / total : 0;

                return part > 2.0 / 3 ? Colors.LimeGreen
                     : part > 1.0 / 3 ? Colors.Orange
                     : Colors.Red;
            }
        }

        [JsonIgnore]
        public bool HasSubTasks => SubTasks.Count > 0;

        [JsonIgnore]
        public string SubTaskText => $"Sub-opdrachten: {SubTasks.Count(s => s.IsDone)}/{SubTasks.Count}";

        [JsonIgnore]
        public List<SubTask> SubTaskList => SubTasks.ToList();

        // Worden door de groep gezet: mag het pijltje zichtbaar zijn?
        [JsonIgnore]
        public bool CanMoveUp { get; set; }

        [JsonIgnore]
        public bool CanMoveDown { get; set; }

        public void SetDeadline(int months, int days, int hours, int minutes)
        {
            DateTime now = DateTime.UtcNow;

            DeadlineStart = now;
            Deadline = now.AddMonths(months).AddDays(days).AddHours(hours).AddMinutes(minutes);

            // Een verlopen taak gaat met een nieuwe deadline weer open.
            if (Expired)
            {
                Expired = false;
                IsDone = false;
            }

            RefreshLook();
        }

        public void ClearDeadline()
        {
            Deadline = null;
            DeadlineStart = null;

            if (Expired)
            {
                Expired = false;
                IsDone = false;
            }

            RefreshLook();
        }

        // Vinkt de taak af als de tijd om is.
        public void CheckDeadline()
        {
            if (!IsDone && Deadline != null && Deadline <= DateTime.UtcNow)
            {
                Expired = true;
                IsDone = true;
            }
        }

        public void RefreshTime()
        {
            Notify(nameof(DeadlineText));
            Notify(nameof(DeadlineColor));
        }

        public void RefreshLook()
        {
            Notify(nameof(TitleColor));
            Notify(nameof(Decorations));
            Notify(nameof(ShowDeadline));
            RefreshTime();
        }

        public void RefreshSubTasks()
        {
            Notify(nameof(SubTaskList));
            Notify(nameof(HasSubTasks));
            Notify(nameof(SubTaskText));
        }

        public void RefreshArrows()
        {
            Notify(nameof(CanMoveUp));
            Notify(nameof(CanMoveDown));
        }
    }
}
using System.Text.Json.Serialization;

namespace TodoApp
{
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
}

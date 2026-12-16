namespace TodoApp
{
    public record PlannedNotification(int Id, DateTime TimeUtc, string Title, string Body);

    // Bepaalt wanneer er voor een taak meldingen komen en wat erin staat.
    public static class NotificationPlanner
    {
        // Elke taak kan vier meldingen hebben: 1 = 2/3 over, 2 = 1/3 over, 3 = dag ervoor, 4 = uur ervoor.
        public static readonly int[] Kinds = { 1, 2, 3, 4 };

        public static int IdFor(TaskItem item, int kind) => item.Id * 10 + kind;

        public static List<PlannedNotification> Plan(TaskItem item, DateTime nowUtc)
        {
            var result = new List<PlannedNotification>();

            if (item.IsDone || item.Id == 0 ||
                item.Deadline is not { } deadline || item.DeadlineStart is not { } start)
                return result;

            long total = (deadline - start).Ticks;

            var candidates = new (int Kind, DateTime Time)[]
            {
                (1, start.AddTicks(total / 3)),
                (2, start.AddTicks(total * 2 / 3)),
                (3, deadline.AddDays(-1)),
                (4, deadline.AddHours(-1))
            };

            foreach (var (kind, time) in candidates)
            {
                // Niet in het verleden en niet pas na de deadline.
                if (time <= nowUtc.AddSeconds(10) || time >= deadline)
                    continue;

                // De dag- en uurmelding vervallen als ze bijna samenvallen met een eerdere melding.
                if (kind >= 3 && result.Any(p => Math.Abs((p.TimeUtc - time).TotalMinutes) < 5))
                    continue;

                // Dezelfde taak en deadline geven altijd dezelfde tekst, ook na een herstart.
                var rng = new Random(Seed(item, kind, deadline));
                string text = NotificationTexts.Pick(kind, rng);

                result.Add(new PlannedNotification(
                    IdFor(item, kind),
                    time,
                    item.Title,
                    $"{text}\n⏳ {Describe(deadline - time)}"));
            }

            return result;
        }

        private static int Seed(TaskItem item, int kind, DateTime deadline) =>
            unchecked(item.Id * 7919 + kind * 104729 + (int)(deadline.Ticks / TimeSpan.TicksPerSecond % 1000003));

        // Bijvoorbeeld "Nog 2 dagen 8 uur over" of "Nog 45 min over".
        public static string Describe(TimeSpan left)
        {
            int minutes = Math.Max(0, (int)Math.Round(left.TotalMinutes));
            int days = minutes / 1440;
            int hours = minutes / 60 % 24;
            int mins = minutes % 60;

            var parts = new List<string>();

            if (days > 0)
                parts.Add(days == 1 ? "1 dag" : $"{days} dagen");

            if (hours > 0)
                parts.Add($"{hours} uur");

            if (mins > 0 && days == 0)
                parts.Add($"{mins} min");

            return parts.Count == 0 ? "Bijna geen tijd meer" : $"Nog {string.Join(" ", parts)} over";
        }
    }
}

using System.Text.Json;

namespace TodoApp
{
    // Leest en schrijft de groepen en taken als JSON.
    public static class JsonStorage
    {
        private static readonly string FilePath =
            Path.Combine(FileSystem.AppDataDirectory, "todos.json");

        private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

        // Zo ziet de bovenkant van het JSON-bestand eruit.
        private class SaveData
        {
            public List<TaskGroup> Groups { get; set; } = new();
        }

        public static List<TaskGroup> Load()
        {
            if (!File.Exists(FilePath))
                return new List<TaskGroup>();

            try
            {
                string json = File.ReadAllText(FilePath);

                // Oud bestand (alleen een lijst met taken): zet alles in "Algemeen".
                if (json.TrimStart().StartsWith('['))
                {
                    var tasks = JsonSerializer.Deserialize<List<TaskItem>>(json) ?? new();
                    return new List<TaskGroup> { new() { Name = "Algemeen", Tasks = tasks } };
                }

                return JsonSerializer.Deserialize<SaveData>(json)?.Groups ?? new();
            }
            catch (JsonException)
            {
                // Bestand is beschadigd: bewaar een kopie en begin opnieuw.
                File.Copy(FilePath, FilePath + ".bak", overwrite: true);
                return new List<TaskGroup>();
            }
        }

        public static void Save(IEnumerable<TaskGroup> groups)
        {
            var data = new SaveData { Groups = groups.ToList() };
            File.WriteAllText(FilePath, JsonSerializer.Serialize(data, Options));
        }
    }
}

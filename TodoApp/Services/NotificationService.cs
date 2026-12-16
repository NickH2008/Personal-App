using System.Diagnostics;
#if ANDROID || IOS
using Plugin.LocalNotification;
using Plugin.LocalNotification.Core.Models;
#endif

namespace TodoApp
{
    // Plant de meldingen in via het besturingssysteem. Dat geeft ze ook af als de app dicht is.
    public static class NotificationService
    {
        // iOS onthoudt maximaal 64 geplande meldingen, dus daar plannen we de eerstvolgende.
#if IOS
        private const int MaxScheduled = 60;
#else
        private const int MaxScheduled = int.MaxValue;
#endif

        private static readonly SemaphoreSlim Gate = new(1, 1);
        private static bool started;

        // Vraagt één keer toestemming en plant daarna alles in.
        public static async Task StartAsync()
        {
            if (started)
                return;

            started = true;

#if ANDROID || IOS
            try
            {
                if (!await LocalNotificationCenter.Current.AreNotificationsEnabled())
                {
                    try
                    {
                        // Op Android vragen we ook om meldingen op de exacte minuut.
                        await LocalNotificationCenter.Current.RequestNotificationPermission(
                            new NotificationPermission { Android = { RequestPermissionToScheduleExactAlarm = true } });
                    }
                    catch (NullReferenceException)
                    {
                        await LocalNotificationCenter.Current.RequestNotificationPermission();
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex);
            }
#endif

            await SyncAsync();
        }

        // Plant alle meldingen opnieuw in op basis van de huidige taken.
        public static void Sync() => _ = SyncAsync();

        public static async Task SyncAsync()
        {
            await Gate.WaitAsync();

            try
            {
                List<TaskItem> tasks = TaskManager.Groups.SelectMany(g => g.Tasks).ToList();

                Cancel(tasks);

                List<PlannedNotification> plans = tasks
                    .SelectMany(t => NotificationPlanner.Plan(t, DateTime.UtcNow))
                    .OrderBy(p => p.TimeUtc)
                    .Take(MaxScheduled)
                    .ToList();

                foreach (PlannedNotification plan in plans)
                    await ScheduleAsync(plan);
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex);
            }
            finally
            {
                Gate.Release();
            }
        }

        // Haalt alle geplande meldingen van deze taken weg.
        public static void Cancel(IEnumerable<TaskItem> items)
        {
#if ANDROID || IOS
            try
            {
                int[] ids = items
                    .Where(t => t.Id != 0)
                    .SelectMany(t => NotificationPlanner.Kinds.Select(k => NotificationPlanner.IdFor(t, k)))
                    .ToArray();

                if (ids.Length > 0)
                    LocalNotificationCenter.Current.Cancel(ids);
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex);
            }
#endif
        }

        private static async Task ScheduleAsync(PlannedNotification plan)
        {
#if ANDROID || IOS
            var request = new NotificationRequest
            {
                NotificationId = plan.Id,
                Title = plan.Title,
                Description = plan.Body,
                Schedule = new NotificationRequestSchedule
                {
                    NotifyTime = new DateTimeOffset(plan.TimeUtc.ToLocalTime())
                }
            };

            await LocalNotificationCenter.Current.Show(request);
#else
            await Task.CompletedTask;
#endif
        }
    }
}

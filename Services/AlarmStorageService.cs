using System.Text.Json;
using AlarmTray.MAUI.Models;

namespace AlarmTray.MAUI.Services
{
    public static class AlarmStorageService
    {
        private static string FilePath => Path.Combine(FileSystem.AppDataDirectory, "alarms.json");

        public static async Task SaveAlarmsAsync(List<AlarmModel> alarms)
        {
            try
            {
                var json = JsonSerializer.Serialize(alarms);
                await File.WriteAllTextAsync(FilePath, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error saving alarms: {ex.Message}");
            }
        }

        public static async Task<List<AlarmModel>> LoadAlarmsAsync()
        {
            try
            {
                if (!File.Exists(FilePath))
                    return new List<AlarmModel>();

                var json = await File.ReadAllTextAsync(FilePath);
                return JsonSerializer.Deserialize<List<AlarmModel>>(json) ?? new List<AlarmModel>();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading alarms: {ex.Message}");
                return new List<AlarmModel>();
            }
        }
    }
}

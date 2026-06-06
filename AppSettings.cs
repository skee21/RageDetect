using System.IO;
using System.Text.Json;

namespace RageDetect
{
    public class AppSettings
    {
        public OverlayPosition Position { get; set; } = OverlayPosition.BottomRight;

        private static string DefaultPath =>
            Path.Combine(AppContext.BaseDirectory, "settings.json");

        public void Save(string? path = null)
        {
            var json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(path ?? DefaultPath, json);
        }

        public static AppSettings Load(string? path = null)
        {
            var filePath = path ?? DefaultPath;
            if (!File.Exists(filePath))
                return new AppSettings();

            try
            {
                var json = File.ReadAllText(filePath);
                return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
            }
            catch
            {
                return new AppSettings();
            }
        }
    }
}

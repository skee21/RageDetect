using System.IO;
using System.Text.Json;

namespace RageDetect
{
    public class CalibrationData
    {
        public double BaselineRms { get; set; }
        public double LoudRms { get; set; }
        public double Threshold { get; set; }

        private static string DefaultPath =>
            Path.Combine(AppContext.BaseDirectory, "calibration.json");

        public void Save(string? path = null)
        {
            var json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(path ?? DefaultPath, json);
        }

        public static CalibrationData? Load(string? path = null)
        {
            var filePath = path ?? DefaultPath;
            if (!File.Exists(filePath))
                return null;

            var json = File.ReadAllText(filePath);
            return JsonSerializer.Deserialize<CalibrationData>(json);
        }

        public static bool Exists(string? path = null) =>
            File.Exists(path ?? DefaultPath);
    }
}

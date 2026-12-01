using LostTechApi.Models;
using System.Text.Json;

namespace LostTechApi.Storage
{
    public static class EquipmentStorage
    {
        private const string FilePath = "equipment.json";

        public static List<Equipment> Load()
        {
            if (!File.Exists(FilePath)) return new List<Equipment>();
            string json = File.ReadAllText(FilePath);
            return JsonSerializer.Deserialize<List<Equipment>>(json)
                   ?? new List<Equipment>();
        }

        public static void Save(List<Equipment> items)
        {
            var options = new JsonSerializerOptions { WriteIndented = true };
            string json = JsonSerializer.Serialize(items, options);
            File.WriteAllText(FilePath, json);
        }
    }
}

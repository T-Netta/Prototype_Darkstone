using System.Collections.Generic;

namespace Darkstone.Source.Data
{
    public class SaveData
    {
        // Vector2 doesn't serialize well, so we use floats
        public float PlayerX { get; set; }
        public float PlayerY { get; set; }
        public List<MonsterSaveEntry> Party { get; set; } = new List<MonsterSaveEntry>();
    }

    public class MonsterSaveEntry
    {
        public string Name { get; set; } = string.Empty;
        public int CurrentHealth { get; set; }
    }
}
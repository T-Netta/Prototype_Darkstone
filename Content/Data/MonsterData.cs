using System.Collections.Generic;

namespace Darkstone.Source.Data
{
    
         public enum Archetype
    {
        Corporeal,
        Semicorporeal,
        Incorporeal
    }
        public class MonsterData
    {
        public string Name { get; set; } = string.Empty;
        public int Health { get; set; }
        public int Attack { get; set; }
        public int Defense { get; set; }
        public int Speed { get; set; }
        public Archetype Archetype { get; set; } // Changed from Element
       
       
        //public List<string> Moves { get; set; } = new List<string>();
    }

    public class MonsterCollection
    {
        public List<MonsterData> Monsters { get; set; } = new List<MonsterData>();
    }
}
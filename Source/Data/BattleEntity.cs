namespace Darkstone.Source.Data
{
    public class BattleEntity
    {
        public MonsterData BaseData { get; private set; }
        public string Name { get; set; }
        public int MaxHp { get; set; }
        public int CurrentHp { get; set; }
        public int Attack { get; set; }
        public int Defense { get; set; }
        public int Speed { get; set; }
        public Archetype Archetype { get; set; }
        
        public bool IsAlive => CurrentHp > 0;

        // Constructor that converts the JSON data into a live entity
        public BattleEntity(MonsterData data)
        {
            BaseData = data;
            Name = data.Name;
            MaxHp = data.Health;
            CurrentHp = data.Health;
            Attack = data.Attack;
            Defense = data.Defense;
            Speed = data.Speed;
            Archetype = data.Archetype;
        }

        // Helper to check if the monster is still standing
    }
}
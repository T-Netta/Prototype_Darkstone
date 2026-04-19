using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Darkstone.Source.Data;

namespace Darkstone.Source.States
{
    public class StarterState : IGameState
    {
        private readonly Game1 _game;
        private int _selectedIndex = 0;
        private string[] _options = { "Banshee", "Demon" };
        private bool _inputLocked = true;

        public StarterState(Game1 game) => _game = game;

        public void Update(GameTime gameTime)
        {
            var kstate = Keyboard.GetState();
            if (kstate.GetPressedKeyCount() == 0) _inputLocked = false;
            if (_inputLocked) return;

            if (kstate.IsKeyDown(Keys.Left)) { _selectedIndex = 0; _inputLocked = true; }
            if (kstate.IsKeyDown(Keys.Right)) { _selectedIndex = 1; _inputLocked = true; }

            if (kstate.IsKeyDown(Keys.Enter))
            {
                // Assign the starter
                var library = _game._monsterLibrary.Monsters;
                var choice = library.Find(m => m.Name == _options[_selectedIndex]);
                
                _game.PlayerReference.Collection.Clear();
                _game.PlayerReference.AddMonster(new MonsterData { 
                    Name = choice.Name, 
                    Health = choice.Health,
                    Archetype = choice.Archetype 
                });

                _game.ChangeState(Game1.GameState.Overworld);
            }
        }

        public void Draw(SpriteBatch sb)
        {
            _game.GraphicsDevice.Clear(Color.DarkSlateBlue);
            sb.Begin();
            sb.DrawString(_game.GetFont(), "CHOOSE YOUR STARTER", new Vector2(450, 200), Color.White);
            
            for(int i = 0; i < _options.Length; i++)
            {
                Color c = (i == _selectedIndex) ? Color.Yellow : Color.Gray;
                sb.DrawString(_game.GetFont(), _options[i], new Vector2(400 + (i * 300), 400), c);
            }
            sb.End();
        }
    }
}
using System.IO; // Added for File.Exists check
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Darkstone.Source.States
{
    public class MainMenuState : IGameState
    {
        #region 1. Fields & Properties
        private readonly Game1 _game;
        private readonly SpriteFont _font;
        private readonly Texture2D _pixel;
        private readonly string[] _options = { "New Game", "Load Game", "Exit" };
        private int _selectedIndex = 0;
        private bool _inputLocked = true; 
        #endregion

        #region 2. Constructor
        public MainMenuState(Game1 game)
        {
            _game = game;
            _font = _game.GetFont();
            _pixel = new Texture2D(_game.GraphicsDevice, 1, 1);
            _pixel.SetData(new[] { Color.White });
        }
        #endregion

        #region 3. Update Logic
        public void Update(GameTime gameTime)
        {
            var kstate = Keyboard.GetState();
            
            // Unlock input once all keys are released
            if (kstate.GetPressedKeyCount() == 0) _inputLocked = false;
            if (_inputLocked) return;

            // Menu Navigation
            if (kstate.IsKeyDown(Keys.Down)) 
            { 
                _selectedIndex = (_selectedIndex + 1) % _options.Length; 
                _inputLocked = true; 
            }
            if (kstate.IsKeyDown(Keys.Up)) 
            { 
                _selectedIndex = (_selectedIndex - 1 + _options.Length) % _options.Length; 
                _inputLocked = true; 
            }

            // Selection Logic
            if (kstate.IsKeyDown(Keys.Enter))
            {
                HandleSelection();
                _inputLocked = true;
            }
        }

        private void HandleSelection()
        {
            switch (_selectedIndex)
            {
                case 0: // New Game
                    _game.ShouldLoadSave = false;
                    _game.ChangeState(Game1.GameState.Starter);
                    break;

                case 1: // Load Game
                    // Only switch if the save file actually exists
                    string savePath = Path.Combine(System.AppDomain.CurrentDomain.BaseDirectory, "savegame.json");
                    if (File.Exists(savePath))
                    {
                        _game.ShouldLoadSave = true;
                        _game.ChangeState(Game1.GameState.Overworld);
                    }
                    break;

                case 2: // Exit
                    _game.Exit();
                    break;
            }
        }
        #endregion

        #region 4. Draw Logic
        public void Draw(SpriteBatch sb)
        {
            _game.GraphicsDevice.Clear(Color.Black);
            sb.Begin();

            // Title
            sb.DrawString(_font, "DARKSTONE", new Vector2(500, 150), Color.Crimson, 0, Vector2.Zero, 3f, SpriteEffects.None, 0);

            // Options
            for (int i = 0; i < _options.Length; i++)
            {
                Color c = (i == _selectedIndex) ? Color.Yellow : Color.White;
                
                // Visual feedback: if it's "Load Game" and no save exists, make it gray
                if (i == 1 && !File.Exists(Path.Combine(System.AppDomain.CurrentDomain.BaseDirectory, "savegame.json")))
                {
                    c = Color.DarkGray;
                }

                sb.DrawString(_font, _options[i], new Vector2(550, 350 + (i * 50)), c);
            }

            sb.End();
        }
        #endregion
    }
}
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Darkstone.Source.UI
{
    public class GeneralMenu
    {
        #region 1. Fields
        private readonly string[] _options = { "Resume", "Party", "Heal Party", "Save Game", "Quit to Menu" };
        private int _selectedIndex = 0;
        private readonly SpriteFont _font;
        private readonly Texture2D _pixel;
        #endregion

        #region 2. Constructor
        public GeneralMenu(SpriteFont font, Texture2D pixel)
        {
            _font = font;
            _pixel = pixel;
        }
        #endregion

        #region 3. Logic
        public string? Update(KeyboardState kstate, ref bool inputLocked)
        {
            // Unlock input if no keys are held
            if (kstate.GetPressedKeyCount() == 0) inputLocked = false;
            if (inputLocked) return null;

            // Navigation
            if (kstate.IsKeyDown(Keys.Down))
            {
                _selectedIndex = (_selectedIndex + 1) % _options.Length;
                inputLocked = true;
            }
            if (kstate.IsKeyDown(Keys.Up))
            {
                _selectedIndex = (_selectedIndex - 1 + _options.Length) % _options.Length;
                inputLocked = true;
            }

            // Selection
            if (kstate.IsKeyDown(Keys.Enter))
            {
                inputLocked = true;
                return _options[_selectedIndex];
            }

            return null;
        }
        #endregion

        #region 4. Draw
        public void Draw(SpriteBatch sb)
        {
            // Define menu box dimensions
            Rectangle menuBox = new Rectangle(500, 200, 280, 250);

            // Draw Background Shadow/Border
            sb.Draw(_pixel, new Rectangle(menuBox.X - 4, menuBox.Y - 4, menuBox.Width + 8, menuBox.Height + 8), Color.Black * 0.8f);
            sb.Draw(_pixel, menuBox, new Color(30, 30, 45)); // Dark blue-ish grey

            // Draw Options
            for (int i = 0; i < _options.Length; i++)
            {
                bool isSelected = (i == _selectedIndex);
                Color textColor = isSelected ? Color.Yellow : Color.LightGray;
                string text = isSelected ? $"> {_options[i]}" : _options[i];

                Vector2 position = new Vector2(menuBox.X + 30, menuBox.Y + 40 + (i * 50));
                sb.DrawString(_font, text, position, textColor);
            }
        }
        #endregion
    }
}
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Darkstone.Source.Data;
using Darkstone.Source.Entities;

namespace Darkstone.Source.UI
{
    public class PartyMenu
    {
        private readonly Player _player;
        private readonly SpriteFont _font;
        private readonly Texture2D _pixel;
        private int _selectedIndex = 0;

        public PartyMenu(Player player, SpriteFont font, Texture2D pixel)
        {
            _player = player;
            _font = font;
            _pixel = pixel;
        }

public MonsterData? Update(KeyboardState kstate, ref bool inputLocked)
{
    if (_player.Collection.Count == 0) return null;

    if (kstate.GetPressedKeyCount() == 0) inputLocked = false;
    if (inputLocked) return null;

    // Navigation logic (Down)
    if (kstate.IsKeyDown(Keys.Down))
    {
        _selectedIndex = (_selectedIndex + 1) % _player.Collection.Count;
        inputLocked = true;
    }
    // Navigation logic (Up)
    else if (kstate.IsKeyDown(Keys.Up))
    {
        _selectedIndex = (_selectedIndex - 1 + _player.Collection.Count) % _player.Collection.Count;
        inputLocked = true;
    }

    // Selection Logic
    if (kstate.IsKeyDown(Keys.Enter))
    {
        // Check if the monster is alive before allowing the switch
        if (_player.Collection[_selectedIndex].Health > 0)
        {
            inputLocked = true;
            return _player.Collection[_selectedIndex];
        }
        else
        {
            // You could add a console log or sound effect here 
            // to tell the player "This monster is fainted!"
            inputLocked = true; 
        }
    }

    return null;
}
        public void Draw(SpriteBatch sb)
        {
            sb.Draw(_pixel, new Rectangle(0, 0, 1280, 720), Color.Black * 0.6f);

            Rectangle menuRect = new Rectangle(440, 100, 400, 440);
            sb.Draw(_pixel, menuRect, Color.LightGray);
            sb.Draw(_pixel, new Rectangle(menuRect.X + 2, menuRect.Y + 2, menuRect.Width - 4, menuRect.Height - 4), new Color(20, 20, 40));

            sb.DrawString(_font, "--- PARTY ---", new Vector2(560, 120), Color.Cyan);

            if (_player.Collection.Count == 0)
            {
                sb.DrawString(_font, "No monsters in party!", new Vector2(480, 200), Color.Red);
            }

           for (int i = 0; i < _player.Collection.Count; i++)
{
    // 1. Determine the status of the monster
    bool isFainted = _player.Collection[i].Health <= 0;
    bool isSelected = i == _selectedIndex;

    // 2. Choose color based on status: Red if fainted, Yellow if selected, Gray otherwise
    Color textColor;
    if (isFainted) textColor = Color.Red * 0.6f; // Dimmed red for fainted
    else if (isSelected) textColor = Color.Yellow;
    else textColor = Color.Gray;

    Vector2 textPos = new Vector2(480, 170 + (i * 40));

    // 3. Draw the selection highlight box (Only if not fainted and is selected)
    if (isSelected)
    {
        // Change highlight color if you're hovering over a fainted one to show "Cannot Select"
        Color highlightBox = isFainted ? Color.Red * 0.2f : Color.White * 0.1f;
        sb.Draw(_pixel, new Rectangle(460, (int)textPos.Y - 5, 360, 30), highlightBox);
    }

    // 4. Update the text string to show status
    string hpStatus = isFainted ? "FAINTED" : $"HP: {_player.Collection[i].Health}";
    sb.DrawString(_font, $"{_player.Collection[i].Name} ({hpStatus})", textPos, textColor);
}

            sb.DrawString(_font, "[ENTER] Switch   [ESC] Back", new Vector2(480, 500), Color.White * 0.7f);
        }
    }
}
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Darkstone.Source.States;

public interface IGameState
{
    void Update(GameTime gameTime);
    void Draw(SpriteBatch spriteBatch);
}
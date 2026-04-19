using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Darkstone;

public abstract class Entity
{
    public Vector2 Position;
    protected Texture2D? Texture;

    public abstract void Update(GameTime gameTime);
    
    public virtual void Draw(SpriteBatch spriteBatch)
    {
        if (Texture != null)
            spriteBatch.Draw(Texture, Position, Color.White);
    }
}
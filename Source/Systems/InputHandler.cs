using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Darkstone;

public static class InputHandler
{
    public static Vector2 GetMovementDirection()
    {
        var state = Keyboard.GetState();
        var direction = Vector2.Zero;

        if (state.IsKeyDown(Keys.W) || state.IsKeyDown(Keys.Up)) direction.Y -= 1;
        if (state.IsKeyDown(Keys.S) || state.IsKeyDown(Keys.Down)) direction.Y += 1;
        if (state.IsKeyDown(Keys.A) || state.IsKeyDown(Keys.Left)) direction.X -= 1;
        if (state.IsKeyDown(Keys.D) || state.IsKeyDown(Keys.Right)) direction.X += 1;

        // Prevent diagonal movement from being faster
        if (direction != Vector2.Zero) direction.Normalize();
        
        return direction;
    }
} 
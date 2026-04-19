using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended.Tiled;
using Darkstone.Source.Data;

namespace Darkstone.Source.Entities
{
    public class Player : Entity
    {
        #region 1. Fields & Properties
        // Movement
        private readonly float _speed = 200f;
        private const int TileSize = 32;
        public bool IsMoving { get; private set; }

        // Animation Logic
        private Texture2D _spriteSheet;
        private Point _frameSize = new Point(64, 64);
        private Point _currentFrame = new Point(0, 10); // Start at Frame 0, Row 10 (Down)
        private float _frameTimer = 0f;
        private float _frameTime = 0.1f;               // Speed of steps
        private int _animRow = 10;                     // Tracks direction row

        // Data
        public List<MonsterData> Collection { get; private set; } = new List<MonsterData>();
        #endregion

        #region 2. Constructor
        public Player(Texture2D texture, Vector2 startPos)
        {
            _spriteSheet = texture;
            Position = startPos;
        }
        #endregion

        #region 3. Collection Management
        public void AddMonster(MonsterData monster)
        {
            Collection.Add(monster);
            // Using Diagnostics for silent terminals
            System.Diagnostics.Debug.WriteLine($"[COLLECTION] Captured {monster.Name}!");
        }
        #endregion

        #region 4. Update Logic
        public override void Update(GameTime gameTime) { /* Required by base */ }

        public void Update(GameTime gameTime, TiledMap map)
        {
            Vector2 direction = InputHandler.GetMovementDirection();
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            
            IsMoving = direction != Vector2.Zero;

            if (IsMoving)
            {
                MoveWithCollision(direction * _speed * dt, map);
            }

            // Always update animation to handle idle vs moving
            UpdateAnimation(gameTime, direction);
        }

        private void UpdateAnimation(GameTime gameTime, Vector2 direction)
        {
            if (!IsMoving)
            {
                _currentFrame.X = 0; // Return to idle standing pose
                _frameTimer = 0;
                return;
            }

            // LPC Row Mapping: 8=Up, 9=Left, 10=Down, 11=Right
            if (direction.Y < 0) _animRow = 8;
            else if (direction.Y > 0) _animRow = 10;
            else if (direction.X < 0) _animRow = 9;
            else if (direction.X > 0) _animRow = 11;

            _currentFrame.Y = _animRow;

            // Step through walk cycle (Frames 1-8)
            _frameTimer += (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (_frameTimer >= _frameTime)
            {
                _frameTimer = 0;
                _currentFrame.X++;
                
                if (_currentFrame.X > 8) _currentFrame.X = 1; 
            }
        }
        #endregion

        #region 5. Collision & Physics
        private void MoveWithCollision(Vector2 velocity, TiledMap map)
        {
            // X-axis Move
            Vector2 nextPosX = new Vector2(Position.X + velocity.X, Position.Y);
            if (!IsCollisionAt(nextPosX, map)) Position.X = nextPosX.X;

            // Y-axis Move
            Vector2 nextPosY = new Vector2(Position.X, Position.Y + velocity.Y);
            if (!IsCollisionAt(nextPosY, map)) Position.Y = nextPosY.Y;
        }

        private bool IsCollisionAt(Vector2 newPos, TiledMap map)
        {
            var obstacleLayer = map.GetLayer<TiledMapTileLayer>("Obstacles");
            if (obstacleLayer == null) return false;

            // Keep the hit-box centered on the bottom half of the 64x64 sprite
            float padSide = 8f;
            float padTop = 16f; 

            float left = newPos.X + padSide;
            float right = newPos.X + TileSize - padSide;
            float top = newPos.Y + padTop;
            float bottom = newPos.Y + TileSize;

            return IsTileBlocked(left, top, map, obstacleLayer) ||
                   IsTileBlocked(right, top, map, obstacleLayer) ||
                   IsTileBlocked(left, bottom, map, obstacleLayer) ||
                   IsTileBlocked(right, bottom, map, obstacleLayer);
        }

        private bool IsTileBlocked(float x, float y, TiledMap map, TiledMapTileLayer layer)
        {
            ushort tx = (ushort)(x / TileSize);
            ushort ty = (ushort)(y / TileSize);

            if (layer.TryGetTile(tx, ty, out TiledMapTile? tile) && tile.HasValue && !tile.Value.IsBlank)
            {
                return true; // Simplified: if tile exists on Obstacle layer, it blocks
            }
            return false;
        }
        #endregion

        #region 6. Draw
        public override void Draw(SpriteBatch spriteBatch)
        {
            Rectangle sourceRect = new Rectangle(
                _currentFrame.X * _frameSize.X,
                _currentFrame.Y * _frameSize.Y,
                _frameSize.X,
                _frameSize.Y
            );

            // Center the 64x64 sprite over the 32x32 collision area
            // We shift it left by 16 and up by 32
            Vector2 originOffset = new Vector2(16, 32);

            spriteBatch.Draw(
                _spriteSheet,
                Position - originOffset,
                sourceRect,
                Color.White
            );
        }
        #endregion
    }
}
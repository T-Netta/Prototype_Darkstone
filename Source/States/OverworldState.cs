using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended;
using MonoGame.Extended.Tiled;
using MonoGame.Extended.Tiled.Renderers;
using Darkstone.Source.Entities;
using Darkstone.Source.UI;
using Darkstone.Source.Data;

namespace Darkstone.Source.States
{
    public class OverworldState : IGameState
    {
        #region 1. Fields & Properties
        private readonly Game1 _game;
        private readonly TiledMap _tiledMap;
        private readonly TiledMapRenderer _tiledMapRenderer;
        private readonly OrthographicCamera _camera;
        private readonly Player _player;
        private readonly Random _rng = new Random();

        // UI & State Management
        private readonly GeneralMenu _generalMenu;
        private readonly Texture2D _pixel;
        private bool _isPaused = false;
        private bool _isPartyMenuOpen = false;
        private bool _inputLocked = false;

        // Encounter Logic
        private Vector2 _lastTilePos;
        private float _encounterCooldownTimer = 0f;
        private const float PostBattleInvincibilityTime = 3.0f;
        #endregion

        #region 2. Constructor
        public OverworldState(Game1 game, TiledMap map, TiledMapRenderer renderer, OrthographicCamera camera, Player player)
        {
            _game = game;
            _tiledMap = map;
            _tiledMapRenderer = renderer;
            _camera = camera;
            _player = player;

            // Generate 1x1 white pixel for UI drawing
            _pixel = new Texture2D(_game.GraphicsDevice, 1, 1);
            _pixel.SetData(new[] { Color.White });
            
            _generalMenu = new GeneralMenu(_game.GetFont(), _pixel);
            _encounterCooldownTimer = PostBattleInvincibilityTime;
        }
        #endregion

        #region 3. Core Logic (Update)
        public void Update(GameTime gameTime)
        {
            var kstate = Keyboard.GetState();
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

            // Global Input Unlocker (prevents rapid-fire menu toggles)
            if (kstate.GetPressedKeyCount() == 0) _inputLocked = false;

            if (_encounterCooldownTimer > 0) _encounterCooldownTimer -= dt;

            // 1. Handle Pause Toggling
            if (kstate.IsKeyDown(Keys.Escape) && !_inputLocked && !_isPartyMenuOpen)
            {
                _isPaused = !_isPaused;
                _inputLocked = true;
            }

            // 2. Branching Logic (Paused vs Playing)
            if (_isPaused)
            {
                UpdateMenuLogic(kstate);
            }
            else
            {
                UpdateGameplayLogic(gameTime, kstate);
            }
        }

        private void UpdateMenuLogic(KeyboardState kstate)
        {
            if (_isPartyMenuOpen)
            {
                if ((kstate.IsKeyDown(Keys.Back) || kstate.IsKeyDown(Keys.Escape)) && !_inputLocked)
                {
                    _isPartyMenuOpen = false;
                    _inputLocked = true;
                }
            }
            else
            {
                string? action = _generalMenu.Update(kstate, ref _inputLocked);
                if (action != null) HandleMenuAction(action);
            }
        }

        private void UpdateGameplayLogic(GameTime gameTime, KeyboardState kstate)
        {
            // Move player and update camera
            _player.Update(gameTime, _tiledMap);
            _camera.LookAt(_player.Position);

            // Manual Battle Trigger (For Testing)
            if (kstate.IsKeyDown(Keys.B) && !_inputLocked)
            {
                _inputLocked = true;
                TriggerBattle();
            }

            // Random Encounters
            if (_player.IsMoving)
            {
                CheckForTileEncounters();
            }
        }
        #endregion

        #region 4. Gameplay Systems
        private void TriggerBattle()
        {
            _encounterCooldownTimer = PostBattleInvincibilityTime;
            _game.ChangeState(Game1.GameState.Battle);
        }

        private void CheckForTileEncounters()
        {
            if (_encounterCooldownTimer > 0) return;

            int tileX = (int)(_player.Position.X / 32);
            int tileY = (int)(_player.Position.Y / 32);
            Vector2 currentTilePos = new Vector2(tileX, tileY);

            if (currentTilePos != _lastTilePos)
            {
                _lastTilePos = currentTilePos;
                var groundLayer = _tiledMap.GetLayer<TiledMapTileLayer>("Ground");

                if (groundLayer != null && groundLayer.TryGetTile((ushort)tileX, (ushort)tileY, out var tile))
                {
                    if (tile.HasValue && !tile.Value.IsBlank)
                    {
                        // Check tileset metadata for Spawn property
                        foreach (var tileset in _tiledMap.Tilesets)
                        {
                            int localId = (int)tile.Value.GlobalIdentifier - 1; 
                            var tileData = tileset.Tiles.Find(t => t.LocalTileIdentifier == localId);
                            
                            if (tileData != null && tileData.Properties.TryGetValue("Type", out string? typeValue) && typeValue == "Spawn")
                            {
                                if (_rng.NextDouble() < 0.15) TriggerBattle();
                                break;
                            }
                        }
                    }
                }
            }
        }

        private void HandleMenuAction(string action)
        {
            switch (action)
            {
                case "Resume":
                    _isPaused = false;
                    break;
                case "Party":
                    _isPartyMenuOpen = true;
                    _inputLocked = true;
                    break;
                case "Save Game":
                    SaveGame();
                    _isPaused = false;
                    break;
                case "Heal Party":
                     HealAllMonsters();
                     _isPaused = false; // Close menu after healing
                     break;
                case "Quit to Menu":
                    _game.ChangeState(Game1.GameState.MainMenu);
                    break;
            }
        }
        #endregion


        private void HealAllMonsters()
{
    foreach (var monster in _player.Collection)
    {
        // For now, we use 100 or lookup their base health from the library
        var baseStats = _game._monsterLibrary.Monsters.Find(m => m.Name == monster.Name);
        monster.Health = baseStats?.Health ?? 100;
    }
    // A quick debug breadcrumb since the terminal is silent
    System.Diagnostics.Debug.WriteLine("Party Healed!");
}
        #region 5. Rendering
        public void Draw(SpriteBatch spriteBatch)
        {
            _game.GraphicsDevice.Clear(Color.Black);

            // 1. Draw Tiled Map
            _tiledMapRenderer?.Draw(_camera.GetViewMatrix());

            // 2. Draw World Entities (Player)
            spriteBatch.Begin(transformMatrix: _camera.GetViewMatrix(), samplerState: SamplerState.PointClamp);
            _player.Draw(spriteBatch);
            spriteBatch.End();

            // 3. Draw UI Overlays
            if (_isPaused)
            {
                spriteBatch.Begin(samplerState: SamplerState.PointClamp);
                
                // Screen Dimming
                spriteBatch.Draw(_pixel, new Rectangle(0, 0, _game.GraphicsDevice.Viewport.Width, _game.GraphicsDevice.Viewport.Height), Color.Black * 0.5f);
                
                if (_isPartyMenuOpen)
                    DrawPartyOverlay(spriteBatch);
                else
                    _generalMenu.Draw(spriteBatch);
                
                spriteBatch.End();
            }
        }

        private void DrawPartyOverlay(SpriteBatch sb)
        {
            Rectangle partyBox = new Rectangle(200, 100, 880, 520);
            sb.Draw(_pixel, new Rectangle(partyBox.X - 4, partyBox.Y - 4, partyBox.Width + 8, partyBox.Height + 8), Color.Gold * 0.8f);
            sb.Draw(_pixel, partyBox, new Color(20, 20, 30));

            sb.DrawString(_game.GetFont(), "--- TEAM OVERVIEW ---", new Vector2(500, 130), Color.Gold);
            
            // List actual party members
            for (int i = 0; i < _player.Collection.Count; i++)
            {
                var m = _player.Collection[i];
                sb.DrawString(_game.GetFont(), $"{i + 1}. {m.Name.ToUpper()}  HP: {m.Health}", new Vector2(250, 220 + (i * 60)), Color.White);
            }

            sb.DrawString(_game.GetFont(), "[BACKSPACE] Return to Menu", new Vector2(480, 580), Color.Gray);
        }
        #endregion

        #region 6. Save & Load Logic
        private string GetSaveFilePath() => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "savegame.json");

        public void SaveGame()
        {
            var data = new SaveData
            {
                PlayerX = _player.Position.X,
                PlayerY = _player.Position.Y,
                Party = new List<MonsterSaveEntry>()
            };

            foreach (var monster in _player.Collection)
            {
                data.Party.Add(new MonsterSaveEntry { Name = monster.Name, CurrentHealth = monster.Health });
            }

            string json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(GetSaveFilePath(), json);
        }

        public void LoadGame()
        {
            string path = GetSaveFilePath();
            if (!File.Exists(path)) return;

            string json = File.ReadAllText(path);
            SaveData? data = JsonSerializer.Deserialize<SaveData>(json);

            if (data != null)
            {
                _player.Position = new Vector2(data.PlayerX, data.PlayerY);
                _player.Collection.Clear();

                foreach (var entry in data.Party)
                {
                    var baseStats = _game._monsterLibrary.Monsters.Find(m => m.Name == entry.Name);
                    if (baseStats != null)
                    {
                        _player.Collection.Add(new MonsterData
                        {
                            Name = baseStats.Name,
                            Health = entry.CurrentHealth,
                            Attack = baseStats.Attack,
                            Defense = baseStats.Defense,
                            Speed = baseStats.Speed,
                            Archetype = baseStats.Archetype
                        });
                    }
                }
                _camera.LookAt(_player.Position);
            }
        }
        #endregion
    }
}
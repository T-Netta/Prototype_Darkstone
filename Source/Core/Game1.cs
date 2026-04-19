using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended;
using MonoGame.Extended.Tiled;
using MonoGame.Extended.Tiled.Renderers;
using Darkstone.Source.States;
using Darkstone.Source.Data;
using Darkstone.Source.Entities;

namespace Darkstone
{
    public class Game1 : Game
    {
        #region 1. Fields & State Management
        private GraphicsDeviceManager _graphics;
        private SpriteBatch _spriteBatch = null!;

        // State Management
        private IGameState _currentState = null!;
        public enum GameState { MainMenu, Starter, Overworld, Battle }
        
        private OverworldState _overworldState = null!;
        public bool ShouldLoadSave { get; set; } = false;
        #endregion

        #region 2. Shared Resources
        private SpriteFont _font = null!;
        public MonsterCollection _monsterLibrary { get; private set; } = null!;
        private OrthographicCamera _camera = null!;
        private TiledMap _tiledMap = null!;
        private TiledMapRenderer _tiledMapRenderer = null!;
        public Player PlayerReference => _player;
        private Player _player = null!;
        #endregion

        #region 3. Constructor & Initialization
        public Game1()
        {
            _graphics = new GraphicsDeviceManager(this);
            Content.RootDirectory = "Content";
            IsMouseVisible = true;

            _graphics.PreferredBackBufferWidth = 1280;
            _graphics.PreferredBackBufferHeight = 720;
        }

        protected override void Initialize()
        {
            _camera = new OrthographicCamera(GraphicsDevice);
            _camera.Zoom = 2.0f; 
            
            base.Initialize();
        }
        #endregion

        #region 4. Content Loading
        protected override void LoadContent()
        {
            _spriteBatch = new SpriteBatch(GraphicsDevice);
            _font = Content.Load<SpriteFont>("BattleFont");

            // 1. Load Monster Data
            LoadMonsterLibrary();

            // 2. Load World Assets
            _tiledMap = Content.Load<TiledMap>("Graphics/Maps/winter_map");
            _tiledMapRenderer = new TiledMapRenderer(GraphicsDevice, _tiledMap);
            
            Texture2D playerTex = Content.Load<Texture2D>("Graphics/Sprites/mc_spritesheet");
            
            // Default starting position for New Game
            _player = new Player(playerTex, new Vector2(100, 100));

            // 3. Initialize Persistent States
            _overworldState = new OverworldState(this, _tiledMap, _tiledMapRenderer, _camera, _player);
            
            // 4. Start at Menu
            ChangeState(GameState.MainMenu); 
        }

        private void LoadMonsterLibrary()
        {
            try
            {
                string jsonPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Content", "Data", "monsters.json");

                if (File.Exists(jsonPath))
                {
                    string jsonString = File.ReadAllText(jsonPath);
                    var options = new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true,
                        Converters = { new JsonStringEnumConverter() }
                    };

                    _monsterLibrary = JsonSerializer.Deserialize<MonsterCollection>(jsonString, options)!;
                }
                else
                {
                    CreateDummyLibrary();
                }
            }
            catch
            {
                CreateDummyLibrary();
            }
        }

        private void CreateDummyLibrary()
        {
            _monsterLibrary = new MonsterCollection
            {
                Monsters = new List<MonsterData>
                {
                    new MonsterData { Name = "Banshee", Health = 40, Attack = 25, Defense = 5, Speed = 15, Archetype = Archetype.Incorporeal },
                    new MonsterData { Name = "Demon", Health = 60, Attack = 14, Defense = 14, Speed = 8, Archetype = Archetype.Semicorporeal }
                }
            };
        }
        #endregion

        #region 5. State Handling Logic
        public void ChangeState(GameState newState)
        {
            switch (newState)
            {
                case GameState.MainMenu:
                    _currentState = new MainMenuState(this);
                    break;
                case GameState.Starter:
                     _currentState = new StarterState(this);
                      break;
                
                case GameState.Overworld:
                    // Only trigger the file-load if the MainMenu specifically requested it
                    if (ShouldLoadSave)
                    {
                        _overworldState.LoadGame();
                        ShouldLoadSave = false; // Reset flag so we don't reload when coming back from battle
                    }
                    _currentState = _overworldState;
                    break;

                case GameState.Battle:
                    _currentState = new BattleState(this, _player, _monsterLibrary, _tiledMap, _tiledMapRenderer, _camera);
                    break;
            }
        }

        public SpriteFont GetFont() => _font;
        #endregion

        #region 6. Core Loop
        protected override void Update(GameTime gameTime)
        {
            _currentState?.Update(gameTime);
            base.Update(gameTime);
        }

        protected override void Draw(GameTime gameTime)
        {
            _currentState?.Draw(_spriteBatch);
            base.Draw(gameTime);
        }
        #endregion
    }
}
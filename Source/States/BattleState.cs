using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Darkstone.Source.Data;
using Darkstone.Source.Entities;
using Darkstone.Source.UI;
using MonoGame.Extended;
using MonoGame.Extended.Tiled;
using MonoGame.Extended.Tiled.Renderers;

namespace Darkstone.Source.States
{
    public class BattleState : IGameState
    {
        #region 1. Fields & State Variables
        private readonly Game1 _game;
        private readonly Player _player;
        private readonly SpriteFont _font;
        private readonly Texture2D _pixel;
        private readonly Random _rng = new();

        // Rendering Dependencies
        private readonly TiledMapRenderer _tiledMapRenderer;
        private readonly OrthographicCamera _camera;

        // Entities & UI Components
        private BattleEntity _playerMonster; 
        private MonsterData _activeMonsterData; // Track the specific object
        private readonly BattleEntity _enemyMonster;
        private readonly PartyMenu _partyMenu; 

        // State Machine
        private enum BattlePhase { PlayerInput, PartyMenu, FirstActive, SecondActive }
        private BattlePhase _currentPhase = BattlePhase.PlayerInput;
        
        // Logic Flags & Timers
        private string _battleLog = "";
        private string _queuedAction = "";
        private bool _isBattleOver = false;
        private bool _inputLocked = false;
        private float _phaseTimer = 0f;
        private float _transitionTimer = 1.0f;
        private bool _isStarting = true;
        private bool _isEnding = false;
        #endregion

 #region 2. Constructor
public BattleState(Game1 game, Player player, MonsterCollection library, TiledMap map, TiledMapRenderer renderer, OrthographicCamera camera)
{
    _game = game;
    _player = player;
    _tiledMapRenderer = renderer;
    _camera = camera;
    _font = _game.GetFont();
    _pixel = new Texture2D(_game.GraphicsDevice, 1, 1);
    _pixel.SetData(new[] { Color.White });

    _partyMenu = new PartyMenu(_player, _font, _pixel);

    // 1. Safety Check: Ensure the library is valid
    if (library?.Monsters == null || library.Monsters.Count == 0)
    {
        throw new Exception("Battle library is empty or null!");
    }

    // 2. Setup Enemy
    var randomData = library.Monsters[_rng.Next(library.Monsters.Count)];
    _enemyMonster = new BattleEntity(randomData);

    // 3. Setup Player Monster (Bulletproof Logic)
    MonsterData startData;

    // Check if the player actually has monsters
    if (_player.Collection != null && _player.Collection.Count > 0)
    {
        // Try to find the first one that isn't fainted
        var healthyMonster = _player.Collection.FirstOrDefault(m => m.Health > 0);
        
        // If they have monsters but all are fainted, just take the first fainted one
        startData = healthyMonster ?? _player.Collection[0];
    }
    else
    {
        // EMERGENCY FALLBACK: Player has NO monsters. 
        // We pull the first one from the library so the game doesn't crash.
        startData = library.Monsters[0];
        Console.WriteLine("DEBUG: Player collection was empty. Using library fallback monster.");
    }

    // 4. Initialize the combat references
    _activeMonsterData = startData; 
    _playerMonster = new BattleEntity(startData);
    _playerMonster.CurrentHp = startData.Health; 

    _battleLog = $"A wild {_enemyMonster.Name} appeared!";
}
#endregion
        #region 3. Core Loop (Update & Draw)
        public void Update(GameTime gameTime)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            var kstate = Keyboard.GetState();

            // 1. Handle Fade transitions
            if (HandleTransitions(dt)) return;

            // 2. Handle Game Over screen
            if (_isBattleOver) { HandlePostBattleInput(kstate); return; }

            // 3. Main State Machine
            switch (_currentPhase)
            {
                case BattlePhase.PlayerInput:
                    HandlePlayerInput(kstate);
                    break;

                case BattlePhase.PartyMenu:
                    // Only allow ESC to close the menu if your active monster is still alive
                    if (!_player.Collection.Any(m => m.Health > 0))
                    {
                    _currentPhase = BattlePhase.PlayerInput;
                    _isBattleOver = true;
                    break;
                    }           
                    if (kstate.IsKeyDown(Keys.Escape) && !_inputLocked && _playerMonster.IsAlive) 
                    {
                        _inputLocked = true;
                        _currentPhase = BattlePhase.PlayerInput;
                        return; // Exit update frame immediately
                    }
                    
                    // Update menu selection; returns MonsterData if player hits 'Enter'
                    var selection = _partyMenu.Update(kstate, ref _inputLocked);
                    if (selection != null) PerformSwitch(selection);
                    break;

                default:
                    // Animation/Wait phases (FirstActive, SecondActive)
                    _phaseTimer -= dt;
                    if (_phaseTimer <= 0) ProcessNextPhase();
                    break;
            }
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            // Draw Background Map
            _tiledMapRenderer.Draw(_camera.GetViewMatrix());
            
            spriteBatch.Begin();
            spriteBatch.Draw(_pixel, new Rectangle(0, 0, 1280, 720), Color.Black * 0.4f);
            spriteBatch.End();

            spriteBatch.Begin(samplerState: SamplerState.PointClamp);

            // Draw Monster Sprites (only if not in Party Menu)
            if (_currentPhase != BattlePhase.PartyMenu)
            {
                Texture2D sprite = _game.Content.Load<Texture2D>("Graphics/Sprites/placeholder");
                spriteBatch.Draw(sprite, new Rectangle(850, 180, 160, 160), Color.Tomato);
                spriteBatch.Draw(sprite, new Rectangle(250, 320, 160, 160), Color.LightSkyBlue);
            }

            // Draw HUDs (Health Bars)
            DrawEntityHUD(spriteBatch, new Vector2(60, 60), _enemyMonster, true);
            DrawEntityHUD(spriteBatch, new Vector2(920, 380), _playerMonster, false);

            // Draw Log Box
            DrawFancyPanel(spriteBatch, new Rectangle(60, 540, 1160, 140), new Color(15, 15, 25, 220));
            spriteBatch.DrawString(_font, _battleLog, new Vector2(90, 600), Color.Gold);

            // Contextual Controls
            if (_currentPhase == BattlePhase.PlayerInput && !_isBattleOver)
                spriteBatch.DrawString(_font, "[F] Fight  [C] Catch  [P] Party", new Vector2(90, 565), Color.Cyan);

            // Draw Party Menu Overlay
            if (_currentPhase == BattlePhase.PartyMenu) _partyMenu.Draw(spriteBatch);

            spriteBatch.End();

            // Draw Overlays (Black/White fades)
            DrawTransitions(spriteBatch);
        }
        #endregion

        #region 4. Input & Transition Helpers
        private void HandlePlayerInput(KeyboardState kstate)
        {
            if (kstate.GetPressedKeyCount() == 0) _inputLocked = false;
            if (_inputLocked) return;

            if (kstate.IsKeyDown(Keys.F)) { _inputLocked = true; _queuedAction = "Attack"; StartTurnSequence(); }
            else if (kstate.IsKeyDown(Keys.C)) { _inputLocked = true; _queuedAction = "Catch"; StartTurnSequence(); }
            else if (kstate.IsKeyDown(Keys.P)) { _inputLocked = true; _currentPhase = BattlePhase.PartyMenu; }
        }

        private void HandlePostBattleInput(KeyboardState kstate)
        {
            if (kstate.IsKeyDown(Keys.Enter)) { _isEnding = true; _transitionTimer = 0f; }
        }

        private bool HandleTransitions(float dt)
        {
            if (_isStarting)
            {
                _transitionTimer -= dt;
                if (_transitionTimer <= 0) { _isStarting = false; _transitionTimer = 0; }
                return true;
            }
            if (_isEnding)
            {
                _transitionTimer += dt;
                if (_transitionTimer >= 1.0f) _game.ChangeState(Game1.GameState.Overworld);
                return true;
            }
            return false;
        }
        #endregion

        #region 5. Combat Engine Logic
        private void StartTurnSequence()
        {
            _currentPhase = BattlePhase.FirstActive;
            _phaseTimer = 1.0f; 
            bool playerFirst = _playerMonster.Speed >= _enemyMonster.Speed;

            if (playerFirst)
            {
                if (_queuedAction == "Attack") PerformAttack(_playerMonster, _enemyMonster);
                else TryCatch();
            }
            else PerformAttack(_enemyMonster, _playerMonster);
        }

        private void ProcessNextPhase()
        {
            if (_isBattleOver) return;

            if (_currentPhase == BattlePhase.FirstActive)
            {
                _currentPhase = BattlePhase.SecondActive;
                _phaseTimer = 1.0f;
                bool playerFirst = _playerMonster.Speed >= _enemyMonster.Speed;

                if (playerFirst) { if (_enemyMonster.IsAlive) PerformAttack(_enemyMonster, _playerMonster); }
                else { if (_playerMonster.IsAlive) { if (_queuedAction == "Attack") PerformAttack(_playerMonster, _enemyMonster); else TryCatch(); } }
            }
            else _currentPhase = BattlePhase.PlayerInput;
        }

        private void PerformAttack(BattleEntity attacker, BattleEntity defender)
        {
            float mult = GetDamageMultiplier(attacker, defender);
            int damage = (int)(Math.Max(1, attacker.Attack - (defender.Defense / 2)) * mult);
            defender.CurrentHp = Math.Max(0, defender.CurrentHp - damage);
            
            // SYNC: If player takes damage, save it to the permanent collection immediately
            if (defender == _playerMonster) SyncActiveMonsterHP();

            _battleLog = $"{attacker.Name} deals {damage} damage!";

            if (!defender.IsAlive)
            {
                if (defender == _enemyMonster)
                {
                    _isBattleOver = true;
                    _battleLog = $"{defender.Name} fainted! You win! [ENTER]";
                }
                else
                {
                   SyncActiveMonsterHP();
            
            // Check if there are any survivors in the party
            bool hasSurvivors = _player.Collection.Any(m => m.Health > 0);

            if (hasSurvivors)
            {
                // We have backups! Force the menu.
                _battleLog = $"{defender.Name} fainted! Choose another!";
                _currentPhase = BattlePhase.PartyMenu;
                _inputLocked = true; 
            }
            else
            {
                // NO BACKUPS. It's officially Game Over.
                _isBattleOver = true;
                _battleLog = "All your monsters fainted! Battle Lost... [ENTER]";
                
                // Ensure we aren't stuck in the PartyMenu phase
                _currentPhase = BattlePhase.PlayerInput; 
            }
        
            }
         }
        }

        private void PerformSwitch(MonsterData newData)
        {
            SyncActiveMonsterHP(); // Save current before swapping

            _battleLog = $"Retreat! Go, {newData.Name}!";
            _activeMonsterData = newData; // Update the pointer to the new data
            _playerMonster = new BattleEntity(newData);
            _playerMonster.CurrentHp = newData.Health; // Sync HP from saved data

            _currentPhase = BattlePhase.SecondActive; 
            _phaseTimer = 1.5f;
        }

private void TryCatch()
{
    float catchChance = 1.0f - ((float)_enemyMonster.CurrentHp / _enemyMonster.MaxHp);
    
    if (_rng.NextDouble() < catchChance) 
    { 
        SyncActiveMonsterHP();

        // FIX: Create a deep copy of the data
        // This ensures this monster has its own unique HP and stats
        var newCatch = new MonsterData {
            Name = _enemyMonster.Name,
            Health = _enemyMonster.MaxHp, // Freshly caught monsters are healed
            Attack = _enemyMonster.Attack,
            Defense = _enemyMonster.Defense,
            Speed = _enemyMonster.Speed,
            Archetype = _enemyMonster.Archetype
        };

        _player.AddMonster(newCatch); 

        _battleLog = $"Caught {newCatch.Name}! [ENTER]"; 
        _isBattleOver = true; 
        _currentPhase = BattlePhase.PlayerInput; 
    }
    else 
    {
        _battleLog = $"{_enemyMonster.Name} broke free!";
    }
}

        private float GetDamageMultiplier(BattleEntity a, BattleEntity d)
        {
            if (a.Archetype == Archetype.Incorporeal && d.Archetype == Archetype.Corporeal) return 1.5f;
            if (a.Archetype == Archetype.Corporeal && d.Archetype == Archetype.Semicorporeal) return 1.5f;
            if (a.Archetype == Archetype.Semicorporeal && d.Archetype == Archetype.Incorporeal) return 1.5f;
            return 1.0f;
        }

        private void SyncActiveMonsterHP()
        {
            if (_activeMonsterData != null)
            {
            _activeMonsterData.Health = _playerMonster.CurrentHp;
            }
        }
        #endregion

        #region 6. UI Drawing Helpers
        private void DrawFancyPanel(SpriteBatch sb, Rectangle rect, Color bgColor)
        {
            sb.Draw(_pixel, rect, Color.LightGray);
            sb.Draw(_pixel, new Rectangle(rect.X + 2, rect.Y + 2, rect.Width - 4, rect.Height - 4), bgColor);
        }

        private void DrawEntityHUD(SpriteBatch sb, Vector2 pos, BattleEntity monster, bool isEnemy)
        {
            DrawFancyPanel(sb, new Rectangle((int)pos.X, (int)pos.Y, 300, 80), new Color(10, 10, 10, 150));
            sb.DrawString(_font, monster.Name, new Vector2(pos.X + 10, pos.Y + 5), isEnemy ? Color.Tomato : Color.SkyBlue);
            
            float pct = (float)monster.CurrentHp / monster.MaxHp;
            sb.Draw(_pixel, new Rectangle((int)pos.X + 10, (int)pos.Y + 40, 280, 20), Color.Black);
            sb.Draw(_pixel, new Rectangle((int)pos.X + 10, (int)pos.Y + 40, (int)(280 * pct), 20), pct > 0.5f ? Color.LimeGreen : Color.Red);
        }

        private void DrawTransitions(SpriteBatch sb)
        {
            if (!_isStarting && !_isEnding) return;
            sb.Begin();
            sb.Draw(_pixel, new Rectangle(0, 0, 1280, 720), (_isStarting ? Color.White : Color.Black) * _transitionTimer);
            sb.End();
        }
        #endregion
    }
}
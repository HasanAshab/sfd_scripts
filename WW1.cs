// =============================================================================
//  WAVE MODE CONTROLLER  -  /wstart  and  /wstop
//  Superfighters Deluxe extension script
// =============================================================================
//  /wstart  Starts the wave scripts, stops the "normal" scripts, switches the
//           server to the Survival map and ends the current game so that the
//           new configuration starts immediately. While the survival match
//           runs it:
//             - moves Team 1 / Team 2 players to Team 4 (100 ms after start)
//             - hides bots from the camera unless they are hitting a human
//             - gives random non-Team-4 players a strength boost on a timer
//               that gets faster over time
//             - runs the /wstop actions automatically once the players lose
//
//  /wstop   Restores the normal scripts, Versus category, Storage map and
//           random map rotation, then ends the current game.
//
//  Everything you are likely to tweak is a top-level constant below.
//  NOTE: the host-command names marked "VERIFY" are not documented in the
//  Script API. Check them with /help in-game and edit the templates if needed.
// =============================================================================


// -----------------------------------------------------------------------------
//  1. CHAT COMMANDS
// -----------------------------------------------------------------------------
private const string COMMAND_START = "WSTART";   // typed as /wstart (Command is always upper-case)
private const string COMMAND_STOP  = "WSTOP";    // typed as /wstop
private const bool   RESTRICT_COMMANDS_TO_HOST_AND_MODERATORS = true;
private const bool   SHOW_STATUS_MESSAGES    = true;   // chat messages when wave mode starts / ends
private const bool   LOG_COMMANDS_TO_CONSOLE = true;   // print every command the script runs


// -----------------------------------------------------------------------------
//  2. HOST COMMAND TEMPLATES  ({0} is replaced by the argument)
// -----------------------------------------------------------------------------
private const string HOST_COMMAND_PREFIX = "/";                 // VERIFY: drop it if Game.RunCommand wants no slash
private const string TPL_START_SCRIPT    = "startscript {0}";
private const string TPL_STOP_SCRIPT     = "stopscript {0}";
private const string TPL_SCRIPT_NAME     = "{0}";               // use "\"{0}\"" to wrap script names in quotes
private const string TPL_MAP_ROTATION    = "maprotation {0}";   // VERIFY
private const string TPL_MAP_CATEGORY    = "changemapcategory {0}";   // VERIFY
private const string TPL_SET_MAP         = "map {0}";           // VERIFY
private const string TPL_GAME_OVER       = "gameover";


// -----------------------------------------------------------------------------
//  3. /wstart CONFIGURATION
// -----------------------------------------------------------------------------
private readonly string[] WSTART_START_SCRIPTS = new string[] { "Real DS", "Regen", "Titan", "Ujiri ABS", "ODM Gear", "Auto Restart" };
private readonly string[] WSTART_STOP_SCRIPTS  = new string[] { "Less TNT", "War" };
private const string WSTART_MAP_ROTATION = "none";
private const string WSTART_MAP_CATEGORY = "Survival";
private const string WSTART_MAP          = "Sanctuary Survival";


// -----------------------------------------------------------------------------
//  4. /wstop CONFIGURATION  (the exact reverse of /wstart)
// -----------------------------------------------------------------------------
private readonly string[] WSTOP_START_SCRIPTS = new string[] { "Less TNT", "War", "Real DS", "Regen", "Titan", "Ujiri ABS", "ODM Gear", "Auto Restart"};
private readonly string[] WSTOP_STOP_SCRIPTS  = new string[] {};
private const string WSTOP_MAP_ROTATION = "random";
private const string WSTOP_MAP_CATEGORY = "Versus";
private const string WSTOP_MAP          = "Storage";


// -----------------------------------------------------------------------------
//  5. WAVE MATCH BEHAVIOUR
// -----------------------------------------------------------------------------
// Only run the wave logic when the loaded map's name contains WSTART_MAP.
// Protects against a stale "active" flag (e.g. after a server crash).
private const bool WAVE_LOGIC_REQUIRES_MATCHING_MAP = true;

// Team conversion (step 7)
private const int        TEAM_CONVERT_DELAY_MS = 100;
private const PlayerTeam TEAM_CONVERT_FROM_A   = PlayerTeam.Team1;
private const PlayerTeam TEAM_CONVERT_FROM_B   = PlayerTeam.Team2;
private const PlayerTeam TEAM_CONVERT_TO       = PlayerTeam.Team1;

// Camera focus (step 8)
private const int CAMERA_UPDATE_INTERVAL_MS     = 200;
private const int CAMERA_BOT_FOCUS_DURATION_MS  = 7000;

// Strength boost (step 9)
private const int        BOOST_INITIAL_INTERVAL_MS = 15000;   // first boost interval
private const int        BOOST_DECAY_EVERY_MS      = 20000;   // every 20 s ...
private const int        BOOST_DECAY_STEP_MS       = 1000;    // ... the interval shrinks by 1 s ...
private const int        BOOST_MIN_INTERVAL_MS     = 3000;    // ... but never below 3 s
private const PlayerTeam BOOST_EXCLUDED_TEAM       = PlayerTeam.Team4;
private const float      BOOST_MELEE_DAMAGE_MULT   = 1.2f;    // "strength" = melee damage dealt ...
private const float      BOOST_MELEE_FORCE_MULT    = 1.2f;    // ... and melee knock-back force
private const float      BOOST_MAX_MELEE_DAMAGE    = 5f;      // stacking cap (API allows up to 100)
private const float      BOOST_MAX_MELEE_FORCE     = 3f;      // stacking cap (API allows up to 10)
private const bool       KEEP_BOOST_RAMP_ACROSS_WAVES = true; // keep the shrinking interval from wave to wave

// Losing (step 10)
private const int  LOSS_CHECK_DELAY_MS          = 500;   // wait after game over so SurvivalWaveCompleted is settled
private const bool LOSS_REQUIRES_NO_EXTRA_LIVES = true;  // false = the first failed wave already counts as a loss

// Internal tick rates / storage keys
private const int    WAVE_TICK_INTERVAL_MS = 100;
private const int    PERSIST_INTERVAL_MS   = 1000;
private const string KEY_ACTIVE            = "WaveMode.Active";          // LocalStorage (survives the map change)
private const string KEY_BOOST_INTERVAL    = "WaveMode.BoostInterval";   // SessionStorage (survives waves)
private const string KEY_BOOST_TIMER       = "WaveMode.BoostTimer";
private const string KEY_DECAY_TIMER       = "WaveMode.DecayTimer";


// -----------------------------------------------------------------------------
//  STATE
// -----------------------------------------------------------------------------
private Events.UserMessageCallback userMessageCb = null;
private Events.UpdateCallback teamConvertCb      = null;
private Events.UpdateCallback cameraCb           = null;
private Events.UpdateCallback waveTickCb         = null;
private Events.ProjectileHitCallback projectileHitCb = null;

private bool  waveSystemsRunning = false;
private readonly System.Random rng = new System.Random();

// bot UniqueID -> game time (ms) until which that bot keeps camera focus
private readonly Dictionary<int, float> botFocusUntil = new Dictionary<int, float>();

private int   boostIntervalMs = BOOST_INITIAL_INTERVAL_MS;
private float boostTimerMs    = 0f;
private float decayTimerMs    = 0f;
private float persistTimerMs  = 0f;
private float lastTickTime    = 0f;

private float gameOverSeenAt  = -1f;
private bool  lossEvaluated   = false;


// =============================================================================
//  STARTUP
// =============================================================================
public void OnStartup()
{
    // Always listen for the commands so /wstart works from any map.
    userMessageCb = Events.UserMessageCallback.Start(OnUserMessage);

    // A new match has just started. Continue wave mode if it is active.
    if (!IsWaveModeActive()) return;

    if (WAVE_LOGIC_REQUIRES_MATCHING_MAP && !MapNameMatches(WSTART_MAP))
    {
        Game.WriteToConsole("[WaveMode] Active flag is set but the current map ('" + Game.MapName +
                            "') does not match '" + WSTART_MAP + "'. Wave logic skipped.");
        return;
    }

    StartWaveSystems();
}


// =============================================================================
//  COMMANDS
// =============================================================================
public void OnUserMessage(UserMessageCallbackArgs args)
{
    if (!args.IsCommand) return;
    if (args.Command != COMMAND_START && args.Command != COMMAND_STOP) return;

    if (RESTRICT_COMMANDS_TO_HOST_AND_MODERATORS && !IsAuthorized(args.User))
    {
        if (args.User != null)
            Game.ShowChatMessage("[WaveMode] Only the host or a moderator can use this command.", args.User.UserIdentifier);
        return;
    }

    if (args.Command == COMMAND_START) RunWaveStart();
    else                               RunWaveStop();
}

private bool IsAuthorized(IUser user)
{
    return user != null && (user.IsHost || user.IsModerator);
}

// ----- /wstart ---------------------------------------------------------------
private void RunWaveStart()
{
    SetWaveModeActive(true);
    ResetBoostRamp();
    Say("[WaveMode] Starting wave mode on " + WSTART_MAP + "...");

    // Steps 1-5, all through Game.RunCommand
    RunScriptCommands(TPL_START_SCRIPT, WSTART_START_SCRIPTS);   // 1. startscript
    RunScriptCommands(TPL_STOP_SCRIPT,  WSTART_STOP_SCRIPTS);    //    stopscript
    RunHostCommand(TPL_MAP_ROTATION, WSTART_MAP_ROTATION);       // 2. rotation = none
    RunHostCommand(TPL_MAP_CATEGORY, WSTART_MAP_CATEGORY);       // 3. category = Survival
    RunHostCommand(TPL_SET_MAP,      WSTART_MAP);                // 4. map = Sanctuary
    RunHostCommand(TPL_GAME_OVER,    null);                      // 5. /gameover -> new match starts
}

// ----- /wstop (also used automatically when the players lose) ----------------
private void RunWaveStop()
{
    StopWaveSystems();
    SetWaveModeActive(false);
    ResetBoostRamp();
    Say("[WaveMode] Stopping wave mode, restoring " + WSTOP_MAP + "...");

    // Steps 1-5, all through Game.RunCommand
    RunScriptCommands(TPL_START_SCRIPT, WSTOP_START_SCRIPTS);    // 1. startscript
    RunScriptCommands(TPL_STOP_SCRIPT,  WSTOP_STOP_SCRIPTS);     //    stopscript
    RunHostCommand(TPL_MAP_CATEGORY, WSTOP_MAP_CATEGORY);        // 2. category = Versus
    RunHostCommand(TPL_SET_MAP,      WSTOP_MAP);                 // 3. map = Storage
    RunHostCommand(TPL_MAP_ROTATION, WSTOP_MAP_ROTATION);        // 4. rotation = random
    RunHostCommand(TPL_GAME_OVER,    null);                      // 5. /gameover
}

private void RunScriptCommands(string template, string[] scriptNames)
{
    foreach (string name in scriptNames)
        RunHostCommand(template, string.Format(TPL_SCRIPT_NAME, name));
}

private void RunHostCommand(string template, string argument)
{
    string command = HOST_COMMAND_PREFIX + (argument == null ? template : string.Format(template, argument));
    if (LOG_COMMANDS_TO_CONSOLE) Game.WriteToConsole("[WaveMode] RunCommand: " + command);
    Game.RunCommand(command);
}

private void Say(string message)
{
    if (SHOW_STATUS_MESSAGES) Game.ShowChatMessage(message);
}


// =============================================================================
//  ACTIVE FLAG  (LocalStorage so it survives the map change caused by /gameover)
// =============================================================================
private bool IsWaveModeActive()
{
    bool active;
    return Game.LocalStorage.TryGetItemBool(KEY_ACTIVE, out active) && active;
}

private void SetWaveModeActive(bool active)
{
    Game.LocalStorage.SetItem(KEY_ACTIVE, active);
}

private bool MapNameMatches(string name)
{
    return Game.MapName != null && Game.MapName.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0;
}


// =============================================================================
//  WAVE MATCH SYSTEMS  (started at the beginning of every wave / match)
// =============================================================================
private void StartWaveSystems()
{
    if (waveSystemsRunning) return;
    waveSystemsRunning = true;

    lossEvaluated  = false;
    gameOverSeenAt = -1f;
    lastTickTime   = Game.TotalElapsedGameTime;
    LoadBoostRamp();

    // 7. 100 ms after the match starts: Team 1 / Team 2 -> Team 4 (runs once)
    teamConvertCb = Events.UpdateCallback.Start(OnTeamConvert, (uint)TEAM_CONVERT_DELAY_MS, 1);

    // 8. camera focus handling
    cameraCb        = Events.UpdateCallback.Start(OnCameraTick, (uint)CAMERA_UPDATE_INTERVAL_MS);
    projectileHitCb = Events.ProjectileHitCallback.Start(OnProjectileHit);

    // 9 + 10. strength boost schedule and loss detection
    waveTickCb = Events.UpdateCallback.Start(OnWaveTick, (uint)WAVE_TICK_INTERVAL_MS);
}

private void StopWaveSystems()
{
    waveSystemsRunning = false;
    if (teamConvertCb   != null) { teamConvertCb.Stop();   teamConvertCb   = null; }
    if (cameraCb        != null) { cameraCb.Stop();        cameraCb        = null; }
    if (waveTickCb      != null) { waveTickCb.Stop();      waveTickCb      = null; }
    if (projectileHitCb != null) { projectileHitCb.Stop(); projectileHitCb = null; }
    botFocusUntil.Clear();
}


// ----- 7. team conversion ----------------------------------------------------
public void OnTeamConvert(float elapsed)
{
    if (!waveSystemsRunning) return;

    foreach (IPlayer player in Game.GetPlayers())
    {
        if (player == null || player.IsRemoved || player.GetTeam() == TEAM_CONVERT_TO) continue;
        PlayerTeam team = player.GetTeam();
        if (team == TEAM_CONVERT_FROM_A || team == TEAM_CONVERT_FROM_B)
            player.SetTeam(TEAM_CONVERT_TO);
    }
}


// ----- 8. camera focus -------------------------------------------------------
// Bots are ignored by the camera, humans are left untouched. A bot gets camera
// focus for CAMERA_BOT_FOCUS_DURATION_MS after one of its projectiles hits a
// human player that is also the bot's current target.
public void OnProjectileHit(IProjectile projectile, ProjectileHitArgs args)
{
    if (!waveSystemsRunning || projectile == null) return;
    if (!args.IsPlayer || args.IsDeflection) return;

    IPlayer victim = Game.GetPlayer(args.HitObjectID);
    if (victim == null || victim.IsBot) return;                       // only humans being hit count

    int shooterId = projectile.InitialOwnerPlayerID;
    if (shooterId == 0) shooterId = projectile.OwnerPlayerID;
    IPlayer shooter = Game.GetPlayer(shooterId);
    if (shooter == null || !shooter.IsBot) return;                    // only bots can earn focus

    IObject target = shooter.GetBotTarget();
    if (target == null || target.UniqueID != victim.UniqueID) return; // bot must be targeting the human it hit

    botFocusUntil[shooter.UniqueID] = Game.TotalElapsedGameTime + CAMERA_BOT_FOCUS_DURATION_MS;
    shooter.SetCameraSecondaryFocusMode(CameraFocusMode.Focus);       // don't wait for the next tick
}

public void OnCameraTick(float elapsed)
{
    if (!waveSystemsRunning) return;

    float now = Game.TotalElapsedGameTime;

    foreach (IPlayer player in Game.GetPlayers())
    {
        if (player == null || player.IsRemoved || !player.IsBot) continue;   // humans are never touched

        float until;
        bool keepFocus = botFocusUntil.TryGetValue(player.UniqueID, out until) && now < until;
        CameraFocusMode wanted = keepFocus ? CameraFocusMode.Focus : CameraFocusMode.Ignore;

        if (player.GetCameraSecondaryFocusMode() != wanted)
            player.SetCameraSecondaryFocusMode(wanted);
    }

    // forget expired entries
    List<int> expired = null;
    foreach (KeyValuePair<int, float> entry in botFocusUntil)
    {
        if (now >= entry.Value)
        {
            if (expired == null) expired = new List<int>();
            expired.Add(entry.Key);
        }
    }
    if (expired != null)
        foreach (int id in expired) botFocusUntil.Remove(id);
}


// ----- 9 + 10. boost schedule, persistence, loss detection -------------------
public void OnWaveTick(float elapsed)
{
    if (!waveSystemsRunning) return;

    // Time is measured from the game clock instead of 'elapsed' so the maths
    // does not depend on how the engine reports it for throttled callbacks.
    float now = Game.TotalElapsedGameTime;
    float dt = now - lastTickTime;
    lastTickTime = now;
    if (dt < 0f) dt = 0f;

    if (!Game.IsGameOver)
    {
        AdvanceBoostSchedule(dt);

        persistTimerMs += dt;
        if (persistTimerMs >= PERSIST_INTERVAL_MS)
        {
            persistTimerMs = 0f;
            SaveBoostRamp();
        }
    }

    CheckForLoss(now);
}

private void AdvanceBoostSchedule(float dt)
{
    boostTimerMs += dt;
    decayTimerMs += dt;

    // every BOOST_DECAY_EVERY_MS the boost interval shrinks, down to the minimum
    while (decayTimerMs >= BOOST_DECAY_EVERY_MS)
    {
        decayTimerMs -= BOOST_DECAY_EVERY_MS;
        boostIntervalMs = Math.Max(BOOST_MIN_INTERVAL_MS, boostIntervalMs - BOOST_DECAY_STEP_MS);
    }

    if (boostTimerMs >= boostIntervalMs)
    {
        boostTimerMs -= boostIntervalMs;
        if (boostTimerMs >= boostIntervalMs) boostTimerMs = 0f;
        GiveRandomStrengthBoost();
    }
}

private void GiveRandomStrengthBoost()
{
    List<IPlayer> candidates = new List<IPlayer>();
    foreach (IPlayer player in Game.GetPlayers())
    {
        if (player == null || player.IsDead || player.IsRemoved) continue;
        if (player.GetTeam() == BOOST_EXCLUDED_TEAM) continue;
        candidates.Add(player);
    }
    if (candidates.Count == 0) return;

    IPlayer chosen = candidates[rng.Next(candidates.Count)];

    PlayerModifiers mods = chosen.GetModifiers();
    mods.MeleeDamageDealtModifier = Math.Min(BOOST_MAX_MELEE_DAMAGE, ValueOrOne(mods.MeleeDamageDealtModifier) * BOOST_MELEE_DAMAGE_MULT);
    mods.MeleeForceModifier       = Math.Min(BOOST_MAX_MELEE_FORCE,  ValueOrOne(mods.MeleeForceModifier)       * BOOST_MELEE_FORCE_MULT);
    chosen.SetModifiers(mods);
}

// modifier fields use negative numbers as "unchanged"/"default" markers
private float ValueOrOne(float value)
{
    return value < 0f ? 1f : value;
}

// ----- boost ramp persistence (SessionStorage survives wave-to-wave) ---------
private void LoadBoostRamp()
{
    boostIntervalMs = BOOST_INITIAL_INTERVAL_MS;
    boostTimerMs = 0f;
    decayTimerMs = 0f;
    persistTimerMs = 0f;
    if (!KEEP_BOOST_RAMP_ACROSS_WAVES) return;

    int interval;
    if (Game.SessionStorage.TryGetItemInt(KEY_BOOST_INTERVAL, out interval) &&
        interval >= BOOST_MIN_INTERVAL_MS && interval <= BOOST_INITIAL_INTERVAL_MS)
        boostIntervalMs = interval;

    float value;
    if (Game.SessionStorage.TryGetItemFloat(KEY_BOOST_TIMER, out value) && value >= 0f) boostTimerMs = value;
    if (Game.SessionStorage.TryGetItemFloat(KEY_DECAY_TIMER, out value) && value >= 0f) decayTimerMs = value;
}

private void SaveBoostRamp()
{
    if (!KEEP_BOOST_RAMP_ACROSS_WAVES) return;
    Game.SessionStorage.SetItem(KEY_BOOST_INTERVAL, boostIntervalMs);
    Game.SessionStorage.SetItem(KEY_BOOST_TIMER, boostTimerMs);
    Game.SessionStorage.SetItem(KEY_DECAY_TIMER, decayTimerMs);
}

private void ResetBoostRamp()
{
    boostIntervalMs = BOOST_INITIAL_INTERVAL_MS;
    boostTimerMs = 0f;
    decayTimerMs = 0f;
    SaveBoostRamp();
    // make sure the reset is stored even when KEEP_BOOST_RAMP_ACROSS_WAVES is off
    Game.SessionStorage.SetItem(KEY_BOOST_INTERVAL, BOOST_INITIAL_INTERVAL_MS);
    Game.SessionStorage.SetItem(KEY_BOOST_TIMER, 0f);
    Game.SessionStorage.SetItem(KEY_DECAY_TIMER, 0f);
}

// ----- 10. losing ------------------------------------------------------------
// Survival waves are cleared automatically by the game. A wave that ends with
// SurvivalWaveCompleted == false (and no extra lives left) is a loss, so the
// same actions as /wstop are performed.
private void CheckForLoss(float now)
{
    if (!Game.IsGameOver)
    {
        gameOverSeenAt = -1f;
        return;
    }
    if (lossEvaluated) return;

    if (gameOverSeenAt < 0f) gameOverSeenAt = now;
    if (now - gameOverSeenAt < LOSS_CHECK_DELAY_MS) return;

    lossEvaluated = true;

    bool waveFailed = !Game.SurvivalWaveCompleted;
    bool outOfLives = !LOSS_REQUIRES_NO_EXTRA_LIVES || Game.SurvivalExtraLives <= 0;

    if (waveFailed && outOfLives)
    {
        Say("[WaveMode] The players lost on wave " + Game.SurvivalWave + ".");
        RunWaveStop();
    }
}
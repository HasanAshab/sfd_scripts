// ============================================================================
//  MARLEY vs PARADIS  -  WAR TRACKER V2
//  Superfighters Deluxe map script (paste into the map editor's script window)
//
//  - No longer tracks battle wins, war counts, shared storage, or co-op resets.
//  - Chat command:   /sh [minutes]   starts the war timer
//                    /sh [minutes]   again replaces (resets) it
//                    /sh 0           cancels it
//    The end time is kept in shared storage, so it survives round restarts.
//    It counts real time (not affected by slow motion).
//  - When the time is up, checks each Team 1 and Team 2 player's user TotalWins
//    via player.GetUser().TotalWins (players on any other team or with no active
//    user are ignored). The team whose player has the highest TotalWins wins.
//    If the round is already over at that moment, it happens in the next round.
//  - When a single winning team is decided:
//      1. input is disabled for every player
//      2. every living winner aims at the sky and fires 3 shots
//         (a pistol is given first if the player has no handgun)
//      3. when that is finished every living loser enters infinite death kneel
//      4. input is never re-enabled for the rest of that match
// ============================================================================

// ------------------------------- CONFIG -------------------------------------
private const string TEAM1_NAME          = "Marley";       // PlayerTeam.Team1
private const string TEAM2_NAME          = "Paradis";      // PlayerTeam.Team2
private const string TIMER_COMMAND       = "SH";           // chat command without '/', always uppercase
private const bool   REQUIRE_HOST_OR_MOD = true;           // only host/moderator can run /sh
private const bool   ANNOUNCE_RESULTS    = true;           // announce the result in chat

private const int    SALUTE_SHOTS               = 3;       // shots fired into the sky by each winner
private const int    SALUTE_SHOT_INTERVAL_MS    = 700;     // pause between those shots
private const int    SALUTE_DRAW_DELAY_MS       = 600;     // after drawing the handgun, before aiming
private const int    SALUTE_AIM_DELAY_MS        = 600;     // after starting to aim, before the first shot
private const int    SALUTE_STOP_DELAY_MS       = 300;     // after lowering the aim, before the sequence ends
private const float  DECLARATION_START_DELAY_MS = 0f;      // wait after time is up before starting the salute
private const float  ROUND_START_GRACE_MS     = 4000f;     // let players spawn before an expired timer fires
private const float  TIMER_CHECK_INTERVAL_MS  = 500f;      // how often the timer is checked
private const string STORAGE_NAME             = "MarleyParadisWar";   // letters only
private const string STORAGE_END_KEY          = "WAR_END_TICKS";
// ----------------------------------------------------------------------------

private const int PHASE_WAIT   = 0;   // waiting for living players to exist / optional start delay
private const int PHASE_SALUTE = 1;   // winners are firing into the sky
private const int PHASE_DONE   = 2;   // losers are death kneeling, everything stays locked

private Events.UpdateCallback m_updateCallback;
private Events.UserMessageCallback m_messageCallback;

private IScriptStorage m_storage;
private long  m_warEndTicks;          // UTC ticks when the war ends, 0 = no timer running
private float m_roundTime;
private float m_timerCheckTime;
private bool  m_waitingNoticeShown;

private bool       m_warDecided;
private PlayerTeam m_warWinner = PlayerTeam.Independent;
private PlayerTeam m_warLoser  = PlayerTeam.Independent;

private int    m_phase;
private float  m_phaseTime;
private float  m_saluteMinMs;
private float  m_saluteTimeoutMs;
private System.Collections.Generic.List<int> m_saluteIds   = new System.Collections.Generic.List<int>();
private System.Collections.Generic.List<int> m_crouchedIds = new System.Collections.Generic.List<int>();

// ============================== GAME HOOKS ==================================

public void OnStartup()
{
    m_storage = Game.GetSharedStorage(STORAGE_NAME);
    if (!m_storage.TryGetItemLong(STORAGE_END_KEY, out m_warEndTicks))
        m_warEndTicks = 0L;

    m_updateCallback  = Events.UpdateCallback.Start(OnUpdate, 0);
    m_messageCallback = Events.UserMessageCallback.Start(OnUserMessage);
}

public void OnShutdown()
{
    if (m_updateCallback != null)  { m_updateCallback.Stop();  m_updateCallback = null; }
    if (m_messageCallback != null) { m_messageCallback.Stop(); m_messageCallback = null; }
}

public void OnUpdate(float elapsed)
{
    if (m_warDecided)
        UpdateDeclaration(elapsed);
    else
        UpdateTimer(elapsed);
}

public void OnUserMessage(UserMessageCallbackArgs args)
{
    if (!args.IsCommand || args.Command != TIMER_COMMAND) return;

    IUser user = args.User;
    if (REQUIRE_HOST_OR_MOD && (user == null || !(user.IsHost || user.IsModerator))) return;

    int minutes;
    string text = (args.CommandArguments ?? "").Trim();
    if (!int.TryParse(text, out minutes) || minutes < 0)
    {
        Game.ShowChatMessage("Usage: /sh [minutes]  (/sh 0 cancels). " + TimeLeftText());
        return;
    }

    if (minutes == 0)
    {
        ClearTimer();
        Game.ShowChatMessage("WAR: timer cancelled");
        return;
    }

    m_warEndTicks = System.DateTime.UtcNow.Ticks + minutes * System.TimeSpan.TicksPerMinute;
    m_storage.SetItem(STORAGE_END_KEY, m_warEndTicks);
    m_waitingNoticeShown = false;

    Game.ShowChatMessage("WAR: timer set, the war ends in " + minutes + " min");
}

// ================================ TIMER =====================================

private void UpdateTimer(float elapsed)
{
    m_roundTime += elapsed;
    m_timerCheckTime += elapsed;
    if (m_timerCheckTime < TIMER_CHECK_INTERVAL_MS) return;
    m_timerCheckTime = 0f;

    if (m_warEndTicks <= 0L || System.DateTime.UtcNow.Ticks < m_warEndTicks) return;

    // Don't fire before everyone has spawned, or when the round has already ended.
    if (m_roundTime < ROUND_START_GRACE_MS || Game.IsGameOver) return;

    DeclareWar();
}

private void DeclareWar()
{
    int team1Max;
    int team2Max;
    PlayerTeam winner = FindHighestWinsWinner(out team1Max, out team2Max);

    // Nobody to compare yet: keep the timer and try again.
    if (team1Max < 0 && team2Max < 0)
    {
        if (!m_waitingNoticeShown)
        {
            Announce("WAR: time is up, waiting for players on " + TEAM1_NAME + " or " + TEAM2_NAME);
            m_waitingNoticeShown = true;
        }
        return;
    }

    ClearTimer();

    if (winner == PlayerTeam.Independent)
    {
        Announce("WAR: tie! Both teams' highest TotalWins is " + team1Max);
        return;
    }

    m_warWinner = winner;
    m_warLoser  = (winner == PlayerTeam.Team1) ? PlayerTeam.Team2 : PlayerTeam.Team1;
    m_warDecided = true;
    m_phase = PHASE_WAIT;
    m_phaseTime = 0f;

    Announce("WAR: " + TeamName(winner) + " wins! ("
        + TEAM1_NAME + " max: " + (team1Max < 0 ? "N/A" : team1Max.ToString()) + " | "
        + TEAM2_NAME + " max: " + (team2Max < 0 ? "N/A" : team2Max.ToString()) + ")");
}

private void ClearTimer()
{
    m_warEndTicks = 0L;
    m_storage.RemoveItem(STORAGE_END_KEY);
}

private string TimeLeftText()
{
    if (m_warEndTicks <= 0L) return "No timer running.";

    long left = m_warEndTicks - System.DateTime.UtcNow.Ticks;
    if (left <= 0L) return "Time is up.";

    int seconds = (int)(left / System.TimeSpan.TicksPerSecond);
    return "Time left: " + (seconds / 60) + "m " + (seconds % 60) + "s";
}

// ============================ WINNER CHECK ==================================

// Compares the highest individual player user.TotalWins on Team 1 and Team 2.
// Players on any other team, removed players, or players with no active IUser
// are ignored. Returns PlayerTeam.Independent on a tie or if no valid players
// are found.
private PlayerTeam FindHighestWinsWinner(out int team1Max, out int team2Max)
{
    team1Max = -1;
    team2Max = -1;

    foreach (IPlayer player in Game.GetPlayers())
    {
        if (player == null || player.IsRemoved) continue;

        PlayerTeam team = player.GetTeam();
        if (team != PlayerTeam.Team1 && team != PlayerTeam.Team2) continue;

        IUser user = player.GetUser();
        if (user == null) continue;

        int wins = user.TotalWins;
        if (team == PlayerTeam.Team1 && wins > team1Max) team1Max = wins;
        else if (team == PlayerTeam.Team2 && wins > team2Max) team2Max = wins;
    }

    if (team1Max > team2Max) return PlayerTeam.Team1;
    if (team2Max > team1Max) return PlayerTeam.Team2;
    return PlayerTeam.Independent;
}

private void Announce(string message)
{
    if (ANNOUNCE_RESULTS) Game.ShowChatMessage(message);
}

private string TeamName(PlayerTeam team)
{
    return (team == PlayerTeam.Team1) ? TEAM1_NAME : TEAM2_NAME;
}

// ============================ DECLARATION ===================================

private void UpdateDeclaration(float elapsed)
{
    IPlayer[] players = Game.GetPlayers();

    // Input must stay off for the whole match (also catches respawns / late joiners).
    // PlayerCommands only run while neither a user nor an AI controls the player.
    LockInput(players);

    m_phaseTime += elapsed;

    switch (m_phase)
    {
        case PHASE_WAIT:
            if (m_phaseTime >= DECLARATION_START_DELAY_MS && HasLivingPlayerOnTeam(players, m_warWinner, m_warLoser))
                BeginSalute(players);
            break;

        case PHASE_SALUTE:
            if (m_phaseTime >= m_saluteTimeoutMs || (m_phaseTime >= m_saluteMinMs && SaluteFinished()))
                BeginCrouch(players);
            break;

        case PHASE_DONE:
            // Losers that show up after the sequence also end up death kneeling.
            CrouchLosers(players);
            break;
    }
}

private void LockInput(IPlayer[] players)
{
    foreach (IPlayer player in players)
    {
        if (player != null && !player.IsRemoved && player.IsInputEnabled)
            player.SetInputEnabled(false);
    }
}

private bool HasLivingPlayerOnTeam(IPlayer[] players, PlayerTeam teamA, PlayerTeam teamB)
{
    foreach (IPlayer player in players)
    {
        if (player == null || player.IsRemoved || player.IsDead) continue;
        PlayerTeam team = player.GetTeam();
        if (team == teamA || team == teamB) return true;
    }
    return false;
}

private bool IsLivingOnTeam(IPlayer player, PlayerTeam team)
{
    return player != null && !player.IsRemoved && !player.IsDead && player.GetTeam() == team;
}

// ---- step 1: winners aim at the sky and fire -------------------------------

private void BeginSalute(IPlayer[] players)
{
    m_saluteIds.Clear();

    foreach (IPlayer player in players)
    {
        if (!IsLivingOnTeam(player, m_warWinner)) continue;

        player.ClearCommandQueue();
        EnsureHandgunWithAmmo(player);
        QueueSalute(player);
        m_saluteIds.Add(player.UniqueID);
    }

    // The sequence can't be quicker than the delays queued in it. The timeout
    // keeps one stuck player from blocking the crouch step forever.
    m_saluteMinMs = SALUTE_DRAW_DELAY_MS + SALUTE_AIM_DELAY_MS + (SALUTE_SHOTS * SALUTE_SHOT_INTERVAL_MS) + SALUTE_STOP_DELAY_MS;
    m_saluteTimeoutMs = m_saluteMinMs + 5000f;

    m_phase = PHASE_SALUTE;
    m_phaseTime = 0f;
}

// Gives a pistol if the player has no handgun, and tops up the magazine if it
// can't cover the salute.
private void EnsureHandgunWithAmmo(IPlayer player)
{
    HandgunWeaponItem handgun = player.CurrentSecondaryWeapon;
    if (handgun.WeaponItemType != WeaponItemType.Handgun || handgun.WeaponItem == WeaponItem.NONE)
    {
        player.GiveWeaponItem(WeaponItem.PISTOL);
        return;
    }

    if (handgun.CurrentAmmo < SALUTE_SHOTS)
        player.SetCurrentSecondaryWeaponAmmo(System.Math.Max(SALUTE_SHOTS, handgun.MagSize), handgun.SpareMags);
}

private PlayerCommand Cmd(PlayerCommandType type, int delayMs)
{
    PlayerCommand command = new PlayerCommand(type);
    command.DelayTime = delayMs;
    return command;
}

private void QueueSalute(IPlayer player)
{
    Vector2 position = player.GetWorldPosition();
    int face = (player.FacingDirection < 0) ? -1 : 1;
    Vector2 sky = new Vector2(position.X + face * 40f, position.Y + 400f);   // world Y points up

    player.AddCommand(Cmd(PlayerCommandType.DrawHandgun, SALUTE_DRAW_DELAY_MS));
    player.AddCommand(new PlayerCommand(PlayerCommandType.StartAimAt, sky, SALUTE_AIM_DELAY_MS));
    for (int i = 0; i < SALUTE_SHOTS; i++)
        player.AddCommand(Cmd(PlayerCommandType.AttackOnce, SALUTE_SHOT_INTERVAL_MS));
    player.AddCommand(Cmd(PlayerCommandType.StopAim, SALUTE_STOP_DELAY_MS));
}

// True once every winner that took part has run through its whole command queue
// (or is dead / gone).
private bool SaluteFinished()
{
    foreach (int id in m_saluteIds)
    {
        IPlayer player = Game.GetPlayer(id);
        if (player == null || player.IsRemoved || player.IsDead) continue;
        if (player.PerformedCommandCount < player.TotalCommandCount) return false;
    }
    return true;
}

// ---- step 2: losers death kneel infinitely, then everything stays as is ----

private void BeginCrouch(IPlayer[] players)
{
    m_crouchedIds.Clear();
    CrouchLosers(players);
    m_phase = PHASE_DONE;
}

private void CrouchLosers(IPlayer[] players)
{
    foreach (IPlayer player in players)
    {
        if (!IsLivingOnTeam(player, m_warLoser)) continue;
        if (m_crouchedIds.Contains(player.UniqueID)) continue;

        player.ClearCommandQueue();
        player.AddCommand(new PlayerCommand(PlayerCommandType.DeathKneelInfinite));
        m_crouchedIds.Add(player.UniqueID);
    }
}
// ============================================================================
//  MARLEY vs PARADIS  -  WAR TRACKER V2
//  Superfighters Deluxe map script (paste into the map editor's script window)
//
//  - No longer tracks battle wins, war counts, or co-op resets.
//  - Chat command:   /sh [minutes]   starts the war timer
//                    /sh [minutes]   again replaces (resets) it
//                    /sh 0           cancels it
//    The end time is kept in shared storage, so it survives round restarts.
//    It counts real time (not affected by slow motion).
//  - While no timer is set, input is disabled for every player.
//    Setting a timer enables it again.
//  - When the time is up, checks each Team 1 and Team 2 player's user TotalWins
//    via player.GetUser().TotalWins (players on any other team or with no active
//    user are ignored). The team whose player has the highest TotalWins wins.
//    If the round is already over at that moment, it happens in the next round.
//  - WIN:
//      1. input is disabled for every player
//      2. every living winner holding a gun fires 3 shots into the sky,
//         a winner without a gun drawn jumps 2 times
//      3. when that is finished every living loser enters infinite death kneel
//      4. input is never re-enabled for the rest of that match
//  - TIE:
//      every living player throws away the items in their inventory (players
//      with nothing stay idle). Input stays disabled until /sh sets a timer.
// ============================================================================

// ------------------------------- CONFIG -------------------------------------
private const string TEAM1_NAME          = "Marley";       // PlayerTeam.Team1
private const string TEAM2_NAME          = "Paradis";      // PlayerTeam.Team2
private const string TIMER_COMMAND       = "SH";           // chat command without '/', always uppercase
private const bool   REQUIRE_HOST_OR_MOD = true;           // only host/moderator can run /sh
private const bool   ANNOUNCE_RESULTS    = true;           // announce the result in chat

private const int    SALUTE_SHOTS               = 3;       // shots fired into the sky by each winner
private const int    SALUTE_SHOT_INTERVAL_MS    = 700;     // pause between those shots
private const int    SALUTE_AIM_DELAY_MS        = 600;     // after starting to aim, before the first shot
private const int    SALUTE_STOP_DELAY_MS       = 300;     // after lowering the aim, before the sequence ends
private const int    JUMP_COUNT                 = 5;       // jumps for a winner without a gun drawn
private const int    JUMP_DELAY_MS              = 300;     // pause after each landing
private const int    TIE_STEP_DELAY_MS          = 300;     // pause between tie throw steps
private const float  WIN_TIMEOUT_MS             = 10000f;  // losers kneel even if a winner is stuck
private const float  TIE_TIMEOUT_MS             = 15000f;
private const float  DECLARATION_START_DELAY_MS = 0f;      // wait after time is up before starting the salute
private const float  ROUND_START_GRACE_MS     = 4000f;     // let players spawn before an expired timer fires
private const float  TIMER_CHECK_INTERVAL_MS  = 500f;      // how often the timer is checked
private const string STORAGE_NAME             = "MarleyParadisWar";   // letters only
private const string STORAGE_END_KEY          = "WAR_END_TICKS";
// ----------------------------------------------------------------------------

private const int PHASE_WAIT   = 0;   // waiting for living players to exist / optional start delay
private const int PHASE_SALUTE = 1;   // winners are celebrating / tied players are throwing
private const int PHASE_DONE   = 2;   // sequence finished, everything stays locked

private Events.UpdateCallback m_updateCallback;
private Events.UserMessageCallback m_messageCallback;

private IScriptStorage m_storage;
private long  m_warEndTicks;          // UTC ticks when the war ends, 0 = no timer running
private float m_roundTime;
private float m_timerCheckTime;
private bool  m_waitingNoticeShown;

private bool       m_ceremony;          // a win or tie sequence is in control
private bool       m_isTie;
private PlayerTeam m_warWinner = PlayerTeam.Independent;
private PlayerTeam m_warLoser  = PlayerTeam.Independent;

private int    m_phase;
private float  m_phaseTime;
private System.Collections.Generic.List<int> m_actorIds    = new System.Collections.Generic.List<int>();
private System.Collections.Generic.List<int> m_crouchedIds = new System.Collections.Generic.List<int>();

// ============================== GAME HOOKS ==================================

public void OnStartup()
{
    m_storage = Game.GetSharedStorage(STORAGE_NAME);
    if (!m_storage.TryGetItemLong(STORAGE_END_KEY, out m_warEndTicks))
        m_warEndTicks = 0L;

    // If the timer ended more than 10 minutes ago, reset it
    if (m_warEndTicks > 0L)
    {
        long now = System.DateTime.UtcNow.Ticks;
        long timeSinceEnd = now - m_warEndTicks;
        long tenMinutesInTicks = 10L * System.TimeSpan.TicksPerMinute;
        
        if (timeSinceEnd > tenMinutesInTicks)
        {
            ClearTimer();
        }
    }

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
    m_roundTime += elapsed;

    if (m_ceremony)
        UpdateDeclaration(elapsed);
    else if (m_warEndTicks <= 0L)
        LockInput(Game.GetPlayers());     // no timer set: nobody can move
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

    // A round that already has a winner stays locked until it restarts.
    bool winnerLocked = m_ceremony && !m_isTie;
    if (!winnerLocked)
    {
        if (m_ceremony) EndTieCeremony();
        UnlockInput();
    }

    Game.ShowChatMessage("WAR: timer set, the war ends in " + minutes + " min"
        + (winnerLocked ? " (this round stays locked until restart)" : ""));
}

// ================================ TIMER =====================================

private void UpdateTimer(float elapsed)
{
    m_timerCheckTime += elapsed;
    if (m_timerCheckTime < TIMER_CHECK_INTERVAL_MS) return;
    m_timerCheckTime = 0f;

    if (System.DateTime.UtcNow.Ticks < m_warEndTicks) return;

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

    m_ceremony = true;
    m_phase = PHASE_WAIT;
    m_phaseTime = 0f;
    m_isTie = (winner == PlayerTeam.Independent);

    if (m_isTie)
    {
        Announce("WAR: tie! Both teams' highest TotalWins is " + team1Max);
        return;
    }

    m_warWinner = winner;
    m_warLoser  = (winner == PlayerTeam.Team1) ? PlayerTeam.Team2 : PlayerTeam.Team1;

    Announce("WAR: " + TeamName(winner) + " wins! ("
        + TEAM1_NAME + " max: " + (team1Max < 0 ? "N/A" : team1Max.ToString()) + " | "
        + TEAM2_NAME + " max: " + (team2Max < 0 ? "N/A" : team2Max.ToString()) + ")");
}

private void EndTieCeremony()
{
    foreach (IPlayer player in Game.GetPlayers())
    {
        if (player != null && !player.IsRemoved && !player.IsDead)
            player.ClearCommandQueue();
    }
    m_ceremony = false;
    m_isTie = false;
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

    // Input stays off during the sequence (also catches respawns / late joiners).
    // PlayerCommands only run while neither a user nor an AI controls the player.
    LockInput(players);

    m_phaseTime += elapsed;

    switch (m_phase)
    {
        case PHASE_WAIT:
            PlayerTeam teamA = m_isTie ? PlayerTeam.Team1 : m_warWinner;
            PlayerTeam teamB = m_isTie ? PlayerTeam.Team2 : m_warLoser;
            if (m_phaseTime >= DECLARATION_START_DELAY_MS && HasLivingPlayerOnTeam(players, teamA, teamB))
            {
                if (m_isTie) BeginTie(players);
                else BeginSalute(players);
            }
            break;

        case PHASE_SALUTE:
            float timeout = m_isTie ? TIE_TIMEOUT_MS : WIN_TIMEOUT_MS;
            if (m_phaseTime >= timeout || (m_phaseTime >= 500f && ActorsFinished()))
            {
                if (m_isTie) m_phase = PHASE_DONE;
                else BeginCrouch(players);
            }
            break;

        case PHASE_DONE:
            // Losers that show up after the sequence also end up death kneeling.
            if (!m_isTie) CrouchLosers(players);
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

private void UnlockInput()
{
    foreach (IPlayer player in Game.GetPlayers())
    {
        if (player != null && !player.IsRemoved && !player.IsInputEnabled)
            player.SetInputEnabled(true);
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

// ---- win, step 1: winners fire into the sky, or jump ------------------------

private void BeginSalute(IPlayer[] players)
{
    m_actorIds.Clear();

    foreach (IPlayer player in players)
    {
        if (!IsLivingOnTeam(player, m_warWinner)) continue;

        player.ClearCommandQueue();

        WeaponItemType drawn = player.CurrentWeaponDrawn;
        if (drawn == WeaponItemType.Handgun || drawn == WeaponItemType.Rifle)
        {
            EnsureAmmo(player, drawn);
            QueueSalute(player);
        }
        else
        {
            QueueJumps(player);
        }
        m_actorIds.Add(player.UniqueID);
    }

    m_phase = PHASE_SALUTE;
    m_phaseTime = 0f;
}

// Tops up the drawn gun if its magazine can't cover the salute.
private void EnsureAmmo(IPlayer player, WeaponItemType drawn)
{
    if (drawn == WeaponItemType.Handgun)
    {
        HandgunWeaponItem handgun = player.CurrentSecondaryWeapon;
        if (handgun.CurrentAmmo < SALUTE_SHOTS)
            player.SetCurrentSecondaryWeaponAmmo(System.Math.Max(SALUTE_SHOTS, handgun.MagSize), handgun.SpareMags);
    }
    else
    {
        RifleWeaponItem rifle = player.CurrentPrimaryWeapon;
        if (rifle.CurrentAmmo < SALUTE_SHOTS)
            player.SetCurrentPrimaryWeaponAmmo(System.Math.Max(SALUTE_SHOTS, rifle.MagSize), rifle.SpareMags);
    }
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

    player.AddCommand(new PlayerCommand(PlayerCommandType.StartAimAt, sky, SALUTE_AIM_DELAY_MS));
    for (int i = 0; i < SALUTE_SHOTS; i++)
        player.AddCommand(Cmd(PlayerCommandType.AttackOnce, SALUTE_SHOT_INTERVAL_MS));
    player.AddCommand(Cmd(PlayerCommandType.StopAim, SALUTE_STOP_DELAY_MS));
}

private void QueueJumps(IPlayer player)
{
    for (int i = 0; i < JUMP_COUNT; i++)
    {
        player.AddCommand(new PlayerCommand(PlayerCommandType.Jump));
        player.AddCommand(Cmd(PlayerCommandType.WaitLand, JUMP_DELAY_MS));
    }
}

// ---- tie: everybody throws their items away --------------------------------

private void BeginTie(IPlayer[] players)
{
    m_actorIds.Clear();

    foreach (IPlayer player in players)
    {
        if (player == null || player.IsRemoved || player.IsDead) continue;

        player.ClearCommandQueue();

        if (player.CurrentMeleeMakeshiftWeapon.WeaponItem != WeaponItem.NONE)
            QueueThrow(player, PlayerCommandType.DrawMelee);
        if (player.CurrentMeleeWeapon.WeaponItem != WeaponItem.NONE)
            QueueThrow(player, PlayerCommandType.DrawMelee);
        if (player.CurrentSecondaryWeapon.WeaponItem != WeaponItem.NONE)
            QueueThrow(player, PlayerCommandType.DrawHandgun);
        if (player.CurrentPrimaryWeapon.WeaponItem != WeaponItem.NONE)
            QueueThrow(player, PlayerCommandType.DrawRifle);

        // Grenades, mines etc. are dropped, not thrown, so nothing goes off.
        if (player.CurrentThrownItem.WeaponItem != WeaponItem.NONE)
        {
            player.AddCommand(Cmd(PlayerCommandType.DrawThrowable, TIE_STEP_DELAY_MS));
            player.AddCommand(Cmd(PlayerCommandType.Drop, TIE_STEP_DELAY_MS));
        }

        // No player command can discard a powerup without using it.
        if (player.CurrentPowerupItem.WeaponItem != WeaponItem.NONE)
        {
            int face = (player.FacingDirection < 0) ? -1 : 1;
            player.Disarm(WeaponItemType.Powerup, new Vector2(face * 3f, 5f));
        }

        m_actorIds.Add(player.UniqueID);
    }

    m_phase = PHASE_SALUTE;
    m_phaseTime = 0f;
}

private void QueueThrow(IPlayer player, PlayerCommandType drawCommand)
{
    player.AddCommand(Cmd(drawCommand, TIE_STEP_DELAY_MS));
    player.AddCommand(Cmd(PlayerCommandType.EnterThrowingMode, TIE_STEP_DELAY_MS));
    player.AddCommand(Cmd(PlayerCommandType.PrepareThrow, TIE_STEP_DELAY_MS));
    player.AddCommand(Cmd(PlayerCommandType.Throw, TIE_STEP_DELAY_MS));
    player.AddCommand(Cmd(PlayerCommandType.ExitThrowingMode, TIE_STEP_DELAY_MS));
}

// True once everyone taking part has run through their whole command queue
// (or is dead / gone).
private bool ActorsFinished()
{
    foreach (int id in m_actorIds)
    {
        IPlayer player = Game.GetPlayer(id);
        if (player == null || player.IsRemoved || player.IsDead) continue;
        if (player.PerformedCommandCount < player.TotalCommandCount) return false;
    }
    return true;
}

// ---- win, step 2: losers death kneel infinitely, everything stays as is ----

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
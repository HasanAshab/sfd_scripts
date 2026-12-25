// CoopGameOver - Automatically restarts the game when no human players remain

private bool gameOverTriggered = false;
private bool timeLimitTriggered = false;
private float gameStartTime = 0;
private const float EARLY_DEATH_WINDOW = 10000; // 10 seconds in milliseconds

public void OnStartup()
{
    // Record game start time
    gameStartTime = Game.TotalElapsedGameTime;
    
    // Reset time limit flag and clear time limit at the start of every match
    timeLimitTriggered = false;
    Game.RunCommand("/TIMELIMIT 0");
    
    // Initialize shared storage early to avoid potential freezing
    IScriptStorage storage = Game.GetSharedStorage("SuperDSCoopSync");
    // Just access it to initialize - no need to set anything
    
    // Set up player death callback to check for early deaths
    Events.PlayerDeathCallback.Start(OnPlayerDeath);
    
    // Create a timer that checks every 500ms for human players
    IObjectTimerTrigger checkTimer = (IObjectTimerTrigger)Game.CreateObject("TimerTrigger");
    checkTimer.SetIntervalTime(500);
    checkTimer.SetRepeatCount(0); // Infinite repeat
    checkTimer.SetScriptMethod("CheckForHumanPlayers");
    checkTimer.Trigger();
}

public void OnPlayerDeath(IPlayer player, PlayerDeathArgs args)
{
    // Don't check if game over is already triggered
    if (gameOverTriggered)
        return;

    // Check if this is a human player dying within the first 10 seconds
    if (!player.IsBot)
    {
        float currentTime = Game.TotalElapsedGameTime;
        float timeSinceStart = currentTime - gameStartTime;
        
        if (timeSinceStart <= EARLY_DEATH_WINDOW)
        {
            gameOverTriggered = true;
            
            // Show a message before restarting
            Game.ShowPopupMessage("Human player died too early. Restarting game...");
            Game.RunCommand("slowmo 0");
            Game.RunCommand("gameover");
        }
    }
}

public void CheckForHumanPlayers(TriggerArgs args)
{
    // Don't check if game over is already triggered
    if (gameOverTriggered)
        return;
    
    // Check if SuperDS.cs is in the middle of splitting P2
    IScriptStorage storage = Game.GetSharedStorage("SuperDSCoopSync");
    bool p2IsSplitting = false;
    float splitEndTime = 0;
    
    // Try to get splitting status from shared storage
    if (storage.TryGetItemBool("P2_SPLITTING", out p2IsSplitting) && p2IsSplitting)
    {
        // P2 is splitting - check if split time hasn't expired
        if (storage.TryGetItemFloat("P2_SPLIT_TIME", out splitEndTime))
        {
            if (Game.TotalElapsedGameTime < splitEndTime)
            {
                // P2 is still in splitting process - don't restart yet
                return;
            }
        }
    }
        
    int aliveHumanCount = 0;
    
    // Get all players and count how many are human (not bots) and alive
    IPlayer[] players = Game.GetPlayers();
    
    foreach (IPlayer player in players)
    {
        // Check if player is not a bot and is alive
        if (!player.IsBot && !player.IsDead)
        {
            aliveHumanCount++;
        }
    }

    // If no human players exist, restart the game
    if (aliveHumanCount == 0 && players.Length > 0)
    {
        gameOverTriggered = true;
        
        // Show a message before restarting
        Game.ShowPopupMessage("No human players remaining. Restarting game...");
        Game.RunCommand("slowmo 0");
        Game.RunCommand("gameover");
    }
    // More than one human alive: disable/reset time limit
    if (aliveHumanCount > 1 && timeLimitTriggered)
    {
        timeLimitTriggered = false;
        Game.RunCommand("/TIMELIMIT 0");
    }
    // Exactly one human alive: apply 60-second time limit
    else if (aliveHumanCount == 1 && !timeLimitTriggered)
    {
        timeLimitTriggered = true;
        Game.RunCommand("/TIMELIMIT 60");
    }
}

public void OnPlayerSpawned(IPlayer player)
{
    // Reset the flag when a new game starts and update game start time
    gameOverTriggered = false;
    gameStartTime = Game.TotalElapsedGameTime;
}
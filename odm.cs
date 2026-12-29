//GrapplingHook Script - Performance Optimized Version
//Made by ClockworkDice
//Optimized for memory efficiency and performance
//
// WHAT CHANGED VS THE ORIGINAL (functionally identical, same features):
//  1. PlayerModifiers get/set consolidated: the original called ply.GetModifiers()/
//     SetModifiers() up to 2x each per tick (once for impact protection, once for the
//     gas bar) for EVERY player, EVERY 10ms, for the whole match - even players who
//     never touch the hook. PlayerModifiers is a full object (not a small struct), so
//     each Get call allocates a new one. This version merges both into a single
//     Get + single Set per tick, and skips the call completely when nothing actually
//     changed (idle players now do ZERO PlayerModifiers calls most ticks).
//  2. Tick source switched from a persistent "TimerTrigger" world object + string-based
//     SetScriptMethod dispatch to Events.UpdateCallback with a direct delegate. Same
//     10ms cadence, same infinite repeat - just no extra world object and no
//     string-keyed method lookup every tick.
//  3. Game.GetPlayers() is now fetched ONCE per tick for all controllers combined
//     (previously each RopeController could call it independently while a hook was
//     mid-flight).
//  4. Vector2.Distance (sqrt) replaced with Vector2.DistanceSquared for pure
//     threshold/range checks (hook range, hook break distance, player proximity,
//     melee ranges, swing-pull distance). Actual distance is only computed with
//     Math.Sqrt when a value (not just a yes/no) is needed, and only after the cheap
//     squared check passes.
//  5. The swing-pull physics computed the same sqrt distance twice per tick
//     (once via Vector2.Distance for the range check, once via Math.Sqrt while
//     normalizing the pull direction). Now computed once.
//  6. Crate-refill detection no longer polls Game.GetObjectsByArea() around every
//     player on every single 10ms tick for as long as that player is below full gas
//     (previously this ran forever, for the whole match, for anyone who'd ever used
//     the hook). IObject.DestructionInitiated is a one-tick-transient flag ("about to
//     be removed next clean-cycle"), so simply polling less often risks missing it
//     entirely rather than just detecting it late - that's not a safe trade to make.
//     Instead this uses Events.ObjectTerminatedCallback, the documented push
//     notification for exactly this ("run just before the object is about to be
//     destroyed or removed"). It's zero-cost when nothing is being destroyed and,
//     unlike polling, can't miss the window. See OnObjectTerminated/TryClaimGasRefill
//     below - same 30x30 box, same gas cap, same "first eligible player claims it"
//     behavior as the original. The one approximation: the original box check was
//     against the crate's full bounding box via Game.GetObjectsByArea, this checks
//     the crate's position point - identical in practice for a crate-sized object.
//  7. Melee lookup in OnPlayerMeleeAction switched from a linear scan to a
//     Dictionary lookup.
//  8. Small per-event heap allocations removed: PendingFallRelease is now a struct
//     instead of a class, and the melee "player UID" scratch buffer is a reused
//     instance array instead of a fresh int[] on every qualifying melee hit.
//  9. A couple of redundant duplicate calls within the same tick were removed
//     (Game.TotalElapsedGameTime cached once per Update()/OnMeleeAction() call
//     instead of being re-read up to 8+ times; GetWorldPosition() no longer called
//     twice back-to-back for the aim indicator).
//
// Nothing about player-facing behavior, timings, costs, or feature logic was changed
// (aside from the one noted approximation in #6) - only how often/how expensively
// the engine is asked for the same information.
//
// FIX (post-playtest): added OnShutdown(). Events.UpdateCallback/ObjectTerminated-
// Callback/PlayerMeleeActionCallback subscriptions are not tied to the match/world
// lifecycle the way a world object (the original's TimerTrigger) is - they keep the
// script instance alive until something calls .Stop() on them. Left unstopped, this
// can hold the previous match's sandbox alive into the next match's sandbox-creation
// step and break scripting for that next match entirely. OnShutdown() is the
// documented hook ("called before a map restart / script deactivates") for exactly
// this cleanup, and now stops all three.

public class RopeController
{
	// Object references
	public IObjectDistanceJoint distanceJoint;
	public IObjectTargetObjectJoint targetObjectJoint;
	public IObjectDistanceJoint regulatorDistanceJoint;
	public IObjectTargetObjectJoint regulatorTargetObjectJoint;
	public IPlayer ply;
	public IObject playerSwingRegulator;
	public IObject anchor;
	public IObject hook;

	// State flags
	public bool isOnRope;
	private bool wasWalkingPressed;
	private bool wasCrouching;
	private bool crouchGasShown;
	private bool walkPressConsumedByCancel;
	private bool pendingGrab;
	private bool pulling;
	private bool isAiming;
	private bool wasRolling;
	private bool wasDiving; // Track diving specifically
	private bool diveRollPowerupActive; // Track if we're waiting for the post-dive roll
	private bool hasLeftGroundSinceGrab;
	private bool impactProtectionActive; // tracks whether we've currently pushed the 0.5 impact modifier to the engine

	// Timing values
	private float ropeReleaseTime;
	private float lastMeleeActionTime;
	private float rollPowerUpEndTime;
	private float walkKeyHoldTime;
	private float grabTime;
	private float lastRopeShrinkTime;
	private float aimAngle;
	private float originalImpactDamageMod = -1f;
	private float currentGas = GAS_MAX_CAPACITY;
	private float lastSyncedGas = GAS_MAX_CAPACITY; // last value actually pushed to PlayerModifiers
	private float slowmoEndRealTime; // Real-time when slowmo should end (unaffected by slowmo)

	// Counters
	private int meleeAreaAttacksRemaining;

	// Vectors (cached to avoid allocations)
	private Vector2 aimStartPosition;
	private Vector2 pendingAnchorPos;
	private Vector2 hookThrowPos;
	private Vector2 lastGoodRegulatorPos;
	private bool hasLastGoodRegulatorPos;
	private bool debugRegulatorGuard = true; // set to false once it's sorted

	// Object reference
	private IObjectText aimIndicator;
	private IObject hookPipe; // BgRailing02A visual hook pipe
	
	// Gas bar visualization using separate text objects for each asterisk
	private IObjectText[] gasIndicatorSegments = null;
	private const int GAS_BAR_SEGMENTS = 6; // 6 asterisk segments
	private const float GAS_PER_SEGMENT = GAS_MAX_CAPACITY / GAS_BAR_SEGMENTS; // ~16.67f per asterisk
	private const float GAS_BAR_OFFSET_Y = 22f; // Height above player head
	private const float GAS_BAR_SEGMENT_SPACING = 3f; // Space between asterisks
	private const float GAS_INDICATOR_SHOW_DURATION = 300f;
	private float gasIndicatorHideTime; // When to hide the gas indicator
	private float crouchStartTime; // When the player started crouching

	// Reused scratch buffer for the melee "is this object actually a player" check,
	// avoids allocating a fresh int[] on every qualifying melee hit.
	private int[] meleePlayerUIDScratch = new int[8];

	// Constants (all in one place for easy tuning)
	private const float IMPACT_PROTECTION_DURATION = 2000f;
	private const float MELEE_COOLDOWN = 100f;
	private const int MAX_MELEE_AREA_ATTACKS_PER_ROPE = 2;
	// Public so the script-level Events.ObjectTerminatedCallback handler (which only
	// has one static/shared registration for the whole match, not one per player)
	// can filter on the same prefix without duplicating the literal.
	public const string GAS_REFILL_OBJECT_PREFIX = "Supply";
	// Half-width of the original 30x30 axis-aligned box used for the refill check
	// (Area(playerPos.Y+15, playerPos.X-15, playerPos.Y-15, playerPos.X+15)).
	private const float GAS_REFILL_BOX_HALF_WIDTH = 15f;
	private const float MELEE_DAMAGE_MAX_DISTANCE = 23f;
	private const float MELEE_DAMAGE_MID_DISTANCE = 15f;
	private const float MELEE_DAMAGE_MIN_DISTANCE = 3f;
	private const float MELEE_DAMAGE_MIN_MULTIPLIER = 1f;
	private const float MELEE_DAMAGE_MID_MULTIPLIER = 1.4f;
	private const float MELEE_DAMAGE_MAX_MULTIPLIER = 1.9f;
	private const float MELEE_DAMAGE_OBJECT_MODIFIER = 1f;
	private const float GAS_MAX_CAPACITY = 60f;
	private const float GAS_PULL_COST_PER_SECOND = 10f;
	private const float GAS_THROW_COST = 2f;
	private const float GAS_REFILL_FROM_CRATE = 17f;
	private const float ROLL_POWERUP_DURATION = 2000f; // Normal roll duration
	private const float DIVE_POWERUP_DURATION = 4000f; // Dive duration (4 seconds)
	private const float DIVE_SLOWMO_DURATION = 4000f; // Slowmo duration in real milliseconds (4 seconds)
	private const float DIVE_SLOWMO_SPEED = 0.25f; // Slowmo speed (25% of normal)
	private const float ROLL_HIT_FALL_INPUT_DISABLE_DURATION = 2000f;
	private const float BLOCK_STUN_EXTRA_DURATION = 1500f; // Extra stun duration when blocking (+1.5s)
	private const float BLOCK_DAMAGE_MULTIPLIER = 0.10f; // 10% damage when blocking
	private const float AIM_DISTANCE = 25f;
	private const float AIM_ROTATE_SPEED = 0.06f;
	private const float QUICK_TAP_THRESHOLD = 200f;
	private const float HOOK_PIPE_OFFSET_X = 1f; // Horizontal offset from player (at glove position)
	private const float HOOK_PIPE_OFFSET_Y = 4f; // Vertical offset from player (at glove position)
	private const float HOOK_PIPE_DEFAULT_ROTATION = 7.9f; // Default rotation offset in radians (matching Cart Titan gun pipe)
	private const float GRAB_DELAY_MS = 100f;
	private const float PULL_FORCE = 0.7f;
	private const float MIN_PULL_DIST = 20f;
	private const float MIN_HOOK_BREAK_DIST = 60f;
	private const float MAX_HOOK_RANGE = 230f;
	private const float ROPE_SHRINK_INTERVAL_MS = 100f;
	private const float GAS_COST_PER_TICK = (GAS_PULL_COST_PER_SECOND / 100f); // Precomputed
	private const float DOWNWARD_FORCE_REDUCTION = 0.8f;
	private const float HOOK_PLAYER_PROXIMITY_DIST = 10f;
	private const float MAX_REGULATOR_ANCHOR_DIST = MAX_HOOK_RANGE * 2f;
	private const float MAX_REGULATOR_ANCHOR_DIST_SQ = MAX_REGULATOR_ANCHOR_DIST * MAX_REGULATOR_ANCHOR_DIST;
	private const float MAX_REGULATOR_JUMP = 120f; // max believable movement in one tick
	private const float MAX_REGULATOR_JUMP_SQ = MAX_REGULATOR_JUMP * MAX_REGULATOR_JUMP;

	// Precomputed squared thresholds - lets range/threshold checks skip Math.Sqrt entirely.
	private const float MAX_HOOK_RANGE_SQ = MAX_HOOK_RANGE * MAX_HOOK_RANGE;
	private const float MIN_HOOK_BREAK_DIST_SQ = MIN_HOOK_BREAK_DIST * MIN_HOOK_BREAK_DIST;
	private const float MIN_PULL_DIST_SQ = MIN_PULL_DIST * MIN_PULL_DIST;
	private const float HOOK_PLAYER_PROXIMITY_DIST_SQ = HOOK_PLAYER_PROXIMITY_DIST * HOOK_PLAYER_PROXIMITY_DIST;
	private const float MELEE_DAMAGE_MAX_DISTANCE_SQ = MELEE_DAMAGE_MAX_DISTANCE * MELEE_DAMAGE_MAX_DISTANCE;

	// Static list for pending fall releases (shared across all controllers)
	private static List<PendingFallRelease> pendingFallReleases = new List<PendingFallRelease>(4); // Pre-allocate capacity
	public static Dictionary<int, RopeController> Controllers = new Dictionary<int, RopeController>();

	// Slow motion compensation. The update callback keeps firing while less GAME time
	// passes between calls, so anything added "per tick" has to be scaled down.
	// TickScale is exactly 1 at normal speed.
	private static float TickScale = 1f;
	private static float lastTickTime = 0f;
	private static float normalTickMs = 1000f / 60f; // replaced by the measured value at normal speed

	public static void UpdateTickScale()
	{
		float now = Game.TotalElapsedGameTime;
		float delta = now - lastTickTime;
		lastTickTime = now;

		if(Game.SlowmotionModifier >= 0.99f)
		{
			// Normal speed: learn how long one tick really is, leave forces untouched
			if(delta > 0f && delta < 50f) normalTickMs += (delta - normalTickMs) * 0.1f;
			TickScale = 1f;
		}
		else
		{
			TickScale = Math.Max(0f, Math.Min(1f, delta / normalTickMs));
		}
	}

	// Struct instead of class: entries live inline in the List's backing array
	// instead of each being a separate heap allocation.
	private struct PendingFallRelease
	{
		public IPlayer Player;
		public float ReleaseTime;
	}

	public RopeController(IPlayer ply)
	{
		this.ply = ply;
		Controllers[ply.UniqueID] = this;

		// TEMP: Disabled for now
		// // Apply custom clothing
		// IProfile profile = ply.GetProfile();
		// Gender playerGender = profile.Gender;

		// profile.ChestOver = new IProfileClothingItem(
		// 	playerGender == Gender.Female ? "Jacket_fem" : "Jacket",
		// 	"ClothingOrange", "ClothingOrange"
		// );
		// profile.Feet = new IProfileClothingItem("RidingBoots", "ClothingDarkBrown");
		// profile.Accessory = new IProfileClothingItem(
		// 	playerGender == Gender.Female ? "Armband_fem" : "Armband",
		// 	"ClothingGray"
		// );

		// ply.SetProfile(profile);

		// Setup gas system - no longer using PlayerModifiers energy bar
		// Gas is tracked internally and displayed with emoji indicators
		currentGas = GAS_MAX_CAPACITY;
		lastSyncedGas = GAS_MAX_CAPACITY;
		
		// Create hook pipe visual
		CreateHookPipe();
	}

	public void CancelRope(float now)
	{
		// Destroy all rope-related objects
		if(distanceJoint != null) { distanceJoint.Destroy(); distanceJoint = null; }
		if(targetObjectJoint != null) { targetObjectJoint.Destroy(); targetObjectJoint = null; }
		if(regulatorDistanceJoint != null) { regulatorDistanceJoint.Destroy(); regulatorDistanceJoint = null; }
		if(regulatorTargetObjectJoint != null) { regulatorTargetObjectJoint.Destroy(); regulatorTargetObjectJoint = null; }
		if(anchor != null) { anchor.Destroy(); anchor = null; }
		if(playerSwingRegulator != null) { playerSwingRegulator.Destroy(); playerSwingRegulator = null; }
		if(hook != null) { hook.Destroy(); hook = null; }

		pendingGrab = false;
		pulling = false;
		hasLastGoodRegulatorPos = false;

		if(isOnRope) ropeReleaseTime = now;
		isOnRope = false;

		walkKeyHoldTime = now;
	}

	public void CancelAiming()
	{
		if(aimIndicator != null)
		{
			aimIndicator.Remove();
			aimIndicator = null;
		}
		isAiming = false;
		// Don't hide gas indicator here - let it auto-hide after duration
	}
	
	// Creates the hook pipe visual (BgRailing02A)
	private void CreateHookPipe()
	{
		if(hookPipe != null && !hookPipe.IsRemoved) return;
		
		Vector2 playerPos = ply.GetWorldPosition();
		int facing = ply.FacingDirection;
		
		// Place pipe at glove position (offset from player)
		Vector2 pipePos = new Vector2(
			playerPos.X + (facing * HOOK_PIPE_OFFSET_X),
			playerPos.Y + HOOK_PIPE_OFFSET_Y
		);
		
		hookPipe = Game.CreateObject("BgRailing02A", pipePos);
		if(hookPipe != null)
		{
			// Set initial rotation to point forward
			hookPipe.SetAngle(HOOK_PIPE_DEFAULT_ROTATION);
		}
	}
	
	// Destroys the hook pipe visual
	private void DestroyHookPipe()
	{
		if(hookPipe != null && !hookPipe.IsRemoved)
		{
			hookPipe.Remove();
		}
		hookPipe = null;
	}
	
	// Updates hook pipe position and rotation
	private void UpdateHookPipe()
	{
		if(hookPipe == null || hookPipe.IsRemoved)
		{
			CreateHookPipe();
			return;
		}
		
		Vector2 playerPos = ply.GetWorldPosition();
		int facing = ply.FacingDirection;
		
		// Update pipe position to follow player's glove
		Vector2 pipePos = new Vector2(
			playerPos.X + (facing * HOOK_PIPE_OFFSET_X),
			playerPos.Y + HOOK_PIPE_OFFSET_Y
		);
		hookPipe.SetWorldPosition(pipePos);
		
		// Update pipe rotation based on aim (if aiming) or default forward direction
		if(isAiming)
		{
			float pipeAngle;
			if(facing == 1)
			{
				pipeAngle = aimAngle + HOOK_PIPE_DEFAULT_ROTATION;
			}
			else
			{
				// Mirror for left-facing: reflect aim direction across the vertical axis
				// (d -> PI - d) and negate the sprite rotation. Simplifies to this.
				pipeAngle = aimAngle - (float)Math.PI - HOOK_PIPE_DEFAULT_ROTATION;
			}
			hookPipe.SetAngle(pipeAngle);
		}
		else
		{
			// Default forward rotation based on facing direction
			float baseRotation = facing == 1 ? HOOK_PIPE_DEFAULT_ROTATION : -HOOK_PIPE_DEFAULT_ROTATION;
			hookPipe.SetAngle(baseRotation);
		}
	}
	
	// Creates/updates the gas indicator with separate colored asterisks
	private void ShowGasIndicator(float now)
	{
		// Calculate how many segments should be filled
		int filledSegments = (int)Math.Ceiling(currentGas / GAS_PER_SEGMENT);
		if(filledSegments > GAS_BAR_SEGMENTS) filledSegments = GAS_BAR_SEGMENTS;
		if(filledSegments < 0) filledSegments = 0;
		
		Vector2 playerPos = ply.GetWorldPosition();
		
		// Calculate layout
		float totalWidth = (GAS_BAR_SEGMENTS - 1) * GAS_BAR_SEGMENT_SPACING;
		float startX = playerPos.X - (totalWidth / 2f);
		
		// Create segments if they don't exist
		if(gasIndicatorSegments == null)
		{
			gasIndicatorSegments = new IObjectText[GAS_BAR_SEGMENTS];
			
			for(int i = 0; i < GAS_BAR_SEGMENTS; i++)
			{
				IObjectText segment = (IObjectText)Game.CreateObject("Text", 
					new Vector2(startX + (i * GAS_BAR_SEGMENT_SPACING), playerPos.Y + GAS_BAR_OFFSET_Y));
				segment.SetTextAlignment(TextAlignment.Middle);
				segment.SetTextScale(1.2f);
				segment.SetText(".");
				gasIndicatorSegments[i] = segment;
			}
		}
		
		// Update colors and positions
		for(int i = 0; i < GAS_BAR_SEGMENTS; i++)
		{
			if(gasIndicatorSegments[i] != null)
			{
				gasIndicatorSegments[i].SetWorldPosition(
					new Vector2(startX + (i * GAS_BAR_SEGMENT_SPACING), playerPos.Y + GAS_BAR_OFFSET_Y));
				
				// Set color based on filled state
				if(i < filledSegments)
				{
					gasIndicatorSegments[i].SetTextColor(new Color(0, 255, 153)); // Green #00FF99
				}
				else
				{
					gasIndicatorSegments[i].SetTextColor(new Color(136, 136, 136)); // Grey #888888
				}
			}
		}
		
		// Set hide time
		gasIndicatorHideTime = now + GAS_INDICATOR_SHOW_DURATION;
	}
	
	private void HideGasIndicator()
	{
		if(gasIndicatorSegments != null)
		{
			for(int i = 0; i < GAS_BAR_SEGMENTS; i++)
			{
				if(gasIndicatorSegments[i] != null)
				{
					gasIndicatorSegments[i].Remove();
				}
			}
			gasIndicatorSegments = null;
		}
	}

	private void UpdateGasIndicator(float now, bool isCrouching)
	{
		if(gasIndicatorSegments != null)
		{
			if(now >= gasIndicatorHideTime && !isCrouching)
			{
				// Time to hide - remove all segments
				HideGasIndicator();
			}
			else
			{
				// Update positions to follow player
				Vector2 playerPos = ply.GetWorldPosition();
				float totalWidth = (GAS_BAR_SEGMENTS - 1) * GAS_BAR_SEGMENT_SPACING;
				float startX = playerPos.X - (totalWidth / 2f);
				
				for(int i = 0; i < GAS_BAR_SEGMENTS; i++)
				{
					if(gasIndicatorSegments[i] != null)
					{
						gasIndicatorSegments[i].SetWorldPosition(
							new Vector2(startX + (i * GAS_BAR_SEGMENT_SPACING), playerPos.Y + GAS_BAR_OFFSET_Y));
					}
				}
			}
		}
	}

	private void ThrowHook(float angleRadians)
	{
		if(currentGas < GAS_THROW_COST)
		{
			Game.PlaySound("OutOfAmmoHeavy", ply.GetWorldPosition());
			return;
		}

		currentGas -= GAS_THROW_COST;
		if(currentGas < 0f) currentGas = 0f;

		float cos = (float)Math.Cos(angleRadians);
		float sin = (float)Math.Sin(angleRadians);
		Vector2 playerPos = ply.GetWorldPosition();

		hook = Game.CreateObject("Bottle00Broken",
			new Vector2(playerPos.X + cos * 10, playerPos.Y + 10),
			0f,
			new Vector2(cos * 40, sin * 40),
			0f);
		hookThrowPos = playerPos;
	}

	[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
	private float GetDefaultAimAngle()
	{
		return (float)Math.Atan2(20f, ply.FacingDirection * 20f);
	}

	private void BuildRegulatorJoints()
	{
		if(regulatorDistanceJoint != null) regulatorDistanceJoint.Destroy();
		if(regulatorTargetObjectJoint != null) regulatorTargetObjectJoint.Destroy();

		Vector2 anchorPos = anchor.GetWorldPosition();
		Vector2 regPos = playerSwingRegulator.GetWorldPosition();

		IObjectDistanceJoint newDistanceJoint = (IObjectDistanceJoint)Game.CreateObject("DistanceJoint");
		newDistanceJoint.SetWorldPosition(anchorPos);
		newDistanceJoint.SetTargetObject(anchor);

		IObjectTargetObjectJoint newTargetObjectJoint = (IObjectTargetObjectJoint)Game.CreateObject("TargetObjectJoint");
		newTargetObjectJoint.SetWorldPosition(new Vector2(regPos.X, regPos.Y + 8f));
		newTargetObjectJoint.SetTargetObject(playerSwingRegulator);

		newDistanceJoint.SetTargetObjectJoint(newTargetObjectJoint);
		newDistanceJoint.SetLineVisual(LineVisual.DJWire);
		newDistanceJoint.SetLengthType(DistanceJointLengthType.Elastic);

		regulatorDistanceJoint = newDistanceJoint;
		regulatorTargetObjectJoint = newTargetObjectJoint;
	}

	// Consolidates impact protection state management. No longer manages gas bar
	// since we use emoji indicators instead of PlayerModifiers.CurrentEnergy.
	private void SyncPlayerState(float now, bool shouldHaveProtection)
	{
		bool enteringProtection = shouldHaveProtection && !impactProtectionActive;
		bool leavingProtection = !shouldHaveProtection && (impactProtectionActive || originalImpactDamageMod >= 0f);

		if(!enteringProtection && !leavingProtection) return;

		PlayerModifiers mods = ply.GetModifiers();

		if(enteringProtection)
		{
			if(originalImpactDamageMod < 0f && mods.ImpactDamageTakenModifier >= 0f)
			{
				originalImpactDamageMod = mods.ImpactDamageTakenModifier;
			}
			mods.ImpactDamageTakenModifier = 0.5f;
			impactProtectionActive = true;
		}
		else if(leavingProtection)
		{
			if(originalImpactDamageMod >= 0f)
			{
				mods.ImpactDamageTakenModifier = originalImpactDamageMod;
			}
			impactProtectionActive = false;
			originalImpactDamageMod = -1f;
			ropeReleaseTime = 0f;
		}

		ply.SetModifiers(mods);
	}

	// allPlayers is fetched once per tick by the caller and shared across every
	// RopeController instead of each one calling Game.GetPlayers() independently.
	public void Update(IPlayer[] allPlayers)
	{
		// Check if this player is a titan - skip rope controller if they are
		if (IsTitanPlayer(ply))
		{
			// Hide hook pipe for titans
			if(hookPipe != null)
			{
				DestroyHookPipe();
			}
			return; // Don't execute rope controller for titan players
		}
		
		// Update hook pipe position/rotation every tick
		UpdateHookPipe();
		
		float now = Game.TotalElapsedGameTime; // read once, reused for the whole tick
		float realNow = Game.TotalElapsedRealTime; // real-time for slowmo tracking

		// Check if slowmo should end (using real-time)
		if(slowmoEndRealTime > 0f && realNow >= slowmoEndRealTime)
		{
			Game.RunCommand("/settime 1");
			slowmoEndRealTime = 0f;
		}

		// Gas refill from crates is now handled by the script-level
		// Events.ObjectTerminatedCallback (see OnObjectTerminated) instead of a
		// per-tick area query here - see the file header for why.

		bool isWalkingNow = ply.IsWalking;
		bool walkJustPressed = isWalkingNow && !wasWalkingPressed;
		bool walkJustReleased = !isWalkingNow && wasWalkingPressed;

		// Cancel rope/hook if walk pressed while rope active
		if(!ply.IsDead && walkJustPressed && (hook != null || pendingGrab || isOnRope))
		{
			CancelAiming();
			CancelRope(now);
			walkPressConsumedByCancel = true;
			wasWalkingPressed = isWalkingNow;
			return;
		}

		// Aiming system
		if(walkJustPressed && !isOnRope && hook == null && !pendingGrab && !isAiming)
		{
			walkKeyHoldTime = now;
		}

		if(!ply.IsDead && isWalkingNow && !walkPressConsumedByCancel && !isOnRope && hook == null && !pendingGrab && !isAiming)
		{
			if(now - walkKeyHoldTime >= QUICK_TAP_THRESHOLD)
			{
				isAiming = true;
				aimAngle = GetDefaultAimAngle();
				aimStartPosition = ply.GetWorldPosition();

				aimIndicator = (IObjectText)Game.CreateObject("Text", aimStartPosition);
				aimIndicator.SetText("+");
				aimIndicator.SetTextScale(0.8f);
				aimIndicator.SetTextAlignment(TextAlignment.Middle);
				aimIndicator.SetTextColor(new Color(255, 255, 255));
			}
		}

		if (ply.IsDead) {
			// do nothing
		}
		else if(isAiming)
		{
			int facingDir = ply.FacingDirection;

			// Rotation input
			if(ply.KeyPressed(facingDir == 1 ? VirtualKey.AIM_RUN_RIGHT : VirtualKey.CROUCH_ROLL_DIVE))
				aimAngle -= AIM_ROTATE_SPEED;
			if(ply.KeyPressed(facingDir == 1 ? VirtualKey.CROUCH_ROLL_DIVE : VirtualKey.AIM_RUN_LEFT))
				aimAngle += AIM_ROTATE_SPEED;

			// Lock position
			Vector2 pos = ply.GetWorldPosition();
			pos.X = aimStartPosition.X;
			ply.SetWorldPosition(pos);

			Vector2 vel = ply.GetLinearVelocity();
			vel.X = 0f;
			ply.SetLinearVelocity(vel);

			// Update indicator - reuse `pos` (the position we just set) instead of
			// asking the engine for the player's position again.
			if(aimIndicator != null)
			{
				aimIndicator.SetWorldPosition(new Vector2(
					pos.X + (float)Math.Cos(aimAngle) * AIM_DISTANCE,
					pos.Y + (float)Math.Sin(aimAngle) * AIM_DISTANCE
				));
			}

			if(walkJustReleased)
			{
				ThrowHook(aimAngle);
				CancelAiming();
			}
		}
		else if(walkJustReleased && !walkPressConsumedByCancel && hook == null && !pendingGrab && !isOnRope)
		{
			if(now - walkKeyHoldTime < QUICK_TAP_THRESHOLD)
			{
				ThrowHook(GetDefaultAimAngle());
			}
		}

		if(walkJustReleased) walkPressConsumedByCancel = false;

		// Hook collision detection
		if(hook != null && !hook.DestructionInitiated)
		{
			Vector2 hookPos = hook.GetWorldPosition();
			float distanceFromThrowSq = Vector2.DistanceSquared(hookPos, hookThrowPos);

			if(distanceFromThrowSq >= MAX_HOOK_RANGE_SQ)
			{
				hook.Destroy();
			}
			else if(distanceFromThrowSq >= MIN_HOOK_BREAK_DIST_SQ)
			{
				Area checkArea = new Area(hookPos.Y + 5, hookPos.X - 5, hookPos.Y - 5, hookPos.X + 5);
				IObject[] nearbyObjects = Game.GetObjectsByArea(checkArea);

				bool hitSomething = false;
				int objCount = nearbyObjects.Length;
				for(int i = 0; i < objCount && !hitSomething; i++)
				{
					IObject obj = nearbyObjects[i];
					string objName = obj.Name;
					if(obj.UniqueID != hook.UniqueID && obj.UniqueID != ply.UniqueID &&
					   !objName.StartsWith("Bg") && !objName.StartsWith("BG") &&
					   !objName.StartsWith("SoundArea") && !objName.Contains("Spawn") &&
					   !objName.Contains("Trigger") && !objName.Contains("Ladder") &&
					   !objName.Contains("Marker"))
					{
						hitSomething = true;
					}
				}

				// Player proximity check (uses the tick-shared player list)
				if(!hitSomething)
				{
					int pCount = allPlayers.Length;
					for(int i = 0; i < pCount && !hitSomething; i++)
					{
						IPlayer p = allPlayers[i];
						if(p.UniqueID != ply.UniqueID && Vector2.DistanceSquared(hookPos, p.GetWorldPosition()) < HOOK_PLAYER_PROXIMITY_DIST_SQ)
						{
							hitSomething = true;
						}
					}
				}

				// Ground check
				if(!hitSomething)
				{
					RayCastResult[] groundCheck = Game.RayCast(hookPos, new Vector2(hookPos.X, hookPos.Y - 8), new RayCastInput() { IncludeOverlap = true });
					if(groundCheck.Length > 0 && groundCheck[0].Hit && groundCheck[0].HitObject == null)
					{
						hitSomething = true;
					}
				}

				if(hitSomething) hook.Destroy();
			}
		}

		// Hook destroyed check
		if(hook != null && hook.DestructionInitiated)
		{
			pendingAnchorPos = hook.GetWorldPosition();
			grabTime = now + GRAB_DELAY_MS;
			pendingGrab = true;
			hook = null;
		}

		// Rope creation
		if(pendingGrab && now >= grabTime)
		{
			CreateRope(pendingAnchorPos);
			pendingGrab = false;
			pulling = true;
			isOnRope = true;
		}

		// Sanity-check the regulator BEFORE anything uses its position (pull physics,
		// joint rebuild, player sync). If it's gone or unstable, release the rope and
		// put the player back at the last good position instead of copying garbage.
		if(playerSwingRegulator != null)
		{
			string problem = null;
			bool regulatorGone = playerSwingRegulator.IsRemoved || playerSwingRegulator.DestructionInitiated;

			if(regulatorGone)
			{
				problem = "regulator destroyed";
			}
			else
			{
				Vector2 rp = playerSwingRegulator.GetWorldPosition();

				// Comparisons with NaN are always false, so NaN/Infinity fail this too.
				if(!(Math.Abs(rp.X) < 100000f && Math.Abs(rp.Y) < 100000f))
				{
					problem = "invalid position";
				}
				else if(anchor != null && !anchor.IsRemoved &&
						Vector2.DistanceSquared(rp, anchor.GetWorldPosition()) > MAX_REGULATOR_ANCHOR_DIST_SQ)
				{
					problem = "too far from anchor";
				}
				else if(hasLastGoodRegulatorPos &&
						Vector2.DistanceSquared(rp, lastGoodRegulatorPos) > MAX_REGULATOR_JUMP_SQ)
				{
					problem = "position jump";
				}
				else
				{
					lastGoodRegulatorPos = rp;
					hasLastGoodRegulatorPos = true;
				}
			}

			if(problem != null)
			{
				Vector2 safePos = hasLastGoodRegulatorPos ? lastGoodRegulatorPos : ply.GetWorldPosition();
				if(regulatorGone) playerSwingRegulator = null; // don't touch a dead object
				CancelAiming();
				CancelRope(now);
				ply.SetWorldPosition(safePos);
				ply.SetLinearVelocity(new Vector2(0f, 0f));
				if(debugRegulatorGuard) Game.ShowChatMessage("Rope released: " + problem);
			}
		}

		// Pulling physics
		if(pulling && anchor != null && playerSwingRegulator != null)
		{
			if(currentGas <= 0f)
			{
				pulling = false;
				BuildRegulatorJoints();
				lastRopeShrinkTime = now;
			}
			else
			{
				currentGas -= GAS_COST_PER_TICK * TickScale;
				if(currentGas < 0f) currentGas = 0f;
			}

			if(pulling)
			{
				Vector2 regPos = playerSwingRegulator.GetWorldPosition();
				Vector2 anchorPos = anchor.GetWorldPosition();

				Vector2 toAnchor = new Vector2(anchorPos.X - regPos.X, anchorPos.Y - regPos.Y);
				float distSq = toAnchor.X * toAnchor.X + toAnchor.Y * toAnchor.Y;

				if(distSq > MIN_PULL_DIST_SQ)
				{
					// Single sqrt (the original computed this same value twice: once via
					// Vector2.Distance for the range check, once via Math.Sqrt to normalize).
					float magnitude = (float)Math.Sqrt(distSq);
					Vector2 dir = new Vector2(toAnchor.X / magnitude, toAnchor.Y / magnitude);

					float pullForce = PULL_FORCE * TickScale;
					if(dir.Y < 0f)
					{
						pullForce *= (1f + dir.Y * DOWNWARD_FORCE_REDUCTION);
					}

					Vector2 currentVel = playerSwingRegulator.GetLinearVelocity();
					playerSwingRegulator.SetLinearVelocity(new Vector2(
						currentVel.X + dir.X * pullForce,
						currentVel.Y + dir.Y * pullForce
					));

					if(now - lastRopeShrinkTime >= ROPE_SHRINK_INTERVAL_MS)
					{
						BuildRegulatorJoints();
						lastRopeShrinkTime = now;
					}
				}
				else
				{
					pulling = false;
					BuildRegulatorJoints();
				}
			}
		}

		// Sync player with regulator
		if(playerSwingRegulator != null)
		{
			ply.SetLinearVelocity(playerSwingRegulator.GetLinearVelocity());
			ply.SetWorldPosition(playerSwingRegulator.GetWorldPosition());
		}

		// Impact protection window (state only - the actual PlayerModifiers write
		// happens once, at the end, in SyncPlayerState)
		bool shouldHaveProtection = isOnRope || (ropeReleaseTime > 0f && (now - ropeReleaseTime) < IMPACT_PROTECTION_DURATION);

		// Roll/Dive detection
		if(isOnRope)
		{
			bool isRollingNow = ply.IsRolling;
			bool isDivingNow = ply.IsDiving;
			bool isRollingOrDiving = isRollingNow || isDivingNow;

			// Check if any roll/dive just ended
			if(wasRolling && !isRollingOrDiving)
			{
				// Determine which type just ended
				if(wasDiving)
				{
					// Dive ended - mark that we need to wait for the post-dive roll
					diveRollPowerupActive = true;
					// Don't give any powerup yet - wait for the roll
				}
				else if(isRollingNow && diveRollPowerupActive)
				{
					// This shouldn't happen - we're still rolling
					// Keep waiting
				}
				else if(!wasDiving && diveRollPowerupActive)
				{
					// Post-dive roll ended - NOW activate the 4 second powerup and slow-mo
					rollPowerUpEndTime = now + DIVE_POWERUP_DURATION;
					
					// Start slowmo using /settime command
					// TEMP: disabled slow motion
					// Game.RunCommand("/settime " + DIVE_SLOWMO_SPEED.ToString());
					
					// Set when slowmo should end (using real-time which is unaffected by slowmo)
					slowmoEndRealTime = realNow + DIVE_SLOWMO_DURATION;
					
					diveRollPowerupActive = false;
				}
				else if(!diveRollPowerupActive)
				{
					// Normal roll ended (not after dive) - set 2 second powerup (no slow-mo)
					rollPowerUpEndTime = now + ROLL_POWERUP_DURATION;
				}
			}
			
			wasRolling = isRollingOrDiving;
			wasDiving = isDivingNow;

			if(!ply.IsOnGround) hasLeftGroundSinceGrab = true;
		}
		else
		{
			wasRolling = false;
			wasDiving = false;
			diveRollPowerupActive = false;
		}

		// Show gas indicator after crouching/sitting for GAS_INDICATOR_SHOW_DURATION,
		// and remove it immediately on standing up.
		bool isCrouchingNow = !ply.IsDead && ply.IsCrouching;
		if(isCrouchingNow)
		{
			if(!wasCrouching)
			{
				crouchStartTime = now;
				crouchGasShown = false;
			}
			else if(!crouchGasShown && now - crouchStartTime >= GAS_INDICATOR_SHOW_DURATION)
			{
				ShowGasIndicator(now);
				crouchGasShown = true;
			}
		}
		else if(wasCrouching)
		{
			crouchGasShown = false;
			HideGasIndicator();
		}

		// Update gas indicator position/visibility
		UpdateGasIndicator(now, isCrouchingNow);

		SyncPlayerState(now, shouldHaveProtection);
		wasWalkingPressed = isWalkingNow;
		wasCrouching = isCrouchingNow;
	}

	// Called from the script-level OnObjectTerminated handler for every destroyed
	// object whose name starts with "Supply". Mirrors the original per-player
	// polling exactly: same 30x30 axis-aligned box (not a circle) centered on the
	// player, same gas cap, same sound at the player's position. Returns true if
	// this player claimed the refill, so the caller knows to stop offering this
	// same crate to any other (further down the list) player - matching the
	// original's behavior where whichever player's check ran first consumed the
	// object via obj.Remove() before anyone else's check could see it.
	public bool TryClaimGasRefill(Vector2 objPos, float now)
	{
		if(currentGas >= GAS_MAX_CAPACITY) return false;

		Vector2 playerPos = ply.GetWorldPosition();
		if(Math.Abs(objPos.X - playerPos.X) > GAS_REFILL_BOX_HALF_WIDTH) return false;
		if(Math.Abs(objPos.Y - playerPos.Y) > GAS_REFILL_BOX_HALF_WIDTH) return false;

		currentGas += GAS_REFILL_FROM_CRATE;
		if(currentGas > GAS_MAX_CAPACITY) currentGas = GAS_MAX_CAPACITY;

		Game.PlaySound("StrengthBoostStart", playerPos);
		
		// Show gas indicator when picking up gas
		ShowGasIndicator(now);
		
		return true;
	}

	[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
	private float CalculateDistanceMultiplier(float distance)
	{
		if(distance >= MELEE_DAMAGE_MAX_DISTANCE) return MELEE_DAMAGE_MIN_MULTIPLIER;
		if(distance <= MELEE_DAMAGE_MIN_DISTANCE) return MELEE_DAMAGE_MAX_MULTIPLIER;

		if(distance >= MELEE_DAMAGE_MID_DISTANCE)
		{
			float t = (MELEE_DAMAGE_MAX_DISTANCE - distance) / (MELEE_DAMAGE_MAX_DISTANCE - MELEE_DAMAGE_MID_DISTANCE);
			return MELEE_DAMAGE_MIN_MULTIPLIER + (MELEE_DAMAGE_MID_MULTIPLIER - MELEE_DAMAGE_MIN_MULTIPLIER) * t;
		}
		else
		{
			float t = (MELEE_DAMAGE_MID_DISTANCE - distance) / (MELEE_DAMAGE_MID_DISTANCE - MELEE_DAMAGE_MIN_DISTANCE);
			return MELEE_DAMAGE_MID_MULTIPLIER + (MELEE_DAMAGE_MAX_MULTIPLIER - MELEE_DAMAGE_MID_MULTIPLIER) * t;
		}
	}

	public void OnMeleeAction()
	{
		if(!isOnRope || !hasLeftGroundSinceGrab) return;

		float now = Game.TotalElapsedGameTime; // read once, reused for this call

		if(now - lastMeleeActionTime < MELEE_COOLDOWN) return;
		if(meleeAreaAttacksRemaining <= 0) return;

		lastMeleeActionTime = now;
		meleeAreaAttacksRemaining--;

		Vector2 playerPos = ply.GetWorldPosition();

		PlayerModifiers attackerMods = ply.GetModifiers();
		float meleeDamageDealt = attackerMods.MeleeDamageDealtModifier;
		if(meleeDamageDealt < 0f) meleeDamageDealt = 1f;

		// Weapon damage
		WeaponItem currentMelee = ply.CurrentMeleeWeapon.WeaponItem;
		float weaponDamage = 7f;
		if(currentMelee == WeaponItem.AXE) weaponDamage = 32f;
		else if(currentMelee == WeaponItem.KATANA) weaponDamage = 26f;
		else if(currentMelee == WeaponItem.MACHETE) weaponDamage = 19f;
		else if(currentMelee == WeaponItem.LEAD_PIPE) weaponDamage = 16f;
		else if(currentMelee == WeaponItem.KNIFE) weaponDamage = 15f;
		else if(currentMelee == WeaponItem.BAT || currentMelee == WeaponItem.HAMMER) weaponDamage = 14f;
		else if(currentMelee == WeaponItem.PIPE) weaponDamage = 12f;
		else if(currentMelee == WeaponItem.BATON) weaponDamage = 11f;
		else if(currentMelee == WeaponItem.CHAIN) weaponDamage = 10f;
		else if(currentMelee == WeaponItem.BOTTLE) weaponDamage = 9f;

		bool hasRollPowerUp = now < rollPowerUpEndTime;
		bool isDiving = ply.IsDiving;
		bool isRollingNow = ply.IsRolling || isDiving;

		PlayerTeam attackerTeam = ply.GetTeam();

		// Player damage loop
		IPlayer[] players = Game.GetPlayers();
		int playerCount = players.Length;
		for(int i = 0; i < playerCount; i++)
		{
			IPlayer target = players[i];
			if(target.UniqueID == ply.UniqueID || target.IsDead) continue;

			Vector2 targetPos = target.GetWorldPosition();
			float distSq = Vector2.DistanceSquared(playerPos, targetPos);

			if(distSq <= MELEE_DAMAGE_MAX_DISTANCE_SQ)
			{
				PlayerTeam targetTeam = target.GetTeam();
				bool shouldDamage = (attackerTeam == PlayerTeam.Independent && targetTeam == PlayerTeam.Independent) ||
				                   (attackerTeam != targetTeam && targetTeam != PlayerTeam.Independent);

				if(shouldDamage)
				{
					float distance = (float)Math.Sqrt(distSq);
					float distanceMultiplier = CalculateDistanceMultiplier(distance);

					if(hasRollPowerUp)
					{
						distanceMultiplier *= isDiving ? 4f : 2f;
					}

					float totalDamage = weaponDamage * meleeDamageDealt * distanceMultiplier;
					bool isBlocking = target.KeyPressed(VirtualKey.BLOCK) || target.IsBlocking;
					if(isBlocking)
					{
						totalDamage *= BLOCK_DAMAGE_MULTIPLIER;
					}

					bool willDie = target.GetHealth() <= totalDamage;

					target.DealDamage(totalDamage, ply.UniqueID);
					Game.PlayEffect(EffectName.Blood, targetPos);

					if(hasRollPowerUp)
					{
						Game.PlayEffect(EffectName.Blood, targetPos);
						Game.PlayEffect(EffectName.Blood, targetPos);
						Game.PlaySound("KatanaDraw", targetPos);
						
						float stunDuration = ROLL_HIT_FALL_INPUT_DISABLE_DURATION + (isBlocking ? BLOCK_STUN_EXTRA_DURATION : 0f);
						ForceFall(target, now, stunDuration);

						if(isDiving && willDie) target.Gib();
					}
					else
					{
						Game.PlaySound("MacheteDraw", targetPos);
						if(isBlocking)
						{
							ForceFall(target, now, BLOCK_STUN_EXTRA_DURATION);
						}
					}
				}
			}
		}

		// Object damage (only if rolling)
		if(isRollingNow || hasRollPowerUp)
		{
			Area objectCheckArea = new Area(
				playerPos.Y + MELEE_DAMAGE_MAX_DISTANCE,
				playerPos.X - MELEE_DAMAGE_MAX_DISTANCE,
				playerPos.Y - MELEE_DAMAGE_MAX_DISTANCE,
				playerPos.X + MELEE_DAMAGE_MAX_DISTANCE
			);
			IObject[] nearbyObjects = Game.GetObjectsByArea(objectCheckArea);

			// Reuse a cached scratch buffer instead of allocating a new int[] every hit
			int playerUIDCount = playerCount;
			if(playerUIDCount > meleePlayerUIDScratch.Length)
			{
				meleePlayerUIDScratch = new int[playerUIDCount];
			}
			for(int i = 0; i < playerUIDCount; i++)
			{
				meleePlayerUIDScratch[i] = players[i].UniqueID;
			}

			int objCount = nearbyObjects.Length;
			for(int i = 0; i < objCount; i++)
			{
				IObject obj = nearbyObjects[i];
				if(obj == null || obj.IsRemoved || !obj.Destructable) continue;

				string objName = obj.Name;
				if(objName.StartsWith("Bg") || objName.StartsWith("BG")) continue;
				if(objName == "BarrelExplosive" || objName == "BarrelWreck" || objName == "PropaneTank") continue;

				int objUID = obj.UniqueID;
				if(objUID == anchor.UniqueID || objUID == playerSwingRegulator.UniqueID) continue;
				if(objName.Contains("Trigger") || objName.Contains("Spawn") || objName.Contains("Marker")) continue;

				// Check if object is a player
				bool isPlayer = false;
				for(int j = 0; j < playerUIDCount; j++)
				{
					if(meleePlayerUIDScratch[j] == objUID)
					{
						isPlayer = true;
						break;
					}
				}
				if(isPlayer) continue;

				Vector2 objPos = obj.GetWorldPosition();
				float distSq = Vector2.DistanceSquared(playerPos, objPos);

				if(distSq <= MELEE_DAMAGE_MAX_DISTANCE_SQ)
				{
					float distance = (float)Math.Sqrt(distSq);
					float distanceMultiplier = CalculateDistanceMultiplier(distance);

					if(hasRollPowerUp)
					{
						distanceMultiplier *= isDiving ? 4f : 2f;
					}

					float totalObjectDamage = weaponDamage * meleeDamageDealt * distanceMultiplier * MELEE_DAMAGE_OBJECT_MODIFIER;
					obj.DealDamage(totalObjectDamage);
					Game.PlayEffect(EffectName.Smack, objPos);
				}
			}
		}
	}

	public void CreateRope(Vector2 anchorPos)
	{
		// Cleanup existing
		if(distanceJoint != null) { distanceJoint.Destroy(); distanceJoint = null; }
		if(targetObjectJoint != null) { targetObjectJoint.Destroy(); targetObjectJoint = null; }
		if(regulatorDistanceJoint != null) { regulatorDistanceJoint.Destroy(); regulatorDistanceJoint = null; }
		if(regulatorTargetObjectJoint != null) { regulatorTargetObjectJoint.Destroy(); regulatorTargetObjectJoint = null; }
		if(anchor != null) { anchor.Destroy(); anchor = null; }
		if(playerSwingRegulator != null) { playerSwingRegulator.Destroy(); playerSwingRegulator = null; }

		anchor = Game.CreateObject("BgValve00E", anchorPos, 0f);
		playerSwingRegulator = Game.CreateObject("StoneDebris00A", ply.GetWorldPosition(), 0f);
		playerSwingRegulator.SetLinearVelocity(ply.GetLinearVelocity());

		BuildRegulatorJoints();

		lastRopeShrinkTime = Game.TotalElapsedGameTime;
		meleeAreaAttacksRemaining = MAX_MELEE_AREA_ATTACKS_PER_ROPE;
		wasRolling = false;
		wasDiving = false;
		diveRollPowerupActive = false;
		rollPowerUpEndTime = 0f;
		hasLeftGroundSinceGrab = false;
		hasLastGoodRegulatorPos = false;
	}

	private bool IsTitanPlayer(IPlayer player)
	{
		if (player == null) return false;
		
		// Check shared storage for titan player list
		IScriptStorage storage = Game.GetSharedStorage("TitanODMSync");
		string titanPlayerList = "";
		
		if (storage.TryGetItemString("TITAN_PLAYERS", out titanPlayerList))
		{
			if (string.IsNullOrEmpty(titanPlayerList)) return false;
			
			// Parse comma-separated list of titan player IDs
			string[] titanIds = titanPlayerList.Split(',');
			string playerIdStr = player.UniqueID.ToString();
			
			foreach (string titanId in titanIds)
			{
				if (titanId == playerIdStr)
				{
					return true;
				}
			}
		}
		
		return false;
	}

	private void ForceFall(IPlayer target, float now, float stunDuration = ROLL_HIT_FALL_INPUT_DISABLE_DURATION)
	{
		target.SetInputEnabled(false);
		target.ClearCommandQueue();
		target.AddCommand(new PlayerCommand(PlayerCommandType.Fall));
		target.AddCommand(new PlayerCommand(PlayerCommandType.StartCrouch));

		float releaseTime = now + stunDuration;
		int targetUID = target.UniqueID;

		RopeController targetController;
		if(Controllers.TryGetValue(targetUID, out targetController) && targetController != null)
		{
			targetController.CancelAiming();
			targetController.CancelRope(now);
		}

		// Find existing entry
		int count = pendingFallReleases.Count;
		for(int i = 0; i < count; i++)
		{
			PendingFallRelease p = pendingFallReleases[i];
			if(p.Player != null && p.Player.UniqueID == targetUID)
			{
				p.ReleaseTime = releaseTime;
				pendingFallReleases[i] = p; // structs are copied out by the indexer, so write back
				return;
			}
		}

		pendingFallReleases.Add(new PendingFallRelease { Player = target, ReleaseTime = releaseTime });
	}

	public static void ProcessPendingFallReleases()
	{
		float currentTime = Game.TotalElapsedGameTime;
		for(int i = pendingFallReleases.Count - 1; i >= 0; i--)
		{
			PendingFallRelease pending = pendingFallReleases[i];
			if(currentTime >= pending.ReleaseTime)
			{
				if(pending.Player != null && !pending.Player.IsRemoved)
				{
					if(!pending.Player.IsDead)
					{
						pending.Player.AddCommand(new PlayerCommand(PlayerCommandType.StopCrouch));
					}
					pending.Player.SetInputEnabled(true);
				}
				pendingFallReleases.RemoveAt(i);
			}
		}
	}
}

List<RopeController> ropeControllers = new List<RopeController>();
Dictionary<int, RopeController> controllersByPlayerId = new Dictionary<int, RopeController>();
HashSet<int> handledStreetsweeperCrates = new HashSet<int>(); // Track which crates have been handled
Events.PlayerMeleeActionCallback meleeCallback = null;
Events.UpdateCallback updateCallback = null;
Events.ObjectTerminatedCallback objectTerminatedCallback = null;
Events.PlayerKeyInputCallback keyInputCallback = null; // For detecting crate activation
Events.PlayerWeaponAddedActionCallback weaponAddedCallback = null; // For detecting speed boost pickup

public void OnStartup()
{
	// Initialize shared storage for cooperation with Titan.cs script
	IScriptStorage storage = Game.GetSharedStorage("TitanODMSync");
	// Just access it to initialize - Titan.cs will manage the actual data
	
	// Direct delegate-based tick callback instead of a persistent TimerTrigger world
	// object with string-based SetScriptMethod dispatch. Same 10ms cadence, same
	// infinite repeat (repeatCount 0).
	updateCallback = Events.UpdateCallback.Start(GrapplingHookUpdate, 10, 0);

	foreach(IPlayer ply in Game.GetPlayers())
	{
		if (ply.IsBot) continue;
		RopeController controller = new RopeController(ply);
		ropeControllers.Add(controller);
		controllersByPlayerId[ply.UniqueID] = controller;
	}

	meleeCallback = Events.PlayerMeleeActionCallback.Start(OnPlayerMeleeAction);

	// Replaces the old per-tick, per-player Game.GetObjectsByArea() polling for
	// broken supply crates - see the file header and TryClaimGasRefill for details.
	objectTerminatedCallback = Events.ObjectTerminatedCallback.Start(OnObjectTerminated);
	
	// Track player interactions to detect streetsweeper crate activations
	keyInputCallback = Events.PlayerKeyInputCallback.Start(OnPlayerKeyInput);
	
	// Track weapon pickups to detect speed boost and grant rope controller
	weaponAddedCallback = Events.PlayerWeaponAddedActionCallback.Start(OnPlayerWeaponAdded);
}

public void GrapplingHookUpdate(float elapsed)
{
	// Fetched once per tick and shared by every controller instead of each one
	// calling Game.GetPlayers() separately.
	IPlayer[] allPlayers = Game.GetPlayers();

	RopeController.UpdateTickScale();

	int count = ropeControllers.Count;
	for(int i = 0; i < count; i++)
	{
		ropeControllers[i].Update(allPlayers);
	}

	RopeController.ProcessPendingFallReleases();
}

public void OnPlayerMeleeAction(IPlayer player, PlayerMeleeHitArg[] args)
{
	RopeController controller;
	if(controllersByPlayerId.TryGetValue(player.UniqueID, out controller))
	{
		controller.OnMeleeAction();
	}
}

public void OnPlayerWeaponAdded(IPlayer player, PlayerWeaponAddedArg arg)
{
	// Check if player picked up a speed boost powerup
	if(arg.WeaponItem == WeaponItem.SPEEDBOOST)
	{
		// Check if player already has a rope controller
		if(!controllersByPlayerId.ContainsKey(player.UniqueID))
		{
			// Create a new rope controller for this player
			RopeController controller = new RopeController(player);
			ropeControllers.Add(controller);
			controllersByPlayerId[player.UniqueID] = controller;
		}
		
		// Remove the speed boost powerup instantly
		player.RemoveWeaponItemType(WeaponItemType.Powerup);
	}
}

// The game calls this before a map restart / script deactivation (see
// GameScriptInterface's documented lifecycle: OnStartup -> AfterStartup ->
// ... -> OnShutdown). Event subscriptions made via Events.*.Start() are NOT
// torn down automatically just because the match/world ends - unlike a world
// object (e.g. the original's TimerTrigger, which the game world destroys on
// its own), a live Events subscription keeps this whole script instance alive
// until something calls .Stop() on it. Left unstopped, that can hold the
// previous match's script/sandbox alive into the next match's sandbox
// creation step - which is exactly what caused the "Failed to create sandbox"
// error after a match transition. Stopping every registered callback here
// fixes that.
public void OnShutdown()
{
	if(updateCallback != null) { updateCallback.Stop(); updateCallback = null; }
	if(objectTerminatedCallback != null) { objectTerminatedCallback.Stop(); objectTerminatedCallback = null; }
	if(meleeCallback != null) { meleeCallback.Stop(); meleeCallback = null; }
	if(keyInputCallback != null) { keyInputCallback.Stop(); keyInputCallback = null; }
	if(weaponAddedCallback != null) { weaponAddedCallback.Stop(); weaponAddedCallback = null; }

	ropeControllers.Clear();
	controllersByPlayerId.Clear();
	RopeController.Controllers.Clear();
	handledStreetsweeperCrates.Clear();
}

public void OnObjectTerminated(IObject[] objs)
{
	float now = Game.TotalElapsedGameTime;
	int objCount = objs.Length;
	for(int i = 0; i < objCount; i++)
	{
		IObject obj = objs[i];
		if(!obj.DestructionInitiated) continue;
		if(!obj.Name.StartsWith(RopeController.GAS_REFILL_OBJECT_PREFIX)) continue;

		Vector2 objPos = obj.GetWorldPosition();

		// First eligible (below max gas, within range) player in list order claims
		// it and the object is removed - same "first come, first served" outcome
		// as the original's per-player polling + obj.Remove() race.
		int count = ropeControllers.Count;
		for(int j = 0; j < count; j++)
		{
			if(ropeControllers[j].TryClaimGasRefill(objPos, now))
			{
				obj.Remove();
				break;
			}
		}
	}
}

private IPlayer lastActivatingPlayer = null;
private const float STREETSWEEPER_CHECK_RADIUS = 30f; // Search radius around player

public void OnPlayerKeyInput(IPlayer player, VirtualKeyInfo[] keyInfos)
{
	// Track when a player presses the interact key and check for nearby streetsweeper crates
	for(int i = 0; i < keyInfos.Length; i++)
	{
		if(keyInfos[i].Event == VirtualKeyEvent.Pressed && 
		   keyInfos[i].Key == VirtualKey.ACTIVATE)
		{
			CheckStreetsweeperCratesNearPlayer(player);
			break;
		}
	}
}

private void CheckStreetsweeperCratesNearPlayer(IPlayer player)
{
	if(player == null || player.IsDead) return;
	
	Vector2 playerPos = player.GetWorldPosition();
	
	// Only search in a small area around the player
	Area searchArea = new Area(
		playerPos.Y + STREETSWEEPER_CHECK_RADIUS,
		playerPos.X - STREETSWEEPER_CHECK_RADIUS,
		playerPos.Y - STREETSWEEPER_CHECK_RADIUS,
		playerPos.X + STREETSWEEPER_CHECK_RADIUS
	);
	
	IObject[] nearbyObjects = Game.GetObjectsByArea(searchArea);
	
	for(int i = 0; i < nearbyObjects.Length; i++)
	{
		IObject obj = nearbyObjects[i];
		if(obj == null || obj.IsRemoved) continue;
		
		IObjectStreetsweeperCrate crate = obj as IObjectStreetsweeperCrate;
		if(crate == null) continue;
		
		// Check if this crate is opening and hasn't been handled yet
		if(crate.IsActivatedAndOpening && !handledStreetsweeperCrates.Contains(crate.UniqueID))
		{
			handledStreetsweeperCrates.Add(crate.UniqueID);
			SpawnStreetsweeperBots(crate, player);
		}
	}
}

private void SpawnStreetsweeperBots(IObjectStreetsweeperCrate crate, IPlayer activator)
{
	if(crate == null || crate.IsRemoved) return;
	
	Vector2 spawnPos = crate.GetWorldPosition();
	
	// Remove the streetsweeper crate/drone
	crate.Remove();
	
	// Don't spawn bots if no valid activator or activator is dead
	if(activator == null || activator.IsDead) return;
	
	PlayerTeam team = activator.GetTeam();
	
	// Determine team colors
	string headColor = team == PlayerTeam.Team1 ? "ClothingBlue" : "ClothingRed";
	string accessoryColor = team == PlayerTeam.Team1 ? "ClothingBlue" : "ClothingRed";
	
	// Use random gender instead of activator's gender
	Gender gender = (Game.GetRandomNumber(0, 2) == 0) ? Gender.Male : Gender.Female;
	
	// Create the bot profile
	IProfile botProfile = new IProfile();
	
	if(gender == Gender.Female)
	{
		botProfile.Head = new IProfileClothingItem("Beret", headColor, headColor);
		botProfile.ChestOver = new IProfileClothingItem("Jacket_fem", "ClothingOrange", "ClothingOrange");
		botProfile.ChestUnder = new IProfileClothingItem("Shirt_fem", "ClothingLightGray");
		botProfile.Legs = new IProfileClothingItem("Pants_fem", "ClothingLightGray");
		botProfile.Feet = new IProfileClothingItem("RidingBoots", "ClothingBrown");
		botProfile.Accessory = new IProfileClothingItem("Armband_fem", accessoryColor);
	}
	else
	{
		botProfile.Head = new IProfileClothingItem("Beret", headColor, headColor);
		botProfile.ChestOver = new IProfileClothingItem("Jacket", "ClothingOrange", "ClothingOrange");
		botProfile.ChestUnder = new IProfileClothingItem("Shirt", "ClothingLightGray");
		botProfile.Legs = new IProfileClothingItem("Pants", "ClothingLightGray");
		botProfile.Feet = new IProfileClothingItem("RidingBoots", "ClothingBrown");
		botProfile.Accessory = new IProfileClothingItem("Armband", accessoryColor);
	}
	botProfile.Gender = gender;
	
	// Spawn 1 bot
	for(int i = 0; i < 1; i++)
	{
		IPlayer bot = Game.CreatePlayer(spawnPos);
		if(bot == null) continue;
		
		bot.SetTeam(team);
		bot.SetProfile(botProfile);
		
		// Set max health to 21
		bot.SetMaxHealth(21f);
		bot.SetHealth(21f);
		
		// Give them weapon
		bot.GiveWeaponItem(WeaponItem.CARBINE);
		
		// Set bot AI behavior
		bot.SetBotBehavior(new BotBehavior(true, PredefinedAIType.BotD));
		
		// Hide UI elements
		bot.SetCameraSecondaryFocusMode(CameraFocusMode.Ignore);
		bot.SetNametagVisible(false);
		bot.SetStatusBarsVisible(false);
	}
}
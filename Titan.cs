// Titan Transformation Script
// When a player picks up strength boost, they transform into a Titan with enhanced abilities
// Titan Types: Pure Titan (50% chance) and Attack Titan (50% chance)

// Configuration: Temporary player name (players with this name are not stored and have special power extract rules)
private const string TEMPORARY_PLAYER_NAME = "com";

// Titan type enum
private enum TitanType
{
    Pure,
    Attack,
    Jaw,
    Armored,
    Cart,
    Beast
}

// Attack Titan hardening mode enum
private enum HardeningMode
{
    Neutral,
    Offensive,
    Defensive
}

// Configuration variables
private const float TRANSFORM_EXPLOSION_RADIUS = 30f;
private const float FALL_IMPACT_RADIUS = 23f;

// Pure Titan stats
private const float PURE_TITAN_HP_BONUS = 0.15f; // 15% HP increase
private const float PURE_TITAN_MELEE_DAMAGE_BONUS = 0.10f; // 10% melee damage increase
private const float PURE_TITAN_MELEE_FORCE_BONUS = 0.25f; // 25% melee force increase
private const float PURE_TITAN_SPEED_PENALTY = 0.30f; // 30% speed reduction (0.7x speed)

// Attack Titan stats
private const float ATTACK_TITAN_HP_BONUS = 0.40f; // 40% HP increase
private const float ATTACK_TITAN_MELEE_DAMAGE_BONUS = 0.20f; // 20% melee damage increase
private const float ATTACK_TITAN_MELEE_FORCE_BONUS = 0.01f; // 1% melee force increase
private const float ATTACK_TITAN_SPEED_PENALTY = 0.10f; // 10% speed reduction
private const float ATTACK_TITAN_ENERGY_BONUS = 0.30f; // 30% energy increase

// Attack Titan hardening costs and bonuses
private const float HARDENING_ENERGY_COST_PER_SECOND = 0.14f; // 14% of max energy per second
private const float HARDENING_OFFENSIVE_DAMAGE_BONUS = 0.35f; // 35% melee damage increase
private const float HARDENING_DEFENSIVE_SPEED_PENALTY = 0.20f; // 20% speed reduction
private const float HARDENING_DEFENSIVE_DEFENSE_BONUS = 0.75f; // 75% damage reduction
private const float HARDENING_OFFENSIVE_TRIGGER_DISTANCE = 25f; // Distance to trigger offensive mode
private const float HARDENING_DEFENSIVE_CHECK_INTERVAL = 2000f; // Check every 2 seconds
private const float HARDENING_OFFENSIVE_MELEE_TIMEOUT = 2000f; // 2 seconds without melee = back to neutral
private const float HARDENING_LOW_ENERGY_THRESHOLD = 0.30f; // 30% energy threshold
private const float HARDENING_AVOID_TRIGGER_CHANCE = 0.80f; // 80% chance to avoid when low energy
private const float HARDENING_SWITCH_TO_NEUTRAL_CHANCE = 0.60f; // 60% chance to switch back when low energy
private const float AIM_DETECTION_RANGE = 800f; // Range for raycast aim detection

// Attack Titan super punch ability
private const int ATTACK_SUPER_PUNCH_COUNT = 2; // 3rd punch is super punch (always death kneels)
private const int ATTACK_SUPER_PUNCH_WINDOW = 600; // 600ms window between punches

// Attack Titan slowmo ability
private const float SLOWMO_ENERGY_COST = 0.30f; // 30% of max energy
private const float SLOWMO_ACTIVATION_DELAY = 1000f; // 1 seconds before ending slowmo

// Jaw Titan stats
private const float JAW_TITAN_HP_BONUS = 0.0f; // 0% HP increase
private const float JAW_TITAN_MELEE_DAMAGE_BONUS = 0.25f; // 25% melee damage increase
private const float JAW_TITAN_MELEE_FORCE_BONUS = 0.0f; // 0% melee force increase
private const float JAW_TITAN_SPEED_PENALTY = -0.07f; // 7% speed increase
private const float JAW_TITAN_ENERGY_BONUS = 0.10f; // 10% energy increase
private const float JAW_TITAN_SIZE = 0.850f; // Fixed size

// Jaw Titan claw ability
private const float JAW_CLAW_BASE_DAMAGE = 7f;
private const float JAW_CLAW_FRONT_MULTIPLIER = 2f; // Front attack multiplier
private const float JAW_CLAW_BACK_MULTIPLIER = 4f; // Backstab multiplier
private const float JAW_CLAW_GIB_THRESHOLD = 0.30f; // 30% overkill = gib

// Jaw Titan hunt ability
private const float JAW_HUNT_VICTIM_STUN_DURATION = 0f; // 0 seconds input disable after hunt

// Jaw Titan bot backstab targeting
private const float JAW_BOT_BACKSTAB_COMBAT_RANGE = 50f;   // Range for in-combat backstab check
private const float JAW_BOT_COMBAT_TIMEOUT_MS = 3000f;     // Time with no melee before considered out-of-combat
private const float JAW_BOT_TARGETING_INTERVAL_MS = 3000f;  // How often to re-evaluate target

// Jaw Titan sharp claw ability
private const int JAW_SHARP_CLAW_PUNCH_COUNT = 3; // 3rd punch breaks objects
private const int JAW_SHARP_CLAW_PUNCH_WINDOW = 600; // 600ms window between punches

// Armored Titan stats
private const float ARMORED_TITAN_HP_BONUS = 0.15f; // 15% HP increase
private const float ARMORED_TITAN_MELEE_DAMAGE_BONUS = 0.23f; // 23% melee damage increase
private const float ARMORED_TITAN_MELEE_FORCE_BONUS = 0.60f; // 60% melee force increase
private const float ARMORED_TITAN_SPEED_PENALTY = 0.50f; // 50% speed reduction
private const float ARMORED_TITAN_ENERGY_BONUS = 0f; // 0% energy increase
private const float ARMORED_TITAN_SIZE = 1.200f; // Fixed size

// Armored Titan armor mode bonuses (when OFF)
private const float ARMORED_ARMOR_OFF_SPEED_BONUS = 0.30f; // 30% speed increase
private const float ARMORED_ARMOR_OFF_ENERGY_REGEN_BONUS = 0.15f; // 15% energy regen increase

// Armored Titan armor mode penalties (when ON)
private const float ARMORED_ARMOR_ON_ENERGY_REGEN_PENALTY = 0.50f; // 50% energy regen reduction while armor is active

// Armored Titan armor mode triggers for bots
private const float ARMORED_ARMOR_ON_TRIGGER_DISTANCE = 35f; // Distance to trigger armor on
private const float ARMORED_ARMOR_ON_CHECK_INTERVAL = 1000f; // Check every 1 second

// Armored Titan rush ability
private const float ARMORED_RUSH_DAMAGE_BASE = 7f;
private const float ARMORED_RUSH_TARGET_FORCE_WEIGHT = 0.5f; // Target force multiplier
private const float ARMORED_RUSH_BALANCER_MOD = 0.02f; // balance stab
private const float ARMORED_RUSH_THROW_SCALE = 300f; // Velocity scaling
private const float ARMORED_RUSH_THROW_UP_RATIO = 0.6f; // Upward component
private const float ARMORED_RUSH_HIT_COOLDOWN = 800f; // Cooldown per target in ms

// Armored Titan bot rush triggers
private const float ARMORED_BOT_RUSH_ENERGY_THRESHOLD = 0.80f; // 80% energy to trigger rush
private const float ARMORED_BOT_RUSH_ABORT_ENERGY = 0.20f; // 20% energy to abort rush
private const float ARMORED_BOT_RUSH_CHECK_DISTANCE = 40f; // Distance to check for enemies
private const int ARMORED_BOT_RUSH_MIN_ENEMIES = 2; // Minimum enemies to trigger rush

// Armored Titan super punch ability
private const int ARMORED_SUPER_PUNCH_COUNT = 3; // 3rd punch is super punch
private const int ARMORED_SUPER_PUNCH_WINDOW = 600; // 600ms window between punches
private const float ARMORED_SUPER_PUNCH_BALANCER_MOD = 0.015f; // balance stab

// Armored Titan armor reflection constants
private const float ARMORED_MELEE_RANGE = 30f; // Melee threat detection range
private const float ARMORED_MELEE_Y_TOLERANCE = 24f; // Vertical tolerance for melee
private const float ARMORED_PROJ_LOOKAHEAD_SEC = 0.06f; // Projectile lookahead time
private const float ARMORED_REFLECT_OFFSET = 6f; // Reflected projectile spawn offset
private const float ARMORED_SHIELD_ENERGY_DRAIN_RATIO = 0.50f; // 50% of blocked damage drained from energy

// Cart Titan stats
private const float CART_TITAN_HP_BONUS = -0.40f;           // -40% HP
private const float CART_TITAN_MELEE_DAMAGE_BONUS = 0.0f;   // +0% melee damage
private const float CART_TITAN_MELEE_FORCE_BONUS = 0.0f;    // +0% melee force
private const float CART_TITAN_SPEED_BONUS = 0.90f;         // +90% speed
private const float CART_TITAN_ENERGY_BONUS = 3.0f;         // +300% energy
private const float CART_TITAN_ENERGY_RECHARGE_BONUS = 3.0f; // +300% energy recharge
private const float CART_TITAN_SIZE = 0.820f;               // Fixed size

// Cart Titan Offensive form stat modifiers (applied on top of base CRT)
private const float CART_OFFENSIVE_SPEED_PENALTY = 0.80f;   // -80% speed
private const float CART_OFFENSIVE_HP_BONUS = 0.40f;        // +40% HP

// Cart Titan rescue ally mechanics
private const float CART_RESCUE_LIFT_COST_PER_SEC = 0.005f; // 0.5% of max energy per second
private const float CART_RESCUE_ALLY_DMG_REDUCTION = 0.50f; // 50% all damage reduction while lifted

// Beast Titan stats
private const float BEAST_TITAN_HP_BONUS = 0.10f;           // +10% HP
private const float BEAST_TITAN_MELEE_DAMAGE_BONUS = -0.30f;  // -30% melee damage
private const float BEAST_TITAN_MELEE_FORCE_BONUS = 0.0f;   // +0% melee force
private const float BEAST_TITAN_SPEED_BONUS = -0.12f;        // -12% speed
private const float BEAST_TITAN_ENERGY_BONUS = 0.01f;       // +1% energy
private const float BEAST_TITAN_SIZE = 1.05f;               // Fixed size

// Beast Titan rock throw mechanics
private const string BEAST_ROCK_TEXT = ".";
private const float BEAST_ROCK_TEXT_SCALE_LARGE = 10f;      // Large rock size
private const float BEAST_ROCK_TEXT_SCALE_SMALL = 3f;   // Small rock size (large/9)
private const float BEAST_ROCK_HIT_RADIUS = 6f;             // Hit detection radius
private const float BEAST_ROCK_VISUAL_OFFSET_Y = 30f;       // Visual offset
private const float BEAST_ROCK_MAX_LIFETIME = 6000f;        // Rock lifetime in ms
private const float BEAST_ROCK_DAMAGE_BASE = 8f;            // Base damage per rock
private const float BEAST_ROCK_DAMAGE_LARGE_MULTIPLIER = 4f; // Large rock damage multiplier
private const int BEAST_ROCK_SMALL_COUNT = 6;               // Number of small rocks
private const float BEAST_ROCK_SMALL_FALL_CHANCE = 0.21f;   // chance to fall on small rock hit

// Beast Titan rock physics
private const float BEAST_ROCK_UNITS_PER_METER = 12.5f;
private const float BEAST_ROCK_GRAVITY_MS2 = 12f;
private const float BEAST_ROCK_AIR_DRAG = 0.02f;
private const float BEAST_ROCK_LAUNCH_BOOST = 1.5f;
private const float BEAST_ROCK_MAX_FRAME_MS = 50f;

// Beast Titan aim line
private const string BEAST_AIM_DOT_TEXT = ".";
private const float BEAST_AIM_DOT_SCALE = 1.4f;
private const float BEAST_AIM_DOT_OFFSET_Y = 2f;      // Raise/lower if dots sit off the real path
private const int BEAST_AIM_DOT_COUNT = 100;           // Dots for the large rock
private const int BEAST_AIM_DOT_COUNT_SMALL = 18;     // Dots per edge line for small rocks
private const float BEAST_AIM_SIM_DT = 1f / 60f;      // Same step size as the flying rock
private const int BEAST_AIM_STEPS_PER_DOT = 3;        // One dot every 0.05 s of flight

// Beast Titan rock fragments
private const int BEAST_ROCK_FRAGMENT_COUNT = 7;
private const float BEAST_FRAGMENT_LIFETIME = 700f;
private const float BEAST_FRAGMENT_SCALE = 0.45f;
private const float BEAST_FRAGMENT_MIN_SPEED = 60f;
private const float BEAST_FRAGMENT_MAX_SPEED = 150f;
private const float BEAST_FRAGMENT_SPREAD = 2.6f;

// Beast Titan fire rocks
private const int BEAST_FIRE_THROWS_PER_PICKUP = 3;
private const float BEAST_FIRE_PARTICLE_INTERVAL = 40f;
private const float BEAST_FIRE_SIDE_OFFSET = 7f;

// Beast Titan weapon conversion
private const float BEAST_THROW_DETECT_RANGE = 50f;
private const float BEAST_MIN_REAL_THROW_MS = 3f;
private const float BEAST_FALLBACK_THROW_MS = 25f;

// Beast Titan bot AI constants
private const float BEAST_BOT_ROCK_TYPE_CHECK_INTERVAL = 1500f; // How often to re-evaluate rock type
private const float BEAST_BOT_THROW_SEQUENCE_TIME = 800f;        // Time for complete throw sequence (ms)
private const float BEAST_BOT_FLEE_RANGE = 40f;                  // Flee if enemy closer than this (inside min throw range)
private const float BEAST_BOT_THROW_MIN_RANGE = 50f;             // Minimum distance to throw from (too close = flee)
private const float BEAST_BOT_THROW_MAX_RANGE = 260f;            // Farthest distance to throw from
private const float BEAST_AIM_WINDUP_SEC = 0.45f;                // Draw + aim + prep time before release (for lead)
private const float BEAST_AIM_ARC_PER_UNIT = 0.04f;             // Upward arc per unit of distance
private const float BEAST_THROW_ENERGY_COST = 0.80f;            // 80% of max energy per throw
private const float BEAST_TITAN_ENERGY_RECHARGE_BONUS = 1.10f;  // +110% energy recharge rate

// Cart Titan uphead gun energy costs
private const float CART_GUN_ENERGY_PER_BULLET_M60 = 0.06f;    // 6% per bullet
private const float CART_GUN_ENERGY_PER_BULLET_SNIPER = 0.35f;  //35% per bullet
private const float CART_SNIPER_BULLET_SPEED = 0.35f;          // 1 = normal, 0.6 = 60% speed

// Cart Titan sniper laser sight (shown for both humans and bots in Sniper mode)
private const float CART_SNIPER_LASER_RANGE = 600f;
private const float CART_SNIPER_LASER_STEP = 1f;
private const string CART_SNIPER_LASER_TEXT = ".";
private const float CART_SNIPER_LASER_SCALE = 0.5f;
private const float CART_SNIPER_LASER_OFFSET_Y = 2f;

// Cart Titan Air Gun (replaces M60)
private const float CART_AIR_RANGE = 80f;
private const float CART_AIR_HALF_ANGLE = 0.22f;        // radians, cone width
private const float CART_AIR_PUSH_NEAR = 7.7f;           // point blank
private const float CART_AIR_PUSH_FAR = 2.1f;             // max range
private const float CART_AIR_DIST_CURVE = 1.6f;         // higher = force drops off faster
private const float CART_AIR_SPEED_INFLUENCE = 0.7f;      // 0 = ignore target speed
private const float CART_AIR_SPEED_MIN_MULT = 0.5f;
private const float CART_AIR_SPEED_MAX_MULT = 1.8f;
private const float CART_AIR_ENERGY_PER_SEC = 0.5f;    // fraction of max energy
private const float CART_AIR_TICK = 50f;                // matches OnUpdate interval
private const float CART_AIR_BODY_PAD = 3.5f;             // body width tolerance

// Cart Titan uphead gun attach offset (above titan head)
private const float CART_GUN_OFFSET_Y = 18f;

// Cart Titan aim distance from gun (crosshair distance)
private const float CART_GUN_AIM_DISTANCE = 30f;

// Cart Titan aim angle limits in radians (MIN = max down limit, MAX = max up limit)
private const float CART_GUN_AIM_MIN_ANGLE = -0.9f; // Maximum down aim limit (adjustable)
private const float CART_GUN_AIM_MAX_ANGLE = (float)(Math.PI * 0.45); // Maximum up aim limit

// Cart Titan gun pipe (BgRailing02A) default rotation offset in radians (adjustable)
private const float CART_GUN_PIPE_DEFAULT_ROTATION = 7.9f;

// Cart Titan aim crosshair update interval
private const float CART_AIM_UPDATE_INTERVAL = 50f; // 50ms

// Cart Titan progressive aim speed (starts slow, increases with hold time)
private const float CART_AIM_SPEED_INITIAL = 0.008f; // Initial aim speed (slower start)
private const float CART_AIM_SPEED_MAX = 0.07f; // Maximum aim speed after prolonged hold
private const float CART_AIM_SPEED_SNIPER_INITIAL = 0.0032f; // Initial aim speed for sniper
private const float CART_AIM_SPEED_SNIPER_MAX = 0.025f; // Maximum aim speed for sniper
private const float CART_AIM_ACCEL_TIME = 500f; // Time (ms) to reach max speed

// Cart Titan bot constants
private const float CRT_BOT_MODE_CHECK_INTERVAL  = 1500f; // How often (ms) to re-evaluate Rescue vs Offensive mode
private const float CRT_BOT_BEH_CHECK_INTERVAL   = 2500f; // How often (ms) to flip avoid/fight roll in Offensive mode
private const float CRT_BOT_RESCUE_HP_TRIGGER     = 0.30f; // Ally HP% to trigger Rescue mode
private const float CRT_BOT_RESCUE_HP_RELEASE     = 0.80f; // Ally HP% to leave Rescue mode
private const float CRT_BOT_AVOID_ENEMY_RANGE     = 80f;   // Enemy detection radius for path-node avoidance
private const float CRT_BOT_M60_RANGE             = 55f;   // Switch to M60 if an enemy is within this range (otherwise Sniper)
private const float CRT_BOT_GUN_SWITCH_DELAY      = 1000f; // Delay (ms) each time bot wants to switch gun mode
private const float CRT_BOT_OFFENSIVE_FIRE_CHANCE = 0.70f; // 70% → fire, 30% → avoid
private const float CRT_BOT_FIRE_ACCURACY         = 0.75f; // Base accuracy (unused when distance scaling is active)
private const float CRT_BOT_ACC_NEAR_DIST         = 60f;   // Distance for max accuracy
private const float CRT_BOT_ACC_FAR_DIST          = 300f;  // Distance for min accuracy
private const float CRT_BOT_ACC_NEAR              = 0.95f; // Accuracy at or closer than CRT_BOT_ACC_NEAR_DIST
private const float CRT_BOT_ACC_FAR               = 0.3f; // Accuracy at or farther than CRT_BOT_ACC_FAR_DIST
private const float CRT_BOT_AIM_SPREAD_MAX        = 0.45f; // Max aim angle error (radians) at 0% accuracy

// Titan size range
private const float TITAN_MIN_SIZE = 0.8f;
private const float TITAN_MAX_SIZE = 1.25f;

// Size-based stat scaling (0.3% per 0.01 size above 0.8)
private const float SIZE_STAT_BONUS_PER_0_01 = 0.003f; // 0.3% = 0.003

// Size-based speed penalty (2% per 0.01 size above 0.8)
private const float SIZE_SPEED_PENALTY_PER_0_01 = 0.02f; // 2% = 0.02

// Grab damage constants
private const float GRAB_DAMAGE_BASE = 7f;
private const float GRAB_DAMAGE_INTERVAL = 50f; // 50ms in milliseconds
private const float GRAB_DAMAGE_MULTIPLIER = 0.15f; // Damage multiplier
private const float GRAB_BLOOD_EFFECT_INTERVAL = 1000f; // Blood effect every 1 second

// Track titan players
private Dictionary<int, TitanType> titanPlayers = new Dictionary<int, TitanType>();
private Dictionary<int, IProfile> originalProfiles = new Dictionary<int, IProfile>();
private Dictionary<int, PlayerModifiers> originalModifiers = new Dictionary<int, PlayerModifiers>();
private Dictionary<int, PlayerTeam> originalTeams = new Dictionary<int, PlayerTeam>();
private Dictionary<int, BotBehavior> originalBotBehaviors = new Dictionary<int, BotBehavior>();
private Dictionary<int, BotBehaviorSet> originalBotBehaviorSets = new Dictionary<int, BotBehaviorSet>();

// Track Attack Titan specific data
private Dictionary<int, HardeningMode> attackTitanHardeningMode = new Dictionary<int, HardeningMode>();
private Dictionary<int, float> attackTitanHardeningEnergyCost = new Dictionary<int, float>();
private Dictionary<int, float> attackTitanLastMeleeTime = new Dictionary<int, float>();
private Dictionary<int, float> attackTitanLastDefensiveCheck = new Dictionary<int, float>();
private Dictionary<int, float> attackTitanSlowmoEndTime = new Dictionary<int, float>();
private Dictionary<int, int> attackTitanPunchCount = new Dictionary<int, int>(); // Track punch count for super punch
private Dictionary<int, float> attackTitanLastPunchTime = new Dictionary<int, float>(); // Track last punch time
private Dictionary<int, float> attackTitanDefensiveBaseMaxHP = new Dictionary<int, float>(); // Track base max HP before defensive hardening

// Track player ground state for fall detection
private Dictionary<int, bool> playerWasOnGround = new Dictionary<int, bool>();

// Track player strength boost state to detect when they pick it up
private Dictionary<int, bool> playerHadStrengthBoost = new Dictionary<int, bool>();

// Track titans that are exhausted (out of energy)
private Dictionary<int, bool> titanExhausted = new Dictionary<int, bool>();

// Track when exhausted titans should recover
private Dictionary<int, float> titanExhaustionRecoverTime = new Dictionary<int, float>();

// Exhaustion duration constant
private const float TITAN_EXHAUSTION_DURATION = 3000f; // 3 seconds in milliseconds

// Track titan sizes for stat calculations
private Dictionary<int, float> titanSizes = new Dictionary<int, float>();

// Track grab damage for titans
private Dictionary<int, GrabDamageData> titanGrabDamage = new Dictionary<int, GrabDamageData>();

// Track titans being grabbed (to manage input disable/enable for attackers)
private Dictionary<int, bool> titanInputDisabled = new Dictionary<int, bool>();

// Track victims gibbed by Pure Titan grab (for power extraction)
private Dictionary<int, int> gibbedByPureTitan = new Dictionary<int, int>(); // victimId -> pureTitanId

// Track Pure Titan bot melee action state (true = Attack 80 / Grab 20 vs Pure Titan target)
private Dictionary<int, bool> pureTitanBotAttackingPure = new Dictionary<int, bool>();

// Track Jaw Titan specific data
private Dictionary<int, int> jawTitanPunchCount = new Dictionary<int, int>(); // Track punch count for sharp claw
private Dictionary<int, float> jawTitanLastPunchTime = new Dictionary<int, float>(); // Track last punch time
private Dictionary<int, IPlayer> jawTitanHuntVictim = new Dictionary<int, IPlayer>(); // Track hunt victims (dive catches)
private Dictionary<int, float> jawTitanHuntDamageTime = new Dictionary<int, float>(); // Track hunt damage timing
private Dictionary<int, float> jawTitanHuntBloodEffectTime = new Dictionary<int, float>(); // Track hunt blood effect timing
private Dictionary<int, float> jawHuntVictimReenableTime = new Dictionary<int, float>(); // Track when to re-enable victim input
private Dictionary<int, float> jawBotLastCombatTime = new Dictionary<int, float>(); // Track last combat time for bot targeting
private Dictionary<int, IPlayer> jawBotCurrentTarget = new Dictionary<int, IPlayer>(); // Current forced bot target
private Dictionary<int, float> jawBotLastTargetCheck = new Dictionary<int, float>(); // Rate-limit target evaluations

// Track Armored Titan specific data
private Dictionary<int, bool> armoredTitanArmorOn = new Dictionary<int, bool>(); // Track armor state (true = on, false = off)
private Dictionary<int, float> armoredTitanLastArmorCheck = new Dictionary<int, float>(); // Track last armor check time for bots
private Dictionary<int, Dictionary<int, float>> armoredTitanRushHitTimes = new Dictionary<int, Dictionary<int, float>>(); // Track rush hit times per target
private Dictionary<int, bool> armoredTitanIsRushing = new Dictionary<int, bool>(); // Track if bot is currently rushing
private Dictionary<int, int> armoredTitanPunchCount = new Dictionary<int, int>(); // Track punch count for super punch
private Dictionary<int, float> armoredTitanLastPunchTime = new Dictionary<int, float>(); // Track last punch time
private Dictionary<int, float> armoredReflectedProjTimes = new Dictionary<int, float>(); // Track projectiles reflected by Armored Titan

// Track player facing directions for Jaw Titan backstab detection
private Dictionary<int, int> playerFacingDirections = new Dictionary<int, int>();

// Track Cart Titan specific data
private enum CartTitanForm { Rescue, Offensive }
private Dictionary<int, CartTitanForm> cartTitanForm = new Dictionary<int, CartTitanForm>();
private Dictionary<int, IObject> cartTitanBackObject = new Dictionary<int, IObject>(); // BgWallPanel01A (Rescue) or BgElectric02C (Offensive)
private Dictionary<int, IPlayer> cartTitanLiftedAlly = new Dictionary<int, IPlayer>(); // Ally on backpack (Rescue)
private Dictionary<int, CartRescuedAllyData> cartTitanLiftedAllyData = new Dictionary<int, CartRescuedAllyData>(); // Store original modifiers of lifted ally
private Dictionary<int, float> cartTitanLiftNextCostTime = new Dictionary<int, float>(); // Next energy drain tick for lift
private Dictionary<int, IObject> cartTitanGunPipe = new Dictionary<int, IObject>(); // BgRailing02A gun pipe (Offensive)
private Dictionary<int, bool> cartTitanGunIsSniper = new Dictionary<int, bool>(); // true=Sniper, false=M60
private Dictionary<int, bool> cartTitanBlockHeld = new Dictionary<int, bool>(); // Is block currently held?
private Dictionary<int, float> cartTitanGunAimAngle = new Dictionary<int, float>(); // Stored aim angle offset in radians (relative to forward)
private Dictionary<int, float> cartTitanAimUpHoldTime = new Dictionary<int, float>(); // Duration JUMP held for aim up
private Dictionary<int, float> cartTitanAimDownHoldTime = new Dictionary<int, float>(); // Duration CROUCH held for aim down
private Dictionary<int, IObjectText> cartTitanCrosshair = new Dictionary<int, IObjectText>(); // '+' crosshair text
private Dictionary<int, List<IObjectText>> cartTitanLaserDots = new Dictionary<int, List<IObjectText>>(); // Red laser sight dots (Sniper mode)
private Dictionary<int, float> cartTitanLastBulletFireTime = new Dictionary<int, float>(); // Throttle bullet fire & energy cost
private Dictionary<int, float> cartAirNextFallTime = new Dictionary<int, float>(); // key = victim
private Dictionary<int, float> cartAirNextSoundTime = new Dictionary<int, float>(); // key = titan

// Cart Titan bot AI state
private enum CrtBotMode { None, Rescue, Offensive }
private Dictionary<int, CrtBotMode> cartTitanBotMode = new Dictionary<int, CrtBotMode>(); // Current bot mode
private Dictionary<int, IPlayer> cartTitanBotRescueTarget = new Dictionary<int, IPlayer>(); // Ally chosen for rescue
private Dictionary<int, float> cartTitanBotLastModeCheck = new Dictionary<int, float>(); // Rate-limit mode evaluation
private Dictionary<int, float> cartTitanBotLastBehCheck = new Dictionary<int, float>(); // Rate-limit behaviour switch (avoid/fight)
private Dictionary<int, bool> cartTitanBotIsAvoiding = new Dictionary<int, bool>(); // Is currently avoiding (vs firing)?
private Dictionary<int, int> cartTitanBotLockedEnemy = new Dictionary<int, int>(); // Locked target ID for bullet-type decision
private Dictionary<int, bool> cartTitanBotLockedIsSniper = new Dictionary<int, bool>(); // Locked bullet type for current target
private Dictionary<int, bool> cartTitanBotPendingGunTarget = new Dictionary<int, bool>(); // Pending gun mode bot wants to switch to
private Dictionary<int, float> cartTitanBotPendingGunSwitchTime = new Dictionary<int, float>(); // When pending bot gun switch executes
// Bots whose input was disabled by the aim code (so only that freeze is undone)
private HashSet<int> cartTitanBotAimFrozen = new HashSet<int>();
private const float CRT_BOT_AIM_DEADZONE = 0.03f; // radians; smaller errors don't move the pipe

// Track Beast Titan specific data
private enum BeastRockMode { Large, Small }
private Dictionary<int, BeastRockMode> beastTitanRockMode = new Dictionary<int, BeastRockMode>(); // Rock mode toggle
private Dictionary<int, int> beastTitanFireThrows = new Dictionary<int, int>(); // Remaining fire rock throws
private List<BeastRockState> beastRocks = new List<BeastRockState>(); // Active rocks
private List<IObject> beastPendingShurikens = new List<IObject>(); // Shurikens to delete
private float beastRockUnitsPerMeter = BEAST_ROCK_UNITS_PER_METER; // Auto-calibrated units per meter
private float beastRockLastGameTime = 0f; // Track game time for slow motion support

// Beast Titan aim line state
private Dictionary<int, List<IObjectText>> beastAimDots = new Dictionary<int, List<IObjectText>>();
private Dictionary<int, Vector2> beastAimLastDir = new Dictionary<int, Vector2>();    // Last aim direction while aiming
private Dictionary<int, float> beastAimLastTime = new Dictionary<int, float>();       // When it was sampled
// Measured from real throws, so the line matches the game's throw (defaults used until the first throw)
private float beastAimThrowSpeedMs = BEAST_FALLBACK_THROW_MS;
private float beastAimAngleOffset = 0f;                        // Radians, positive = above aim
private Vector2 beastAimSpawnOffset = new Vector2(8f, 12f);    // X is forward

// Beast Titan bot AI state
private enum BeastBotMode { None, Pickup, Throw, Flee }
private Dictionary<int, BeastBotMode> beastTitanBotMode = new Dictionary<int, BeastBotMode>(); // Current bot mode
private Dictionary<int, float> beastTitanBotLastThrowTime = new Dictionary<int, float>(); // Track last throw time for cooldown
private Dictionary<int, float> beastTitanBotThrowLockUntil = new Dictionary<int, float>(); // Lock during throw sequence
private Dictionary<int, float> beastTitanBotLastRockTypeCheck = new Dictionary<int, float>(); // Rate-limit rock type evaluation
private Dictionary<int, int> beastTitanBotLockedEnemy = new Dictionary<int, int>(); // Locked target ID for rock-type decision
private Dictionary<int, bool> beastTitanBotLockedIsLarge = new Dictionary<int, bool>(); // Locked rock type for current target
private Dictionary<int, IObjectPathNode> beastTitanBotFleeTarget = new Dictionary<int, IObjectPathNode>(); // Flee destination node
private Dictionary<int, float> beastTitanBotLastShurikenGiveTime = new Dictionary<int, float>(); // Track last shuriken regeneration time
private Dictionary<int, int> beastTitanReservedShurikens = new Dictionary<int, int>(); // Shurikens held in reserve while energy < throw cost
private Dictionary<int, float> beastTitanTransformTime = new Dictionary<int, float>(); // Time when player transformed into Beast Titan

// Beast Titan bot shuriken regeneration
private const float BEAST_BOT_SHURIKEN_REGEN_INTERVAL = 7000f; // Give 1 shuriken every 7 seconds

// Beast Titan rock state class
private class BeastRockState
{
    public IObjectText Obj;
    public Vector2 Vel;         // Velocity in world units/second
    public Vector2 Pos;         // Current position
    public float Age;           // Age in ms
    public bool Fire;           // Is fire rock
    public bool IsFragment;     // Is fragment (burst piece)
    public int OwnerId;         // Beast Titan player ID
    public float BaseScale;     // Base scale
    public Color BaseColor;     // Base color
    public float FireTimer;     // Fire particle timer
    public bool IsLarge;        // Large rock (hits allies) vs small rocks (enemies only)
}

// Track assigned titan powers (does not mean transformed, just assigned power)
private Dictionary<int, TitanType> assignedTitanPowers = new Dictionary<int, TitanType>();

// Track player name to ID mapping for storage/restoration
private Dictionary<string, int> playerNameToId = new Dictionary<string, int>();
private Dictionary<int, string> playerIdToName = new Dictionary<int, string>();

// Distribution mode: "A" = VIP scenario (permanent, 2-day expiry), "B" = normal (30-min expiry), "C" = Undir/Udoy scenario (permanent, 2-day expiry, TitanPowerStorageC)
private string distributionMode = "";

// VIP player names that trigger Scenario A
private static readonly string[] VIP_PLAYER_NAMES = new string[] { "Pakhi", "Xray", "Kokola", "Bichi" };

// Player names that trigger Scenario C (using TitanPowerStorageC)
private static readonly string[] STORAGE_C_PLAYER_NAMES = new string[] { "Undir", "Udoy" };

// Per-player expiry unix-day (Scenario A) or unix-minute (Scenario B)
// Key = player name, Value = expiry timestamp
private Dictionary<string, long> playerPowerExpiry = new Dictionary<string, long>();

// Last time we checked expiry (every 30s is fine)
private float lastExpiryCheckTime = 0f;
private const float EXPIRY_CHECK_INTERVAL = 30000f; // 30 seconds

// Track titan type labels above players' heads
private Dictionary<int, IObjectText> titanTypeLabels = new Dictionary<int, IObjectText>();

// Track bots whose PowerupUsage has been set to false
private HashSet<int> configuredBotPowerupUsage = new HashSet<int>();

// Track players who received startup strength boost
private HashSet<int> givenStartupStrengthBoost = new HashSet<int>();

// Track bot strength boost activation check times
private Dictionary<int, float> botLastStrengthBoostCheck = new Dictionary<int, float>();
private const float BOT_STRENGTH_BOOST_CHECK_INTERVAL = 1000f; // 1 second check interval

// Detach (detransform) tracking
private Dictionary<int, float> botLastDetachCheck = new Dictionary<int, float>();
private const float BOT_DETACH_CHECK_INTERVAL = 1000f; // 1 second check interval
private const float BOT_DETACH_HP_HIGH = 0.15f; // 15% HP = 20% detach chance
private const float BOT_DETACH_HP_LOW = 0.05f; // 5% HP = 90% detach chance
private const float BOT_DETACH_CHANCE_MIN = 0.20f; // 20% chance at 15% HP
private const float BOT_DETACH_CHANCE_MAX = 0.90f; // 90% chance at 5% HP
private Dictionary<int, float> walkKeyPressStartTime = new Dictionary<int, float>();
private const float HUMAN_DETACH_HOLD_TIME = 800f; // 800ms hold walk key to detach
private const uint DETACH_SPAWN_DELAY_MS = 1500; // 1500ms delay between killing titan body and spawning human

// Zombie spawn trigger for detach animation
private IObjectPlayerSpawnTrigger zombieSpawnTrigger = null;

// Helper class for grab damage tracking
private class GrabDamageData
{
    public IPlayer Victim;
    public float NextDamageTime;
    public float TitanMeleeDamage;
    public float NextBloodEffectTime; // Track blood effect timing separately
}

// Helper class for Cart Titan rescued ally modifier tracking
private class CartRescuedAllyData
{
    public IPlayer Ally;
    public float OriginalMeleeDamageTaken;
    public float OriginalProjDamageTaken;
    public float OriginalExplDamageTaken;
    public float OriginalImpactDamageTaken;
    public int OriginalCanBurn;
}

// Random generator
private Random rnd = new Random();

public void OnStartup()
{
    // Initialize shared storage for cooperation with odm.cs script
    IScriptStorage storage = Game.GetSharedStorage("TitanODMSync");
    storage.SetItem("TITAN_PLAYERS", ""); // Initialize with empty string
    
    // Create zombie spawn trigger once for detach animation
    zombieSpawnTrigger = (IObjectPlayerSpawnTrigger)Game.CreateObject("PlayerSpawnTrigger");
    if (zombieSpawnTrigger != null)
    {
        zombieSpawnTrigger.SetActivateOnStartup(false);
        zombieSpawnTrigger.SetEnabled(true);
        zombieSpawnTrigger.SetPredefinedAI(PredefinedAIType.ZombieA);
        zombieSpawnTrigger.SetSpawnWeaponItemRifle(WeaponItem.NONE);
        zombieSpawnTrigger.SetSpawnWeaponItemHandgun(WeaponItem.NONE);
        zombieSpawnTrigger.SetSpawnWeaponItemMelee(WeaponItem.NONE);
        zombieSpawnTrigger.SetSpawnWeaponItemThrown(WeaponItem.NONE);
        zombieSpawnTrigger.SetSpawnWeaponItemPowerup(WeaponItem.NONE);
    }
    
    // Set up update callback to detect strength boost pickups and falls
    Events.UpdateCallback.Start(OnUpdate, 50); // Check every 50ms
    
    // High-FPS update callback for Cart Titan aim adjusting and moving (matching odm.cs rope throw aim)
    Events.UpdateCallback.Start(CartTitanFastAimUpdate, 10, 0);
    
    // Beast Titan rock update with game time for slow motion support
    Events.UpdateCallback.Start(OnBeastRockUpdate, 0); // every tick, so rocks stay smooth in slow-mo
    
    // Beast Titan aim line
    Events.UpdateCallback.Start(OnBeastAimLineUpdate, 20);
    
    // Set up key input callback for Attack Titan abilities
    Events.PlayerKeyInputCallback.Start(OnPlayerKeyInput);
    
    // Set up melee action callback for Attack Titan hardening and Jaw Titan abilities
    Events.PlayerMeleeActionCallback.Start(OnPlayerMeleeAction);
    
    // Set up player death callback for Pure Titan power extract ability
    Events.PlayerDeathCallback.Start(OnPlayerDeath);
    
    // Set up projectile hit callback for Armored Titan reflection
    Events.ProjectileHitCallback.Start(OnProjectileHit);
    
    // Set up player damage callback for Armored Titan safety net
    Events.PlayerDamageCallback.Start(OnPlayerDamage);
    
    // Set up object created callback for Beast Titan rock throw
    Events.ObjectCreatedCallback.Start(OnBeastObjectCreated);
    
    // Set up weapon added callback for Beast Titan fire rocks and weapon conversion
    Events.PlayerWeaponAddedActionCallback.Start(OnBeastWeaponAdded);
    
    // Delay initialization until all players are spawned (500ms wait for other scripts)
    IObjectTimerTrigger initTimer = (IObjectTimerTrigger)Game.CreateObject("TimerTrigger");
    initTimer.SetIntervalTime(500); // 500ms delay to wait for all players
    initTimer.SetRepeatCount(1); // Run once
    initTimer.SetScriptMethod("InitializeTitanDistribution");
    initTimer.Trigger();

    // strength boost
    const float OTHERS_SCALE = 0.7f; // 1.0 = unchanged, 0.2 = others are 5x rarer
    short boost = (short)WeaponItem.STRENGTHBOOST;
    short speedboost = (short)WeaponItem.SPEEDBOOST;
    short sweeper = (short)WeaponItem.STREETSWEEPER;

    Dictionary<short, int> current = Game.GetWeaponSpawnChances();
    Dictionary<short, int> chances = new Dictionary<short, int>();

    foreach (KeyValuePair<short, int> kv in current)
    {
        if (kv.Key == boost || kv.Key == speedboost || kv.Key == sweeper || kv.Value <= 0) continue;
        int scaled = (int)Math.Round(kv.Value * OTHERS_SCALE);
        chances.Add(kv.Key, Math.Max(1, scaled));
    }

    chances.Add(boost, 90);
    chances.Add(speedboost, 80);
    chances.Add(sweeper, 79);             
    Game.UpdateWeaponSpawnChances(chances);
}

public void InitializeTitanDistribution(TriggerArgs args)
{
    IPlayer[] allPlayers = Game.GetPlayers();
    
    // Build player name to ID mapping
    playerNameToId.Clear();
    playerIdToName.Clear();
    foreach (IPlayer p in allPlayers)
    {
        if (p != null)
        {
            playerNameToId[p.Name] = p.UniqueID;
            playerIdToName[p.UniqueID] = p.Name;
        }
    }

    // Detect which scenario to use
    bool hasStorageCPlayer = false;
    bool hasVip = false;
    foreach (IPlayer p in allPlayers)
    {
        if (p == null) continue;
        foreach (string cName in STORAGE_C_PLAYER_NAMES)
        {
            if (p.Name.Equals(cName, System.StringComparison.OrdinalIgnoreCase))
            {
                hasStorageCPlayer = true;
                break;
            }
        }
        foreach (string vip in VIP_PLAYER_NAMES)
        {
            if (p.Name.Equals(vip, System.StringComparison.OrdinalIgnoreCase))
            {
                hasVip = true;
                break;
            }
        }
    }
    
    if (hasStorageCPlayer)
        distributionMode = "C";
    else if (hasVip)
        distributionMode = "A";
    else
        distributionMode = "B";
    Game.ShowChatMessage("[Titan] Mode " + distributionMode, Color.Yellow);
    
    if (distributionMode == "A" || distributionMode == "C")
    {
        // Scenario A / C: permanent per-player powers.
        bool hasStoredPowers = RestoreAssignedPowersFromStorage();
        bool hasPendingPowers = HasPendingTitanPowers();
        LoadPlayerExpiryFromStorage();
        
        if ((hasStoredPowers || hasPendingPowers) && !HasDuplicateHumanoids(allPlayers))
        {
            Game.ShowChatMessage("[Titan] Restoring permanent distribution (Scenario " + distributionMode + ")...", Color.Green);
            // Check if any restored power expired while the game was away
            CheckScenarioAExpiry();
            // Assign pending extracted powers to team pure titans
            AssignPendingTitanPowers(allPlayers);
        }
        else
        {
            Game.ShowChatMessage("[Titan] Distributing powers (Scenario " + distributionMode + ")...", Color.Green);
            DistributeTitanPowers(args);
        }
    }
    else
    {
        // Scenario B: expires after 30 minutes per player.
        RestoreAssignedPowersFromStorage();
        LoadPlayerExpiryFromStorage();
        
        // Assign pending extracted powers before Scenario B handles missing humanoids
        AssignPendingTitanPowers(allPlayers);
        
        // Handles existing powers, removes expired, and redistributes only missing humanoids
        HandleScenarioBDistribution(allPlayers);
    }
    
    // Create labels (with expiry info for Scenario A)
    CreateTitanTypeLabels(allPlayers);
    
    // Give strength boost to all humanoid titan owners for this match
    GiveStrengthBoostToHumanoidTitans();
    
    // Spawn one permanent nurse each for Team 1 and Team 2
    // SpawnInitialTeamNurses(Game.GetPlayers());
}

private void GiveStrengthBoostToHumanoidTitans()
{
    IPlayer[] allPlayers = Game.GetPlayers();
    foreach (IPlayer player in allPlayers)
    {
        if (player == null || player.IsDead) continue;
        
        int playerId = player.UniqueID;
        if (assignedTitanPowers.ContainsKey(playerId))
        {
            TitanType titanType = assignedTitanPowers[playerId];
            if (titanType != TitanType.Pure && !givenStartupStrengthBoost.Contains(playerId))
            {
                player.GiveWeaponItem(WeaponItem.STRENGTHBOOST);
                givenStartupStrengthBoost.Add(playerId);
            }
            else if (titanType == TitanType.Pure && !givenStartupStrengthBoost.Contains(playerId))
            {
                // Add Streetsweeper to search items for players without titan powers
                if (player.IsBot)
                {
                    BotBehaviorSet bS = player.GetBotBehaviorSet();
                    if (bS != null)
                    {
                        bS.SearchItems |= SearchItems.Streetsweeper;
                        player.SetBotBehaviorSet(bS);
                    }
                }
                givenStartupStrengthBoost.Add(playerId);
            }
        }
    }
}

// Helper method to get today's date as a string (YYYY-MM-DD format)
private string GetTodayDateString()
{
    DateTime now = DateTime.Now;
    return now.Year.ToString() + "-" + 
           now.Month.ToString("00") + "-" + 
           now.Day.ToString("00");
}

// Returns a human-readable power name for chat/popup messages
private string GetTitanPowerName(TitanType titanType)
{
    if (titanType == TitanType.Attack)  return "Attack Titan";
    if (titanType == TitanType.Jaw)     return "Jaw Titan";
    if (titanType == TitanType.Armored) return "Armored Titan";
    if (titanType == TitanType.Cart)    return "Cart Titan";
    return "Pure Titan";
}

// Returns current UTC time as unix day number (days since epoch)
private long GetUnixDay()
{
    DateTime epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    return (long)(DateTime.UtcNow - epoch).TotalDays;
}

// Returns current UTC time as unix minute number (minutes since epoch)
private long GetUnixMinute()
{
    DateTime epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    return (long)(DateTime.UtcNow - epoch).TotalMinutes;
}

// Returns days remaining until expiry unix-day (0 = expired or same day)
private int DaysUntilExpiry(long expiryUnixDay)
{
    long now = GetUnixDay();
    long diff = expiryUnixDay - now;
    return (int)Math.Max(0, diff);
}

// --- Per-Player Storage Helpers (No Group Key) ---
private IScriptStorage GetCurrentStorage()
{
    string storageName = "TitanPowerStorageB";
    if (distributionMode == "C")
        storageName = "TitanPowerStorageC";
    else if (distributionMode == "A")
        storageName = "TitanPowerStorageA";
    return Game.GetSharedStorage(storageName);
}

private bool TryGetStoredPlayerPower(string playerName, out TitanType power)
{
    power = TitanType.Pure;
    if (string.IsNullOrEmpty(playerName)) return false;
    IScriptStorage storage = GetCurrentStorage();
    string key = "POWER_" + playerName;
    if (!storage.ContainsKey(key)) return false;
    
    string val = "";
    if (storage.TryGetItemString(key, out val) && !string.IsNullOrEmpty(val))
    {
        int intVal;
        if (int.TryParse(val, out intVal) && intVal > 0)
        {
            power = (TitanType)intVal;
            return true;
        }
    }
    return false;
}

private void SetStoredPlayerPower(string playerName, TitanType power)
{
    if (string.IsNullOrEmpty(playerName) || playerName.ToLower() == TEMPORARY_PLAYER_NAME.ToLower()) return;
    IScriptStorage storage = GetCurrentStorage();
    string key = "POWER_" + playerName;
    if (power == TitanType.Pure)
    {
        // Don't store pure titans (0); clear key if it previously existed
        if (storage.ContainsKey(key))
            storage.SetItem(key, "");
    }
    else
    {
        storage.SetItem(key, ((int)power).ToString());
    }
}

private bool TryGetStoredPlayerExpiry(string playerName, out long expiryTime)
{
    expiryTime = 0;
    if (string.IsNullOrEmpty(playerName)) return false;
    IScriptStorage storage = GetCurrentStorage();
    string key = "EXPIRY_" + playerName;
    if (!storage.ContainsKey(key)) return false;
    
    string val = "";
    if (storage.TryGetItemString(key, out val) && !string.IsNullOrEmpty(val))
    {
        return long.TryParse(val, out expiryTime);
    }
    return false;
}

private void SetStoredPlayerExpiry(string playerName, long expiryTime)
{
    if (string.IsNullOrEmpty(playerName) || playerName.ToLower() == TEMPORARY_PLAYER_NAME.ToLower()) return;
    IScriptStorage storage = GetCurrentStorage();
    storage.SetItem("EXPIRY_" + playerName, expiryTime.ToString());
}

private void RemoveStoredPlayerExpiry(string playerName)
{
    if (string.IsNullOrEmpty(playerName)) return;
    IScriptStorage storage = GetCurrentStorage();
    string key = "EXPIRY_" + playerName;
    storage.SetItem(key, "");
}

// --- Pending Extracted Powers Storage & Assignment ---
private class PendingTitanPower
{
    public TitanType Power;
    public PlayerTeam Team;
    public PendingTitanPower(TitanType power, PlayerTeam team)
    {
        Power = power;
        Team = team;
    }
}

private const string PENDING_POWERS_KEY = "PENDING_TITAN_POWERS";

private void AddPendingTitanPower(TitanType power, PlayerTeam team)
{
    IScriptStorage storage = GetCurrentStorage();
    string val = "";
    storage.TryGetItemString(PENDING_POWERS_KEY, out val);
    string entry = ((int)power).ToString() + ":" + ((int)team).ToString();
    if (string.IsNullOrEmpty(val))
    {
        storage.SetItem(PENDING_POWERS_KEY, entry);
    }
    else
    {
        storage.SetItem(PENDING_POWERS_KEY, val + ";" + entry);
    }
}

private List<PendingTitanPower> ReadPendingFromStorage(IScriptStorage storage)
{
    List<PendingTitanPower> list = new List<PendingTitanPower>();
    if (storage == null) return list;
    string val = "";
    if (storage.TryGetItemString(PENDING_POWERS_KEY, out val) && !string.IsNullOrEmpty(val))
    {
        string[] entries = val.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
        foreach (string entry in entries)
        {
            string[] parts = entry.Split(':');
            if (parts.Length == 2)
            {
                int pVal, tVal;
                if (int.TryParse(parts[0], out pVal) && int.TryParse(parts[1], out tVal))
                {
                    list.Add(new PendingTitanPower((TitanType)pVal, (PlayerTeam)tVal));
                }
            }
        }
    }
    return list;
}

private List<PendingTitanPower> GetPendingTitanPowers()
{
    List<PendingTitanPower> list = ReadPendingFromStorage(GetCurrentStorage());
    if (list.Count == 0)
    {
        if (distributionMode != "A")
        {
            list = ReadPendingFromStorage(Game.GetSharedStorage("TitanPowerStorageA"));
            if (list.Count > 0)
            {
                Game.GetSharedStorage("TitanPowerStorageA").SetItem(PENDING_POWERS_KEY, "");
                SavePendingTitanPowers(list);
                return list;
            }
        }
        if (distributionMode != "C")
        {
            list = ReadPendingFromStorage(Game.GetSharedStorage("TitanPowerStorageC"));
            if (list.Count > 0)
            {
                Game.GetSharedStorage("TitanPowerStorageC").SetItem(PENDING_POWERS_KEY, "");
                SavePendingTitanPowers(list);
                return list;
            }
        }
        if (distributionMode != "B")
        {
            list = ReadPendingFromStorage(Game.GetSharedStorage("TitanPowerStorageB"));
            if (list.Count > 0)
            {
                Game.GetSharedStorage("TitanPowerStorageB").SetItem(PENDING_POWERS_KEY, "");
                SavePendingTitanPowers(list);
                return list;
            }
        }
    }
    return list;
}

private void SavePendingTitanPowers(List<PendingTitanPower> list)
{
    IScriptStorage storage = GetCurrentStorage();
    if (list == null || list.Count == 0)
    {
        storage.SetItem(PENDING_POWERS_KEY, "");
    }
    else
    {
        List<string> parts = new List<string>();
        foreach (var p in list)
        {
            parts.Add(((int)p.Power).ToString() + ":" + ((int)p.Team).ToString());
        }
        storage.SetItem(PENDING_POWERS_KEY, string.Join(";", parts.ToArray()));
    }
}

private bool HasPendingTitanPowers()
{
    return GetPendingTitanPowers().Count > 0;
}

private void AssignPendingTitanPowers(IPlayer[] allPlayers)
{
    List<PendingTitanPower> pendingList = GetPendingTitanPowers();
    if (pendingList.Count == 0) return;
    
    List<PendingTitanPower> remaining = new List<PendingTitanPower>();
    bool anyAssigned = false;
    
    foreach (PendingTitanPower pending in pendingList)
    {
        if (pending.Power == TitanType.Pure) continue;
        
        // Prevent duplicate if someone already holds this power among present players
        bool alreadyHeld = false;
        foreach (var kvp in assignedTitanPowers)
        {
            if (kvp.Value == pending.Power)
            {
                alreadyHeld = true;
                break;
            }
        }
        if (alreadyHeld) continue;
        
        IPlayer candidate = GetRandomPureTitanOnTeam(pending.Team, allPlayers);
        if (candidate != null)
        {
            int cid = candidate.UniqueID;
            assignedTitanPowers[cid] = pending.Power;
            
            long expiry;
            if (distributionMode == "A" || distributionMode == "C")
                expiry = GetUnixDay() + 2;
            else
                expiry = GetUnixMinute() + 30L;
                
            playerPowerExpiry[candidate.Name] = expiry;
            SetStoredPlayerPower(candidate.Name, pending.Power);
            SetStoredPlayerExpiry(candidate.Name, expiry);
            
            Game.ShowChatMessage("[Titan] Extracted " + GetTitanPowerName(pending.Power) + " power assigned to " + candidate.Name + " (" + candidate.GetTeam().ToString() + ")!", Color.Yellow);
            anyAssigned = true;
        }
        else
        {
            // Teammate not available this match; keep pending for next match
            remaining.Add(pending);
        }
    }
    
    SavePendingTitanPowers(remaining);
    
    if (anyAssigned)
    {
        SaveAssignedPowersToStorage();
        SaveExpiryToStorage();
    }
}

public void DistributeTitanPowers(TriggerArgs args)
{
    IPlayer[] allPlayers = Game.GetPlayers();
    
    if (allPlayers.Length == 0)
    {
        Game.ShowChatMessage("[Titan] No players found!", Color.Red);
        return;
    }
    
    assignedTitanPowers.Clear();
    playerPowerExpiry.Clear();
    
    if (distributionMode == "A" || distributionMode == "C")
        DistributeScenarioA(allPlayers);
    else
        DistributeScenarioB(allPlayers);
    
    // Save to per-player storage
    SaveAssignedPowersToStorage();
    SaveExpiryToStorage();
    
    Game.ShowChatMessage("[Titan] Powers distributed! Pick up strength boost to transform.", Color.Cyan);
}

// --- Scenario A: VIP present. 50% humanoid per player, all 5 types guaranteed, NO DUPLICATION, 2-day expiry ---
private void DistributeScenarioA(IPlayer[] allPlayers)
{
    List<TitanType> humanoidPool = new List<TitanType> { TitanType.Attack, TitanType.Jaw, TitanType.Armored, TitanType.Cart, TitanType.Beast };
    
    // Shuffle humanoid pool
    for (int i = humanoidPool.Count - 1; i > 0; i--)
    {
        int j = rnd.Next(0, i + 1);
        TitanType tmp = humanoidPool[i]; humanoidPool[i] = humanoidPool[j]; humanoidPool[j] = tmp;
    }
    
    List<IPlayer> eligiblePlayers = new List<IPlayer>();
    foreach (IPlayer p in allPlayers)
    {
        if (p != null && p.Name.ToLower() != TEMPORARY_PLAYER_NAME.ToLower())
            eligiblePlayers.Add(p);
    }
    
    int targetHumanoidCount = Math.Min(humanoidPool.Count, eligiblePlayers.Count);
    
    // First pass: 50% chance per player
    List<IPlayer> humanoidCandidates = new List<IPlayer>();
    List<IPlayer> pureCandidates = new List<IPlayer>();
    
    foreach (IPlayer player in eligiblePlayers)
    {
        if (rnd.Next(0, 2) == 0)
            humanoidCandidates.Add(player);
        else
            pureCandidates.Add(player);
    }
    
    // Shuffle both candidate pools
    for (int i = humanoidCandidates.Count - 1; i > 0; i--)
    {
        int j = rnd.Next(0, i + 1);
        IPlayer tmp = humanoidCandidates[i]; humanoidCandidates[i] = humanoidCandidates[j]; humanoidCandidates[j] = tmp;
    }
    for (int i = pureCandidates.Count - 1; i > 0; i--)
    {
        int j = rnd.Next(0, i + 1);
        IPlayer tmp = pureCandidates[i]; pureCandidates[i] = pureCandidates[j]; pureCandidates[j] = tmp;
    }
    
    // Ensure all 5 humanoid types are covered: pull from pure candidates if not enough won the 50% roll
    while (humanoidCandidates.Count < targetHumanoidCount && pureCandidates.Count > 0)
    {
        IPlayer p = pureCandidates[0];
        pureCandidates.RemoveAt(0);
        humanoidCandidates.Add(p);
    }
    
    // Ensure NO DUPLICATION for Case A: demote excess candidates if more than 3 won the 50% roll
    while (humanoidCandidates.Count > targetHumanoidCount)
    {
        IPlayer p = humanoidCandidates[humanoidCandidates.Count - 1];
        humanoidCandidates.RemoveAt(humanoidCandidates.Count - 1);
        pureCandidates.Add(p);
    }
    
    // Exactly one unique humanoid type per candidate (no duplicates)
    for (int i = 0; i < humanoidCandidates.Count; i++)
    {
        int pid = humanoidCandidates[i].UniqueID;
        assignedTitanPowers[pid] = humanoidPool[i];
    }
    
    // All other players are Pure Titans (do not store pure titans in storage)
    foreach (IPlayer p in pureCandidates)
    {
        assignedTitanPowers[p.UniqueID] = TitanType.Pure;
        playerPowerExpiry.Remove(p.Name);
        SetStoredPlayerPower(p.Name, TitanType.Pure);
        RemoveStoredPlayerExpiry(p.Name);
    }
    
    // Assign 2-day expiry to all humanoid players
    long expiryDay = GetUnixDay() + 2;
    foreach (IPlayer p in humanoidCandidates)
    {
        playerPowerExpiry[p.Name] = expiryDay;
    }
    
    // Save expiry to storage
    SaveExpiryToStorage();
}

// --- Scenario B: No VIP. Player 1+2 get humanoid, rest get remaining types, 30-min expiry ---
// Preserves existing valid humanoids and only redistributes missing ones
private void DistributeScenarioB(IPlayer[] allPlayers)
{
    HandleScenarioBDistribution(allPlayers);
}

private void HandleScenarioBDistribution(IPlayer[] allPlayers)
{
    List<IPlayer> eligible = new List<IPlayer>();
    foreach (IPlayer p in allPlayers)
    {
        if (p != null && p.Name.ToLower() != TEMPORARY_PLAYER_NAME.ToLower())
            eligible.Add(p);
    }
    
    if (eligible.Count == 0) return;
    
    long nowMinute = GetUnixMinute();
    
    // 1. Remove expired humanoid powers
    foreach (IPlayer p in eligible)
    {
        int pid = p.UniqueID;
        if (assignedTitanPowers.ContainsKey(pid) && assignedTitanPowers[pid] != TitanType.Pure)
        {
            long expMinute;
            if (!playerPowerExpiry.TryGetValue(p.Name, out expMinute) || nowMinute >= expMinute)
            {
                // Expired: revert to pure and clear storage
                assignedTitanPowers[pid] = TitanType.Pure;
                playerPowerExpiry.Remove(p.Name);
                SetStoredPlayerPower(p.Name, TitanType.Pure);
                RemoveStoredPlayerExpiry(p.Name);
            }
        }
    }
    
    // 2. Resolve duplicates among present players (if any)
    Dictionary<TitanType, IPlayer> heldOwners = new Dictionary<TitanType, IPlayer>();
    foreach (IPlayer p in eligible)
    {
        int pid = p.UniqueID;
        if (!assignedTitanPowers.ContainsKey(pid))
        {
            assignedTitanPowers[pid] = TitanType.Pure;
            continue;
        }
        
        TitanType power = assignedTitanPowers[pid];
        if (power == TitanType.Pure) continue;
        
        if (heldOwners.ContainsKey(power))
        {
            // Duplicate detected among present players: demote this player to Pure
            assignedTitanPowers[pid] = TitanType.Pure;
            playerPowerExpiry.Remove(p.Name);
            SetStoredPlayerPower(p.Name, TitanType.Pure);
            RemoveStoredPlayerExpiry(p.Name);
        }
        else
        {
            heldOwners[power] = p;
        }
    }
    
    // 3. Find which humanoid titans are MISSING among present players
    List<TitanType> allHumanoidTypes = new List<TitanType> { TitanType.Attack, TitanType.Jaw, TitanType.Armored, TitanType.Cart, TitanType.Beast };
    List<TitanType> missingHumanoids = new List<TitanType>();
    foreach (TitanType t in allHumanoidTypes)
    {
        if (!heldOwners.ContainsKey(t))
            missingHumanoids.Add(t);
    }
    
    // Shuffle missing types
    for (int i = missingHumanoids.Count - 1; i > 0; i--)
    {
        int j = rnd.Next(0, i + 1);
        TitanType tmp = missingHumanoids[i]; missingHumanoids[i] = missingHumanoids[j]; missingHumanoids[j] = tmp;
    }
    
    // If no missing humanoids, all present players have their valid powers
    if (missingHumanoids.Count == 0)
    {
        Game.ShowChatMessage("[Titan] Restoring distribution (Scenario B)...", Color.Green);
        return;
    }
    
    // 4. Find all players who are currently Pure Titans and can receive missing powers
    List<IPlayer> purePlayers = new List<IPlayer>();
    foreach (IPlayer p in eligible)
    {
        int pid = p.UniqueID;
        if (assignedTitanPowers[pid] == TitanType.Pure)
            purePlayers.Add(p);
    }
    
    if (purePlayers.Count == 0)
    {
        Game.ShowChatMessage("[Titan] Restoring distribution (Scenario B)...", Color.Green);
        return;
    }
    
    // 5. If Player 1 or Player 2 are pure, give them missing humanoid powers first
    if (eligible.Count >= 1 && purePlayers.Contains(eligible[0]) && missingHumanoids.Count > 0)
    {
        IPlayer p1 = eligible[0];
        TitanType assignedType = missingHumanoids[0];
        missingHumanoids.RemoveAt(0);
        purePlayers.Remove(p1);
        
        AssignHumanoidPowerScenarioB(p1, assignedType, nowMinute);
    }
    
    if (eligible.Count >= 2 && purePlayers.Contains(eligible[1]) && missingHumanoids.Count > 0)
    {
        IPlayer p2 = eligible[1];
        TitanType assignedType = missingHumanoids[0];
        missingHumanoids.RemoveAt(0);
        purePlayers.Remove(p2);
        
        AssignHumanoidPowerScenarioB(p2, assignedType, nowMinute);
    }
    
    // 6. Rest of players get remaining missing humanoid titan powers randomly
    while (missingHumanoids.Count > 0 && purePlayers.Count > 0)
    {
        TitanType assignedType = missingHumanoids[0];
        missingHumanoids.RemoveAt(0);
        
        int rIdx = rnd.Next(0, purePlayers.Count);
        IPlayer targetPlayer = purePlayers[rIdx];
        purePlayers.RemoveAt(rIdx);
        
        AssignHumanoidPowerScenarioB(targetPlayer, assignedType, nowMinute);
    }
    
    Game.ShowChatMessage("[Titan] Scenario B: Active humanoids set & missing powers distributed.", Color.Green);
}

private void AssignHumanoidPowerScenarioB(IPlayer player, TitanType power, long nowMinute)
{
    int pid = player.UniqueID;
    assignedTitanPowers[pid] = power;
    long expiry = nowMinute + 30L;
    playerPowerExpiry[player.Name] = expiry;
    SetStoredPlayerPower(player.Name, power);
    SetStoredPlayerExpiry(player.Name, expiry);
    Game.ShowChatMessage("[Titan] " + player.Name + " received " + GetTitanPowerName(power) + "!", Color.Cyan);
}

// Checks if any humanoid type is duplicated among present players
private bool HasDuplicateHumanoids(IPlayer[] allPlayers)
{
    List<IPlayer> eligible = new List<IPlayer>();
    foreach (IPlayer p in allPlayers)
        if (p != null && p.Name.ToLower() != TEMPORARY_PLAYER_NAME.ToLower()) eligible.Add(p);
    
    int atkCount = 0;
    int jawCount = 0;
    int armCount = 0;
    int crtCount = 0;
    
    foreach (IPlayer p in eligible)
    {
        int pid = p.UniqueID;
        if (!assignedTitanPowers.ContainsKey(pid)) continue;
        TitanType t = assignedTitanPowers[pid];
        if (t == TitanType.Attack) atkCount++;
        else if (t == TitanType.Jaw) jawCount++;
        else if (t == TitanType.Armored) armCount++;
        else if (t == TitanType.Cart) crtCount++;
    }
    
    return (atkCount > 1 || jawCount > 1 || armCount > 1 || crtCount > 1);
}

private void SaveAssignedPowersToStorage()
{
    foreach (var kvp in assignedTitanPowers)
    {
        int playerId = kvp.Key;
        string playerName = null;
        
        IPlayer player = Game.GetPlayer(playerId);
        if (player != null)
            playerName = player.Name;
        else if (playerIdToName.ContainsKey(playerId))
            playerName = playerIdToName[playerId];
        
        if (string.IsNullOrEmpty(playerName) || playerName.ToLower() == TEMPORARY_PLAYER_NAME.ToLower())
            continue;
        
        SetStoredPlayerPower(playerName, kvp.Value);
    }
}

private bool RestoreAssignedPowersFromStorage()
{
    IPlayer[] allPlayers = Game.GetPlayers();
    playerNameToId.Clear();
    playerIdToName.Clear();
    foreach (IPlayer player in allPlayers)
    {
        if (player != null)
        {
            playerNameToId[player.Name] = player.UniqueID;
            playerIdToName[player.UniqueID] = player.Name;
        }
    }
    
    assignedTitanPowers.Clear();
    int humanoidFound = 0;
    
    foreach (IPlayer player in allPlayers)
    {
        if (player == null || player.Name.ToLower() == TEMPORARY_PLAYER_NAME.ToLower()) continue;
        TitanType power;
        if (TryGetStoredPlayerPower(player.Name, out power))
        {
            assignedTitanPowers[player.UniqueID] = power;
            if (power != TitanType.Pure)
                humanoidFound++;
        }
        else
        {
            assignedTitanPowers[player.UniqueID] = TitanType.Pure;
        }
    }
    
    return (humanoidFound > 0);
}

// --- Expiry helpers ---

private void SaveExpiryToStorage()
{
    foreach (var kvp in playerPowerExpiry)
    {
        string playerName = kvp.Key;
        if (string.IsNullOrEmpty(playerName) || playerName.ToLower() == TEMPORARY_PLAYER_NAME.ToLower())
            continue;
        
        SetStoredPlayerExpiry(playerName, kvp.Value);
    }
}

private void LoadPlayerExpiryFromStorage()
{
    playerPowerExpiry.Clear();
    IPlayer[] allPlayers = Game.GetPlayers();
    foreach (IPlayer p in allPlayers)
    {
        if (p == null || p.Name.ToLower() == TEMPORARY_PLAYER_NAME.ToLower()) continue;
        long exp;
        if (TryGetStoredPlayerExpiry(p.Name, out exp))
        {
            playerPowerExpiry[p.Name] = exp;
        }
    }
}

// Check expiry for all humanoid-power players. Called in OnUpdate every 30s.
private void CheckPowerExpiry(float currentTime)
{
    if (currentTime - lastExpiryCheckTime < EXPIRY_CHECK_INTERVAL) return;
    lastExpiryCheckTime = currentTime;
    
    if (distributionMode == "A" || distributionMode == "C")
    {
        CheckScenarioAExpiry();
    }
    // Scenario B expiry is handled at match-start (RestoreAssignedPowersFromStorage path),
    // no mid-match inheritance needed.
}

private void CheckScenarioAExpiry()
{
    long nowDay = GetUnixDay();
    IPlayer[] allPlayers = Game.GetPlayers();
    
    // Build name→player map
    Dictionary<string, IPlayer> nameToPlayer = new Dictionary<string, IPlayer>();
    foreach (IPlayer p in allPlayers)
        if (p != null && !p.IsDead) nameToPlayer[p.Name] = p;
    
    // Find all expired humanoid powers
    List<string> expiredNames = new List<string>();
    Dictionary<string, TitanType> expiredPowers = new Dictionary<string, TitanType>();
    
    foreach (var kvp in playerPowerExpiry)
    {
        if (nowDay >= kvp.Value)
        {
            string playerName = kvp.Key;
            if (!nameToPlayer.ContainsKey(playerName)) continue;
            
            IPlayer expiredPlayer = nameToPlayer[playerName];
            int expiredId = expiredPlayer.UniqueID;
            if (!assignedTitanPowers.ContainsKey(expiredId)) continue;
            
            TitanType expiredPower = assignedTitanPowers[expiredId];
            if (expiredPower == TitanType.Pure) continue; // Already pure, skip
            
            expiredNames.Add(playerName);
            expiredPowers[playerName] = expiredPower;
        }
    }
    
    if (expiredNames.Count == 0) return; // No expired powers
    
    // Process all expired powers
    foreach (string expiredName in expiredNames)
    {
        IPlayer expiredPlayer = nameToPlayer[expiredName];
        int expiredId = expiredPlayer.UniqueID;
        TitanType expiredPower = expiredPowers[expiredName];
        string powerName = GetTitanPowerName(expiredPower);
        PlayerTeam expiredTeam = expiredPlayer.GetTeam();
        
        // Find potential inheritors: teammates who are NOT expired
        List<IPlayer> nonExpiredCandidates = new List<IPlayer>();
        
        foreach (IPlayer p in allPlayers)
        {
            if (p == null || p.IsDead || p.UniqueID == expiredId) continue;
            if (!assignedTitanPowers.ContainsKey(p.UniqueID)) continue;
            if (assignedTitanPowers[p.UniqueID] != TitanType.Pure) continue;
            // Same team (or both independent)
            if (p.GetTeam() != expiredTeam && expiredTeam != PlayerTeam.Independent) continue;
            // Must NOT be in expired list
            if (expiredNames.Contains(p.Name)) continue;
            
            nonExpiredCandidates.Add(p);
        }
        
        IPlayer inheritor = null;
        
        if (nonExpiredCandidates.Count > 0)
        {
            // Priority: give to non-expired teammates
            inheritor = nonExpiredCandidates[rnd.Next(0, nonExpiredCandidates.Count)];
        }
        else
        {
            // Fallback: give to expired teammates, but NOT the same player who had this power
            List<IPlayer> expiredCandidates = new List<IPlayer>();
            
            foreach (IPlayer p in allPlayers)
            {
                if (p == null || p.IsDead || p.UniqueID == expiredId) continue;
                if (!assignedTitanPowers.ContainsKey(p.UniqueID)) continue;
                // Same team (or both independent)
                if (p.GetTeam() != expiredTeam && expiredTeam != PlayerTeam.Independent) continue;
                // Must be in expired list (but not the current expired player)
                if (!expiredNames.Contains(p.Name)) continue;
                // Must not give them their own expired power back
                if (expiredPowers.ContainsKey(p.Name) && expiredPowers[p.Name] == expiredPower) continue;
                
                expiredCandidates.Add(p);
            }
            
            if (expiredCandidates.Count > 0)
                inheritor = expiredCandidates[rnd.Next(0, expiredCandidates.Count)];
        }
        
        // Transfer power
        assignedTitanPowers[expiredId] = TitanType.Pure;
        playerPowerExpiry.Remove(expiredName);
        RemoveStoredPlayerExpiry(expiredName);
        SetStoredPlayerPower(expiredName, TitanType.Pure);
        
        if (inheritor != null)
        {
            int inheritorId = inheritor.UniqueID;
            assignedTitanPowers[inheritorId] = expiredPower;
            playerPowerExpiry[inheritor.Name] = GetUnixDay() + 2; // Fresh 2-day expiry
            SetStoredPlayerPower(inheritor.Name, expiredPower);
            SetStoredPlayerExpiry(inheritor.Name, GetUnixDay() + 2);
            
            // Update labels
            CreateLabelForPlayer(expiredPlayer, expiredId, TitanType.Pure);
            CreateLabelForPlayer(inheritor, inheritorId, expiredPower);
            
            // Show popup
            int daysLeft = DaysUntilExpiry(playerPowerExpiry[inheritor.Name]);
            Game.ShowPopupMessage(expiredName + "'s " + powerName + " expired. The next chosen inheritor is " + inheritor.Name + "!", Color.Yellow);
            Game.ShowChatMessage(expiredName + "'s " + powerName + " expired. Inherited by " + inheritor.Name + "!", Color.Yellow);
        }
        else
        {
            // No inheritor available — power lost
            CreateLabelForPlayer(expiredPlayer, expiredId, TitanType.Pure);
            Game.ShowChatMessage(expiredName + "'s " + powerName + " expired with no inheritor available.", Color.Yellow);
        }
        
        // Save updated state
        SaveAssignedPowersToStorage();
        SaveExpiryToStorage();
    }
}
// Retired: replaced by DistributeScenarioA and DistributeScenarioB
private void DistributeWithOriginalAlgorithm(IPlayer[] allPlayers) { }


// Retired: replaced by DistributeScenarioA and DistributeScenarioB
private void DistributeWithHalfSplit(IPlayer[] allPlayers) { }


private void CreateTitanTypeLabels(IPlayer[] allPlayers)
{
    foreach (IPlayer player in allPlayers)
    {
        if (player == null) continue;
        
        int playerId = player.UniqueID;
        if (assignedTitanPowers.ContainsKey(playerId))
        {
            CreateLabelForPlayer(player, playerId, assignedTitanPowers[playerId]);
        }
    }
}

private void CreateLabelForPlayer(IPlayer player, int playerId, TitanType titanType)
{
    // Clean up existing label if any
    if (titanTypeLabels.ContainsKey(playerId))
    {
        IObjectText existingLabel = titanTypeLabels[playerId];
        if (existingLabel != null && !existingLabel.IsRemoved)
            existingLabel.Remove();
        titanTypeLabels.Remove(playerId);
    }
    
    if (titanType == TitanType.Pure) return;
    
    string labelText = "";
    Color labelColor = Color.White;
    
    if (titanType == TitanType.Attack)
    {
        labelText = "[ATK";
        labelColor = new Color(255, 100, 100);
    }
    else if (titanType == TitanType.Jaw)
    {
        labelText = "[JAW";
        labelColor = new Color(100, 255, 100);
    }
    else if (titanType == TitanType.Armored)
    {
        labelText = "[ARM";
        labelColor = new Color(255, 255, 0);
    }
    else if (titanType == TitanType.Cart)
    {
        labelText = "[CRT";
        labelColor = new Color(100, 200, 255);
    }
    else if (titanType == TitanType.Beast)
    {
        labelText = "[BST";
        labelColor = new Color(160, 120, 80); // Brown/tan color
    }
    else return;
    
    // Append expiry info for Scenario A and C
    if ((distributionMode == "A" || distributionMode == "C") && playerPowerExpiry.ContainsKey(player.Name))
    {
        int daysLeft = DaysUntilExpiry(playerPowerExpiry[player.Name]);
        labelText += ":" + daysLeft.ToString();
    }
    
    labelText += "]";
    
    Vector2 playerPos = player.GetWorldPosition();
    IObjectText label = (IObjectText)Game.CreateObject("Text",
        new Vector2(playerPos.X, playerPos.Y + 20f));
    
    label.SetText(labelText);
    label.SetTextAlignment(TextAlignment.Middle);
    label.SetTextScale(0.4f);
    label.SetTextColor(labelColor);
    
    titanTypeLabels[playerId] = label;
}

private void UpdateTitanTypeLabels()
{
    // Update label positions to follow players
    foreach (var kvp in titanTypeLabels)
    {
        int playerId = kvp.Key;
        IObjectText label = kvp.Value;
        
        if (label != null && !label.IsRemoved)
        {
            IPlayer player = Game.GetPlayer(playerId);
            if (player != null && !player.IsRemoved && !player.IsDead)
            {
                Vector2 playerPos = player.GetWorldPosition();
                label.SetWorldPosition(new Vector2(playerPos.X, playerPos.Y + 20f));
            }
            else
            {
                // Player removed or died, remove label
                label.Remove();
            }
        }
    }
}

private void TransformToTitan(IPlayer player)
{
    int playerId = player.UniqueID;
    
    // Don't transform if already a titan
    if (titanPlayers.ContainsKey(playerId))
    {
        return;
    }
    
    // Get the assigned titan type for this player
    TitanType titanType = TitanType.Pure; // Default to Pure if not assigned
    if (assignedTitanPowers.ContainsKey(playerId))
    {
        titanType = assignedTitanPowers[playerId];
    }
    
    Vector2 playerPos = player.GetWorldPosition();
    
    // 1. Explosion effect + sound at player position
    Game.PlayEffect(EffectName.Explosion, playerPos);
    Game.PlayEffect(EffectName.CameraShaker, playerPos);
    Game.PlaySound("Explosion", playerPos);
    Game.PlaySound("Explosion", playerPos);
    Game.PlaySound("Explosion", playerPos);
    
    // Make nearby non-titan players fall
    MakeNearbyPlayersFall(playerPos, TRANSFORM_EXPLOSION_RADIUS, playerId);
    
    // 2. Remove strength boost powerup
    player.RemoveWeaponItemType(WeaponItemType.Powerup);
    
    // Restore any fearful AI state before snapshotting original bot behavior
    HumanBotFearEnd(player, playerId, Game.TotalElapsedRealTime, false);
    
    // Store original profile, modifiers, team, and bot behaviors (if bot)
    originalProfiles[playerId] = player.GetProfile();
    originalModifiers[playerId] = player.GetModifiers();
    originalTeams[playerId] = player.GetTeam();
    
    if (player.IsBot)
    {
        originalBotBehaviors[playerId] = player.GetBotBehavior();
        originalBotBehaviorSets[playerId] = player.GetBotBehaviorSet();
    }
    
    // 3. Transform based on titan type
    if (titanType == TitanType.Pure)
    {
        TransformToPureTitan(player, playerId);
    }
    else if (titanType == TitanType.Attack)
    {
        TransformToAttackTitan(player, playerId);
    }
    else if (titanType == TitanType.Jaw)
    {
        TransformToJawTitan(player, playerId);
    }
    else if (titanType == TitanType.Cart)
    {
        TransformToCartTitan(player, playerId);
    }
    else if (titanType == TitanType.Beast)
    {
        TransformToBeastTitan(player, playerId);
    }
    else
    {
        TransformToArmoredTitan(player, playerId);
    }
    
    // Mark as titan
    titanPlayers[playerId] = titanType;
    
    // Update shared storage to notify odm.cs script
    UpdateTitanPlayersStorage();
    
    // Snapshot titan state for Nurse Bot revival
    NurseSnapshotTitan(player, playerId);
    
    // Show transformation message
    string titanTypeName = "";
    if (titanType == TitanType.Pure)
    {
        titanTypeName = "PURE TITAN";
    }
    else if (titanType == TitanType.Attack)
    {
        titanTypeName = "ATTACK TITAN";
    }
    else if (titanType == TitanType.Jaw)
    {
        titanTypeName = "JAW TITAN";
    }
    else if (titanType == TitanType.Cart)
    {
        titanTypeName = "CART TITAN";
    }
    else if (titanType == TitanType.Beast)
    {
        titanTypeName = "BEAST TITAN";
    }
    else
    {
        titanTypeName = "ARMORED TITAN";
    }
    Game.ShowChatMessage(player.Name + " has transformed into a " + titanTypeName + "!", Color.Red);
}

private void TransformToPureTitan(IPlayer player, int playerId)
{
    // Clear all items FIRST before profile change
    player.RemoveWeaponItemType(WeaponItemType.Rifle);
    player.RemoveWeaponItemType(WeaponItemType.Handgun);
    player.RemoveWeaponItemType(WeaponItemType.Melee);
    player.RemoveWeaponItemType(WeaponItemType.Thrown);
    player.RemoveWeaponItemType(WeaponItemType.Powerup);
    
    // Set Pure Titan profile while keeping player trademarks
    IProfile currentProfile = player.GetProfile();
    IProfile titanProfile = new IProfile()
    {
        Gender = currentProfile.Gender,
        Skin = new IProfileClothingItem(
            currentProfile.Gender == Gender.Female ? "Normal_fem" : "Normal",
            currentProfile.Skin.Color1,
            "ClothingLightPink"
        ),
        Head = currentProfile.Head,
        Accesory = currentProfile.Accesory,
    };
    player.SetProfile(titanProfile);
    
    // Pure Titans switch to Team 4 (previous team is restored on extract/detach)
    player.SetTeam(PlayerTeam.Team4);
    
    // Remove strength boost after transformation
    player.SetStrengthBoostTime(0);
    
    // Get modifiers
    PlayerModifiers mods = player.GetModifiers();
    
    // Apply Pure Titan stats
    int newMaxHealth = (int)(mods.MaxHealth * (1f + PURE_TITAN_HP_BONUS));
    int healthIncrease = newMaxHealth - mods.MaxHealth;
    mods.MaxHealth = newMaxHealth;
    mods.CurrentHealth = mods.CurrentHealth + healthIncrease;
    
    mods.MeleeDamageDealtModifier *= (1f + PURE_TITAN_MELEE_DAMAGE_BONUS);
    mods.MeleeForceModifier *= (1f + PURE_TITAN_MELEE_FORCE_BONUS);
    mods.RunSpeedModifier *= (1f - PURE_TITAN_SPEED_PENALTY);
    mods.SprintSpeedModifier *= (1f - PURE_TITAN_SPEED_PENALTY);
    mods.EnergyConsumptionModifier = 0f; // Infinite energy (no energy consumption)
    mods.ItemDropMode = 1;
    
    player.SetModifiers(mods);
    
    // Set bot behavior to BotD
    player.SetBotBehavior(new BotBehavior(true, PredefinedAIType.BotD));
    
    // Configure bot behavior
    BotBehaviorSet bS = player.GetBotBehaviorSet();
    bS.SearchItems = 0;
    
    // Configure bot melee actions:
    BotMeleeActions meleeActions = new BotMeleeActions();
    meleeActions.Attack = 0;
    meleeActions.Grab = 100;
    meleeActions.Wait = 0;
    bS.SetMeleeActionsAll(meleeActions);
    
    player.SetBotBehaviorSet(bS);
    
    // Apply size-based scaling
    ApplySizeScaling(player, playerId, mods);
}

private void TransformToAttackTitan(IPlayer player, int playerId)
{
    // Calculate team HP differ before applying scaling
    float differ = CalculateTeamHPDiffer(player, playerId);
    
    // Clear all items FIRST before profile change
    player.RemoveWeaponItemType(WeaponItemType.Rifle);
    player.RemoveWeaponItemType(WeaponItemType.Handgun);
    player.RemoveWeaponItemType(WeaponItemType.Melee);
    player.RemoveWeaponItemType(WeaponItemType.Thrown);
    player.RemoveWeaponItemType(WeaponItemType.Powerup);
    
    // Set Attack Titan profile
    IProfile titanProfile = new IProfile()
    {
        Gender = Gender.Female,
        Skin = new IProfileClothingItem("Normal_fem", "Skin2", "ClothingLightOrange"),
        Head = new IProfileClothingItem("AviatorHat2_fem", "ClothingDarkGray", "ClothingLightGreen"),
        Accesory = new IProfileClothingItem("Glasses", "ClothingGreen", "ClothingGreen"),
    };
    player.SetProfile(titanProfile);
    
    // Remove strength boost after transformation
    player.SetStrengthBoostTime(0);
    
    // Get modifiers
    PlayerModifiers mods = player.GetModifiers();
    
    // Apply Attack Titan stats
    int newMaxHealth = (int)(mods.MaxHealth * (1f + ATTACK_TITAN_HP_BONUS));
    int healthIncrease = newMaxHealth - mods.MaxHealth;
    mods.MaxHealth = newMaxHealth;
    mods.CurrentHealth = mods.CurrentHealth + healthIncrease;
    
    mods.MeleeDamageDealtModifier *= (1f + ATTACK_TITAN_MELEE_DAMAGE_BONUS);
    mods.MeleeForceModifier *= (1f + ATTACK_TITAN_MELEE_FORCE_BONUS);
    mods.RunSpeedModifier *= (1f - ATTACK_TITAN_SPEED_PENALTY);
    mods.SprintSpeedModifier *= (1f - ATTACK_TITAN_SPEED_PENALTY);
    
    // Attack Titan has increased energy
    mods.MaxEnergy = (int)(mods.MaxEnergy * (1f + ATTACK_TITAN_ENERGY_BONUS));
    mods.CurrentEnergy = (int)(mods.CurrentEnergy * (1f + ATTACK_TITAN_ENERGY_BONUS));
    
    mods.ItemDropMode = 1;
    
    player.SetModifiers(mods);
    
    // Set bot behavior to BotA (better AI for Attack Titan)
    player.SetBotBehavior(new BotBehavior(true, PredefinedAIType.BotA));
    
    // Configure bot behavior
    BotBehaviorSet bS = player.GetBotBehaviorSet();
    bS.SearchItems = 0;
    player.SetBotBehaviorSet(bS);
    
    // Initialize Attack Titan hardening mode to Neutral
    attackTitanHardeningMode[playerId] = HardeningMode.Neutral;
    
    // Initialize Attack Titan punch count
    attackTitanPunchCount[playerId] = 0;
    
    // Apply height-based scaling (different from Pure Titan's random size)
    ApplyAttackTitanHeightScaling(player, playerId, mods, differ);
}

private void TransformToJawTitan(IPlayer player, int playerId)
{
    // Clear all items FIRST before profile change
    player.RemoveWeaponItemType(WeaponItemType.Rifle);
    player.RemoveWeaponItemType(WeaponItemType.Handgun);
    player.RemoveWeaponItemType(WeaponItemType.Melee);
    player.RemoveWeaponItemType(WeaponItemType.Thrown);
    player.RemoveWeaponItemType(WeaponItemType.Powerup);
    
    // Set Jaw Titan profile
    IProfile titanProfile = new IProfile()
    {
        Gender = Gender.Female,
        Skin = new IProfileClothingItem("Zombie_fem", ""),
        Head = new IProfileClothingItem("Hood", "ClothingDarkGray"),
        Hands = new IProfileClothingItem("FingerlessGloves", "ClothingLightGray"),
        Feet = new IProfileClothingItem("Shoes", "ClothingLightGray"),
        Accesory = new IProfileClothingItem("GoalieMask", ""),
    };
    player.SetProfile(titanProfile);
    
    // Remove strength boost after transformation
    player.SetStrengthBoostTime(0);
    
    // Get modifiers
    PlayerModifiers mods = player.GetModifiers();
    
    // Apply Jaw Titan stats
    int newMaxHealth = (int)(mods.MaxHealth * (1f + JAW_TITAN_HP_BONUS));
    int healthIncrease = newMaxHealth - mods.MaxHealth;
    mods.MaxHealth = newMaxHealth;
    mods.CurrentHealth = mods.CurrentHealth + healthIncrease;
    
    mods.MeleeDamageDealtModifier *= (1f + JAW_TITAN_MELEE_DAMAGE_BONUS);
    mods.MeleeForceModifier *= (1f + JAW_TITAN_MELEE_FORCE_BONUS);
    mods.RunSpeedModifier *= (1f - JAW_TITAN_SPEED_PENALTY);
    mods.SprintSpeedModifier *= (1f - JAW_TITAN_SPEED_PENALTY);
    
    // Jaw Titan has increased energy
    mods.MaxEnergy = (int)(mods.MaxEnergy * (1f + JAW_TITAN_ENERGY_BONUS));
    mods.CurrentEnergy = (int)(mods.CurrentEnergy * (1f + JAW_TITAN_ENERGY_BONUS));
    
    // Set fixed size
    mods.SizeModifier = JAW_TITAN_SIZE;
    
    // Set melee stun immunity
    mods.MeleeStunImmunity = 1;
    
    mods.ItemDropMode = 1;
    
    // Set health to full
    mods.CurrentHealth = mods.MaxHealth;
    
    player.SetModifiers(mods);
    
    // Set bot behavior to BotD
    player.SetBotBehavior(new BotBehavior(true, PredefinedAIType.BotD));
    
    // Configure bot behavior
    BotBehaviorSet bS = player.GetBotBehaviorSet();
    bS.SearchItems = 0;
    
    // Configure bot melee actions for Jaw Titan: Jump 60, Grab 30, with dive behavior
    BotMeleeActions meleeActions = new BotMeleeActions();
    meleeActions.Jump = 50;
    meleeActions.Grab = 30;
    meleeActions.Attack = 20;
    bS.SetMeleeActionsAll(meleeActions);
    
    // Set dive and sprint levels for offensive behavior
    bS.OffensiveDiveLevel = 1f; // 100% dive tendency
    bS.OffensiveSprintLevel = 0.7f; // 70% sprint tendency
    
    player.SetBotBehaviorSet(bS);
    
    // Initialize Jaw Titan punch count
    jawTitanPunchCount[playerId] = 0;
    
    // Store titan size
    titanSizes[playerId] = JAW_TITAN_SIZE;
}

private void TransformToArmoredTitan(IPlayer player, int playerId)
{
    // Clear all items FIRST before profile change
    player.RemoveWeaponItemType(WeaponItemType.Rifle);
    player.RemoveWeaponItemType(WeaponItemType.Handgun);
    player.RemoveWeaponItemType(WeaponItemType.Melee);
    player.RemoveWeaponItemType(WeaponItemType.Thrown);
    player.RemoveWeaponItemType(WeaponItemType.Powerup);
    
    // Set Armored Titan profile (armor ON by default)
    IProfile titanProfile = new IProfile()
    {
        Gender = Gender.Male,
        Skin = new IProfileClothingItem("Normal", "Skin5", "ClothingLightGray"),
        Head = new IProfileClothingItem("Buzzcut", "ClothingLightGray"),
        ChestUnder = new IProfileClothingItem("BodyArmor", "ClothingLightGray"),
        Hands = new IProfileClothingItem("Gloves", "ClothingLightGray"),
        Legs = new IProfileClothingItem("Pants", "ClothingLightGray"),
        Feet = new IProfileClothingItem("Boots", "ClothingLightGray"),
        Accesory = new IProfileClothingItem("ClownMakeup", "ClothingLightGray"),
    };
    player.SetProfile(titanProfile);
    
    // Remove strength boost after transformation
    player.SetStrengthBoostTime(0);
    
    // Get modifiers
    PlayerModifiers mods = player.GetModifiers();
    
    // Apply Armored Titan stats
    int newMaxHealth = (int)(mods.MaxHealth * (1f + ARMORED_TITAN_HP_BONUS));
    int healthIncrease = newMaxHealth - mods.MaxHealth;
    mods.MaxHealth = newMaxHealth;
    mods.CurrentHealth = mods.CurrentHealth + healthIncrease;
    
    mods.MeleeDamageDealtModifier *= (1f + ARMORED_TITAN_MELEE_DAMAGE_BONUS);
    mods.MeleeForceModifier *= (1f + ARMORED_TITAN_MELEE_FORCE_BONUS);
    mods.RunSpeedModifier *= (1f - ARMORED_TITAN_SPEED_PENALTY);
    mods.SprintSpeedModifier *= (1f - ARMORED_TITAN_SPEED_PENALTY);
    
    // Armored Titan has increased energy
    mods.MaxEnergy = (int)(mods.MaxEnergy * (1f + ARMORED_TITAN_ENERGY_BONUS));
    mods.CurrentEnergy = (int)(mods.CurrentEnergy * (1f + ARMORED_TITAN_ENERGY_BONUS));
    
    // Set fixed size
    mods.SizeModifier = ARMORED_TITAN_SIZE;
    
    // Set melee stun immunity
    mods.MeleeStunImmunity = 1;
    
    mods.ItemDropMode = 1;
    
    // Set health to full
    mods.CurrentHealth = mods.MaxHealth;
    
    player.SetModifiers(mods);
    
    // Set bot behavior to BotA (tactical AI)
    player.SetBotBehavior(new BotBehavior(true, PredefinedAIType.BotA));
    
    // Configure bot behavior
    BotBehaviorSet bS = player.GetBotBehaviorSet();
    bS.SearchItems = 0;
    
    // Configure bot melee actions for Armored Titan
    BotMeleeActions meleeActions = new BotMeleeActions();
    meleeActions.Attack = 13;
    meleeActions.AttackCombo = 36;
    meleeActions.Block = 21;
    meleeActions.Grab = 22;
    meleeActions.Wait = 8;
    bS.SetMeleeActionsAll(meleeActions);
    
    player.SetBotBehaviorSet(bS);
    
    // Initialize Armored Titan armor state to ON (via ApplyArmoredTitanArmor to ensure modifiers are applied)
    ApplyArmoredTitanArmor(player, playerId, true);
    
    // Initialize rush hit tracking
    armoredTitanRushHitTimes[playerId] = new Dictionary<int, float>();
    
    // Store titan size
    titanSizes[playerId] = ARMORED_TITAN_SIZE;
}

private void ApplySizeScaling(IPlayer player, int playerId, PlayerModifiers mods)
{
    // Generate random size for Pure Titan
    float titanSize = TITAN_MIN_SIZE + (float)(rnd.NextDouble() * (TITAN_MAX_SIZE - TITAN_MIN_SIZE));
    
    // Calculate stat multiplier based on size (ratio-based: bigger titans get proportionally more stats)
    float statMultiplier = titanSize / TITAN_MIN_SIZE;
    
    // Calculate speed penalty based on size (ratio-based)
    float speedMultiplier = TITAN_MIN_SIZE / titanSize;
    
    // Apply size
    mods.SizeModifier = titanSize;
    
    // Apply size-based stat bonuses
    mods.MaxHealth = (int)(mods.MaxHealth * statMultiplier);
    mods.MeleeDamageDealtModifier *= statMultiplier;
    mods.MeleeForceModifier *= statMultiplier;
    mods.MeleeStunImmunity = 1;
    
    // Apply size-based speed penalty
    mods.RunSpeedModifier *= speedMultiplier;
    mods.SprintSpeedModifier *= speedMultiplier;
    
    // Set health to full
    mods.CurrentHealth = mods.MaxHealth;
    
    player.SetModifiers(mods);
    
    // Store titan size
    titanSizes[playerId] = titanSize;
}

private float CalculateTeamHPDiffer(IPlayer player, int playerId)
{
    // Calculate team health totals
    PlayerTeam ownTeam = player.GetTeam();
    float ownTeamTotalHP = 0f;
    float opponentTeamTotalHP = 0f;
    
    IPlayer[] allPlayers = Game.GetPlayers();
    foreach (IPlayer p in allPlayers)
    {
        if (p == null || p.IsDead) continue;
        
        PlayerTeam pTeam = p.GetTeam();
        PlayerModifiers pMods = p.GetModifiers();
        float pHP = pMods.CurrentHealth;
        
        // Add 100 bonus HP if player has a titan power
        if (assignedTitanPowers.ContainsKey(p.UniqueID))
        {
            pHP += 100f;
        }
        
        if (ownTeam == PlayerTeam.Independent)
        {
            // If own team is Independent/None, self is own team, everyone else is opponent
            if (p.UniqueID == playerId)
            {
                ownTeamTotalHP += pHP;
            }
            else
            {
                opponentTeamTotalHP += pHP;
            }
        }
        else
        {
            // Normal team logic
            if (pTeam == ownTeam)
            {
                ownTeamTotalHP += pHP;
            }
            else if (pTeam != PlayerTeam.Independent)
            {
                opponentTeamTotalHP += pHP;
            }
        }
    }
    
    // Calculate and return differ
    return opponentTeamTotalHP / (ownTeamTotalHP > 0f ? ownTeamTotalHP : 1f);
}

private void ApplyAttackTitanHeightScaling(IPlayer player, int playerId, PlayerModifiers mods, float differ)
{
    // Calculate size based on differ: linear interpolation from 1f->3f to 0.860f->1.300f
    float sizeMod;
    bool giveStrengthBoost = false;
    
    if (differ <= 1f)
    {
        sizeMod = 0.860f;
    }
    else if (differ <= 3f)
    {
        // Linear interpolation from differ 1f to 3f -> size 0.860f to 1.300f
        float t = (differ - 1f) / (3f - 1f);
        sizeMod = 0.860f + (1.300f - 0.860f) * t;
    }
    else if (differ < 3.5f)
    {
        // Between 3f and 3.5f: stay at 1.300f
        sizeMod = 1.300f;
    }
    else
    {
        // 3.5 or more: 1.300f + strength boost
        sizeMod = 1.300f;
        giveStrengthBoost = true;
    }
    
    // Apply size
    mods.SizeModifier = sizeMod;

    // Apply ratio-based size scaling (same as Pure Titan)
    float statMultiplier = sizeMod / TITAN_MIN_SIZE;
    float speedMultiplier = TITAN_MIN_SIZE / sizeMod;
    
    mods.MaxHealth = (int)(mods.MaxHealth * statMultiplier);
    mods.MeleeDamageDealtModifier *= statMultiplier;
    mods.MeleeForceModifier *= statMultiplier;
    mods.MeleeStunImmunity = 1;
    
    mods.RunSpeedModifier *= speedMultiplier;
    mods.SprintSpeedModifier *= speedMultiplier;
    
    // Set health to full
    mods.CurrentHealth = mods.MaxHealth;
    
    player.SetModifiers(mods);

    // Give infinite strength boost if differ >= 3.5
    if (giveStrengthBoost)
    {
        player.SetStrengthBoostTime(999999f);
    }
    
    // Store titan size
    titanSizes[playerId] = sizeMod;
}

public void OnPlayerKeyInput(IPlayer player, VirtualKeyInfo[] keyInfos)
{
    if (player == null || player.IsDead) return;
    
    int playerId = player.UniqueID;
    
    // Detach: human players (non-bot) can detach by holding Walk key for 800ms (non-Pure titans only)
    if (!player.IsBot && titanPlayers.ContainsKey(playerId) && titanPlayers[playerId] != TitanType.Pure)
    {
        foreach (VirtualKeyInfo keyInfo in keyInfos)
        {
            if (keyInfo.Key == VirtualKey.WALKING)
            {
                if (keyInfo.Event == VirtualKeyEvent.Pressed)
                {
                    if (!walkKeyPressStartTime.ContainsKey(playerId))
                    {
                        walkKeyPressStartTime[playerId] = Game.TotalElapsedRealTime;
                    }
                }
                else if (keyInfo.Event == VirtualKeyEvent.Released)
                {
                    walkKeyPressStartTime.Remove(playerId);
                }
            }
        }
    }
    
    // Check if player is an Attack Titan
    if (titanPlayers.ContainsKey(playerId) && titanPlayers[playerId] == TitanType.Attack)
    {
        // Only allow human players to use abilities
        if (player.IsBot) return;
        
        foreach (VirtualKeyInfo keyInfo in keyInfos)
        {
            // DRAW_SPECIAL key: Slowmo ability
            if (keyInfo.Event == VirtualKeyEvent.Pressed && keyInfo.Key == VirtualKey.DRAW_SPECIAL)
            {
                ActivateAttackTitanSlowmo(player, playerId);
            }
            
            // SHEATHE key: Toggle hardening mode
            if (keyInfo.Event == VirtualKeyEvent.Pressed && keyInfo.Key == VirtualKey.SHEATHE)
            {
                ToggleAttackTitanHardening(player, playerId);
            }
        }
        return;
    }
    
    // Check if player is an Armored Titan
    if (titanPlayers.ContainsKey(playerId) && titanPlayers[playerId] == TitanType.Armored)
    {
        // Only allow human players to use abilities
        if (player.IsBot) return;
        
        foreach (VirtualKeyInfo keyInfo in keyInfos)
        {
            // SHEATHE key: Toggle armor
            if (keyInfo.Event == VirtualKeyEvent.Pressed && keyInfo.Key == VirtualKey.SHEATHE)
            {
                ToggleArmoredTitanArmor(player, playerId);
            }
        }
        return;
    }
    
    // Check if player is a Cart Titan
    if (titanPlayers.ContainsKey(playerId) && titanPlayers[playerId] == TitanType.Cart)
    {
        // Only allow human players to use abilities
        if (player.IsBot) return;
        
        foreach (VirtualKeyInfo keyInfo in keyInfos)
        {
            // SHEATHE key: Toggle form (Rescue <-> Offensive)
            if (keyInfo.Event == VirtualKeyEvent.Pressed && keyInfo.Key == VirtualKey.SHEATHE)
            {
                ToggleCartTitanForm(player, playerId);
            }
            
            // DRAW_SPECIAL: Pick up or release ally (Rescue form)
            if (keyInfo.Event == VirtualKeyEvent.Pressed && keyInfo.Key == VirtualKey.DRAW_SPECIAL)
            {
                CartTitanPickupOrReleaseAlly(player, playerId);
            }
            
            // DRAW_RIFLE: Switch to sniper (Offensive form)
            if (keyInfo.Event == VirtualKeyEvent.Pressed && keyInfo.Key == VirtualKey.DRAW_RIFLE)
            {
                CartTitanSwitchGun(playerId, true);
            }
            
            // DRAW_HANDGUN: Switch to M60 (Offensive form)
            if (keyInfo.Event == VirtualKeyEvent.Pressed && keyInfo.Key == VirtualKey.DRAW_HANDGUN)
            {
                CartTitanSwitchGun(playerId, false);
            }
            
            // BLOCK: Enter/exit aim-adjust mode (Offensive form)
            if (keyInfo.Key == VirtualKey.BLOCK)
            {
                bool blockHeld = (keyInfo.Event == VirtualKeyEvent.Pressed);
                CartTitanSetBlockMode(player, playerId, blockHeld);
            }
        }
        return;
    }
    
    // Check if player is a Beast Titan
    if (titanPlayers.ContainsKey(playerId) && titanPlayers[playerId] == TitanType.Beast)
    {
        // Only allow human players to use abilities
        if (player.IsBot) return;
        
        foreach (VirtualKeyInfo keyInfo in keyInfos)
        {
            // SHEATHE key: Toggle rock mode (Large <-> Small)
            if (keyInfo.Event == VirtualKeyEvent.Pressed && keyInfo.Key == VirtualKey.SHEATHE)
            {
                ToggleBeastTitanRockMode(player, playerId);
            }
            
            // DRAW_SPECIAL key: Convert current shurikens to fire mode (40% of current count)
            if (keyInfo.Event == VirtualKeyEvent.Pressed && keyInfo.Key == VirtualKey.DRAW_SPECIAL)
            {
                BeastTitanActivateFireVolley(player, playerId);
            }
        }
        return;
    }
}

private void ToggleBeastTitanRockMode(IPlayer player, int playerId)
{
    BeastRockMode currentMode = beastTitanRockMode.ContainsKey(playerId) ? beastTitanRockMode[playerId] : BeastRockMode.Large;
    BeastRockMode newMode = (currentMode == BeastRockMode.Large) ? BeastRockMode.Small : BeastRockMode.Large;
    beastTitanRockMode[playerId] = newMode;
    
    string modeName = (newMode == BeastRockMode.Large) ? "SINGLE LARGE ROCK" : "MULTIPLE SMALL ROCKS";
    Game.PlayEffect(EffectName.CustomFloatText, player.GetWorldPosition(), modeName);
    Game.PlaySound("StrengthBoostStart", player.GetWorldPosition());
}

private void BeastTitanActivateFireVolley(IPlayer player, int playerId)
{
    // Do not activate on the first 1s of transformation (prevents consuming DRAW_SPECIAL from the transform action)
    float tTime;
    if (beastTitanTransformTime.TryGetValue(playerId, out tTime) && Game.TotalElapsedRealTime - tTime < 1000f)
    {
        return;
    }
    
    ThrownWeaponItem thrown = player.CurrentThrownItem;
    int inHand = (thrown.WeaponItem == WeaponItem.SHURIKEN) ? thrown.CurrentAmmo : 0;
    int reserved = beastTitanReservedShurikens.ContainsKey(playerId) ? beastTitanReservedShurikens[playerId] : 0;
    int currentCount = inHand > 0 ? inHand : reserved;
    
    int fireCount = (int)Math.Floor((double)currentCount * 0.4);
    if (fireCount <= 0)
    {
        Game.PlayEffect(EffectName.CustomFloatText, player.GetWorldPosition(), "Not Enough Rocks");
        Game.PlaySound("OutOfAmmoHeavy", player.GetWorldPosition());
        return;
    }
    
    // Set current shuriken to floor(currentshurikenCount * 0.4), and all of them will be of fire
    if (inHand > 0)
    {
        player.SetCurrentThrownItemAmmo(fireCount);
    }
    else
    {
        beastTitanReservedShurikens[playerId] = fireCount;
    }
    
    beastTitanFireThrows[playerId] = fireCount;
    
    Game.PlayEffect(EffectName.CustomFloatText, player.GetWorldPosition(), "FIRE x" + fireCount);
    Game.PlaySound("StrengthBoostStart", player.GetWorldPosition());
}

private void BeastTitanManageShurikenGate(IPlayer player, int playerId)
{
    PlayerModifiers mods = player.GetModifiers();
    float throwCostAbs = mods.MaxEnergy * BEAST_THROW_ENERGY_COST;
    bool canAfford = mods.CurrentEnergy >= throwCostAbs;
    
    ThrownWeaponItem thrown = player.CurrentThrownItem;
    bool hasShurikens = thrown.WeaponItem == WeaponItem.SHURIKEN && thrown.CurrentAmmo > 0;
    int reserved = beastTitanReservedShurikens.ContainsKey(playerId) ? beastTitanReservedShurikens[playerId] : 0;
    
    if (canAfford)
    {
        // Restore reserved shurikens if any
        if (reserved > 0)
        {
            beastTitanReservedShurikens[playerId] = 0;
            AddShurikens(player, reserved);
            if (!player.IsBot)
            {
                QuickCommand(player, new PlayerCommand(PlayerCommandType.DrawThrowable));
            }
        }
    }
    else
    {
        // Not enough energy: confiscate all shurikens to reserve
        if (hasShurikens)
        {
            int ammo = thrown.CurrentAmmo;
            beastTitanReservedShurikens[playerId] = reserved + ammo;
            player.RemoveWeaponItemType(WeaponItemType.Thrown);
        }
    }
}

private void BeastTitanUpdateSpeed(IPlayer player, int playerId)
{
    // Get total shuriken count (visible + reserved)
    ThrownWeaponItem thrown = player.CurrentThrownItem;
    int visibleShurikens = (thrown.WeaponItem == WeaponItem.SHURIKEN) ? thrown.CurrentAmmo : 0;
    int reservedShurikens = beastTitanReservedShurikens.ContainsKey(playerId) ? beastTitanReservedShurikens[playerId] : 0;
    int totalShurikens = visibleShurikens + reservedShurikens;
    
    // Calculate speed penalty: 20% per shuriken
    float speedPenalty = totalShurikens * 0.09f; // 9% per shuriken
    float speedMultiplier = Math.Max(0.1f, 1f - speedPenalty); // Min 10% speed
    
    // Apply speed modifier (preserve base Beast Titan speed bonus)
    PlayerModifiers mods = player.GetModifiers();
    float baseSpeedModifier = 1f + BEAST_TITAN_SPEED_BONUS;
    mods.RunSpeedModifier = baseSpeedModifier * speedMultiplier;
    mods.SprintSpeedModifier = baseSpeedModifier * speedMultiplier;
    player.SetModifiers(mods);
}

private void BeastTitanAddShurikenOrReserve(IPlayer player, int playerId, int amount)
{
    PlayerModifiers gateMods = player.GetModifiers();
    float throwCostAbs = gateMods.MaxEnergy * BEAST_THROW_ENERGY_COST;
    bool canAfford = gateMods.CurrentEnergy >= throwCostAbs;
    
    if (canAfford)
    {
        AddShurikens(player, amount);
    }
    else
    {
        int reserved = beastTitanReservedShurikens.ContainsKey(playerId) ? beastTitanReservedShurikens[playerId] : 0;
        beastTitanReservedShurikens[playerId] = reserved + amount;
    }
}

private void ActivateAttackTitanSlowmo(IPlayer player, int playerId)
{
    float currentTime = Game.TotalElapsedRealTime;
    
    // Check if slowmo is already active
    if (attackTitanSlowmoEndTime.ContainsKey(playerId) && attackTitanSlowmoEndTime[playerId] > currentTime)
    {
        // Slowmo already active, ignore
        return;
    }
    
    PlayerModifiers mods = player.GetModifiers();
    
    // Check if player has enough energy (20% of max)
    float energyCost = mods.MaxEnergy * SLOWMO_ENERGY_COST;
    if (mods.CurrentEnergy < energyCost)
    {
        Game.PlaySound("OutOfAmmoHeavy", player.GetWorldPosition());
        return;
    }
    
    // Deduct energy cost
    mods.CurrentEnergy -= (int)energyCost;
    player.SetModifiers(mods);
    
    // Give SLOWMO_5 powerup
    player.GiveWeaponItem(WeaponItem.SLOWMO_5);
    
    // Force player to draw powerup
    QuickCommand(player, new PlayerCommand(PlayerCommandType.DrawPowerup));
    
    // Schedule slowmo end after 2 seconds
    attackTitanSlowmoEndTime[playerId] = currentTime + SLOWMO_ACTIVATION_DELAY;
}

private void ToggleAttackTitanHardening(IPlayer player, int playerId)
{
    // Get current hardening mode
    HardeningMode currentMode = HardeningMode.Neutral;
    if (attackTitanHardeningMode.ContainsKey(playerId))
    {
        currentMode = attackTitanHardeningMode[playerId];
    }
    
    // Toggle between modes: Neutral -> Offensive -> Defensive -> Neutral
    HardeningMode newMode;
    if (currentMode == HardeningMode.Neutral)
    {
        newMode = HardeningMode.Offensive;
    }
    else if (currentMode == HardeningMode.Offensive)
    {
        newMode = HardeningMode.Defensive;
    }
    else
    {
        newMode = HardeningMode.Neutral;
    }
    
    // Apply hardening mode
    ApplyAttackTitanHardening(player, playerId, newMode);
}

private void ApplyAttackTitanHardening(IPlayer player, int playerId, HardeningMode newMode)
{
    HardeningMode oldMode = HardeningMode.Neutral;
    if (attackTitanHardeningMode.ContainsKey(playerId))
    {
        oldMode = attackTitanHardeningMode[playerId];
    }
    
    // Get modifiers
    PlayerModifiers mods = player.GetModifiers();
    
    // Remove old mode effects
    if (oldMode == HardeningMode.Offensive)
    {
        // Remove offensive bonus
        mods.MeleeDamageDealtModifier /= (1f + HARDENING_OFFENSIVE_DAMAGE_BONUS);
    }
    else if (oldMode == HardeningMode.Defensive)
    {
        // Remove defensive effects
        mods.RunSpeedModifier /= (1f - HARDENING_DEFENSIVE_SPEED_PENALTY);
        mods.SprintSpeedModifier /= (1f - HARDENING_DEFENSIVE_SPEED_PENALTY);
        
        // Restore HP: calculate current HP percentage, restore base max HP, then apply percentage
        if (attackTitanDefensiveBaseMaxHP.ContainsKey(playerId))
        {
            float currentHP = player.GetHealth();
            int boostedMaxHP = mods.MaxHealth;
            float hpPercentage = boostedMaxHP > 0 ? (currentHP / boostedMaxHP) : 1f;
            
            // Restore base max HP
            int baseMaxHP = (int)attackTitanDefensiveBaseMaxHP[playerId];
            mods.MaxHealth = baseMaxHP;
            player.SetModifiers(mods);
            
            // Set current HP to same percentage of base max HP
            float restoredHP = baseMaxHP * hpPercentage;
            player.SetHealth(restoredHP);
            
            // Clean up tracking
            attackTitanDefensiveBaseMaxHP.Remove(playerId);
        }
    }
    
    // Apply new mode effects
    if (newMode == HardeningMode.Offensive)
    {
        // Apply offensive bonus
        mods.MeleeDamageDealtModifier *= (1f + HARDENING_OFFENSIVE_DAMAGE_BONUS);
        
        // Set offensive profile
        player.SetProfile(new IProfile()
        {
            Gender = Gender.Female,
            Skin = new IProfileClothingItem("Normal_fem", "Skin2", "ClothingLightOrange"),
            Head = new IProfileClothingItem("AviatorHat2_fem", "ClothingDarkGray", "ClothingLightGreen"),
            Hands = new IProfileClothingItem("SafetyGloves_fem", "ClothingLightGray"),
            Accesory = new IProfileClothingItem("Glasses", "ClothingGreen", "ClothingGreen"),
        });
    }
    else if (newMode == HardeningMode.Defensive)
    {
        // Apply defensive effects
        mods.RunSpeedModifier *= (1f - HARDENING_DEFENSIVE_SPEED_PENALTY);
        mods.SprintSpeedModifier *= (1f - HARDENING_DEFENSIVE_SPEED_PENALTY);
        
        // Get current HP BEFORE changing MaxHealth
        float currentHP = player.GetHealth();
        int baseMaxHP = mods.MaxHealth;
        
        // Store base max HP before boost
        attackTitanDefensiveBaseMaxHP[playerId] = baseMaxHP;
        
        // Calculate current HP percentage
        float hpPercentage = baseMaxHP > 0 ? (currentHP / baseMaxHP) : 1f;
        
        // Increase max HP by defense bonus
        int boostedMaxHP = (int)(baseMaxHP * (1f + HARDENING_DEFENSIVE_DEFENSE_BONUS));
        mods.MaxHealth = boostedMaxHP;
        
        // Apply modifiers FIRST to set new MaxHealth
        player.SetModifiers(mods);
        
        // THEN set current HP to same percentage of boosted max HP
        // This must happen AFTER SetModifiers so the new MaxHealth is active
        float boostedHP = boostedMaxHP * hpPercentage;
        player.SetHealth(boostedHP);
        
        // Set defensive profile
        player.SetProfile(new IProfile()
        {
            Gender = Gender.Female,
            Skin = new IProfileClothingItem("Normal_fem", "Skin2", "ClothingLightOrange"),
            Head = new IProfileClothingItem("AviatorHat2_fem", "ClothingDarkGray", "ClothingLightGreen"),
            ChestUnder = new IProfileClothingItem("ShirtWithTie_fem", "ClothingLightGray", "ClothingLightGray"),
            Accesory = new IProfileClothingItem("Glasses", "ClothingGreen", "ClothingGreen"),
        });
    }
    else
    {
        // Neutral mode - set default Attack Titan profile
        player.SetProfile(new IProfile()
        {
            Gender = Gender.Female,
            Skin = new IProfileClothingItem("Normal_fem", "Skin2", "ClothingLightOrange"),
            Head = new IProfileClothingItem("AviatorHat2_fem", "ClothingDarkGray", "ClothingLightGreen"),
            Accesory = new IProfileClothingItem("Glasses", "ClothingGreen", "ClothingGreen"),
        });
    }
    
    // Apply modifiers (skip for Defensive mode as it was already applied with custom HP)
    if (newMode != HardeningMode.Defensive)
    {
        player.SetModifiers(mods);
    }
    
    // Update hardening mode
    attackTitanHardeningMode[playerId] = newMode;
}

public void OnPlayerMeleeAction(IPlayer player, PlayerMeleeHitArg[] args)
{
    if (player == null || player.IsDead) return;
    
    int playerId = player.UniqueID;
    float currentTime = Game.TotalElapsedRealTime;
    
    // Handle Attack Titan melee
    if (titanPlayers.ContainsKey(playerId) && titanPlayers[playerId] == TitanType.Attack)
    {
        HandleAttackTitanMelee(player, playerId, args, currentTime);
        return;
    }
    
    // Handle Jaw Titan melee
    if (titanPlayers.ContainsKey(playerId) && titanPlayers[playerId] == TitanType.Jaw)
    {
        HandleJawTitanMelee(player, playerId, args, currentTime);
        return;
    }
    
    // Handle Armored Titan melee
    if (titanPlayers.ContainsKey(playerId) && titanPlayers[playerId] == TitanType.Armored)
    {
        HandleArmoredTitanMelee(player, playerId, args, currentTime);
        return;
    }
    
    // Update facing direction for all players (for backstab detection)
    if (!playerFacingDirections.ContainsKey(playerId))
    {
        playerFacingDirections[playerId] = player.FacingDirection;
    }
    else
    {
        playerFacingDirections[playerId] = player.FacingDirection;
    }
}

private void HandleAttackTitanMelee(IPlayer attackTitan, int attackTitanId, PlayerMeleeHitArg[] args, float currentTime)
{
    // Update last melee time for offensive mode timeout
    attackTitanLastMeleeTime[attackTitanId] = currentTime;
    
    // Only track punch combos when not kicking
    bool isPunch = !attackTitan.IsKicking && !attackTitan.IsJumpKicking;
    
    if (isPunch)
    {
        // Update punch count and timing
        if (!attackTitanLastPunchTime.ContainsKey(attackTitanId))
        {
            attackTitanPunchCount[attackTitanId] = 1;
            attackTitanLastPunchTime[attackTitanId] = currentTime;
        }
        else
        {
            float timeSinceLastPunch = currentTime - attackTitanLastPunchTime[attackTitanId];
            if (timeSinceLastPunch <= ATTACK_SUPER_PUNCH_WINDOW)
            {
                // Within window, increment punch count
                attackTitanPunchCount[attackTitanId]++;
            }
            else
            {
                // Outside window, reset to 1
                attackTitanPunchCount[attackTitanId] = 1;
            }
            attackTitanLastPunchTime[attackTitanId] = currentTime;
        }
    }
    
    int currentPunchCount = attackTitanPunchCount.ContainsKey(attackTitanId) ? attackTitanPunchCount[attackTitanId] : 0;
    bool isSuperPunch = isPunch && currentPunchCount >= ATTACK_SUPER_PUNCH_COUNT;
    
    // Process hit targets
    if (args != null && args.Length > 0)
    {
        foreach (PlayerMeleeHitArg hitArg in args)
        {
            if (hitArg.HitObject == null || !hitArg.IsPlayer) continue;
            
            IPlayer hitPlayer = hitArg.HitObject as IPlayer;
            if (hitPlayer == null)
            {
                hitPlayer = Game.GetPlayer(hitArg.HitObject.UniqueID);
            }
            if (hitPlayer == null || hitPlayer.IsDead) continue;
            
            // Super Punch: on third punch, victim will always death kneel (enemies only)
            if (isSuperPunch)
            {
                // Only apply to enemies, not teammates
                if (!IsTeammate(attackTitan, hitPlayer))
                {
                    QuickCommand(hitPlayer, new PlayerCommand(PlayerCommandType.DeathKneel));
                }
            }
        }
    }
    
    // Reset punch count after 3rd punch
    if (isSuperPunch)
    {
        attackTitanPunchCount[attackTitanId] = 0;
    }
}

private void HandleJawTitanMelee(IPlayer jawTitan, int jawTitanId, PlayerMeleeHitArg[] args, float currentTime)
{
    // Update punch count and timing
    if (!jawTitanLastPunchTime.ContainsKey(jawTitanId))
    {
        jawTitanPunchCount[jawTitanId] = 1;
        jawTitanLastPunchTime[jawTitanId] = currentTime;
    }
    else
    {
        float timeSinceLastPunch = currentTime - jawTitanLastPunchTime[jawTitanId];
        if (timeSinceLastPunch <= JAW_SHARP_CLAW_PUNCH_WINDOW)
        {
            // Within window, increment punch count
            jawTitanPunchCount[jawTitanId]++;
        }
        else
        {
            // Outside window, reset to 1
            jawTitanPunchCount[jawTitanId] = 1;
        }
        jawTitanLastPunchTime[jawTitanId] = currentTime;
    }
    
    // Record combat timestamp for bot backstab targeting logic
    if (jawTitan.IsBot)
    {
        jawBotLastCombatTime[jawTitanId] = currentTime;
    }
    
    int currentPunchCount = jawTitanPunchCount[jawTitanId];
    bool isJumpAttack = jawTitan.IsJumpAttacking && !jawTitan.IsJumpKicking && !jawTitan.IsKicking;
    
    foreach (PlayerMeleeHitArg hitArg in args)
    {
        if (hitArg.HitObject == null) continue;
        
        // Handle player hits
        if (hitArg.IsPlayer)
        {
            IPlayer victim = hitArg.HitObject as IPlayer;
            if (victim == null || victim.IsDead) continue;
            
            // Claw ability: extra damage on jump attacks (only against enemies)
            if (isJumpAttack && !IsTeammate(jawTitan, victim))
            {
                HandleJawTitanClawAttack(jawTitan, jawTitanId, victim);
            }
        }
        // Sharp Claw 3rd punch object breaking feature disabled
        /*
        else
        {
            // Handle object hits - Sharp Claw: 3rd punch breaks objects
            if (currentPunchCount >= JAW_SHARP_CLAW_PUNCH_COUNT)
            {
                IObject hitObject = hitArg.HitObject;
                
                // Destroy the object
                hitObject.Destroy();
                
                // Visual feedback
                Game.PlayEffect(EffectName.DestroyMetal, hitObject.GetWorldPosition());
                Game.PlaySound("DestroyMetal", hitObject.GetWorldPosition());
            }
        }
        */
    }
    
    // Reset punch count after 3rd punch
    if (currentPunchCount >= JAW_SHARP_CLAW_PUNCH_COUNT)
    {
        jawTitanPunchCount[jawTitanId] = 0;
    }
}

private void HandleJawTitanClawAttack(IPlayer jawTitan, int jawTitanId, IPlayer victim)
{
    if (victim == null || victim.IsDead || IsTeammate(jawTitan, victim)) return;
    
    int victimId = victim.UniqueID;
    
    // Get victim's facing direction (stored before hit to prevent instant turn-around exploitation)
    int victimFacing = playerFacingDirections.ContainsKey(victimId) ? 
                      playerFacingDirections[victimId] : 
                      victim.FacingDirection;
    
    int attackerFacing = jawTitan.FacingDirection;
    
    // Determine if this is a backstab (same facing direction = attacking from behind)
    bool isBackstab = (attackerFacing == victimFacing);
    
    // Calculate damage
    PlayerModifiers jawMods = jawTitan.GetModifiers();
    float baseDamage = JAW_CLAW_BASE_DAMAGE * jawMods.MeleeDamageDealtModifier;
    float damageMultiplier = isBackstab ? JAW_CLAW_BACK_MULTIPLIER : JAW_CLAW_FRONT_MULTIPLIER;
    float totalDamage = baseDamage * damageMultiplier;
    
    // Get victim's health before damage
    PlayerModifiers victimMods = victim.GetModifiers();
    float healthBeforeDamage = victimMods.CurrentHealth;
    
    // Deal damage with source ID (OnPlayerDamage will handle armor blocking automatically)
    victim.DealDamage(totalDamage, jawTitanId);
    
    // Play sound based on attack type
    Vector2 victimPos = victim.GetWorldPosition();
    if (isBackstab)
    {
        Game.PlaySound("KatanaDraw", victimPos);
    }
    else
    {
        Game.PlaySound("MacheteDraw", victimPos);
    }
    
    // Check if victim should be gibbed (took more than 30% extra damage beyond max HP)
    float overkillDamage = totalDamage - healthBeforeDamage;
    float overkillThreshold = victimMods.MaxHealth * JAW_CLAW_GIB_THRESHOLD;
    
    if (victim.IsDead && overkillDamage > overkillThreshold)
    {
        victim.Gib();
    }
}

private void HandleArmoredTitanMelee(IPlayer armoredTitan, int armoredTitanId, PlayerMeleeHitArg[] args, float currentTime)
{
    // Update punch count and timing
    if (!armoredTitanLastPunchTime.ContainsKey(armoredTitanId))
    {
        armoredTitanPunchCount[armoredTitanId] = 1;
        armoredTitanLastPunchTime[armoredTitanId] = currentTime;
    }
    else
    {
        float timeSinceLastPunch = currentTime - armoredTitanLastPunchTime[armoredTitanId];
        if (timeSinceLastPunch <= ARMORED_SUPER_PUNCH_WINDOW)
        {
            // Within window, increment punch count
            armoredTitanPunchCount[armoredTitanId]++;
        }
        else
        {
            // Outside window, reset to 1
            armoredTitanPunchCount[armoredTitanId] = 1;
        }
        armoredTitanLastPunchTime[armoredTitanId] = currentTime;
    }
    
    int currentPunchCount = armoredTitanPunchCount[armoredTitanId];
    
    // Check if this is the 3rd punch (super punch)
    if (currentPunchCount >= ARMORED_SUPER_PUNCH_COUNT)
    {
        float titanForce = GetPlayerForce(armoredTitan);
        float titanHeight = GetPlayerHeight(armoredTitan);
        float titanPower = titanForce * titanHeight;
        int titanFacing = armoredTitan.FacingDirection;
        
        // Apply super punch to all hit players and objects
        foreach (PlayerMeleeHitArg hitArg in args)
        {
            if (hitArg.HitObject == null) continue;
            
            if (hitArg.IsPlayer)
            {
                IPlayer victim = hitArg.HitObject as IPlayer;
                if (victim == null || victim.IsDead) continue;
                
                // Only throw enemies, not teammates
                if (IsTeammate(armoredTitan, victim))
                    continue;
                
                // Calculate throw power: (Titan Force × Height) - (Target Force × Height)
                float victimForce = GetPlayerForce(victim);
                float victimHeight = GetPlayerHeight(victim);
                float victimPower = victimForce * victimHeight;
                
                float throwPower = (titanPower - (victimPower * ARMORED_RUSH_TARGET_FORCE_WEIGHT)) * ARMORED_SUPER_PUNCH_BALANCER_MOD;
                throwPower = Math.Max(throwPower, 0f); // Never negative
                
                if (throwPower > 0)
                {
                    // Apply fall command
                    // QuickCommand(victim, new PlayerCommand(PlayerCommandType.Fall));
                    
                    // Apply throw velocity
                    float velocity = throwPower * (ARMORED_RUSH_THROW_SCALE * 0.7f);
                    victim.SetLinearVelocity(new Vector2(titanFacing * (velocity * 0.4f), velocity * (ARMORED_RUSH_THROW_UP_RATIO * 4.1f)));
                    
                    // Visual feedback
                    Game.PlayEffect(EffectName.CameraShaker, victim.GetWorldPosition());
                    Game.PlaySound("DestroyMetal", victim.GetWorldPosition());
                }
            }
            else
            {
                IObject hitObj = hitArg.HitObject;
                if (hitObj.IsRemoved || !hitObj.Destructable) continue;
                if (hitObj.UniqueID == armoredTitanId) continue;
                
                string objName = hitObj.Name;
                if (objName.StartsWith("Bg") || objName.StartsWith("BG")) continue;
                if (objName.StartsWith("SoundArea")) continue;
                if (objName.Contains("Trigger") || objName.Contains("Spawn") ||
                    objName.Contains("Marker")  || objName.Contains("Ladder") ||
                    objName.Contains("Joint")) continue;
                
                // Skip if object is under the titan's feet
                if (hitObj.GetWorldPosition().Y < armoredTitan.GetAABB().Bottom) continue;
                
                float throwPower = titanPower * ARMORED_SUPER_PUNCH_BALANCER_MOD;
                if (throwPower > 0)
                {
                    float velocity = throwPower * ARMORED_RUSH_THROW_SCALE;
                    hitObj.SetLinearVelocity(new Vector2(titanFacing * (velocity * 0.4f), velocity * (ARMORED_RUSH_THROW_UP_RATIO * 3.1f)));
                    
                    // Visual feedback
                    Game.PlayEffect(EffectName.CameraShaker, hitObj.GetWorldPosition());
                    Game.PlaySound("DestroyMetal", hitObj.GetWorldPosition());
                }
            }
        }
        
        // Reset punch count after super punch
        armoredTitanPunchCount[armoredTitanId] = 0;
    }
}

public void OnPlayerDeath(IPlayer deadPlayer)
{
    if (deadPlayer == null) return;
    
    int deadPlayerId = deadPlayer.UniqueID;
    
    // Record body for Nurse Bot revival
    NurseRecordTitanBody(deadPlayer);
    
    // Clean up Cart Titan data on death (releases any lifted ally and restores modifiers like fire immunity)
    if (titanPlayers.ContainsKey(deadPlayerId) && titanPlayers[deadPlayerId] == TitanType.Cart)
    {
        CleanupCartTitanData(deadPlayerId);
    }
    
    Game.ShowChatMessage("OnPlayerDeath called for: " + deadPlayer.Name, Color.Cyan);
    
    // Check if this player was gibbed by a Pure Titan during grab
    if (!gibbedByPureTitan.ContainsKey(deadPlayerId))
    {
        Game.ShowChatMessage("Not in gibbedByPureTitan dictionary", Color.Red);
        return;
    }
    
    Game.ShowChatMessage("Found in gibbedByPureTitan!", Color.Green);
    
    int pureTitanId = gibbedByPureTitan[deadPlayerId];
    
    // Clean up tracking immediately to prevent double processing
    gibbedByPureTitan.Remove(deadPlayerId);
    
    IPlayer pureTitan = Game.GetPlayer(pureTitanId);
    
    // Verify Pure Titan still exists and is still a Pure Titan
    if (pureTitan == null || !titanPlayers.ContainsKey(pureTitanId) || titanPlayers[pureTitanId] != TitanType.Pure)
    {
        Game.ShowChatMessage("Pure Titan check failed", Color.Red);
        return;
    }
    
    // Check if victim had a humanoid titan power
    if (!assignedTitanPowers.ContainsKey(deadPlayerId)) 
    {
        Game.ShowChatMessage("Victim has no assigned power", Color.Red);
        return;
    }
    
    TitanType extractedPower = assignedTitanPowers[deadPlayerId];
    if (extractedPower == TitanType.Pure)
    {
        Game.ShowChatMessage("Victim was Pure Titan", Color.Red);
        return; // Pure titans don't trigger power extract
    }
    
    Game.ShowChatMessage("Extracting power!", Color.Green);
    
    // Extract the power!
    ExtractTitanPower(pureTitan, pureTitanId, deadPlayer, deadPlayerId, extractedPower);
}

public void OnProjectileHit(IProjectile projectile, ProjectileHitArgs args)
{
    // Check if hit an Armored Titan
    if (!args.IsPlayer) return;
    
    IPlayer hitPlayer = Game.GetPlayer(args.HitObjectID);
    if (hitPlayer == null) return;
    
    int hitPlayerId = hitPlayer.UniqueID;
    
    // Check if Armored Titan with armor ON
    if (!titanPlayers.ContainsKey(hitPlayerId) || titanPlayers[hitPlayerId] != TitanType.Armored) return;
    if (!armoredTitanArmorOn.ContainsKey(hitPlayerId) || !armoredTitanArmorOn[hitPlayerId]) return;
    
    // Check if hit from front (projectiles from behind deal normal damage)
    if (!IsArmoredFrontProjectileHit(hitPlayer, projectile, args.HitPosition)) return;
    
    // Track reflected projectile ID for OnPlayerDamage safety net
    armoredReflectedProjTimes[projectile.InstanceID] = (float)Game.TotalElapsedGameTime;
    if (armoredReflectedProjTimes.Count > 30)
    {
        float curTime = (float)Game.TotalElapsedGameTime;
        List<int> oldKeys = null;
        foreach (var kvp in armoredReflectedProjTimes)
        {
            if (curTime - kvp.Value > 1000f)
            {
                if (oldKeys == null) oldKeys = new List<int>();
                oldKeys.Add(kvp.Key);
            }
        }
        if (oldKeys != null)
        {
            for (int i = 0; i < oldKeys.Count; i++) armoredReflectedProjTimes.Remove(oldKeys[i]);
        }
    }
    
    // Reflect the projectile
    Vector2 projDir = projectile.Direction;
    Vector2 reflected = new Vector2(-projDir.X, projDir.Y); // Mirror reflection (flip X)
    
    // Spawn reflected projectile
    Vector2 spawnPos = args.HitPosition + reflected * ARMORED_REFLECT_OFFSET;
    IProjectile newProj = Game.SpawnProjectile(projectile.ProjectileItem, spawnPos, reflected);
    
    if (newProj != null)
    {
        newProj.DamageDealtModifier = projectile.DamageDealtModifier;
        // Note: Cannot set InitialOwnerPlayerID (read-only), but projectile will use OwnerPlayerID from spawn
    }
    
    // Remove original projectile
    projectile.FlagForRemoval();
    
    // Play effects
    Game.PlayEffect(EffectName.Sparks, args.HitPosition);
    Game.PlayEffect(EffectName.Block, args.HitPosition);
}

public void OnPlayerDamage(IPlayer player, PlayerDamageArgs args)
{
    // Safety net: refund damage that slipped through armor
    if (player == null) return;
    
    int playerId = player.UniqueID;
    
    // Check if damaged player is a bot that can activate strength boost
    if (player.IsBot && !player.IsDead)
    {
        TryActivateBotStrengthBoost(player, playerId);
    }
    
    // If an ally was damaged, check if any allied Cart Titan bot owner should transform to rescue (< 25% HP)
    PlayerTeam damagedTeam = player.GetTeam();
    foreach (var kvp in assignedTitanPowers)
    {
        if (kvp.Value == TitanType.Cart)
        {
            IPlayer cartOwner = Game.GetPlayer(kvp.Key);
            if (cartOwner != null && cartOwner.IsBot && !cartOwner.IsDead && cartOwner.UniqueID != playerId && !titanPlayers.ContainsKey(cartOwner.UniqueID))
            {
                if (damagedTeam == PlayerTeam.Independent || cartOwner.GetTeam() == damagedTeam)
                {
                    TryActivateBotStrengthBoost(cartOwner, cartOwner.UniqueID);
                }
            }
        }
    }
    
    // Check if Armored Titan with armor ON
    if (!titanPlayers.ContainsKey(playerId) || titanPlayers[playerId] != TitanType.Armored) return;
    if (!armoredTitanArmorOn.ContainsKey(playerId) || !armoredTitanArmorOn[playerId]) return;
    
    // Only handle melee, projectile, and thrown damage
    bool isFrontHit = false;
    
    if (args.DamageType == PlayerDamageEventType.Projectile)
    {
        if (armoredReflectedProjTimes.ContainsKey(args.SourceID))
        {
            armoredReflectedProjTimes.Remove(args.SourceID);
            isFrontHit = true;
        }
        else
        {
            IProjectile proj = Game.GetProjectile(args.SourceID);
            if (proj != null && IsArmoredFrontProjectileHit(player, proj, proj.Position))
            {
                isFrontHit = true;
            }
        }
    }
    else if (args.DamageType == PlayerDamageEventType.Melee || args.DamageType == PlayerDamageEventType.Other)
    {
        IPlayer attacker = Game.GetPlayer(args.SourceID);
        if (attacker != null)
        {
            Vector2 sourcePos = attacker.GetWorldPosition();
            isFrontHit = IsArmoredInFront(player, sourcePos);
        }
    }
    else if (args.DamageType == PlayerDamageEventType.Explosion)
    {
        // Thrown weapons (grenades, molotovs) cause explosion damage
        // Use the source position from the explosion
        // We'll consider it from front if no specific direction can be determined
        // For simplicity, check if any thrown weapon is near the player
        Vector2 playerPos = player.GetWorldPosition();
        
        // Simple heuristic: if explosion is in front, block it
        // This is a simplified check - you might want to enhance this
        Vector2 sourcePos = playerPos + new Vector2(player.FacingDirection * 10f, 0); // Assume front
        isFrontHit = IsArmoredInFront(player, sourcePos);
    }
    
    // If source is from front, refund damage
    if (isFrontHit)
    {
        player.SetHealth(player.GetHealth() + args.Damage);
        
        // Shield body absorbed damage: cut energy by 50% of the damage amount
        // For "Other" damage type (grabs, claw, hunt), apply 1.5x multiplier (75% energy drain)
        if (args.Damage > 0f)
        {
            PlayerModifiers titanMods = player.GetModifiers();
            float energyDrainMultiplier = (args.DamageType == PlayerDamageEventType.Other) ? 2.5f : 1.0f;
            float energyDrain = args.Damage * ARMORED_SHIELD_ENERGY_DRAIN_RATIO * energyDrainMultiplier;
            titanMods.CurrentEnergy = Math.Max(0f, titanMods.CurrentEnergy - energyDrain);
            player.SetModifiers(titanMods);
        }
        
        // Play Sparks effect on melee/projectile/explosion hit
        if (args.DamageType == PlayerDamageEventType.Melee || 
            args.DamageType == PlayerDamageEventType.Projectile ||
            args.DamageType == PlayerDamageEventType.Explosion)
        {
            Game.PlayEffect(EffectName.Sparks, player.GetWorldPosition());
        }
    }
}

private void ExtractTitanPower(IPlayer pureTitan, int pureTitanId, IPlayer victim, int victimId, TitanType extractedPower)
{
    Vector2 pureTitanPos = pureTitan.GetWorldPosition();
    int pureTitanFacing = pureTitan.FacingDirection;
    PlayerTeam pureTitanTeam = originalTeams.ContainsKey(pureTitanId) ? originalTeams[pureTitanId] : pureTitan.GetTeam();
    bool isBot = pureTitan.IsBot;
    string playerName = pureTitan.Name;
    string victimName = (victim != null) ? victim.Name : ""; // Capture now, victim may be removed by spawn time
    
    // Check if the Pure Titan is a temporary player
    bool isTemporaryPlayer = playerName.ToLower() == TEMPORARY_PLAYER_NAME.ToLower();
    
    // Get original profile and modifiers (human form)
    IProfile humanProfile = originalProfiles.ContainsKey(pureTitanId) ? originalProfiles[pureTitanId] : pureTitan.GetProfile();
    PlayerModifiers humanMods = originalModifiers.ContainsKey(pureTitanId) ? originalModifiers[pureTitanId] : new PlayerModifiers();
    
    // Get original bot behaviors
    BotBehavior humanBotBehavior = originalBotBehaviors.ContainsKey(pureTitanId) ? originalBotBehaviors[pureTitanId] : new BotBehavior(true, PredefinedAIType.BotA);
    BotBehaviorSet humanBotBehaviorSet = originalBotBehaviorSets.ContainsKey(pureTitanId) ? originalBotBehaviorSets[pureTitanId] : null;
    
    // Get user controller (for human players) before anything happens
    IUser user = pureTitan.GetUser();
    
    // 1. Detransform Pure Titan with smoke and destruction effect
    Game.PlayEffect(EffectName.Steam, pureTitanPos);
    Game.PlayEffect(EffectName.Steam, pureTitanPos);
    Game.PlaySound("BarrelDestroyed", pureTitanPos);
    
    // Remove old label immediately so it doesn't float above the corpse
    if (titanTypeLabels.ContainsKey(pureTitanId))
    {
        IObjectText label = titanTypeLabels[pureTitanId];
        if (label != null && !label.IsRemoved)
        {
            label.Remove();
        }
        titanTypeLabels.Remove(pureTitanId);
    }
    
    // Preserve old pure titan power before removing
    TitanType tempPureTitanPower = assignedTitanPowers.ContainsKey(pureTitanId) ? assignedTitanPowers[pureTitanId] : TitanType.Pure;
    assignedTitanPowers.Remove(pureTitanId);
    
    // Record titan body before CleanupTitanData removes it from titanPlayers
    NurseRecordTitanBody(pureTitan);
    NurseStartRespawn(pureTitanId);
    
    // Clean up all titan tracking data for this player BEFORE killing
    CleanupTitanData(pureTitanId);
    
    // Update shared storage immediately to notify odm.cs that titan is dead
    UpdateTitanPlayersStorage();
    
    // Prevent the game from declaring round-over during the 1500ms spawn delay
    // Use the same SuperDSCoopSync storage/keys as SuperDS.cs so CoopGameOver.cs handles it automatically
    Game.AutoVictoryConditionEnabled = false;
    IScriptStorage extractStorage = Game.GetSharedStorage("SuperDSCoopSync");
    extractStorage.SetItem("P2_SPLITTING", true);
    extractStorage.SetItem("P2_SPLIT_TIME", Game.TotalElapsedGameTime + 3000f); // 3s buffer
    
    // Kill the pure titan player immediately (leaving the titan corpse on the ground to steam)
    pureTitan.Kill();
    
    // Determine power name for chat message
    string powerName = "UNKNOWN";
    if (extractedPower == TitanType.Attack) powerName = "ATTACK TITAN";
    else if (extractedPower == TitanType.Jaw) powerName = "JAW TITAN";
    else if (extractedPower == TitanType.Armored) powerName = "ARMORED TITAN";
    
    // The detransformed human spawns after 1500ms of the titan body being killed
    Events.UpdateCallback.Start((float dt) =>
    {
        // Calculate ground position where corpse landed
        Vector2 corpsePos = (pureTitan != null) ? pureTitan.GetWorldPosition() : pureTitanPos;
        Area corpseArea = (pureTitan != null) ? pureTitan.GetAABB() : new Area(corpsePos.Y + 10f, corpsePos.X - 10f, corpsePos.Y - 10f, corpsePos.X + 10f);
        Vector2 spawnPos = corpsePos;
        
        if (pureTitan != null && pureTitan.IsOnGround)
        {
            spawnPos = new Vector2(corpsePos.X, corpseArea.Bottom + 10f);
        }
        else
        {
            RayCastInput rcInput = new RayCastInput(true)
            {
                ClosestHitOnly = true,
                MaskBits = 0x0001,
                FilterOnMaskBits = true
            };
            RayCastResult[] hits = Game.RayCast(corpsePos, corpsePos - new Vector2(0f, 200f), rcInput);
            if (hits.Length > 0 && hits[0].Hit)
            {
                spawnPos = new Vector2(corpsePos.X, hits[0].Position.Y + 10f);
            }
            else
            {
                spawnPos = new Vector2(corpsePos.X, corpseArea.Bottom + 10f);
            }
        }
        
        // Steam effect at spawn position
        Game.PlayEffect(EffectName.Steam, spawnPos);
        
        // Fire the trigger itself to spawn the player with the zombie emerging animation
        IPlayer humanPlayer = null;
        if (zombieSpawnTrigger != null)
        {
            zombieSpawnTrigger.SetWorldPosition(spawnPos);
            zombieSpawnTrigger.SetFaceDirection(pureTitanFacing);
            zombieSpawnTrigger.SetEnabled(true);
            zombieSpawnTrigger.Trigger();
            humanPlayer = zombieSpawnTrigger.GetLastCreatedPlayer();
        }
        if (humanPlayer == null)
        {
            humanPlayer = Game.CreatePlayer(spawnPos);
        }
        if (humanPlayer == null)
        {
            return;
        }
        
        int humanPlayerId = humanPlayer.UniqueID;
        NurseLink(pureTitanId, humanPlayerId);
        
        // Set team
        humanPlayer.SetTeam(pureTitanTeam);
        
        // Set the human profile
        humanPlayer.SetProfile(humanProfile);
        
        // Set bot name if bot
        if (isBot)
        {
            humanPlayer.SetBotName(playerName);
        }
        
        // Re-attach user controller for human players (temporarily disable input so emerging animation plays without key interruption)
        if (user != null)
        {
            humanPlayer.SetUser(user);
            humanPlayer.SetInputEnabled(false);
        }
        
        // Set full HP and full energy from original modifiers
        if (humanMods.MaxHealth <= 0) humanMods.MaxHealth = 100;
        if (humanMods.MaxEnergy <= 0) humanMods.MaxEnergy = 100;
        humanMods.CurrentHealth = humanMods.MaxHealth;
        humanMods.CurrentEnergy = humanMods.MaxEnergy;
        humanPlayer.SetModifiers(humanMods);
        
        // Set facing direction directly without queuing a command that could cancel the emergence animation
        humanPlayer.SetFaceDirection(pureTitanFacing);
        
        // After 1000ms, restore the real behavior for both bots and human players
        Events.UpdateCallback.Start((float dt2) =>
        {
            if (humanPlayer == null || humanPlayer.IsDead || humanPlayer.IsRemoved) return;
            
            if (isBot)
            {
                humanPlayer.SetInputEnabled(true);
                humanPlayer.AddCommand(new PlayerCommand(PlayerCommandType.StopCrouch));
                
                BotBehavior botBeh = humanBotBehavior;
                if (botBeh == null || !botBeh.Active || botBeh.PredefinedAI == PredefinedAIType.None)
                {
                    botBeh = new BotBehavior(true, PredefinedAIType.BotA);
                }
                humanPlayer.SetBotBehavior(botBeh);
                humanPlayer.SetBotBehaviorActive(true);
                
                BotBehaviorSet bS = humanBotBehaviorSet ?? humanPlayer.GetBotBehaviorSet() ?? BotBehaviorSet.GetBotBehaviorPredefinedSet(botBeh.PredefinedAI);
                if (bS == null) bS = new BotBehaviorSet();
                bS.PowerupUsage = true;
                humanPlayer.SetBotBehaviorSet(bS);
                
                configuredBotPowerupUsage.Remove(humanPlayerId);
            }
            else
            {
                humanPlayer.SetBotBehavior(new BotBehavior(false, PredefinedAIType.None));
                humanPlayer.SetBotBehaviorActive(false);
                if (user != null)
                {
                    humanPlayer.SetUser(user);
                    humanPlayer.SetInputEnabled(true);
                    humanPlayer.AddCommand(new PlayerCommand(PlayerCommandType.StopCrouch));
                }
            }
        }, 1000, 1);
        
        // Re-enable auto-victory now that the human player has spawned successfully
        Game.AutoVictoryConditionEnabled = true;
        IScriptStorage postExtractStorage = Game.GetSharedStorage("SuperDSCoopSync");
        postExtractStorage.SetItem("P2_SPLITTING", false);
        
        // Mark as already given startup strength boost so they don't immediately get another one
        givenStartupStrengthBoost.Add(humanPlayerId);
        
        // Clean up old original data references
        originalProfiles.Remove(pureTitanId);
        originalModifiers.Remove(pureTitanId);
        originalTeams.Remove(pureTitanId);
        originalBotBehaviors.Remove(pureTitanId);
        originalBotBehaviorSets.Remove(pureTitanId);
        
        // Update name mapping
        playerNameToId[playerName] = humanPlayerId;
        playerIdToName[humanPlayerId] = playerName;
        
        // Allow the bot to seek and pick up powerups (strength boost) after detransforming
        if (isBot)
        {
            configuredBotPowerupUsage.Remove(humanPlayerId);
            BotBehaviorSet bS = humanPlayer.GetBotBehaviorSet();
            if (bS != null)
            {
                bS.PowerupUsage = true;
                humanPlayer.SetBotBehaviorSet(bS);
            }
        }
        
        // 2. Handle power distribution based on whether extractor is temporary
        if (isTemporaryPlayer)
        {
            // Save pending power and team to storage for next match assignment
            AddPendingTitanPower(extractedPower, pureTitanTeam);
            
            // Victim gets Pure Titan power
            assignedTitanPowers[victimId] = TitanType.Pure;
            
            if (!string.IsNullOrEmpty(victimName))
            {
                playerPowerExpiry.Remove(victimName);
                RemoveStoredPlayerExpiry(victimName);
                SetStoredPlayerPower(victimName, TitanType.Pure);
            }
            SaveExpiryToStorage();
            
            if (victim != null && !victim.IsRemoved && assignedTitanPowers.ContainsKey(victimId))
            {
                CreateLabelForPlayer(victim, victimId, TitanType.Pure);
            }
            
            // Remove the temporary player's entry so it doesn't pollute storage
            assignedTitanPowers.Remove(humanPlayerId);
            
            Game.ShowChatMessage(playerName + " extracted the " + powerName + " power! It will be assigned to a " + pureTitanTeam.ToString() + " teammate next match.", Color.Yellow);
            
            // Remove the temporary player from the map now that extraction is complete
            nurseSkipCorpses.Add(pureTitanId);
            nurseSkipCorpses.Add(humanPlayerId);
            if (humanPlayer != null && !humanPlayer.IsRemoved)
                humanPlayer.Remove();
        }
        else
        {
            // Normal player: Standard power swap
            assignedTitanPowers[humanPlayerId] = extractedPower; // Extractor gets humanoid power
            assignedTitanPowers[victimId] = tempPureTitanPower; // Victim gets Pure Titan power
            
            // Create label for the new human player
            CreateLabelForPlayer(humanPlayer, humanPlayerId, extractedPower);
            
            // Update victim label if still around
            if (victim != null && !victim.IsRemoved && assignedTitanPowers.ContainsKey(victimId))
            {
                CreateLabelForPlayer(victim, victimId, tempPureTitanPower);
            }
            
            if (distributionMode == "A" || distributionMode == "C")
                playerPowerExpiry[playerName] = GetUnixDay() + 2;
            else
                playerPowerExpiry[playerName] = GetUnixMinute() + 30L;

            if (!string.IsNullOrEmpty(victimName))
            {
                playerPowerExpiry.Remove(victimName);
                RemoveStoredPlayerExpiry(victimName);
            }
            SaveExpiryToStorage();
            
            Game.ShowChatMessage(playerName + " extracted the " + powerName + " power from " + victim.Name + "!", Color.Yellow);
        }
        
        // Save updated powers
        SaveAssignedPowersToStorage();
        
        // Additionally force-write the victim's power by name directly, since Game.GetPlayer(victimId)
        // returns null for dead/removed players
        if (!string.IsNullOrEmpty(victimName) && victimName.ToLower() != TEMPORARY_PLAYER_NAME.ToLower())
        {
            TitanType victimNewPower = assignedTitanPowers.ContainsKey(victimId) ? assignedTitanPowers[victimId] : TitanType.Pure;
            SetStoredPlayerPower(victimName, victimNewPower);
        }
        
        // Update shared storage
        UpdateTitanPlayersStorage();
    }, DETACH_SPAWN_DELAY_MS, 1);
}

private void UpdateLabelsAfterPowerSwap(int player1Id, int player2Id)
{
    // Remove old labels
    if (titanTypeLabels.ContainsKey(player1Id))
    {
        IObjectText label = titanTypeLabels[player1Id];
        if (label != null && !label.IsRemoved)
        {
            label.Remove();
        }
        titanTypeLabels.Remove(player1Id);
    }
    
    if (titanTypeLabels.ContainsKey(player2Id))
    {
        IObjectText label = titanTypeLabels[player2Id];
        if (label != null && !label.IsRemoved)
        {
            label.Remove();
        }
        titanTypeLabels.Remove(player2Id);
    }
    
    // Create new labels based on new powers
    IPlayer player1 = Game.GetPlayer(player1Id);
    IPlayer player2 = Game.GetPlayer(player2Id);
    
    if (player1 != null && !player1.IsRemoved && assignedTitanPowers.ContainsKey(player1Id))
    {
        CreateLabelForPlayer(player1, player1Id, assignedTitanPowers[player1Id]);
    }
    
    // Player2 might be dead/removed, only create label if they exist
    if (player2 != null && !player2.IsRemoved && assignedTitanPowers.ContainsKey(player2Id))
    {
        CreateLabelForPlayer(player2, player2Id, assignedTitanPowers[player2Id]);
    }
}

private IPlayer GetRandomPureTitanOnTeam(PlayerTeam targetTeam, IPlayer[] allPlayers)
{
    if (targetTeam == PlayerTeam.Independent) return null;
    
    List<IPlayer> pureTitanTeammates = new List<IPlayer>();
    foreach (IPlayer p in allPlayers)
    {
        if (p == null || p.IsDead) continue;
        if (p.Name.ToLower() == TEMPORARY_PLAYER_NAME.ToLower()) continue;
        if (p.GetTeam() != targetTeam) continue;
        
        // Check if has Pure Titan power assigned
        if (assignedTitanPowers.ContainsKey(p.UniqueID) && 
            assignedTitanPowers[p.UniqueID] == TitanType.Pure)
        {
            pureTitanTeammates.Add(p);
        }
    }
    
    // Return random teammate if any found
    if (pureTitanTeammates.Count > 0)
    {
        int randomIndex = rnd.Next(0, pureTitanTeammates.Count);
        return pureTitanTeammates[randomIndex];
    }
    
    return null;
}

private IPlayer GetRandomPureTitanTeammate(IPlayer player)
{
    if (player == null) return null;
    return GetRandomPureTitanOnTeam(player.GetTeam(), Game.GetPlayers());
}

private void MakeNearbyPlayersFall(Vector2 explosionPos, float radius, int titanPlayerId)
{
    IPlayer[] allPlayers = Game.GetPlayers();
    
    foreach (IPlayer player in allPlayers)
    {
        if (player == null || player.IsDead) continue;
        if (player.UniqueID == titanPlayerId) continue;
        
        // Skip if already a titan
        if (titanPlayers.ContainsKey(player.UniqueID))
        {
            continue;
        }
        
        Vector2 playerPos = player.GetWorldPosition();
        float distance = Vector2.Distance(explosionPos, playerPos);
        
        if (distance <= radius)
        {
            // Make player fall
            QuickCommand(player, new PlayerCommand(PlayerCommandType.Fall));
        }
    }
}

// ============================================================
// BEAST TITAN TRANSFORMATION
// ============================================================
private void TransformToBeastTitan(IPlayer player, int playerId)
{
    // Clear all items FIRST before profile change
    player.RemoveWeaponItemType(WeaponItemType.Rifle);
    player.RemoveWeaponItemType(WeaponItemType.Handgun);
    player.RemoveWeaponItemType(WeaponItemType.Melee);
    player.RemoveWeaponItemType(WeaponItemType.Thrown);
    player.RemoveWeaponItemType(WeaponItemType.Powerup);
    
    // Set Beast Titan profile
    player.SetProfile(new IProfile()
    {
        Gender = Gender.Male,
        Skin = new IProfileClothingItem("BearSkin", ""),
    });
    
    // Remove strength boost
    player.SetStrengthBoostTime(0);
    
    // Get modifiers
    PlayerModifiers mods = player.GetModifiers();
    
    // Apply Beast Titan base stats
    int newMaxHealth = (int)(mods.MaxHealth * (1f + BEAST_TITAN_HP_BONUS));
    newMaxHealth = Math.Max(1, newMaxHealth);
    mods.MaxHealth = newMaxHealth;
    mods.CurrentHealth = newMaxHealth;
    
    mods.MeleeDamageDealtModifier *= (1f + BEAST_TITAN_MELEE_DAMAGE_BONUS);
    mods.MeleeForceModifier       *= (1f + BEAST_TITAN_MELEE_FORCE_BONUS);
    mods.RunSpeedModifier          *= (1f + BEAST_TITAN_SPEED_BONUS);
    mods.SprintSpeedModifier       *= (1f + BEAST_TITAN_SPEED_BONUS);
    
    mods.MaxEnergy = (int)(mods.MaxEnergy * (1f + BEAST_TITAN_ENERGY_BONUS));
    mods.EnergyRechargeModifier = (int)(mods.EnergyRechargeModifier * (1f + BEAST_TITAN_ENERGY_RECHARGE_BONUS));
    mods.CurrentEnergy = mods.MaxEnergy;
    
    mods.SizeModifier = BEAST_TITAN_SIZE;
    mods.ItemDropMode = 1;
    
    player.SetModifiers(mods);
    
    // Bot behaviour
    player.SetBotBehavior(new BotBehavior(true, PredefinedAIType.BotA));
    BotBehaviorSet bS = player.GetBotBehaviorSet();
    bS.SearchItems = 0;
    
    // Disable melee, ranged, and powerup usage for Beast Titan bots (they should only throw rocks)
    if (player.IsBot)
    {
        bS.EliminateEnemies = false;
        bS.MeleeUsage = false;
        bS.MeleeWeaponUsage = false;
        bS.PowerupUsage = false;
        bS.RangedWeaponUsage = false;
    }
    
    player.SetBotBehaviorSet(bS);
    
    // Initialize Beast Titan state (Large rock mode by default)
    beastTitanRockMode[playerId] = BeastRockMode.Large;
    beastTitanFireThrows[playerId] = 0;
    beastTitanReservedShurikens[playerId] = 0;
    beastTitanTransformTime[playerId] = Game.TotalElapsedRealTime;
    
    // Store titan size
    titanSizes[playerId] = BEAST_TITAN_SIZE;
    
    // Give 3 shurikens to start
    AddShurikens(player, 3);
    if (!player.IsBot)
    {
        QuickCommand(player, new PlayerCommand(PlayerCommandType.DrawThrowable));
    }
}

public void OnUpdate(float elapsed)
{
    IPlayer[] allPlayers = Game.GetPlayers();
    float currentTime = Game.TotalElapsedRealTime;
    
    // Update titan type labels to follow players
    UpdateTitanTypeLabels();
    
    // Check power expiry (Scenario A: 2-day; Scenario B: handled at match start)
    CheckPowerExpiry(currentTime);
    HumanBotFearCleanup(currentTime);
    NurseUpdate(currentTime);
    CheckForceDetachPureTitans();
    
    foreach (IPlayer player in allPlayers)
    {
        if (player == null || player.IsDead) continue;
        
        int playerId = player.UniqueID;
        if (nurseIds.Contains(playerId)) continue;
        
        // Ensure humanoid titan owners get startup strength boost if not yet received
        if (assignedTitanPowers.ContainsKey(playerId) && assignedTitanPowers[playerId] != TitanType.Pure)
        {
            if (!givenStartupStrengthBoost.Contains(playerId))
            {
                player.GiveWeaponItem(WeaponItem.STRENGTHBOOST);
                givenStartupStrengthBoost.Add(playerId);
            }
        }
        
        // Only disable PowerupUsage after a bot has picked up or received a strength boost
        // (If disabled beforehand, bots won't seek/pick up strength boosts and default powerup usage won't work)
        bool hasStrengthBoostItem = player.CurrentPowerupItem.WeaponItem == WeaponItem.STRENGTHBOOST;
        if (player.IsBot && (hasStrengthBoostItem || player.GetStrengthBoostTime() > 0) && !configuredBotPowerupUsage.Contains(playerId))
        {
            BotBehaviorSet bS = player.GetBotBehaviorSet();
            if (bS != null)
            {
                bS.PowerupUsage = false;
                player.SetBotBehaviorSet(bS);
            }
            configuredBotPowerupUsage.Add(playerId);
        }
        
        // Check bot strength boost activation based on HP percentage
        CheckBotStrengthBoostActivation(player, playerId, currentTime);
        
        // Initialize tracking
        if (!playerWasOnGround.ContainsKey(playerId))
        {
            playerWasOnGround[playerId] = player.IsOnGround;
        }
        
        if (!playerHadStrengthBoost.ContainsKey(playerId))
        {
            playerHadStrengthBoost[playerId] = false;
        }
        
        // Check if player just picked up strength boost
        bool hasStrengthBoost = player.GetStrengthBoostTime() > 0;
        bool hadStrengthBoost = playerHadStrengthBoost[playerId];
        
        if (hasStrengthBoost && !hadStrengthBoost)
        {
            // Player just picked up strength boost - transform!
            TransformToTitan(player);
        }
        
        playerHadStrengthBoost[playerId] = hasStrengthBoost;
        
        // Check titan-specific updates
        if (titanPlayers.ContainsKey(playerId))
        {
            TitanType titanType = titanPlayers[playerId];
            
            if (titanType == TitanType.Pure)
            {
                // Pure Titan updates
                CheckTitanExhaustion(player, playerId);
                CheckTitanGrabDamage(player, playerId);
                
                if (player.IsBot)
                {
                    CheckPureTitanBotMeleeActions(player, playerId);
                }
            }
            else if (titanType == TitanType.Attack)
            {
                // Attack Titan updates
                CheckAttackTitanSlowmo(player, playerId, currentTime);
                CheckAttackTitanHardeningEnergy(player, playerId, currentTime);
                CheckAttackTitanBotHardening(player, playerId, currentTime);
                
                // Attack Titan also has exhaustion
                CheckTitanExhaustion(player, playerId);
            }
            else if (titanType == TitanType.Jaw)
            {
                // Jaw Titan updates
                CheckJawTitanHuntDamage(player, playerId, currentTime);
                CheckTitanGrabDamage(player, playerId); // Jaw Titan also has grab damage
                
                // Jaw Titan also has exhaustion
                CheckTitanExhaustion(player, playerId);
                
                // Bot backstab targeting
                if (player.IsBot)
                {
                    CheckJawTitanBotTargeting(player, playerId, currentTime);
                }
            }
            else if (titanType == TitanType.Armored)
            {
                // Armored Titan updates
                CheckArmoredTitanBotArmor(player, playerId, currentTime);
                CheckArmoredTitanRush(player, playerId, currentTime);
                CheckArmoredTitanBotRush(player, playerId, currentTime);
                // No need this, it's already done in OnPlayerDamage
                // CheckArmoredTitanArmor(player, playerId, currentTime);
                
                // Armored Titan also has exhaustion
                CheckTitanExhaustion(player, playerId);
            }
            else if (titanType == TitanType.Cart)
            {
                // Cart Titan updates
                CartTitanUpdate(player, playerId, currentTime);
                
                // Cart Titan also has exhaustion
                CheckTitanExhaustion(player, playerId);
            }
            else if (titanType == TitanType.Beast)
            {
                // Beast Titan updates
                // UpdateBeastTitanRocks now called via separate callback for slow-mo support
                
                // Manage shuriken gate: hide/restore shurikens based on energy level
                BeastTitanManageShurikenGate(player, playerId);
                
                // Update speed based on shuriken count
                BeastTitanUpdateSpeed(player, playerId);
                
                // Shuriken regeneration for all Beast Titans (1 shuriken every 7 seconds)
                BeastTitanShurikenRegen(player, playerId, currentTime);
                
                // Bot AI: action decision and behavior
                if (player.IsBot)
                {
                    BeastTitanBotUpdate(player, playerId, currentTime);
                }
                
                // Beast Titan also has exhaustion
                CheckTitanExhaustion(player, playerId);
            }
            
            // Bot detach check: non-Pure bot titans may detach based on HP percentage
            if (player.IsBot && titanType != TitanType.Pure)
            {
                CheckBotDetach(player, playerId, currentTime);
            }
            else if (!player.IsBot && titanType != TitanType.Pure)
            {
                // Human detach check: hold walk for 800ms
                CheckHumanDetach(player, playerId, currentTime);
            }
            
            // Melee stun immunity: titans can stun each other but remain immune to regular players
            // If another titan is actively meleeing this titan in range → vulnerable (0)
            // Otherwise → immune (1)
            bool underTitanMeleeThreat = IsUnderMeleeThreatOfTitan(player);
            PlayerModifiers threatMods = player.GetModifiers();
            int desiredImmunity = underTitanMeleeThreat ? 0 : 1;
            if (threatMods.MeleeStunImmunity != desiredImmunity)
            {
                threatMods.MeleeStunImmunity = desiredImmunity;
                player.SetModifiers(threatMods);
            }
        }
        
        // Human-form bots briefly flee from enemy titans; team bots don't target enemies within 30f of former-teammate Pure Titans
        if (player.IsBot && !titanPlayers.ContainsKey(playerId))
        {
            EnforcePureTitanNoTargetTick(player, playerId);
            HumanBotFearTick(player, playerId, currentTime);
        }
        else if (player.IsBot && titanPlayers.ContainsKey(playerId))
        {
            TitanType botTitanType = titanPlayers[playerId];
            if (botTitanType == TitanType.Attack || botTitanType == TitanType.Jaw || botTitanType == TitanType.Armored)
            {
                EnforcePureTitanNoTargetTick(player, playerId);
            }
        }
        
        // Update facing direction for all players (every update tick for accurate backstab detection)
        playerFacingDirections[playerId] = player.FacingDirection;
        
        // Check if this player needs input re-enabled after Jaw Titan hunt
        if (jawHuntVictimReenableTime.ContainsKey(playerId))
        {
            if (currentTime >= jawHuntVictimReenableTime[playerId])
            {
                if (!player.IsDead)
                {
                    player.AddCommand(new PlayerCommand(PlayerCommandType.StopCrouch));
                    player.SetInputEnabled(true);
                }
                jawHuntVictimReenableTime.Remove(playerId);
            }
        }
    }
}

private void CheckJawTitanHuntDamage(IPlayer jawTitan, int jawTitanId, float currentTime)
{
    // Check for new dive catches
    IPlayer[] allPlayers = Game.GetPlayers();
    
    // Look for victims caught in dive by this Jaw Titan (ignore teammates)
    foreach (IPlayer potentialVictim in allPlayers)
    {
        if (potentialVictim == null || potentialVictim.IsDead || potentialVictim.UniqueID == jawTitanId) continue;
        if (IsTeammate(jawTitan, potentialVictim)) continue;
        
        // Check if victim is caught in dive by this Jaw Titan
        if (potentialVictim.CaughtByPlayerInDiveID == jawTitanId)
        {
            // Start tracking this victim if not already tracked
            if (!jawTitanHuntVictim.ContainsKey(jawTitanId))
            {
                jawTitanHuntVictim[jawTitanId] = potentialVictim;
                jawTitanHuntDamageTime[jawTitanId] = currentTime;
                jawTitanHuntBloodEffectTime[jawTitanId] = currentTime; // Initialize blood effect timer
            }
            break;
        }
    }
    
    // Check if Jaw Titan has a hunt victim
    if (!jawTitanHuntVictim.ContainsKey(jawTitanId))
    {
        return;
    }
    
    IPlayer victim = jawTitanHuntVictim[jawTitanId];
    
    // Check if victim is still valid (must not be dead, removed, or teammate)
    if (victim == null || victim.IsDead || victim.IsRemoved || IsTeammate(jawTitan, victim))
    {
        jawTitanHuntVictim.Remove(jawTitanId);
        jawTitanHuntDamageTime.Remove(jawTitanId);
        jawTitanHuntBloodEffectTime.Remove(jawTitanId);
        return;
    }
    
    // Check if Jaw Titan is still diving/catching the victim
    if (victim.CaughtByPlayerInDiveID != jawTitanId)
    {
        // Hunt ended - disable victim's input and crouch until stun ends
        victim.SetInputEnabled(false);
        victim.AddCommand(new PlayerCommand(PlayerCommandType.StartCrouch));
        
        // Track when to re-enable (will be checked in OnUpdate)
        float reenableTime = currentTime + JAW_HUNT_VICTIM_STUN_DURATION;
        jawHuntVictimReenableTime[victim.UniqueID] = reenableTime;
        
        // Clean up hunt tracking
        jawTitanHuntVictim.Remove(jawTitanId);
        jawTitanHuntDamageTime.Remove(jawTitanId);
        jawTitanHuntBloodEffectTime.Remove(jawTitanId);
        return;
    }
    
    // Apply damage every 50ms (same as grab damage)
    if (!jawTitanHuntDamageTime.ContainsKey(jawTitanId))
    {
        jawTitanHuntDamageTime[jawTitanId] = currentTime;
        jawTitanHuntBloodEffectTime[jawTitanId] = currentTime; // Initialize blood effect timer
    }
    
    if (currentTime >= jawTitanHuntDamageTime[jawTitanId])
    {
        // Calculate damage (2.5x as grab damage)
        PlayerModifiers jawMods = jawTitan.GetModifiers();
        float damagePerInterval = GRAB_DAMAGE_BASE * jawMods.MeleeDamageDealtModifier * (GRAB_DAMAGE_MULTIPLIER * 2.5f);
        
        // Check victim health before dealing damage
        PlayerModifiers victimMods = victim.GetModifiers();
        bool willDie = victimMods.CurrentHealth <= damagePerInterval;
        
        // Deal damage with source ID (OnPlayerDamage will handle armor blocking automatically)
        victim.DealDamage(damagePerInterval, jawTitanId);
        
        // Play blood effect on victim (only once per second)
        if (currentTime >= jawTitanHuntBloodEffectTime[jawTitanId])
        {
            Vector2 victimPos = victim.GetWorldPosition();
            Game.PlayEffect(EffectName.Blood, victimPos);
            jawTitanHuntBloodEffectTime[jawTitanId] = currentTime + GRAB_BLOOD_EFFECT_INTERVAL;
        }
        
        // If victim died from hunt damage, gib them
        if (willDie && victim.IsDead)
        {
            victim.Gib();
        }
        
        // Update next damage time
        jawTitanHuntDamageTime[jawTitanId] = currentTime + GRAB_DAMAGE_INTERVAL;
    }
}

// Checks and updates the Jaw Titan bot's forced target using backstab-priority logic:
// Priority 1 (global, out-of-combat): closest enemy with back exposed
// Priority 2 (in-combat, range 50f): any enemy with back exposed
// Priority 3 (in-combat, none in range): keep current target
// Priority 4 (out-of-combat 3s+, none in range): fall back to priority 1
private void CheckJawTitanBotTargeting(IPlayer jawBot, int jawBotId, float currentTime)
{
    // Rate-limit evaluations
    if (jawBotLastTargetCheck.ContainsKey(jawBotId) &&
        currentTime - jawBotLastTargetCheck[jawBotId] < JAW_BOT_TARGETING_INTERVAL_MS)
    {
        return;
    }
    jawBotLastTargetCheck[jawBotId] = currentTime;
    
    PlayerTeam jawTeam = jawBot.GetTeam();
    Vector2 jawPos = jawBot.GetWorldPosition();
    int jawFacing = jawBot.FacingDirection;
    
    // Build list of alive enemies (excluding enemies within 30f of former-teammate Pure Titans)
    IPlayer[] enemies = Game.GetPlayers().Where(p =>
        p != null &&
        !p.IsDead &&
        p.UniqueID != jawBotId &&
        p.GetTeam() != jawTeam &&
        !IsProtectedByFormerTeammatePureTitan(jawBot, p)
    ).ToArray();
    
    if (enemies.Length == 0)
    {
        jawBot.SetForcedBotTarget(null);
        jawBotCurrentTarget.Remove(jawBotId);
        return;
    }
    
    // A target has its back exposed when it faces the SAME direction as the Jaw Titan
    // (jaw is behind them — they face away from jaw)
    // We use playerFacingDirections (updated every tick) for accuracy
    
    // Determine in-combat state: was a melee hit registered recently?
    bool isInCombat = jawBotLastCombatTime.ContainsKey(jawBotId) &&
                      (currentTime - jawBotLastCombatTime[jawBotId]) < JAW_BOT_COMBAT_TIMEOUT_MS;
    
    // --- Priority 2 / 3: In-combat ---
    if (isInCombat)
    {
        // Look for backstab target within combat range
        IPlayer backstabTarget = null;
        float closestDist = float.MaxValue;
        
        foreach (IPlayer enemy in enemies)
        {
            float dist = Vector2.Distance(jawPos, enemy.GetWorldPosition());
            if (dist > JAW_BOT_BACKSTAB_COMBAT_RANGE) continue;
            
            // Back exposed = enemy faces same direction as the Jaw Titan
            int enemyFacing = playerFacingDirections.ContainsKey(enemy.UniqueID)
                ? playerFacingDirections[enemy.UniqueID]
                : enemy.FacingDirection;
            
            if (enemyFacing == jawFacing && dist < closestDist)
            {
                closestDist = dist;
                backstabTarget = enemy;
            }
        }
        
        if (backstabTarget != null)
        {
            // Priority 2: found a backstab target in range — switch to it
            jawBotCurrentTarget[jawBotId] = backstabTarget;
            jawBot.SetForcedBotTarget(backstabTarget);
        }
        // else Priority 3: keep current target unchanged
        
        return;
    }
    
    // --- Priority 1 / 4: Out-of-combat (or timed out) ---
    // Find globally closest enemy with back exposed
    IPlayer globalBackstab = null;
    float globalClosestDist = float.MaxValue;
    
    foreach (IPlayer enemy in enemies)
    {
        int enemyFacing = playerFacingDirections.ContainsKey(enemy.UniqueID)
            ? playerFacingDirections[enemy.UniqueID]
            : enemy.FacingDirection;
        
        if (enemyFacing != jawFacing) continue; // Not a backstab opportunity
        
        float dist = Vector2.Distance(jawPos, enemy.GetWorldPosition());
        if (dist < globalClosestDist)
        {
            globalClosestDist = dist;
            globalBackstab = enemy;
        }
    }
    
    if (globalBackstab != null)
    {
        jawBotCurrentTarget[jawBotId] = globalBackstab;
        jawBot.SetForcedBotTarget(globalBackstab);
    }
    else
    {
        // No backstab opportunity at all — let AI choose freely
        jawBot.SetForcedBotTarget(null);
        jawBotCurrentTarget.Remove(jawBotId);
    }
}

private void CheckAttackTitanSlowmo(IPlayer player, int playerId, float currentTime)
{
    // Check if slowmo should end
    if (attackTitanSlowmoEndTime.ContainsKey(playerId) && attackTitanSlowmoEndTime[playerId] > 0)
    {
        if (currentTime >= attackTitanSlowmoEndTime[playerId])
        {
            Game.RunCommand("/settime 1");
            attackTitanSlowmoEndTime[playerId] = 0;
        }
    }
}

private void CheckAttackTitanHardeningEnergy(IPlayer player, int playerId, float currentTime)
{
    // Only apply energy cost if in hardening mode (not neutral)
    HardeningMode mode = HardeningMode.Neutral;
    if (!attackTitanHardeningMode.ContainsKey(playerId))
    {
        return;
    }
    
    mode = attackTitanHardeningMode[playerId];
    if (mode == HardeningMode.Neutral)
    {
        return;
    }
    
    // Calculate energy cost per tick (50ms = 0.05 seconds)
    PlayerModifiers mods = player.GetModifiers();
    float energyCostPerTick = (mods.MaxEnergy * HARDENING_ENERGY_COST_PER_SECOND) * 0.05f;
    
    // Deduct energy
    mods.CurrentEnergy -= energyCostPerTick;
    
    // If energy drops to 0 or below, switch back to neutral
    if (mods.CurrentEnergy <= 0)
    {
        mods.CurrentEnergy = 0;
        player.SetModifiers(mods); // Set energy to 0 first
        ApplyAttackTitanHardening(player, playerId, HardeningMode.Neutral); // Then switch mode (will handle modifiers properly)
    }
    else
    {
        // Only set modifiers if we're not switching modes
        player.SetModifiers(mods);
    }
}

private void CheckAttackTitanBotHardening(IPlayer player, int playerId, float currentTime)
{
    // Only for bots
    if (!player.IsBot) return;
    
    // Get current mode
    HardeningMode currentMode = HardeningMode.Neutral;
    if (attackTitanHardeningMode.ContainsKey(playerId))
    {
        currentMode = attackTitanHardeningMode[playerId];
    }
    
    // Get player modifiers for energy check
    PlayerModifiers mods = player.GetModifiers();
    float energyPercent = mods.CurrentEnergy / (float)mods.MaxEnergy;
    
    // Check if should avoid triggering due to low energy
    bool shouldAvoidTrigger = false;
    if (energyPercent < HARDENING_LOW_ENERGY_THRESHOLD)
    {
        if (currentMode == HardeningMode.Neutral)
        {
            // 80% chance to avoid switching to a mode
            shouldAvoidTrigger = rnd.NextDouble() < HARDENING_AVOID_TRIGGER_CHANCE;
        }
        else
        {
            // 60% chance to switch back to neutral
            if (rnd.NextDouble() < HARDENING_SWITCH_TO_NEUTRAL_CHANCE)
            {
                ApplyAttackTitanHardening(player, playerId, HardeningMode.Neutral);
                return;
            }
        }
    }
    
    if (shouldAvoidTrigger) return;
    
    // Check offensive mode trigger: target is close (25f)
    IObject target = player.GetBotTarget();
    if (target is IPlayer && IsProtectedByFormerTeammatePureTitan(player, (IPlayer)target))
    {
        target = null;
    }
    if (target != null && !target.IsRemoved)
    {
        Vector2 playerPos = player.GetWorldPosition();
        Vector2 targetPos = target.GetWorldPosition();
        float distance = Vector2.Distance(playerPos, targetPos);
        
        if (distance <= HARDENING_OFFENSIVE_TRIGGER_DISTANCE)
        {
            // Switch to offensive mode
            if (currentMode != HardeningMode.Offensive)
            {
                ApplyAttackTitanHardening(player, playerId, HardeningMode.Offensive);
                attackTitanLastMeleeTime[playerId] = currentTime;
            }
        }
        else if (currentMode == HardeningMode.Offensive)
        {
            // Check if stopped melee for 2 seconds
            if (attackTitanLastMeleeTime.ContainsKey(playerId))
            {
                float timeSinceLastMelee = currentTime - attackTitanLastMeleeTime[playerId];
                if (timeSinceLastMelee >= HARDENING_OFFENSIVE_MELEE_TIMEOUT)
                {
                    ApplyAttackTitanHardening(player, playerId, HardeningMode.Neutral);
                }
            }
        }
    }
    else if (currentMode == HardeningMode.Offensive)
    {
        // No target, check if stopped melee for 2 seconds
        if (attackTitanLastMeleeTime.ContainsKey(playerId))
        {
            float timeSinceLastMelee = currentTime - attackTitanLastMeleeTime[playerId];
            if (timeSinceLastMelee >= HARDENING_OFFENSIVE_MELEE_TIMEOUT)
            {
                ApplyAttackTitanHardening(player, playerId, HardeningMode.Neutral);
            }
        }
    }
    
    // Check defensive mode trigger: enemy aims at bot and no close target
    if (!attackTitanLastDefensiveCheck.ContainsKey(playerId) || 
        currentTime - attackTitanLastDefensiveCheck[playerId] >= HARDENING_DEFENSIVE_CHECK_INTERVAL)
    {
        attackTitanLastDefensiveCheck[playerId] = currentTime;
        
        bool enemyAimingAtBot = false;
        bool hasCloseTarget = false;
        
        // Check if target is close
        if (target != null && !target.IsRemoved)
        {
            Vector2 playerPos = player.GetWorldPosition();
            Vector2 targetPos = target.GetWorldPosition();
            float distance = Vector2.Distance(playerPos, targetPos);
            
            if (distance <= HARDENING_OFFENSIVE_TRIGGER_DISTANCE)
            {
                hasCloseTarget = true;
            }
        }
        
        // Check if any enemy is aiming at this bot
        if (!hasCloseTarget)
        {
            Vector2 botPos = player.GetWorldPosition();
            PlayerTeam botTeam = player.GetTeam();
            
            // Get all players for checking
            IPlayer[] allPlayersForCheck = Game.GetPlayers();
            
            foreach (IPlayer otherPlayer in allPlayersForCheck)
            {
                if (otherPlayer == null || otherPlayer.IsDead || otherPlayer.UniqueID == playerId) continue;
                
                PlayerTeam otherTeam = otherPlayer.GetTeam();
                if (otherTeam == botTeam || otherTeam == PlayerTeam.Independent) continue;
                
                // Use raycast to check if other player is aiming at this bot
                IPlayer aimedTarget = GetAimedPlayer(otherPlayer);
                if (aimedTarget != null && aimedTarget.UniqueID == playerId)
                {
                    enemyAimingAtBot = true;
                    break;
                }
            }
        }
        
        // Apply defensive mode if conditions met
        if (enemyAimingAtBot && !hasCloseTarget)
        {
            if (currentMode != HardeningMode.Defensive)
            {
                ApplyAttackTitanHardening(player, playerId, HardeningMode.Defensive);
            }
        }
        else if (currentMode == HardeningMode.Defensive)
        {
            // Conditions no longer true, switch back to neutral
            ApplyAttackTitanHardening(player, playerId, HardeningMode.Neutral);
        }
    }
}

private void ToggleArmoredTitanArmor(IPlayer player, int playerId)
{
    // Get current armor state
    bool armorOn = true;
    if (armoredTitanArmorOn.ContainsKey(playerId))
    {
        armorOn = armoredTitanArmorOn[playerId];
    }
    
    // Toggle armor
    ApplyArmoredTitanArmor(player, playerId, !armorOn);
}

private void ApplyArmoredTitanArmor(IPlayer player, int playerId, bool armorOn)
{
    // oldArmorState defaults to false when no key exists yet (meaning: no prior effects were applied)
    bool oldArmorState = armoredTitanArmorOn.ContainsKey(playerId) ? armoredTitanArmorOn[playerId] : false;
    
    // Get modifiers
    PlayerModifiers mods = player.GetModifiers();
    
    // Remove old armor state effects
    if (!oldArmorState)
    {
        // Was OFF: remove speed and energy regen bonuses
        mods.RunSpeedModifier /= (1f + ARMORED_ARMOR_OFF_SPEED_BONUS);
        mods.SprintSpeedModifier /= (1f + ARMORED_ARMOR_OFF_SPEED_BONUS);
        mods.EnergyRechargeModifier /= (1f + ARMORED_ARMOR_OFF_ENERGY_REGEN_BONUS);
    }
    else
    {
        // Was ON: remove energy regen penalty
        mods.EnergyRechargeModifier *= (1f + ARMORED_ARMOR_ON_ENERGY_REGEN_PENALTY);
    }
    
    // Apply new armor state effects
    if (!armorOn)
    {
        // Turning OFF: add speed and energy regen bonuses
        mods.RunSpeedModifier *= (1f + ARMORED_ARMOR_OFF_SPEED_BONUS);
        mods.SprintSpeedModifier *= (1f + ARMORED_ARMOR_OFF_SPEED_BONUS);
        mods.EnergyRechargeModifier *= (1f + ARMORED_ARMOR_OFF_ENERGY_REGEN_BONUS);
        
        // Set armor OFF profile
        player.SetProfile(new IProfile()
        {
            Gender = Gender.Male,
            Skin = new IProfileClothingItem("Normal", "Skin5", "ClothingLightGray"),
            Head = new IProfileClothingItem("Buzzcut", "ClothingLightGray"),
        });
    }
    else
    {
        // Turning ON: apply energy regen penalty
        mods.EnergyRechargeModifier /= (1f + ARMORED_ARMOR_ON_ENERGY_REGEN_PENALTY);
        
        // Set armor ON profile
        player.SetProfile(new IProfile()
        {
            Gender = Gender.Male,
            Skin = new IProfileClothingItem("Normal", "Skin5", "ClothingLightGray"),
            Head = new IProfileClothingItem("Buzzcut", "ClothingLightGray"),
            ChestUnder = new IProfileClothingItem("BodyArmor", "ClothingLightGray"),
            Hands = new IProfileClothingItem("Gloves", "ClothingLightGray"),
            Legs = new IProfileClothingItem("Pants", "ClothingLightGray"),
            Feet = new IProfileClothingItem("Boots", "ClothingLightGray"),
            Accesory = new IProfileClothingItem("ClownMakeup", "ClothingLightGray"),
        });
    }
    
    player.SetModifiers(mods);
    
    // Update armor state
    armoredTitanArmorOn[playerId] = armorOn;
}

private void CheckArmoredTitanArmor(IPlayer player, int playerId, float currentTime)
{
    // Only process if armor is ON
    if (!armoredTitanArmorOn.ContainsKey(playerId) || !armoredTitanArmorOn[playerId])
    {
        return;
    }
    
    // Check for front melee and projectile threats to apply damage immunity
    bool meleeThreat = IsArmoredFrontMeleeThreat(player, playerId);
    bool projThreat = IsArmoredFrontProjectileThreat(player, playerId);
    
    PlayerModifiers mods = player.GetModifiers();
    bool modsChanged = false;
    
    // Set damage modifiers based on threats
    float newMeleeDamageTaken = meleeThreat ? 0f : -2f; // 0 = immune, -2 = reset to default
    float newProjDamageTaken = projThreat ? 0f : -2f;
    
    if (mods.MeleeDamageTakenModifier != newMeleeDamageTaken)
    {
        mods.MeleeDamageTakenModifier = newMeleeDamageTaken;
        modsChanged = true;
    }
    
    if (mods.ProjectileDamageTakenModifier != newProjDamageTaken)
    {
        mods.ProjectileDamageTakenModifier = newProjDamageTaken;
        modsChanged = true;
    }
    
    if (modsChanged)
    {
        player.SetModifiers(mods);
    }
}

private void CheckArmoredTitanBotArmor(IPlayer player, int playerId, float currentTime)
{
    // Only for bots
    if (!player.IsBot) return;
    
    // Don't turn armor on while exhausted
    if (titanExhausted.ContainsKey(playerId) && titanExhausted[playerId]) return;
    
    // Check armor state periodically
    if (!armoredTitanLastArmorCheck.ContainsKey(playerId) || 
        currentTime - armoredTitanLastArmorCheck[playerId] >= ARMORED_ARMOR_ON_CHECK_INTERVAL)
    {
        armoredTitanLastArmorCheck[playerId] = currentTime;
        
        bool shouldArmorOn = false;
        
        // Check if target is close
        IObject target = player.GetBotTarget();
        if (target != null && !target.IsRemoved)
        {
            Vector2 playerPos = player.GetWorldPosition();
            Vector2 targetPos = target.GetWorldPosition();
            float distance = Vector2.Distance(playerPos, targetPos);
            
            if (distance <= ARMORED_ARMOR_ON_TRIGGER_DISTANCE)
            {
                shouldArmorOn = true;
            }
        }
        
        // Check if any enemy is aiming at this bot
        if (!shouldArmorOn)
        {
            IPlayer aimedBy = GetPlayerAimingAtBot(player, playerId);
            if (aimedBy != null)
            {
                shouldArmorOn = true;
            }
        }
        
        // Apply armor state if it needs to change
        bool currentArmorOn = armoredTitanArmorOn.ContainsKey(playerId) ? armoredTitanArmorOn[playerId] : true;
        if (currentArmorOn != shouldArmorOn)
        {
            ApplyArmoredTitanArmor(player, playerId, shouldArmorOn);
        }
    }
}

private void CheckArmoredTitanRush(IPlayer player, int playerId, float currentTime)
{
    // Only process if player is sprinting
    if (!player.IsSprinting) return;
    
    // Rush ability is only available when armor is ON
    bool armorOn = armoredTitanArmorOn.ContainsKey(playerId) ? armoredTitanArmorOn[playerId] : true;
    if (!armorOn) return;
    
    // Get titan stats
    PlayerModifiers titanMods = player.GetModifiers();
    float titanForce = GetPlayerForce(player);
    float titanHeight = GetPlayerHeight(player);
    float titanPower = titanForce * titanHeight;
    int titanFacing = player.FacingDirection;
    PlayerTeam titanTeam = player.GetTeam();
    
    // Get titan collision area
    Area titanArea = player.GetAABB();
    
    // Get hit tracking for this titan
    Dictionary<int, float> hitTimes = armoredTitanRushHitTimes.ContainsKey(playerId) ? 
                                      armoredTitanRushHitTimes[playerId] : 
                                      new Dictionary<int, float>();
    
    // Check all players for collisions
    IPlayer[] allPlayers = Game.GetPlayers();
    foreach (IPlayer target in allPlayers)
    {
        if (target == null || target.IsDead || target.UniqueID == playerId) continue;
        
        // Skip teammates (but Independent players have no teammates except themselves)
        PlayerTeam targetTeam = target.GetTeam();
        if (titanTeam != PlayerTeam.Independent && titanTeam == targetTeam) continue;
        
        // Check collision
        if (!titanArea.Intersects(target.GetAABB())) continue;
        
        int targetId = target.UniqueID;
        
        // Check cooldown
        if (hitTimes.ContainsKey(targetId) && currentTime - hitTimes[targetId] < ARMORED_RUSH_HIT_COOLDOWN)
        {
            continue;
        }
        
        // Record hit time
        hitTimes[targetId] = currentTime;
        
        // Calculate throw power
        float targetForce = GetPlayerForce(target);
        float targetHeight = GetPlayerHeight(target);
        float targetPower = targetForce * targetHeight;
        if (target.GetStrengthBoostTime() > 0)
        {
            targetPower *= 1.4f;
        }
        
        float power = (titanPower - (targetPower * ARMORED_RUSH_TARGET_FORCE_WEIGHT)) * ARMORED_RUSH_BALANCER_MOD;
        power = Math.Max(power, 0f);
        
        // Apply throw
        if (power > 0)
        {
            float velocity = power * ARMORED_RUSH_THROW_SCALE;
            target.SetLinearVelocity(new Vector2(titanFacing * velocity, velocity * ARMORED_RUSH_THROW_UP_RATIO));
            
            // Make player fall while being thrown
            QuickCommand(target, new PlayerCommand(PlayerCommandType.Fall));
        }
        
        // Apply damage
        float damage = ARMORED_RUSH_DAMAGE_BASE * titanMods.MeleeDamageDealtModifier;
        target.DealDamage(damage, playerId);
    }
    
    // Check all objects for collisions and throw them
    IObject[] allObjects = Game.GetObjectsByArea(titanArea);
    foreach (IObject obj in allObjects)
    {
        if (obj == null || obj.IsRemoved) continue;
        
        // Only throw destructible objects
        if (!obj.Destructable) continue;
        
        // Check collision
        if (!titanArea.Intersects(obj.GetAABB())) continue;
        
        // Skip the titan player itself
        if (obj.UniqueID == playerId) continue;
        
        string objName = obj.Name;
        
        // Skip background/non-physical objects (mirrors ODM script filter)
        if (objName.StartsWith("Bg") || objName.StartsWith("BG")) continue;
        if (objName.StartsWith("SoundArea")) continue;
        if (objName.Contains("Trigger") || objName.Contains("Spawn") ||
            objName.Contains("Marker")  || objName.Contains("Ladder") ||
            objName.Contains("Joint")) continue;
        
        // Skip objects under the titan (e.g. under feet/being stood on) as throwing them launches them up into the titan
        if (obj.GetWorldPosition().Y < titanArea.Bottom || obj.GetAABB().Top <= titanArea.Bottom + 4f) continue;
        
        // Only throw objects in front of titan in rush direction
        float objDx = obj.GetWorldPosition().X - player.GetWorldPosition().X;
        if (objDx != 0 && Math.Sign(objDx) != titanFacing) continue;
        
        // Skip player objects (players are handled separately)
        bool isPlayerObj = false;
        foreach (IPlayer p in allPlayers)
        {
            if (p != null && p.UniqueID == obj.UniqueID)
            {
                isPlayerObj = true;
                break;
            }
        }
        if (isPlayerObj) continue;
        
        int objId = obj.UniqueID;
        
        // Check cooldown
        if (hitTimes.ContainsKey(objId) && currentTime - hitTimes[objId] < ARMORED_RUSH_HIT_COOLDOWN)
        {
            continue;
        }
        
        // Record hit time
        hitTimes[objId] = currentTime;
        
        // Throw the object
        float throwVelocity = titanPower * ARMORED_RUSH_THROW_SCALE * ARMORED_RUSH_BALANCER_MOD;
        obj.SetLinearVelocity(new Vector2(titanFacing * throwVelocity, throwVelocity * ARMORED_RUSH_THROW_UP_RATIO));
        
        // Apply damage to object
        float objDamage = ARMORED_RUSH_DAMAGE_BASE * titanMods.MeleeDamageDealtModifier * 5f;
        obj.DealDamage(objDamage);
    }
    
    // Store updated hit times
    armoredTitanRushHitTimes[playerId] = hitTimes;
}

private void CheckArmoredTitanBotRush(IPlayer player, int playerId, float currentTime)
{
    // Only for bots
    if (!player.IsBot) return;
    
    // Rush ability is only available when armor is ON
    bool armorOn = armoredTitanArmorOn.ContainsKey(playerId) ? armoredTitanArmorOn[playerId] : true;
    if (!armorOn)
    {
        if (armoredTitanIsRushing.ContainsKey(playerId))
            armoredTitanIsRushing[playerId] = false;
        return;
    }
    
    PlayerModifiers mods = player.GetModifiers();
    float energyPercent = mods.CurrentEnergy / (float)mods.MaxEnergy;
    
    // Check if currently rushing
    bool isRushing = armoredTitanIsRushing.ContainsKey(playerId) ? armoredTitanIsRushing[playerId] : false;
    
    if (isRushing)
    {
        // Check abort conditions: energy falls below 20%
        if (energyPercent < ARMORED_BOT_RUSH_ABORT_ENERGY)
        {
            // Abort rush
            armoredTitanIsRushing[playerId] = false;
            return;
        }
        
        // Continue rushing (movement handled by game AI)
        return;
    }
    
    // Check trigger conditions: energy > 80% and multiple enemies in same direction
    if (energyPercent < ARMORED_BOT_RUSH_ENERGY_THRESHOLD) return;
    
    // Count enemies in facing direction within distance
    Vector2 titanPos = player.GetWorldPosition();
    int titanFacing = player.FacingDirection;
    PlayerTeam titanTeam = player.GetTeam();
    int enemyCount = 0;
    
    IPlayer[] allPlayers = Game.GetPlayers();
    foreach (IPlayer otherPlayer in allPlayers)
    {
        if (otherPlayer == null || otherPlayer.IsDead || otherPlayer.UniqueID == playerId) continue;
        
        PlayerTeam otherTeam = otherPlayer.GetTeam();
        if (otherTeam == titanTeam || otherTeam == PlayerTeam.Independent) continue;
        if (IsProtectedByFormerTeammatePureTitan(player, otherPlayer)) continue;
        
        Vector2 otherPos = otherPlayer.GetWorldPosition();
        float distance = Vector2.Distance(titanPos, otherPos);
        
        if (distance > ARMORED_BOT_RUSH_CHECK_DISTANCE) continue;
        
        // Check if in facing direction
        float dx = otherPos.X - titanPos.X;
        if (Math.Sign(dx) == titanFacing)
        {
            enemyCount++;
        }
    }
    
    // Trigger rush if enough enemies
    if (enemyCount >= ARMORED_BOT_RUSH_MIN_ENEMIES)
    {
        armoredTitanIsRushing[playerId] = true;
        
        // Command bot to sprint (use Fall as proxy since StartSprinting doesn't exist)
        // Bot AI will handle sprinting behavior naturally when chasing targets
    }
}

private void TryActivateBotStrengthBoost(IPlayer player, int playerId)
{
    if (player.CurrentPowerupItem.WeaponItem != WeaponItem.STRENGTHBOOST) return;
    if (player.GetStrengthBoostTime() > 0) return;
    if (titanPlayers.ContainsKey(playerId)) return;
    
    // Extra trigger for Cart Titan bot owner: if any ally has < 25% HP, transform immediately!
    if (assignedTitanPowers.ContainsKey(playerId) && assignedTitanPowers[playerId] == TitanType.Cart)
    {
        PlayerTeam myTeam = player.GetTeam();
        foreach (IPlayer ally in Game.GetPlayers())
        {
            if (ally == null || ally.IsDead || ally.IsRemoved || ally.UniqueID == playerId) continue;
            if (myTeam != PlayerTeam.Independent && ally.GetTeam() != myTeam) continue;
            
            PlayerModifiers aMods = ally.GetModifiers();
            float allyMaxHp = aMods.MaxHealth > 0 ? (float)aMods.MaxHealth : 100f;
            float hpPct = (float)ally.GetHealth() / allyMaxHp;
            if (hpPct < 0.25f)
            {
                QuickCommand(player, new PlayerCommand(PlayerCommandType.DrawPowerup));
                return;
            }
        }
    }
    
    PlayerModifiers mods = player.GetModifiers();
    float currentHp = player.GetHealth();
    float maxHp = mods.MaxHealth;
    float hpPercent = (maxHp > 0) ? (currentHp / maxHp) : 1f;
    hpPercent = Math.Max(0f, Math.Min(1f, hpPercent));
    
    // HP 100% to 0% = activate 0% to 100%
    float activationChance = 1f - hpPercent;
    
    if (rnd.NextDouble() < activationChance)
    {
        QuickCommand(player, new PlayerCommand(PlayerCommandType.DrawPowerup));
    }
}

private void CheckBotStrengthBoostActivation(IPlayer player, int playerId, float currentTime)
{
    if (!player.IsBot || player.IsDead) return;
    
    // Check periodically
    if (!botLastStrengthBoostCheck.ContainsKey(playerId) || currentTime - botLastStrengthBoostCheck[playerId] >= BOT_STRENGTH_BOOST_CHECK_INTERVAL)
    {
        botLastStrengthBoostCheck[playerId] = currentTime;
        TryActivateBotStrengthBoost(player, playerId);
    }
}

private void OnTitanFalling(IPlayer titan)
{
    Vector2 titanPos = titan.GetWorldPosition();
    
    // Camera shake while falling
    Game.PlayEffect(EffectName.CameraShaker, titanPos);
    
    // Make nearby non-titan players fall
    MakeNearbyPlayersFall(titanPos, FALL_IMPACT_RADIUS, titan.UniqueID);
}

private void CheckTitanExhaustion(IPlayer titan, int titanId)
{
    if (titan == null || titan.IsDead || titan.IsRemoved) return;
    
    PlayerModifiers mods = titan.GetModifiers();
    
    // Initialize exhaustion state if not tracked
    if (!titanExhausted.ContainsKey(titanId))
    {
        titanExhausted[titanId] = false;
    }
    
    bool isExhausted = titanExhausted[titanId];
    bool hasNoEnergy = mods.CurrentEnergy <= 0;
    float currentTime = Game.TotalElapsedRealTime;
    
    // Titan just ran out of energy
    if (hasNoEnergy && !isExhausted)
    {
        // Disable input temporarily for all titans
        titan.SetInputEnabled(false);
        
        // Humanoid titans (all except Pure) also crouch while exhausted
        bool isHumanoid = titanPlayers.ContainsKey(titanId) && titanPlayers[titanId] != TitanType.Pure;
        if (isHumanoid)
        {
            titan.AddCommand(new PlayerCommand(PlayerCommandType.StartCrouch));
        }
        
        titanExhausted[titanId] = true;
        
        // Turn off armor if Armored Titan
        if (titanPlayers.ContainsKey(titanId) && titanPlayers[titanId] == TitanType.Armored)
        {
            ApplyArmoredTitanArmor(titan, titanId, false);
        }
        
        // Set recovery time
        titanExhaustionRecoverTime[titanId] = currentTime + TITAN_EXHAUSTION_DURATION;
    }
    // Check if titan has finished exhaustion period
    else if (isExhausted && currentTime >= titanExhaustionRecoverTime[titanId])
    {
        // If humanoid titan, stop crouching
        bool isHumanoid = titanPlayers.ContainsKey(titanId) && titanPlayers[titanId] != TitanType.Pure;
        if (isHumanoid)
        {
            titan.AddCommand(new PlayerCommand(PlayerCommandType.StopCrouch));
        }
        
        // Re-enable input
        titan.SetInputEnabled(true);
        
        // Restore energy to full
        mods.CurrentEnergy = mods.MaxEnergy;
        titan.SetModifiers(mods);
        
        titanExhausted[titanId] = false;
    }
}

private void CheckPureTitanBotMeleeActions(IPlayer player, int playerId)
{
    IObject targetObj = player.GetBotTarget();
    IPlayer targetPlayer = targetObj as IPlayer;
    bool targetIsPureTitan = targetPlayer != null &&
                             !targetPlayer.IsDead &&
                             !targetPlayer.IsRemoved &&
                             titanPlayers.ContainsKey(targetPlayer.UniqueID) &&
                             titanPlayers[targetPlayer.UniqueID] == TitanType.Pure;
    
    bool lastState;
    if (pureTitanBotAttackingPure.TryGetValue(playerId, out lastState) && lastState == targetIsPureTitan)
        return;
    
    pureTitanBotAttackingPure[playerId] = targetIsPureTitan;
    
    BotBehaviorSet bS = player.GetBotBehaviorSet();
    if (bS == null) return;
    
    BotMeleeActions meleeActions = new BotMeleeActions();
    if (targetIsPureTitan)
    {
        meleeActions.Attack = 80;
        meleeActions.Grab = 20;
        meleeActions.Wait = 0;
    }
    else
    {
        meleeActions.Attack = 0;
        meleeActions.Grab = 100;
        meleeActions.Wait = 0;
    }
    bS.SetMeleeActionsAll(meleeActions);
    player.SetBotBehaviorSet(bS);
}

private void CheckTitanGrabDamage(IPlayer titan, int titanId)
{
    if (titan == null || titan.IsDead) return;
    
    // Verify this player is actually a Pure Titan or Jaw Titan before applying grab damage
    // Attack Titans don't have grab damage ability
    if (!titanPlayers.ContainsKey(titanId))
    {
        return;
    }
    
    TitanType titanType = titanPlayers[titanId];
    if (titanType != TitanType.Pure && titanType != TitanType.Jaw)
    {
        // Clean up any leftover grab data if this titan was previously Pure/Jaw and transformed
        if (titanGrabDamage.ContainsKey(titanId))
        {
            titanGrabDamage.Remove(titanId);
        }
        return;
    }
    
    float currentTime = Game.TotalElapsedRealTime;
    
    // Check all players to find who the titan is grabbing
    IPlayer[] allPlayers = Game.GetPlayers();
    IPlayer currentVictim = null;
    
    foreach (IPlayer player in allPlayers)
    {
        if (player == null || player.IsDead || player.UniqueID == titanId) continue;
        
        // Check if this player is caught in a grab specifically by THIS titan
        if (player.IsCaughtByPlayerInGrab && player.CaughtByPlayerInGrabID == titanId)
        {
            currentVictim = player;
            break;
        }
    }
    
    // Initialize or update grab damage tracking
    if (!titanGrabDamage.ContainsKey(titanId))
    {
        if (currentVictim == null) return; // No victim, no tracking needed
        
        // Disable titan's (attacker's) input when grabbing (only for bots)
        if (titan.IsBot)
        {
            DisableTitanInput(titan);
        }
        
        // Get titan's melee damage modifier
        PlayerModifiers titanMods = titan.GetModifiers();
        float titanMeleeDamage = titanMods.MeleeDamageDealtModifier;
        
        // Initialize grab damage data - start damaging immediately (0s delay)
        titanGrabDamage[titanId] = new GrabDamageData()
        {
            Victim = currentVictim,
            NextDamageTime = currentTime, // Start damage immediately
            NextBloodEffectTime = currentTime, // Initialize blood effect timer
            TitanMeleeDamage = titanMeleeDamage
        };
    }
    else
    {
        GrabDamageData grabData = titanGrabDamage[titanId];
        
        // Check if victim changed or grab ended
        if (currentVictim == null || currentVictim.UniqueID != grabData.Victim?.UniqueID)
        {
            // Re-enable titan's (attacker's) input when grab ends (only for bots)
            if (titan.IsBot)
            {
                EnableTitanInput(titan);
            }
            
            // Grab ended or victim changed, reset tracking
            if (currentVictim != null)
            {
                // New victim - start damaging immediately and disable titan's input again (only for bots)
                if (titan.IsBot)
                {
                    DisableTitanInput(titan);
                }
                
                PlayerModifiers titanMods = titan.GetModifiers();
                grabData.Victim = currentVictim;
                grabData.NextDamageTime = currentTime; // Start damage immediately
                grabData.NextBloodEffectTime = currentTime; // Initialize blood effect timer
                grabData.TitanMeleeDamage = titanMods.MeleeDamageDealtModifier;
            }
            else
            {
                // No victim, remove tracking
                titanGrabDamage.Remove(titanId);
            }
            return;
        }
        
        // Apply damage if it's time
        if (currentTime >= grabData.NextDamageTime)
        {
            // Calculate damage: 7 * titanMeleeDamage * 0.15 per 50ms
            float damagePerInterval = GRAB_DAMAGE_BASE * grabData.TitanMeleeDamage * GRAB_DAMAGE_MULTIPLIER;
            
            // Check victim health before dealing damage
            PlayerModifiers victimMods = grabData.Victim.GetModifiers();
            bool willDie = victimMods.CurrentHealth <= damagePerInterval;
            
            // Deal damage with source ID (OnPlayerDamage will handle armor blocking automatically)
            grabData.Victim.DealDamage(damagePerInterval, titanId);
            
            // Pure Titan health restoration: heal for half the damage dealt
            if (titanPlayers.ContainsKey(titanId) && titanPlayers[titanId] == TitanType.Pure)
            {
                PlayerModifiers titanMods = titan.GetModifiers();
                float healAmount = damagePerInterval;
                titanMods.CurrentHealth = Math.Min(titanMods.MaxHealth, titanMods.CurrentHealth + healAmount);
                titan.SetModifiers(titanMods);
            }
            
            // Play blood effect on victim (only once per second)
            if (currentTime >= grabData.NextBloodEffectTime)
            {
                Vector2 victimPos = grabData.Victim.GetWorldPosition();
                Game.PlayEffect(EffectName.Blood, victimPos);
                grabData.NextBloodEffectTime = currentTime + GRAB_BLOOD_EFFECT_INTERVAL;
            }
            
            // If victim died from grab damage, gib them and re-enable titan's input (only for bots)
            if (willDie && grabData.Victim.IsDead)
            {
                // Track this gib for power extraction (only if victim has humanoid titan power)
                int victimId = grabData.Victim.UniqueID;
                if (assignedTitanPowers.ContainsKey(victimId))
                {
                    TitanType victimPower = assignedTitanPowers[victimId];
                    // Only track if victim had humanoid power and killer is Pure Titan (currently transformed)
                    if (victimPower != TitanType.Pure && titanPlayers.ContainsKey(titanId) && titanPlayers[titanId] == TitanType.Pure)
                    {
                        gibbedByPureTitan[victimId] = titanId;
                        Game.ShowChatMessage("Pure Titan grab gib detected! Victim: " + grabData.Victim.Name, Color.Yellow);
                    }
                }
                
                grabData.Victim.Gib();
                
                if (titan.IsBot)
                {
                    EnableTitanInput(titan);
                }
            }
            
            // Update next damage time
            grabData.NextDamageTime = currentTime + GRAB_DAMAGE_INTERVAL;
        }
    }
}

private void DisableTitanInput(IPlayer titan)
{
    if (titan == null || titan.IsDead) return;
    
    int titanId = titan.UniqueID;
    
    // Check if input is already disabled
    if (titanInputDisabled.ContainsKey(titanId) && titanInputDisabled[titanId])
    {
        return; // Already disabled
    }
    
    // Disable input
    titan.SetInputEnabled(false);
    titanInputDisabled[titanId] = true;
}

private void EnableTitanInput(IPlayer titan)
{
    if (titan == null) return;
    
    int titanId = titan.UniqueID;
    
    // Check if input was disabled by us
    if (!titanInputDisabled.ContainsKey(titanId) || !titanInputDisabled[titanId])
    {
        return; // We didn't disable it
    }
    
    // Re-enable input
    if (!titan.IsRemoved)
    {
        titan.SetInputEnabled(true);
    }
    titanInputDisabled[titanId] = false;
}

private void UpdateTitanPlayersStorage()
{
    // Create a comma-separated list of titan player IDs
    List<string> titanIds = new List<string>();
    
    foreach (var kvp in titanPlayers)
    {
        titanIds.Add(kvp.Key.ToString());
    }
    
    string titanPlayerList = string.Join(",", titanIds.ToArray());
    
    // Update shared storage
    IScriptStorage storage = Game.GetSharedStorage("TitanODMSync");
    storage.SetItem("TITAN_PLAYERS", titanPlayerList);
}

// Helper method to detect which player (if any) is being aimed at using raycast
private IPlayer GetAimedPlayer(IPlayer shooter)
{
    if (shooter == null || shooter.IsDead || !shooter.IsManualAiming) return null;
    
    // Get aim ray starting point and direction
    Vector2 start, dir;
    if (!shooter.GetWeaponMuzzleInfo(out start, out dir))
    {
        // No weapon drawn: fall back to player position + AimVector
        start = shooter.GetWorldPosition();
        dir = shooter.AimVector;
    }
    
    // Normalize direction vector to ensure consistent ray length
    float dirLength = (float)Math.Sqrt(dir.X * dir.X + dir.Y * dir.Y);
    if (dirLength > 0)
    {
        dir = new Vector2(dir.X / dirLength, dir.Y / dirLength);
    }
    
    // Cast ray to detect what the player is aiming at
    RayCastInput input = new RayCastInput(false);
    Vector2 end = start + dir * AIM_DETECTION_RANGE;
    RayCastResult[] results = Game.RayCast(start, end, input);

    // Check results for player hits
    foreach (RayCastResult r in results)
    {
        if (!r.Hit || !r.IsPlayer) continue;
        IPlayer hitPlayer = r.HitObject as IPlayer;
        if (hitPlayer != null && hitPlayer.UniqueID != shooter.UniqueID)
        {
            return hitPlayer;
        }
    }
    
    return null;
}

// Helper method for Armored Titan bot armor check
private IPlayer GetPlayerAimingAtBot(IPlayer bot, int botId)
{
    PlayerTeam botTeam = bot.GetTeam();
    IPlayer[] allPlayers = Game.GetPlayers();
    
    foreach (IPlayer otherPlayer in allPlayers)
    {
        if (otherPlayer == null || otherPlayer.IsDead || otherPlayer.UniqueID == botId) continue;
        
        PlayerTeam otherTeam = otherPlayer.GetTeam();
        if (otherTeam == botTeam || otherTeam == PlayerTeam.Independent) continue;
        
        IPlayer aimedTarget = GetAimedPlayer(otherPlayer);
        if (aimedTarget != null && aimedTarget.UniqueID == botId)
        {
            return otherPlayer;
        }
    }
    
    return null;
}

// Helper method to check if two players are allies / on the same team
private bool IsTeammate(IPlayer p1, IPlayer p2)
{
    if (p1 == null || p2 == null) return false;
    if (p1.UniqueID == p2.UniqueID) return true;
    PlayerTeam t1 = p1.GetTeam();
    PlayerTeam t2 = p2.GetTeam();
    return t1 != PlayerTeam.Independent && t1 == t2;
}

// Helper methods for Armored Titan force/height calculation
private float GetPlayerForce(IPlayer player)
{
    float force = player.GetModifiers().MeleeForceModifier;
    return (force < 0) ? 1f : force; // -1/-2 = unset, treat as default 1
}

private float GetPlayerHeight(IPlayer player)
{
    float size = player.GetModifiers().SizeModifier;
    return (size < 0) ? 1f : size; // -1/-2 = unset, treat as default 1
}

// Helper method to check if a projectile hit is hitting the front of Armored Titan
private bool IsArmoredFrontProjectileHit(IPlayer armoredTitan, IProjectile projectile, Vector2 hitPosition)
{
    if (armoredTitan == null || projectile == null) return false;
    
    int facing = armoredTitan.FacingDirection; // -1 (left) or +1 (right)
    float dirX = projectile.Direction.X;
    
    // If the projectile is moving horizontally
    if (Math.Abs(dirX) > 0.01f)
    {
        // Moving toward the front face of the titan means dirX and facing have opposite signs
        return (dirX * facing) < 0f;
    }
    
    // For purely vertical projectiles, check hit position relative to titan center
    Vector2 titanPos = armoredTitan.GetWorldPosition();
    float forwardDistance = (hitPosition.X - titanPos.X) * facing;
    return forwardDistance > 0f;
}

// Helper method to check if point is in front of Armored Titan
private bool IsArmoredInFront(IPlayer armoredTitan, Vector2 point)
{
    Vector2 titanPos = armoredTitan.GetWorldPosition();
    int facing = armoredTitan.FacingDirection; // -1 (left) or +1 (right)
    float dx = point.X - titanPos.X;

    // Positive = in front of the titan, negative = behind it
    float forwardDistance = dx * facing;
    // In front, OR only slightly behind (attacker just passed the titan)
    return forwardDistance >= -10f;
}

// Helper method to check for front melee threat
private bool IsArmoredFrontMeleeThreat(IPlayer armoredTitan, int armoredTitanId)
{
    Vector2 titanPos = armoredTitan.GetWorldPosition();
    IPlayer[] allPlayers = Game.GetPlayers();
    
    foreach (IPlayer enemy in allPlayers)
    {
        if (enemy == null || enemy.IsDead || enemy.UniqueID == armoredTitanId) continue;
        if (!enemy.IsMeleeAttacking && !enemy.IsKicking) continue;
        
        Vector2 enemyPos = enemy.GetWorldPosition();
        Vector2 d = enemyPos - titanPos;
        
        if (Math.Abs(d.X) <= ARMORED_MELEE_RANGE && 
            Math.Abs(d.Y) <= ARMORED_MELEE_Y_TOLERANCE && 
            IsArmoredInFront(armoredTitan, enemyPos))
        {
            return true;
        }
    }
    
    return false;
}

// Helper method to check for front projectile threat
private bool IsArmoredFrontProjectileThreat(IPlayer armoredTitan, int armoredTitanId)
{
    Vector2 titanPos = armoredTitan.GetWorldPosition();
    Area titanArea = armoredTitan.GetAABB();
    int facing = armoredTitan.FacingDirection;
    
    IProjectile[] projectiles = Game.GetProjectiles();
    
    foreach (IProjectile proj in projectiles)
    {
        if (proj == null || proj.IsRemoved) continue;
        if (proj.InitialOwnerPlayerID == armoredTitanId) continue; // Ignore own projectiles
        
        Vector2 projPos = proj.Position;
        Vector2 projVel = proj.Velocity;
        
        // Predict next position
        Vector2 nextPos = projPos + projVel * ARMORED_PROJ_LOOKAHEAD_SEC;
        
        // Check if projectile is moving toward titan
        bool movingToward = Math.Sign(projVel.X) == -facing;
        
        if (movingToward && 
            IsArmoredInFront(armoredTitan, projPos) &&
            nextPos.X >= titanArea.Left && nextPos.X <= titanArea.Right)
        {
            return true;
        }
    }
    
    return false;
}

private void CheckHumanDetach(IPlayer player, int playerId, float currentTime)
{
    if (player.KeyPressed(VirtualKey.WALKING))
    {
        if (!walkKeyPressStartTime.ContainsKey(playerId))
        {
            walkKeyPressStartTime[playerId] = currentTime;
        }
        else if (currentTime - walkKeyPressStartTime[playerId] >= HUMAN_DETACH_HOLD_TIME)
        {
            walkKeyPressStartTime.Remove(playerId);
            DetachTitan(player, playerId);
        }
    }
    else
    {
        if (walkKeyPressStartTime.ContainsKey(playerId))
        {
            walkKeyPressStartTime.Remove(playerId);
        }
    }
}

private void CheckBotDetach(IPlayer player, int playerId, float currentTime)
{
    // Prevent detach if not a titan or if Pure Titan
    if (!titanPlayers.ContainsKey(playerId) || titanPlayers[playerId] == TitanType.Pure)
    {
        return;
    }

    // Periodic check
    if (botLastDetachCheck.ContainsKey(playerId) && currentTime - botLastDetachCheck[playerId] < BOT_DETACH_CHECK_INTERVAL)
    {
        return;
    }
    botLastDetachCheck[playerId] = currentTime;
    
    PlayerModifiers mods = player.GetModifiers();
    
    // Check if this titan is strength boosted (any titan type, regardless of size)
    bool isStrengthBoosted = player.IsStrengthBoostActive || player.GetStrengthBoostTime() > 0;
    
    float hpPercent;
    
    // When strength boosted, only consider detach when boost health is active; do not detach on first (regular) HP
    if (isStrengthBoosted)
    {
        // If boost health has not activated yet, titan is still on first HP bar - do not detach
        if (!player.IsBoostHealthActive)
        {
            return;
        }
        
        // Use boost health percentage for detach calculation
        float boostHealth = player.GetBoostHealth();
        float maxBoostHealth = 100f; // Boost health max is 100
        hpPercent = (maxBoostHealth > 0) ? (boostHealth / maxBoostHealth) : 1f;
    }
    else
    {
        // Use regular health percentage
        hpPercent = (mods.MaxHealth > 0) ? ((float)mods.CurrentHealth / mods.MaxHealth) : 1f;
    }
    
    hpPercent = Math.Max(0f, Math.Min(1f, hpPercent));
    
    // Only consider detach when HP is between 15% and 5%
    if (hpPercent > BOT_DETACH_HP_HIGH || hpPercent <= 0f) return;
    
    // Calculate detach chance: linearly interpolate from 20% at 15% HP to 90% at 5% HP
    float detachChance;
    if (hpPercent <= BOT_DETACH_HP_LOW)
    {
        detachChance = BOT_DETACH_CHANCE_MAX; // 90% at 5% or below
    }
    else
    {
        // Interpolate: as HP goes from 15% down to 5%, chance goes from 20% up to 90%
        float t = (BOT_DETACH_HP_HIGH - hpPercent) / (BOT_DETACH_HP_HIGH - BOT_DETACH_HP_LOW);
        detachChance = BOT_DETACH_CHANCE_MIN + (BOT_DETACH_CHANCE_MAX - BOT_DETACH_CHANCE_MIN) * t;
    }
    
    if (rnd.NextDouble() < detachChance)
    {
        DetachTitan(player, playerId);
    }
}

private void DetachTitan(IPlayer titanPlayer, int titanPlayerId, bool forcePure = false)
{
    // Prevent detach if not a titan or if Pure Titan (unless forced)
    if (!titanPlayers.ContainsKey(titanPlayerId)) return;
    if (!forcePure && titanPlayers[titanPlayerId] == TitanType.Pure) return;
    
    walkKeyPressStartTime.Remove(titanPlayerId);
    
    Vector2 titanPos = titanPlayer.GetWorldPosition();
    int titanFacing = titanPlayer.FacingDirection;
    PlayerTeam titanTeam = originalTeams.ContainsKey(titanPlayerId) ? originalTeams[titanPlayerId] : titanPlayer.GetTeam();
    bool isBot = titanPlayer.IsBot;
    string playerName = titanPlayer.Name;
    
    // Get original profile and modifiers (human form)
    IProfile humanProfile = originalProfiles.ContainsKey(titanPlayerId) ? originalProfiles[titanPlayerId] : titanPlayer.GetProfile();
    PlayerModifiers humanMods = originalModifiers.ContainsKey(titanPlayerId) ? originalModifiers[titanPlayerId] : new PlayerModifiers();
    
    // Get original bot behaviors
    BotBehavior humanBotBehavior = originalBotBehaviors.ContainsKey(titanPlayerId) ? originalBotBehaviors[titanPlayerId] : new BotBehavior(true, PredefinedAIType.BotA);
    BotBehaviorSet humanBotBehaviorSet = originalBotBehaviorSets.ContainsKey(titanPlayerId) ? originalBotBehaviorSets[titanPlayerId] : null;
    
    // Get user controller (for human players) before anything happens
    IUser user = titanPlayer.GetUser();
    
    // Play detransformation effects at titan position
    Game.PlayEffect(EffectName.Steam, titanPos);
    Game.PlayEffect(EffectName.Steam, titanPos);
    Game.PlaySound("BarrelDestroyed", titanPos);
    
    // Remove old label immediately so it doesn't float above the corpse
    if (titanTypeLabels.ContainsKey(titanPlayerId))
    {
        IObjectText label = titanTypeLabels[titanPlayerId];
        if (label != null && !label.IsRemoved)
        {
            label.Remove();
        }
        titanTypeLabels.Remove(titanPlayerId);
    }
    
    // Preserve assigned titan power
    TitanType power = TitanType.Pure;
    bool hasPower = false;
    if (assignedTitanPowers.ContainsKey(titanPlayerId))
    {
        power = assignedTitanPowers[titanPlayerId];
        hasPower = true;
        assignedTitanPowers.Remove(titanPlayerId);
    }
    
    // Record titan body before CleanupTitanData removes it from titanPlayers
    NurseRecordTitanBody(titanPlayer);
    NurseStartRespawn(titanPlayerId);
    
    // Clean up all titan tracking data for this player BEFORE killing
    CleanupTitanData(titanPlayerId);
    
    // Update shared storage immediately to notify odm.cs that titan is dead
    UpdateTitanPlayersStorage();
    
    // Prevent the game from declaring round-over during the 1500ms spawn delay
    // Use the same SuperDSCoopSync storage/keys as SuperDS.cs so CoopGameOver.cs handles it automatically
    Game.AutoVictoryConditionEnabled = false;
    IScriptStorage detachStorage = Game.GetSharedStorage("SuperDSCoopSync");
    detachStorage.SetItem("P2_SPLITTING", true);
    detachStorage.SetItem("P2_SPLIT_TIME", Game.TotalElapsedGameTime + 3000f); // 3s buffer
    
    // Kill the titan player immediately (leaving the titan corpse on the ground to steam)
    titanPlayer.Kill();
    
    // Show detach message
    Game.ShowChatMessage(playerName + " has detached from their Titan form!", Color.Cyan);
    
    // The detransformed human spawns after 1500ms of the titan body being killed
    Events.UpdateCallback.Start((float dt) =>
    {
        // Calculate ground position where corpse landed
        Vector2 corpsePos = (titanPlayer != null) ? titanPlayer.GetWorldPosition() : titanPos;
        Area corpseArea = (titanPlayer != null) ? titanPlayer.GetAABB() : new Area(corpsePos.Y + 10f, corpsePos.X - 10f, corpsePos.Y - 10f, corpsePos.X + 10f);
        Vector2 spawnPos = corpsePos;
        
        if (titanPlayer != null && titanPlayer.IsOnGround)
        {
            spawnPos = new Vector2(corpsePos.X, corpseArea.Bottom + 10f);
        }
        else
        {
            RayCastInput rcInput = new RayCastInput(true)
            {
                ClosestHitOnly = true,
                MaskBits = 0x0001,
                FilterOnMaskBits = true
            };
            RayCastResult[] hits = Game.RayCast(corpsePos, corpsePos - new Vector2(0f, 200f), rcInput);
            if (hits.Length > 0 && hits[0].Hit)
            {
                spawnPos = new Vector2(corpsePos.X, hits[0].Position.Y + 10f);
            }
            else
            {
                spawnPos = new Vector2(corpsePos.X, corpseArea.Bottom + 10f);
            }
        }
        
        // Steam effect at spawn position
        Game.PlayEffect(EffectName.Steam, spawnPos);
        
        // Fire the trigger itself to spawn the player with the zombie emerging animation
        IPlayer humanPlayer = null;
        if (zombieSpawnTrigger != null)
        {
            zombieSpawnTrigger.SetWorldPosition(spawnPos);
            zombieSpawnTrigger.SetFaceDirection(titanFacing);
            zombieSpawnTrigger.SetEnabled(true);
            zombieSpawnTrigger.Trigger();
            humanPlayer = zombieSpawnTrigger.GetLastCreatedPlayer();
        }
        if (humanPlayer == null)
        {
            humanPlayer = Game.CreatePlayer(spawnPos);
        }
        if (humanPlayer == null)
        {
            return;
        }
        
        int humanPlayerId = humanPlayer.UniqueID;
        NurseLink(titanPlayerId, humanPlayerId);
        
        // Set team
        humanPlayer.SetTeam(titanTeam);
        
        // Set the human profile
        humanPlayer.SetProfile(humanProfile);
        
        // Set bot name if bot
        if (isBot)
        {
            humanPlayer.SetBotName(playerName);
        }
        
        // Re-attach user controller for human players (temporarily disable input so emerging animation plays without key interruption)
        if (user != null)
        {
            humanPlayer.SetUser(user);
            humanPlayer.SetInputEnabled(false);
        }
        
        // Set full HP and full energy from original modifiers
        if (humanMods.MaxHealth <= 0) humanMods.MaxHealth = 100;
        if (humanMods.MaxEnergy <= 0) humanMods.MaxEnergy = 100;
        humanMods.CurrentHealth = humanMods.MaxHealth;
        humanMods.CurrentEnergy = humanMods.MaxEnergy;
        humanPlayer.SetModifiers(humanMods);
        
        // Set facing direction directly without queuing a command that could cancel the emergence animation
        humanPlayer.SetFaceDirection(titanFacing);
        
        // After 1000ms, restore the real behavior for both bots and human players
        Events.UpdateCallback.Start((float dt2) =>
        {
            if (humanPlayer == null || humanPlayer.IsDead || humanPlayer.IsRemoved) return;
            
            if (isBot)
            {
                humanPlayer.SetInputEnabled(true);
                humanPlayer.AddCommand(new PlayerCommand(PlayerCommandType.StopCrouch));
                
                BotBehavior botBeh = humanBotBehavior;
                if (botBeh == null || !botBeh.Active || botBeh.PredefinedAI == PredefinedAIType.None)
                {
                    botBeh = new BotBehavior(true, PredefinedAIType.BotA);
                }
                humanPlayer.SetBotBehavior(botBeh);
                humanPlayer.SetBotBehaviorActive(true);
                
                BotBehaviorSet bS = humanBotBehaviorSet ?? humanPlayer.GetBotBehaviorSet() ?? BotBehaviorSet.GetBotBehaviorPredefinedSet(botBeh.PredefinedAI);
                if (bS == null) bS = new BotBehaviorSet();
                bS.PowerupUsage = true;
                humanPlayer.SetBotBehaviorSet(bS);
                
                configuredBotPowerupUsage.Remove(humanPlayerId);
            }
            else
            {
                humanPlayer.SetBotBehavior(new BotBehavior(false, PredefinedAIType.None));
                humanPlayer.SetBotBehaviorActive(false);
                if (user != null)
                {
                    humanPlayer.SetUser(user);
                    humanPlayer.SetInputEnabled(true);
                    humanPlayer.AddCommand(new PlayerCommand(PlayerCommandType.StopCrouch));
                }
            }
        }, 1000, 1);
        
        // Re-enable auto-victory now that the human player has spawned successfully
        Game.AutoVictoryConditionEnabled = true;
        IScriptStorage postDetachStorage = Game.GetSharedStorage("SuperDSCoopSync");
        postDetachStorage.SetItem("P2_SPLITTING", false);
        
        // Mark as already given startup strength boost so they don't immediately get another one
        givenStartupStrengthBoost.Add(humanPlayerId);
        
        // Transfer assigned power to the new player ID
        if (hasPower)
        {
            assignedTitanPowers[humanPlayerId] = power;
            
            // Update label for the new player
            CreateLabelForPlayer(humanPlayer, humanPlayerId, power);
        }
        
        // Clean up old original data references
        originalProfiles.Remove(titanPlayerId);
        originalModifiers.Remove(titanPlayerId);
        originalTeams.Remove(titanPlayerId);
        originalBotBehaviors.Remove(titanPlayerId);
        originalBotBehaviorSets.Remove(titanPlayerId);
        
        // Update name mapping
        playerNameToId[playerName] = humanPlayerId;
        playerIdToName[humanPlayerId] = playerName;
        
        // Allow the bot to seek and pick up powerups (strength boost) after detransforming
        if (isBot)
        {
            configuredBotPowerupUsage.Remove(humanPlayerId);
            BotBehaviorSet bS = humanPlayer.GetBotBehaviorSet();
            if (bS != null)
            {
                bS.PowerupUsage = true;
                humanPlayer.SetBotBehaviorSet(bS);
            }
        }
        
        // Save updated powers
        SaveAssignedPowersToStorage();
    }, DETACH_SPAWN_DELAY_MS, 1);
}

private void CleanupTitanData(int titanPlayerId)
{
    // Remove from titan players list
    titanPlayers.Remove(titanPlayerId);
    
    // Clean up common titan data
    titanSizes.Remove(titanPlayerId);
    titanGrabDamage.Remove(titanPlayerId);
    titanInputDisabled.Remove(titanPlayerId);
    titanExhausted.Remove(titanPlayerId);
    titanExhaustionRecoverTime.Remove(titanPlayerId);
    playerWasOnGround.Remove(titanPlayerId);
    playerHadStrengthBoost.Remove(titanPlayerId);
    
    // Clean up Attack Titan data
    attackTitanHardeningMode.Remove(titanPlayerId);
    attackTitanHardeningEnergyCost.Remove(titanPlayerId);
    attackTitanLastMeleeTime.Remove(titanPlayerId);
    attackTitanLastDefensiveCheck.Remove(titanPlayerId);
    attackTitanSlowmoEndTime.Remove(titanPlayerId);
    attackTitanPunchCount.Remove(titanPlayerId);
    attackTitanLastPunchTime.Remove(titanPlayerId);
    attackTitanDefensiveBaseMaxHP.Remove(titanPlayerId);
    
    // Clean up Jaw Titan data
    jawTitanPunchCount.Remove(titanPlayerId);
    jawTitanLastPunchTime.Remove(titanPlayerId);
    jawTitanHuntVictim.Remove(titanPlayerId);
    jawTitanHuntDamageTime.Remove(titanPlayerId);
    jawTitanHuntBloodEffectTime.Remove(titanPlayerId);
    jawHuntVictimReenableTime.Remove(titanPlayerId);
    jawBotLastCombatTime.Remove(titanPlayerId);
    jawBotCurrentTarget.Remove(titanPlayerId);
    jawBotLastTargetCheck.Remove(titanPlayerId);
    
    // Clean up Armored Titan data
    armoredTitanArmorOn.Remove(titanPlayerId);
    armoredTitanLastArmorCheck.Remove(titanPlayerId);
    armoredTitanRushHitTimes.Remove(titanPlayerId);
    armoredTitanIsRushing.Remove(titanPlayerId);
    armoredTitanPunchCount.Remove(titanPlayerId);
    armoredTitanLastPunchTime.Remove(titanPlayerId);
    
    // Clean up Cart Titan data
    CleanupCartTitanData(titanPlayerId);
    
    // Clean up Pure Titan bot melee action state and no-target state
    pureTitanBotAttackingPure.Remove(titanPlayerId);
    avoidingPureNoTargetBots.Remove(titanPlayerId);
    forcedAwayFromPureBots.Remove(titanPlayerId);
    
    // Clean up bot detach check
    botLastDetachCheck.Remove(titanPlayerId);
    botLastStrengthBoostCheck.Remove(titanPlayerId);
    
    // Clean up facing direction
    playerFacingDirections.Remove(titanPlayerId);
    
    // Clean up strength boost tracking
    givenStartupStrengthBoost.Remove(titanPlayerId);
    
    // Clean up walk key press tracking
    walkKeyPressStartTime.Remove(titanPlayerId);
}

// ============================================================
// CART TITAN IMPLEMENTATION
// ============================================================

private void TransformToCartTitan(IPlayer player, int playerId)
{
    // Clear all items FIRST before profile change
    player.RemoveWeaponItemType(WeaponItemType.Rifle);
    player.RemoveWeaponItemType(WeaponItemType.Handgun);
    player.RemoveWeaponItemType(WeaponItemType.Melee);
    player.RemoveWeaponItemType(WeaponItemType.Thrown);
    player.RemoveWeaponItemType(WeaponItemType.Powerup);
    
    // Set Cart Titan Rescue profile (default form)
    player.SetProfile(GetCartTitanRescueProfile());
    
    // Remove strength boost
    player.SetStrengthBoostTime(0);
    
    // Get modifiers
    PlayerModifiers mods = player.GetModifiers();
    
    // Apply Cart Titan base stats
    int newMaxHealth = (int)(mods.MaxHealth * (1f + CART_TITAN_HP_BONUS));
    newMaxHealth = Math.Max(1, newMaxHealth);
    mods.MaxHealth = newMaxHealth;
    mods.CurrentHealth = newMaxHealth;
    
    mods.MeleeDamageDealtModifier *= (1f + CART_TITAN_MELEE_DAMAGE_BONUS);
    mods.MeleeForceModifier       *= (1f + CART_TITAN_MELEE_FORCE_BONUS);
    mods.RunSpeedModifier          *= (1f + CART_TITAN_SPEED_BONUS);
    mods.SprintSpeedModifier       *= (1f + CART_TITAN_SPEED_BONUS);
    
    mods.MaxEnergy = (int)(mods.MaxEnergy * (1f + CART_TITAN_ENERGY_BONUS));
    mods.EnergyRechargeModifier = (int)(mods.EnergyRechargeModifier * (1f + CART_TITAN_ENERGY_RECHARGE_BONUS));
    mods.CurrentEnergy = mods.MaxEnergy;
    
    mods.SizeModifier = CART_TITAN_SIZE;
    mods.ItemDropMode = 1;
    
    player.SetModifiers(mods);
    
    // Bot behaviour
    player.SetBotBehavior(new BotBehavior(true, PredefinedAIType.BotA));
    BotBehaviorSet bS = player.GetBotBehaviorSet();
    bS.SearchItems = 0;
    player.SetBotBehaviorSet(bS);
    
    // Initialise state (Rescue form)
    cartTitanForm[playerId] = CartTitanForm.Rescue;
    cartTitanGunIsSniper[playerId] = false;
    cartTitanBlockHeld[playerId] = false;
    cartTitanGunAimAngle[playerId] = 0f;
    
    // Attach backpack object for Rescue form
    CartTitanAttachBackObject(player, playerId, CartTitanForm.Rescue);
    
    // Store titan size
    titanSizes[playerId] = CART_TITAN_SIZE;
}

private IProfile GetCartTitanRescueProfile()
{
    return new IProfile()
    {
        Gender = Gender.Female,
        Skin = new IProfileClothingItem("Normal_fem", "Skin4", "ClothingLightPink"),
        Accesory = new IProfileClothingItem("SunGlasses", "", "ClothingLightRed"),
    };
}

private IProfile GetCartTitanOffensiveProfile()
{
    return new IProfile()
    {
        Gender = Gender.Female,
        Skin = new IProfileClothingItem("Normal_fem", "Skin4", "ClothingLightPink"),
        Head = new IProfileClothingItem("WeldingHelmet", "ClothingLightGray"),
        Accesory = new IProfileClothingItem("SunGlasses", "", "ClothingLightRed"),
    };
}

// Attach/replace the back-attached object (BgWallPanel01A for Rescue, BgElectric02C for Offensive)
private void CartTitanAttachBackObject(IPlayer player, int playerId, CartTitanForm form)
{
    // Remove old back object if it exists
    if (cartTitanBackObject.ContainsKey(playerId))
    {
        IObject old = cartTitanBackObject[playerId];
        if (old != null && !old.IsRemoved) old.Remove();
        cartTitanBackObject.Remove(playerId);
    }
    
    string objName = (form == CartTitanForm.Rescue) ? "BgWallPanel01A" : "BgElectric02C";
    IObject backObj = Game.CreateObject(objName, player.GetWorldPosition());
    if (backObj != null)
    {
        cartTitanBackObject[playerId] = backObj;
    }
}

// Toggle between Rescue and Offensive form
private void ToggleCartTitanForm(IPlayer player, int playerId)
{
    CartTitanForm currentForm = cartTitanForm.ContainsKey(playerId) ? cartTitanForm[playerId] : CartTitanForm.Rescue;
    CartTitanForm newForm = (currentForm == CartTitanForm.Rescue) ? CartTitanForm.Offensive : CartTitanForm.Rescue;
    
    // Death kneel + sound as mode switch animation
    CrtBotReleaseAimFreeze(player, playerId);
    QuickCommand(player, new PlayerCommand(PlayerCommandType.DeathKneelInfinite));
    Game.PlaySound("ShotgunReload", player.GetWorldPosition());
    
    // Apply new form after brief kneel
    int pid = playerId;
    Events.UpdateCallback.Start((float dt) =>
    {
        IPlayer p = Game.GetPlayer(pid);
        if (p == null || p.IsDead || p.IsRemoved) return;
        if (!titanPlayers.ContainsKey(pid) || titanPlayers[pid] != TitanType.Cart) return;
        
        QuickCommand(p, new PlayerCommand(PlayerCommandType.StopDeathKneel));
        ApplyCartTitanForm(p, pid, newForm);
    }, 600, 1);
}

private void ApplyCartTitanForm(IPlayer player, int playerId, CartTitanForm newForm)
{
    CartTitanForm oldForm = cartTitanForm.ContainsKey(playerId) ? cartTitanForm[playerId] : CartTitanForm.Rescue;
    if (oldForm == newForm) return;
    
    PlayerModifiers mods = player.GetModifiers();
    
    // Remove old form modifiers
    if (oldForm == CartTitanForm.Offensive)
    {
        // Remove offensive speed penalty and HP bonus
        mods.RunSpeedModifier    /= (1f - CART_OFFENSIVE_SPEED_PENALTY);
        mods.SprintSpeedModifier /= (1f - CART_OFFENSIVE_SPEED_PENALTY);
        int hpRemove = (int)(mods.MaxHealth * CART_OFFENSIVE_HP_BONUS / (1f + CART_OFFENSIVE_HP_BONUS));
        mods.MaxHealth -= hpRemove;
        mods.CurrentHealth = Math.Min(mods.CurrentHealth, mods.MaxHealth);
        mods.CanBurn = 1;
        float revertMod = (originalModifiers.ContainsKey(playerId) && originalModifiers[playerId].ProjectileDamageDealtModifier >= 0f)
            ? originalModifiers[playerId].ProjectileDamageDealtModifier
            : -2f;
        mods.ProjectileDamageDealtModifier = revertMod;
        
        // Kill and clean up the gun pipe
        CartTitanDestroyGunPipe(playerId);
        
        // Remove crosshair
        CartTitanDestroyCrosshair(playerId);
        
        // Reset block mode
        cartTitanBlockHeld[playerId] = false;
        player.SetInputMode(PlayerInputMode.Enabled);
    }
    else // oldForm == Rescue
    {
        // Release ally if carried
        CartTitanReleaseAlly(player, playerId);
    }
    
    // Apply new form
    if (newForm == CartTitanForm.Offensive)
    {
        // Apply speed penalty and HP bonus
        mods.RunSpeedModifier    *= (1f - CART_OFFENSIVE_SPEED_PENALTY);
        mods.SprintSpeedModifier *= (1f - CART_OFFENSIVE_SPEED_PENALTY);
        int hpAdd = (int)(mods.MaxHealth * CART_OFFENSIVE_HP_BONUS);
        mods.MaxHealth += hpAdd;
        mods.CurrentHealth = Math.Min(mods.CurrentHealth + hpAdd, mods.MaxHealth);
        mods.CanBurn = 0;
        mods.ProjectileDamageDealtModifier = 0.05f;
        player.ClearFire();
        
        player.SetProfile(GetCartTitanOffensiveProfile());
        player.SetModifiers(mods);
        
        // Create gun pipe (BgRailing02A)
        CartTitanCreateGunPipe(player, playerId);
    }
    else // newForm == Rescue
    {
        mods.CanBurn = 1;
        player.SetProfile(GetCartTitanRescueProfile());
        player.SetModifiers(mods);
    }
    
    cartTitanForm[playerId] = newForm;
    
    // Swap back object
    CartTitanAttachBackObject(player, playerId, newForm);
}

// Create the gun pipe (BgRailing02A) object for Offensive form
private void CartTitanCreateGunPipe(IPlayer cartTitan, int cartTitanId)
{
    // Remove old gun pipe if any
    CartTitanDestroyGunPipe(cartTitanId);
    
    Vector2 spawnPos = cartTitan.GetWorldPosition() + new Vector2(0f, CART_GUN_OFFSET_Y);
    IObject pipeObj = Game.CreateObject("BgRailing02A", spawnPos);
    if (pipeObj != null)
    {
        cartTitanGunPipe[cartTitanId] = pipeObj;
    }
    
    cartTitanGunIsSniper[cartTitanId] = false;
    cartTitanGunAimAngle[cartTitanId] = 0f;
    
    // Create crosshair '+' text object
    CartTitanCreateCrosshair(cartTitanId, spawnPos + new Vector2(cartTitan.FacingDirection * CART_GUN_AIM_DISTANCE, 0f));
}

private void CartTitanDestroyGunPipe(int cartTitanId)
{
    CartTitanDestroySniperLaser(cartTitanId);
    if (cartTitanGunPipe.ContainsKey(cartTitanId))
    {
        IObject pipeObj = cartTitanGunPipe[cartTitanId];
        if (pipeObj != null && !pipeObj.IsRemoved)
        {
            pipeObj.Remove();
        }
        cartTitanGunPipe.Remove(cartTitanId);
    }
}

private void CartTitanSwitchGun(int cartTitanId, bool toSniper)
{
    cartTitanGunIsSniper[cartTitanId] = toSniper;
    if (!toSniper)
    {
        CartTitanDestroySniperLaser(cartTitanId);
    }
    if (cartTitanCrosshair.ContainsKey(cartTitanId))
    {
        IObjectText ch = cartTitanCrosshair[cartTitanId];
        if (ch != null && !ch.IsRemoved)
        {
            ch.SetTextColor(toSniper ? Color.Red : new Color(255, 255, 100));
        }
    }

    IPlayer cartTitan = Game.GetPlayer(cartTitanId);
    if (cartTitan != null && !cartTitan.IsDead && !cartTitan.IsRemoved)
    {
        PlayerModifiers cMods = cartTitan.GetModifiers();
        float revertMod = (originalModifiers.ContainsKey(cartTitanId) && originalModifiers[cartTitanId].ProjectileDamageDealtModifier >= 0f)
            ? originalModifiers[cartTitanId].ProjectileDamageDealtModifier
            : -2f;
        cMods.ProjectileDamageDealtModifier = toSniper ? revertMod : 0.11f;
        cartTitan.SetModifiers(cMods);
    }
}

private void CartTitanSetBlockMode(IPlayer cartTitan, int cartTitanId, bool blockHeld)
{
    // Only in Offensive form
    CartTitanForm form = cartTitanForm.ContainsKey(cartTitanId) ? cartTitanForm[cartTitanId] : CartTitanForm.Rescue;
    if (form != CartTitanForm.Offensive) return;
    
    cartTitanBlockHeld[cartTitanId] = blockHeld;
    
    if (blockHeld)
    {
        // Enter read-only: disable cart titan input so JUMP/CROUCH adjust aim instead
        cartTitan.SetInputMode(PlayerInputMode.ReadOnly);
    }
    else
    {
        // Re-enable input
        cartTitan.SetInputMode(PlayerInputMode.Enabled);
    }
}

private void CartTitanLiftAlly(IPlayer cartTitan, int cartTitanId, IPlayer ally, float currentTime)
{
    cartTitanLiftedAlly[cartTitanId] = ally;
    cartTitanLiftNextCostTime[cartTitanId] = currentTime + 1000f; // first cost after 1 second
    
    PlayerModifiers allyMods = ally.GetModifiers();
    
    // Capture original modifiers so they can be reliably restored on release
    CartRescuedAllyData data = new CartRescuedAllyData();
    data.Ally = ally;
    data.OriginalMeleeDamageTaken  = allyMods.MeleeDamageTakenModifier;
    data.OriginalProjDamageTaken   = allyMods.ProjectileDamageTakenModifier;
    data.OriginalExplDamageTaken   = allyMods.ExplosionDamageTakenModifier;
    data.OriginalImpactDamageTaken = allyMods.ImpactDamageTakenModifier;
    data.OriginalCanBurn           = allyMods.CanBurn;
    cartTitanLiftedAllyData[cartTitanId] = data;
    
    // Set energy to full at the moment of lifting
    if (allyMods.MaxEnergy <= 0)
    {
        float maxE = ally.GetMaxEnergy();
        allyMods.MaxEnergy = maxE > 0 ? (int)maxE : 100;
    }
    allyMods.CurrentEnergy = allyMods.MaxEnergy;
    
    // Immune to fire while being rescued
    allyMods.CanBurn = 0;
    
    // 50% damage reduction: in SFD negative modifiers (-1) mean default 1.0x damage
    float baseMelee  = (data.OriginalMeleeDamageTaken < 0) ? 1.0f : data.OriginalMeleeDamageTaken;
    float baseProj   = (data.OriginalProjDamageTaken < 0) ? 1.0f : data.OriginalProjDamageTaken;
    float baseExpl   = (data.OriginalExplDamageTaken < 0) ? 1.0f : data.OriginalExplDamageTaken;
    float baseImpact = (data.OriginalImpactDamageTaken < 0) ? 1.0f : data.OriginalImpactDamageTaken;
    
    allyMods.MeleeDamageTakenModifier      = baseMelee * (1f - CART_RESCUE_ALLY_DMG_REDUCTION);
    allyMods.ProjectileDamageTakenModifier = baseProj * (1f - CART_RESCUE_ALLY_DMG_REDUCTION);
    allyMods.ExplosionDamageTakenModifier  = baseExpl * (1f - CART_RESCUE_ALLY_DMG_REDUCTION);
    allyMods.ImpactDamageTakenModifier     = baseImpact * (1f - CART_RESCUE_ALLY_DMG_REDUCTION);
    
    ally.SetModifiers(allyMods);
    ally.ClearFire();
    
    Game.ShowChatMessage(cartTitan.Name + " lifted " + ally.Name + " onto the backpack!", Color.Cyan);
}

private void CartTitanReleaseAlly(IPlayer cartTitan, int cartTitanId)
{
    if (!cartTitanLiftedAlly.ContainsKey(cartTitanId)) return;
    IPlayer ally = cartTitanLiftedAlly[cartTitanId];
    cartTitanLiftedAlly.Remove(cartTitanId);
    cartTitanLiftNextCostTime.Remove(cartTitanId);
    
    CartRescuedAllyData data = null;
    if (cartTitanLiftedAllyData.ContainsKey(cartTitanId))
    {
        data = cartTitanLiftedAllyData[cartTitanId];
        cartTitanLiftedAllyData.Remove(cartTitanId);
    }
    
    if (ally == null || ally.IsDead || ally.IsRemoved) return;
    
    // Restore damage modifiers and CanBurn back to original state
    PlayerModifiers allyMods = ally.GetModifiers();
    if (data != null)
    {
        allyMods.MeleeDamageTakenModifier      = (data.OriginalMeleeDamageTaken < 0) ? -2f : data.OriginalMeleeDamageTaken;
        allyMods.ProjectileDamageTakenModifier = (data.OriginalProjDamageTaken < 0) ? -2f : data.OriginalProjDamageTaken;
        allyMods.ExplosionDamageTakenModifier  = (data.OriginalExplDamageTaken < 0) ? -2f : data.OriginalExplDamageTaken;
        allyMods.ImpactDamageTakenModifier     = (data.OriginalImpactDamageTaken < 0) ? -2f : data.OriginalImpactDamageTaken;
        allyMods.CanBurn = (data.OriginalCanBurn == 0) ? 0 : 1;
    }
    else
    {
        allyMods.MeleeDamageTakenModifier      = -2f;
        allyMods.ProjectileDamageTakenModifier = -2f;
        allyMods.ExplosionDamageTakenModifier  = -2f;
        allyMods.ImpactDamageTakenModifier     = -2f;
        allyMods.CanBurn = 1;
    }
    ally.SetModifiers(allyMods);
    
    Game.ShowChatMessage(ally.Name + " was released from the backpack.", Color.Cyan);
}

private void CartTitanPickupOrReleaseAlly(IPlayer cartTitan, int cartTitanId)
{
    // If already lifting an ally, release them
    if (cartTitanLiftedAlly.ContainsKey(cartTitanId) && cartTitanLiftedAlly[cartTitanId] != null)
    {
        CartTitanReleaseAlly(cartTitan, cartTitanId);
        return;
    }
    
    // Otherwise, try to pick up closest ally within 7f range
    Vector2 cartPos = cartTitan.GetWorldPosition();
    PlayerTeam cartTeam = cartTitan.GetTeam();
    float pickupRange = 7f;
    float closestDist = pickupRange;
    IPlayer closestAlly = null;
    
    IPlayer[] players = Game.GetPlayers();
    foreach (IPlayer p in players)
    {
        if (p == null || p.IsDead || p.IsRemoved) continue;
        if (p.UniqueID == cartTitanId) continue; // Skip self
        
        // Check if teammate (or Independent can pick anyone)
        PlayerTeam pTeam = p.GetTeam();
        bool isTeammate = (cartTeam == PlayerTeam.Independent) || (pTeam == cartTeam);
        if (!isTeammate) continue;
        
        float dist = Vector2.Distance(cartPos, p.GetWorldPosition());
        if (dist < closestDist)
        {
            closestDist = dist;
            closestAlly = p;
        }
    }
    
    // Pick up the closest ally if found
    if (closestAlly != null)
    {
        float currentTime = Game.TotalElapsedRealTime;
        CartTitanLiftAlly(cartTitan, cartTitanId, closestAlly, currentTime);
    }
}

// Create crosshair '+' text at aim position
private void CartTitanCreateCrosshair(int cartTitanId, Vector2 pos)
{
    CartTitanDestroyCrosshair(cartTitanId);
    IObjectText ch = (IObjectText)Game.CreateObject("Text", pos);
    if (ch != null)
    {
        bool isSniper = cartTitanGunIsSniper.ContainsKey(cartTitanId) && cartTitanGunIsSniper[cartTitanId];
        ch.SetText("+");
        ch.SetTextAlignment(TextAlignment.Middle);
        ch.SetTextScale(0.95f);
        ch.SetTextColor(isSniper ? Color.Red : new Color(255, 255, 100));
        cartTitanCrosshair[cartTitanId] = ch;
    }
}

private void CartTitanDestroyCrosshair(int cartTitanId)
{
    if (cartTitanCrosshair.ContainsKey(cartTitanId))
    {
        IObjectText ch = cartTitanCrosshair[cartTitanId];
        if (ch != null && !ch.IsRemoved) ch.Remove();
        cartTitanCrosshair.Remove(cartTitanId);
    }
}

private void CartTitanUpdateSniperLaser(int cartTitanId, Vector2 muzzlePos, Vector2 aimDirection)
{
    Vector2 maxEnd = muzzlePos + aimDirection * CART_SNIPER_LASER_RANGE;
    RayCastInput rcInput = new RayCastInput(false)
    {
        ClosestHitOnly = false,
        IncludeOverlap = false,
        ProjectileHit = RayCastFilterMode.True
    };
    RayCastResult[] hits = Game.RayCast(muzzlePos, maxEnd, rcInput);

    int pipeId = -1;
    IObject pipeObj;
    if (cartTitanGunPipe.TryGetValue(cartTitanId, out pipeObj) && pipeObj != null && !pipeObj.IsRemoved)
        pipeId = pipeObj.UniqueID;

    int backId = -1;
    IObject backObj;
    if (cartTitanBackObject.TryGetValue(cartTitanId, out backObj) && backObj != null && !backObj.IsRemoved)
        backId = backObj.UniqueID;

    bool hitSomething = false;
    float bestFraction = float.MaxValue;
    Vector2 endPos = maxEnd;

    foreach (RayCastResult r in hits)
    {
        if (!r.Hit || r.Fraction >= bestFraction) continue;

        if (r.IsPlayer)
        {
            // Ignore self and players that bullets pass through (dead, removed, rolling, diving)
            if (r.ObjectID == cartTitanId) continue;
            IPlayer p = Game.GetPlayer(r.ObjectID);
            if (p == null || p.IsDead || p.IsRemoved || p.IsRolling || p.IsDiving) continue;
        }
        else
        {
            if (r.ObjectID == pipeId || r.ObjectID == backId) continue;
            if (r.HitObject != null)
            {
                if (r.HitObject.IsRemoved) continue;

                // Only stop on objects that actually absorb/stop projectiles
                CollisionFilter filter = r.HitObject.GetCollisionFilter();
                if (!filter.ProjectileHit || !filter.AbsorbProjectile) continue;
            }
        }

        bestFraction = r.Fraction;
        endPos = r.Position;
        hitSomething = true;
    }

    float length = Vector2.Distance(muzzlePos, endPos);

    List<IObjectText> dots;
    if (!cartTitanLaserDots.TryGetValue(cartTitanId, out dots))
    {
        dots = new List<IObjectText>();
        cartTitanLaserDots[cartTitanId] = dots;
    }

    int count = (int)(length / CART_SNIPER_LASER_STEP);
    int used = 0;
    Color beamColor = new Color(252, 157, 157);

    for (int i = 1; i <= count; i++)
    {
        Vector2 pos = muzzlePos + aimDirection * (i * CART_SNIPER_LASER_STEP) + new Vector2(0f, CART_SNIPER_LASER_OFFSET_Y);
        SetCartTitanLaserDot(dots, used++, pos, beamColor, CART_SNIPER_LASER_SCALE);
    }

    if (hitSomething)
    {
        Vector2 hitDotPos = endPos + new Vector2(0f, CART_SNIPER_LASER_OFFSET_Y);
        SetCartTitanLaserDot(dots, used++, hitDotPos, new Color(255, 0, 0), CART_SNIPER_LASER_SCALE * 1.6f);
    }

    for (int i = dots.Count - 1; i >= used; i--)
    {
        if (dots[i] != null && !dots[i].IsRemoved) dots[i].Remove();
        dots.RemoveAt(i);
    }
}

private void SetCartTitanLaserDot(List<IObjectText> dots, int index, Vector2 pos, Color color, float scale)
{
    if (index >= dots.Count) dots.Add(null);

    IObjectText dot = dots[index];
    if (dot == null || dot.IsRemoved)
    {
        dot = (IObjectText)Game.CreateObject("Text", pos);
        if (dot == null) return;
        dot.SetText(CART_SNIPER_LASER_TEXT);
        dot.SetTextAlignment(TextAlignment.Middle);
        dots[index] = dot;
    }
    dot.SetWorldPosition(pos);
    dot.SetTextColor(color);
    dot.SetTextScale(scale);
}

private void CartTitanDestroySniperLaser(int cartTitanId)
{
    List<IObjectText> dots;
    if (!cartTitanLaserDots.TryGetValue(cartTitanId, out dots)) return;
    foreach (IObjectText dot in dots)
    {
        if (dot != null && !dot.IsRemoved) dot.Remove();
    }
    cartTitanLaserDots.Remove(cartTitanId);
}

// Per-tick update for Cart Titan
private void CartTitanUpdate(IPlayer player, int playerId, float currentTime)
{
    CartTitanForm form = cartTitanForm.ContainsKey(playerId) ? cartTitanForm[playerId] : CartTitanForm.Rescue;
    
    Vector2 playerPos = player.GetWorldPosition();
    
    // ---- Position back-attached object ----
    if (cartTitanBackObject.ContainsKey(playerId))
    {
        IObject backObj = cartTitanBackObject[playerId];
        if (backObj != null && !backObj.IsRemoved)
        {
            // Place behind the titan (opposite of facing)
            int facing = player.FacingDirection;
            Vector2 backPos = playerPos + new Vector2(-facing * 8f, 4f);
            backObj.SetWorldPosition(backPos);
        }
        else
        {
            cartTitanBackObject.Remove(playerId);
        }
    }
    
    // ---- Bot AI: mode switch and behaviour ----
    if (player.IsBot)
    {
        CartTitanBotUpdate(player, playerId, currentTime, playerPos, form);
    }
    
    if (form == CartTitanForm.Rescue)
    {
        CartTitanUpdateRescue(player, playerId, currentTime, playerPos);
    }
    else
    {
        CartTitanUpdateOffensive(player, playerId, currentTime, playerPos);
    }
}

private void CartTitanUpdateRescue(IPlayer player, int playerId, float currentTime, Vector2 playerPos)
{
    // If not currently lifting an ally, check if cart titan is holding an ally in a dive
    if (!cartTitanLiftedAlly.ContainsKey(playerId) || cartTitanLiftedAlly[playerId] == null)
    {
        if (player.HoldingPlayerInDiveID > 0)
        {
            IPlayer tackled = Game.GetPlayer(player.HoldingPlayerInDiveID);
            if (tackled != null && !tackled.IsDead && !tackled.IsRemoved && tackled.UniqueID != playerId)
            {
                PlayerTeam crtTeam = player.GetTeam();
                if (crtTeam == PlayerTeam.Independent || tackled.GetTeam() == crtTeam)
                {
                    CartTitanLiftAlly(player, playerId, tackled, currentTime);
                }
            }
        }
        return;
    }
    
    IPlayer ally = cartTitanLiftedAlly[playerId];
    if (ally == null || ally.IsDead || ally.IsRemoved)
    {
        CartTitanReleaseAlly(player, playerId);
        return;
    }
    
    // Position ally on back
    int facing = player.FacingDirection;
    Vector2 allyPos = playerPos + new Vector2(-facing * 6f, 10f);
    ally.SetWorldPosition(allyPos);
    ally.SetLinearVelocity(player.GetLinearVelocity());
    
    // Rescuing ally gets full energy and CanBurn = 0 on every update until released
    PlayerModifiers allyMods = ally.GetModifiers();
    bool allyModsChanged = false;
    float maxEnergy = allyMods.MaxEnergy > 0 ? (float)allyMods.MaxEnergy : ally.GetMaxEnergy();
    if (maxEnergy <= 0f) maxEnergy = 100f;
    if (allyMods.CurrentEnergy < maxEnergy)
    {
        allyMods.CurrentEnergy = maxEnergy;
        allyModsChanged = true;
    }
    if (allyMods.CanBurn != 0)
    {
        allyMods.CanBurn = 0;
        allyModsChanged = true;
    }
    if (allyModsChanged)
    {
        ally.SetModifiers(allyMods);
    }
    if (ally.IsBurning)
    {
        ally.ClearFire();
    }
    
    // Energy cost: 0.5% of max energy per second
    if (currentTime >= cartTitanLiftNextCostTime[playerId])
    {
        cartTitanLiftNextCostTime[playerId] = currentTime + 1000f;
        PlayerModifiers mods = player.GetModifiers();
        float cost = mods.MaxEnergy * CART_RESCUE_LIFT_COST_PER_SEC;
        mods.CurrentEnergy = Math.Max(0f, mods.CurrentEnergy - cost);
        player.SetModifiers(mods);
        
        if (mods.CurrentEnergy <= 0)
        {
            CartTitanReleaseAlly(player, playerId);
            return;
        }
    }
}

// High-FPS update loop (10ms callback like odm.cs rope throw aim) for smooth aim adjusting and movement
private void CartTitanFastAimUpdate(float elapsed)
{
    if (titanPlayers.Count == 0) return;
    
    foreach (KeyValuePair<int, TitanType> kv in titanPlayers)
    {
        if (kv.Value != TitanType.Cart) continue;
        int playerId = kv.Key;
        IPlayer player = Game.GetPlayer(playerId);
        if (player == null || player.IsDead || player.IsRemoved) continue;
        
        CartTitanForm form = cartTitanForm.ContainsKey(playerId) ? cartTitanForm[playerId] : CartTitanForm.Rescue;
        Vector2 playerPos = player.GetWorldPosition();
        
        // Update back object position smoothly at 10ms FPS
        if (cartTitanBackObject.ContainsKey(playerId))
        {
            IObject backObj = cartTitanBackObject[playerId];
            if (backObj != null && !backObj.IsRemoved)
            {
                int facing = player.FacingDirection;
                Vector2 backPos = playerPos + new Vector2(-facing * 8f, 4f);
                backObj.SetWorldPosition(backPos);
            }
        }
        
        if (form == CartTitanForm.Offensive)
        {
            CartTitanUpdateAimFast(player, playerId, playerPos, elapsed);
        }
    }
}

private void CartTitanUpdateAimFast(IPlayer player, int playerId, Vector2 playerPos, float elapsed)
{
    if (!cartTitanGunPipe.ContainsKey(playerId)) return;
    IObject pipeObj = cartTitanGunPipe[playerId];
    if (pipeObj == null || pipeObj.IsRemoved)
    {
        cartTitanGunPipe.Remove(playerId);
        CartTitanDestroyCrosshair(playerId);
        CartTitanDestroySniperLaser(playerId);
        return;
    }
    
    // Gun pipe rides on titan's head - update at 10ms for smooth movement
    Vector2 gunPos = playerPos + new Vector2(0f, CART_GUN_OFFSET_Y);
    pipeObj.SetWorldPosition(gunPos);
    
    // Block/aim-adjust mode: JUMP = aim up, CROUCH_ROLL_DIVE = aim down
    bool blockHeld = cartTitanBlockHeld.ContainsKey(playerId) && cartTitanBlockHeld[playerId];
    bool isSniper = cartTitanGunIsSniper.ContainsKey(playerId) && cartTitanGunIsSniper[playerId];
    if (blockHeld && !player.IsBot)
    {
        float currentAngle = cartTitanGunAimAngle.ContainsKey(playerId) ? cartTitanGunAimAngle[playerId] : 0f;
        
        // Track hold times for progressive aim speed
        bool jumpPressed = player.KeyPressed(VirtualKey.JUMP);
        bool crouchPressed = player.KeyPressed(VirtualKey.CROUCH_ROLL_DIVE);
        
        // Update hold times
        if (!cartTitanAimUpHoldTime.ContainsKey(playerId))
            cartTitanAimUpHoldTime[playerId] = 0f;
        if (!cartTitanAimDownHoldTime.ContainsKey(playerId))
            cartTitanAimDownHoldTime[playerId] = 0f;
        
        if (jumpPressed)
            cartTitanAimUpHoldTime[playerId] += elapsed;
        else
            cartTitanAimUpHoldTime[playerId] = 0f;
        
        if (crouchPressed)
            cartTitanAimDownHoldTime[playerId] += elapsed;
        else
            cartTitanAimDownHoldTime[playerId] = 0f;
        
        // Calculate progressive aim speed based on hold time
        if (jumpPressed)
        {
            float holdTime = cartTitanAimUpHoldTime[playerId];
            float speedMin = isSniper ? CART_AIM_SPEED_SNIPER_INITIAL : CART_AIM_SPEED_INITIAL;
            float speedMax = isSniper ? CART_AIM_SPEED_SNIPER_MAX : CART_AIM_SPEED_MAX;
            float t = Math.Min(1f, holdTime / CART_AIM_ACCEL_TIME);
            float aimSpeed = speedMin + (speedMax - speedMin) * t;
            currentAngle += aimSpeed;
        }
        else if (crouchPressed)
        {
            float holdTime = cartTitanAimDownHoldTime[playerId];
            float speedMin = isSniper ? CART_AIM_SPEED_SNIPER_INITIAL : CART_AIM_SPEED_INITIAL;
            float speedMax = isSniper ? CART_AIM_SPEED_SNIPER_MAX : CART_AIM_SPEED_MAX;
            float t = Math.Min(1f, holdTime / CART_AIM_ACCEL_TIME);
            float aimSpeed = speedMin + (speedMax - speedMin) * t;
            currentAngle -= aimSpeed;
        }
            
        // Clamp to avoid aiming completely backwards or beyond down limit
        currentAngle = MathHelper.Clamp(currentAngle, CART_GUN_AIM_MIN_ANGLE, CART_GUN_AIM_MAX_ANGLE);
        cartTitanGunAimAngle[playerId] = currentAngle;
    }
    
    // Calculate aim direction and target relative to current gunPos along a circle
    float aimAngleOffset = cartTitanGunAimAngle.ContainsKey(playerId) ? cartTitanGunAimAngle[playerId] : 0f;
    float cosAngle = (float)Math.Cos(aimAngleOffset);
    float sinAngle = (float)Math.Sin(aimAngleOffset);
    Vector2 aimDirection = new Vector2(player.FacingDirection * cosAngle, sinAngle);
    Vector2 aimTarget = gunPos + aimDirection * CART_GUN_AIM_DISTANCE;
    
    // Rotate gun pipe based on aim + default rotation offset
    float angle = (float)Math.Atan2(aimDirection.Y, aimDirection.X) + CART_GUN_PIPE_DEFAULT_ROTATION;
    pipeObj.SetAngle(angle);
    
    // Update crosshair position (moves with the titan and aim at 10ms FPS)
    if (cartTitanCrosshair.ContainsKey(playerId))
    {
        IObjectText ch = cartTitanCrosshair[playerId];
        if (ch != null && !ch.IsRemoved)
        {
            ch.SetWorldPosition(aimTarget);
        }
        else
        {
            cartTitanCrosshair.Remove(playerId);
            CartTitanCreateCrosshair(playerId, aimTarget);
        }
    }
    
    // Update red sniper laser sight for both humans and bots
    if (isSniper)
    {
        CartTitanUpdateSniperLaser(playerId, gunPos + aimDirection * 10f, aimDirection);
    }
    else
    {
        CartTitanDestroySniperLaser(playerId);
    }
}

private void CartTitanUpdateOffensive(IPlayer player, int playerId, float currentTime, Vector2 playerPos)
{
    if (!cartTitanGunPipe.ContainsKey(playerId)) return;
    
    // Keep aim and positions synchronized
    CartTitanUpdateAimFast(player, playerId, playerPos, 50f);
    
    bool isSniper = cartTitanGunIsSniper.ContainsKey(playerId) && cartTitanGunIsSniper[playerId];
    Vector2 gunPos = playerPos + new Vector2(0f, CART_GUN_OFFSET_Y);
    
    float aimAngleOffset = cartTitanGunAimAngle.ContainsKey(playerId) ? cartTitanGunAimAngle[playerId] : 0f;
    float cosAngle = (float)Math.Cos(aimAngleOffset);
    float sinAngle = (float)Math.Sin(aimAngleOffset);
    Vector2 aimDirection = new Vector2(player.FacingDirection * cosAngle, sinAngle);
    
    // ATTACK fire: drain energy per bullet and spawn projectile (can fire while adjusting aim / block held)
    if (!isSniper)
    {
        if (!player.IsBot && player.KeyPressed(VirtualKey.ATTACK))
            CartTitanFireAir(player, playerId, gunPos + aimDirection * 10f, aimDirection, currentTime);
        return;
    }

    bool attackHeld = !player.IsBot && player.KeyPressed(VirtualKey.ATTACK);
    float fireInterval = 1500f;
    bool canFire = attackHeld &&
        (!cartTitanLastBulletFireTime.ContainsKey(playerId) || currentTime - cartTitanLastBulletFireTime[playerId] >= fireInterval);
    
    // Energy check: do not fire if not enough energy
    if (canFire)
    {
        PlayerModifiers crtMods = player.GetModifiers();
        float energyCost = crtMods.MaxEnergy * CART_GUN_ENERGY_PER_BULLET_SNIPER;
        if (crtMods.CurrentEnergy < energyCost)
            canFire = false;
    }
        
    if (canFire)
    {
        cartTitanLastBulletFireTime[playerId] = currentTime;
        
        Vector2 muzzlePos = gunPos + aimDirection * 10f;
        IProjectile proj = Game.SpawnProjectile(ProjectileItem.SNIPER, muzzlePos, aimDirection, ProjectilePowerup.Fire);
        if (proj != null)
        {
            proj.PowerupFireActive = true;
            proj.Velocity *= CART_SNIPER_BULLET_SPEED;
        }
        Game.PlaySound("Sniper", muzzlePos);
        
        PlayerModifiers fireMods = player.GetModifiers();
        float fireCost = fireMods.MaxEnergy * CART_GUN_ENERGY_PER_BULLET_SNIPER;
        fireMods.CurrentEnergy = Math.Max(0f, fireMods.CurrentEnergy - fireCost);
        player.SetModifiers(fireMods);
    }
}

private Vector2 CartRotate(Vector2 v, float a)
{
    float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
    return new Vector2(v.X * c - v.Y * s, v.X * s + v.Y * c);
}

private float CartAirSpeedMultiplier(IPlayer target)
{
    PlayerModifiers m = target.GetModifiers();
    // Negative means unset, so treat it as the default 1.0
    float run = m.RunSpeedModifier < 0 ? 1f : m.RunSpeedModifier;
    float sprint = m.SprintSpeedModifier < 0 ? 1f : m.SprintSpeedModifier;
    float avg = (run + sprint) / 2f;
    float mult = 1f + (avg - 1f) * CART_AIR_SPEED_INFLUENCE;
    return MathHelper.Clamp(mult, CART_AIR_SPEED_MIN_MULT, CART_AIR_SPEED_MAX_MULT);
}

// Tests feet, middle and head instead of only the center
private bool CartAirHits(Vector2 origin, Vector2 dir, IPlayer p, out float hitDist)
{
    hitDist = 0f;
    float tan = (float)Math.Tan(CART_AIR_HALF_ANGLE);
    float[] heights = new float[] { 2f, 8f, 14f };
    foreach (float h in heights)
    {
        Vector2 point = p.GetWorldPosition() + new Vector2(0f, h);
        Vector2 to = point - origin;
        float forward = to.X * dir.X + to.Y * dir.Y;
        float side = Math.Abs(to.X * dir.Y - to.Y * dir.X);
        if (forward <= 0f || forward > CART_AIR_RANGE) continue;
        if (side > forward * tan + CART_AIR_BODY_PAD) continue;

        RayCastInput wall = new RayCastInput(true)
        {
            ClosestHitOnly = true,
            MaskBits = 0x0001,
            FilterOnMaskBits = true
        };
        RayCastResult[] hits = Game.RayCast(origin, point, wall);
        if (hits.Length > 0 && hits[0].Hit) continue;

        hitDist = Vector2.Distance(origin, point);
        return true;
    }
    return false;
}

// Returns false if there is not enough energy
private bool CartTitanFireAir(IPlayer titan, int titanId, Vector2 muzzle, Vector2 dir, float now)
{
    PlayerModifiers mods = titan.GetModifiers();
    float cost = mods.MaxEnergy * CART_AIR_ENERGY_PER_SEC * (CART_AIR_TICK / 1000f);
    if (mods.CurrentEnergy < cost) return false;
    mods.CurrentEnergy = Math.Max(0f, mods.CurrentEnergy - cost);
    titan.SetModifiers(mods);

    CartTitanAirEffects(titanId, muzzle, dir, now);

    foreach (IPlayer p in Game.GetPlayers())
    {
        if (p == null || p.IsDead || p.IsRemoved) continue;
        if (p.UniqueID == titanId || IsTeammate(titan, p)) continue;
        if (cartTitanLiftedAlly.ContainsKey(titanId) && cartTitanLiftedAlly[titanId] != null
            && cartTitanLiftedAlly[titanId].UniqueID == p.UniqueID) continue;

        Vector2 origin = muzzle - dir * 10f; // gun position, so close targets count
        float dist;
        if (!CartAirHits(origin, dir, p, out dist)) continue;

        float closeness = MathHelper.Clamp(1f - dist / CART_AIR_RANGE, 0f, 1f);
        float distForce = CART_AIR_PUSH_FAR +
            (CART_AIR_PUSH_NEAR - CART_AIR_PUSH_FAR) * (float)Math.Pow(closeness, CART_AIR_DIST_CURVE);
        float speed = distForce * CartAirSpeedMultiplier(p);
        Vector2 vel = p.GetLinearVelocity();
        // Raise speed along the blast up to the target, so it never stacks forever
        float add = Math.Max(0f, speed - (vel.X * dir.X + vel.Y * dir.Y));
        vel = vel + dir * add;
        if (p.IsOnGround)
        {
            p.SetWorldPosition(p.GetWorldPosition() + new Vector2(0f, 2f)); // unstick from floor
            vel = new Vector2(vel.X, Math.Max(vel.Y, 2.5f));
        }

        if (!cartAirNextFallTime.ContainsKey(p.UniqueID) || now >= cartAirNextFallTime[p.UniqueID])
        {
            cartAirNextFallTime[p.UniqueID] = now + 500f;
            // QuickCommand(p, new PlayerCommand(PlayerCommandType.Fall));
        }
        p.SetLinearVelocity(vel);
        IPlayer target = p;
        Vector2 pushVel = vel;
        Events.UpdateCallback.Start((float dt) =>
        {
            if (target != null && !target.IsDead && !target.IsRemoved)
                target.SetLinearVelocity(pushVel);
        }, 20, 1);
        Game.PlayEffect(EffectName.DustTrail, p.GetWorldPosition());
    }
    return true;
}

private void CartTitanAirEffects(int titanId, Vector2 muzzle, Vector2 dir, float now)
{
    // Two wavefronts travelling outward, widening with the cone
    float gap = CART_AIR_RANGE / 2f;
    float phase = (now * 0.25f) % gap;
    for (int w = 0; w < 2; w++)
    {
        float d = phase + w * gap;
        for (int i = -1; i <= 1; i++)
        {
            float jitter = (float)(rnd.NextDouble() - 0.5) * 0.08f;
            Vector2 pos = muzzle + CartRotate(dir, i * CART_AIR_HALF_ANGLE * 0.9f + jitter) * d;
            Game.PlayEffect(i == 0 ? EffectName.Steam : EffectName.SmokeTrail, pos);
        }
    }
    Game.PlayEffect(EffectName.Steam, muzzle); // nozzle puff

    if (!cartAirNextSoundTime.ContainsKey(titanId) || now >= cartAirNextSoundTime[titanId])
    {
        cartAirNextSoundTime[titanId] = now + 200f;
        Game.PlaySound("Flamethrower", muzzle); // verify this sound ID in game
        Game.PlayEffect(EffectName.CameraShaker, muzzle, 1f, 150f, false);
    }
}

// ============================================================
// CART TITAN BOT AI
// ============================================================

/// <summary>
/// Main bot update: runs every tick and orchestrates mode-switch, form-toggle, and behaviour.
/// </summary>
private void CartTitanBotUpdate(IPlayer bot, int botId, float currentTime, Vector2 botPos, CartTitanForm currentForm)
{
    // --- 1. Periodic mode evaluation ---
    bool modeCheckDue = !cartTitanBotLastModeCheck.ContainsKey(botId) ||
                        currentTime - cartTitanBotLastModeCheck[botId] >= CRT_BOT_MODE_CHECK_INTERVAL;
    if (modeCheckDue)
    {
        cartTitanBotLastModeCheck[botId] = currentTime;
        CrtBotMode newMode = CrtBotEvaluateMode(bot, botId, currentTime, botPos);
        CrtBotApplyMode(bot, botId, currentTime, currentForm, newMode);
    }
    
    CrtBotMode mode = cartTitanBotMode.ContainsKey(botId) ? cartTitanBotMode[botId] : CrtBotMode.Offensive;
    
    // --- 2. Behaviour tick ---
    if (mode == CrtBotMode.Rescue)
    {
        CrtBotTickRescue(bot, botId, currentTime, botPos);
    }
    else
    {
        CrtBotTickOffensive(bot, botId, currentTime, botPos);
    }
}

/// <summary>
/// Decide whether to be in Rescue or Offensive mode.
/// Rescue: at least one ally exists with HP &lt;= 20%.
/// </summary>
private CrtBotMode CrtBotEvaluateMode(IPlayer bot, int botId, float currentTime, Vector2 botPos)
{
    PlayerTeam team = bot.GetTeam();
    
    // Check for rescue target already in progress — only release when ally is at >80% HP
    CrtBotMode current = cartTitanBotMode.ContainsKey(botId) ? cartTitanBotMode[botId] : CrtBotMode.Offensive;
    if (current == CrtBotMode.Rescue && cartTitanBotRescueTarget.ContainsKey(botId))
    {
        IPlayer existingTarget = cartTitanBotRescueTarget[botId];
        if (existingTarget != null && !existingTarget.IsDead && !existingTarget.IsRemoved)
        {
            PlayerModifiers tm = existingTarget.GetModifiers();
            float hpPct = (float)existingTarget.GetHealth() / (float)tm.MaxHealth;
            if (hpPct < CRT_BOT_RESCUE_HP_RELEASE)
            {
                // Keep rescuing until healed
                return CrtBotMode.Rescue;
            }
        }
        // Target healed or gone — release ally and fall through to fresh evaluation
        if (cartTitanLiftedAlly.ContainsKey(botId))
        {
            CartTitanReleaseAlly(bot, botId);
        }
        cartTitanBotRescueTarget.Remove(botId);
    }
    
    // Find best rescue candidate
    IPlayer bestCandidate = null;
    int bestScore = -1;
    
    foreach (IPlayer p in Game.GetPlayers())
    {
        if (p == null || p.IsDead || p.IsRemoved) continue;
        if (p.UniqueID == botId) continue;
        // Must be allied
        PlayerTeam pt = p.GetTeam();
        if (team != PlayerTeam.Independent && pt != team) continue;
        
        // Must be low HP
        PlayerModifiers pm = p.GetModifiers();
        float hp = (float)p.GetHealth() / (float)pm.MaxHealth;
        if (hp > CRT_BOT_RESCUE_HP_TRIGGER) continue;
        
        // Score:
        int score = 0;
        // Closest (4 pts)
        float dist = Vector2.Distance(botPos, p.GetWorldPosition());
        if (dist <= Vector2.Distance(botPos, (bestCandidate != null ? bestCandidate.GetWorldPosition() : botPos + new Vector2(99999f, 0f))))
            score += 4;
        // Is P1 or P2 (2 pts) — UserIdentifier 1 = P1, 2 = P2 (0 = no user / bot)
        if (p.UserIdentifier == 1 || p.UserIdentifier == 2)
            score += 2;
        // Is titan owner (3 pts)
        if (assignedTitanPowers.ContainsKey(p.UniqueID) && assignedTitanPowers[p.UniqueID] != TitanType.Pure)
            score += 3;
        // Is Armored titan (2 pts) — also still a titan power holder
        if (assignedTitanPowers.ContainsKey(p.UniqueID) && assignedTitanPowers[p.UniqueID] == TitanType.Armored)
            score += 2;
        
        if (score > bestScore || bestScore < 0)
        {
            bestScore = score;
            bestCandidate = p;
        }
    }
    
    if (bestCandidate != null)
    {
        cartTitanBotRescueTarget[botId] = bestCandidate;
        return CrtBotMode.Rescue;
    }
    
    return CrtBotMode.Offensive;
}

/// <summary>
/// Apply a new bot mode: toggle Cart Titan form if needed, set bot behavior set.
/// </summary>
private void CrtBotApplyMode(IPlayer bot, int botId, float currentTime, CartTitanForm currentForm, CrtBotMode newMode)
{
    CrtBotMode oldMode = cartTitanBotMode.ContainsKey(botId) ? cartTitanBotMode[botId] : CrtBotMode.None;
    
    // Toggle form if mode changed
    if (newMode == CrtBotMode.Rescue && currentForm != CartTitanForm.Rescue)
    {
        // Switch to Rescue form
        ToggleCartTitanForm(bot, botId);
    }
    else if (newMode == CrtBotMode.Offensive && currentForm != CartTitanForm.Offensive)
    {
        // Switch to Offensive form
        ToggleCartTitanForm(bot, botId);
    }
    
    cartTitanBotMode[botId] = newMode;
    
    // Apply BotBehavior and BotBehaviorSet
    bot.SetBotBehavior(new BotBehavior(true, PredefinedAIType.BotA));
    BotBehaviorSet bS = bot.GetBotBehaviorSet();
    bS.SearchItems = 0;
    bS.MeleeUsage = false;
    if (newMode == CrtBotMode.Rescue)
    {
        bS.EliminateEnemies = false;
        bS.RangedWeaponUsage = false;
        bS.MeleeWeaponUsage = false;
        bS.ChaseRange = 250;
        bS.GuardRange = 5;
    }
    else
    {
        // Offensive: EliminateEnemies = true, but melee off — AI will chase/engage normally
        bS.EliminateEnemies = true;
        bS.RangedWeaponUsage = false; // We handle ranged manually
        bS.MeleeWeaponUsage = false;
    }
    bot.SetBotBehaviorSet(bS);
}

private bool CrtBotIsSafeFleeNode(IObjectPathNode n)
{
    if (n == null || n.IsRemoved) return false;
    if (!n.GetNodeEnabled() || n.GetNodeBlockedByPathZone()) return false;
    if (n.GetIsElevatorNode() || n.GetFollowObject() != null) return false;
    PathNodeType t = n.GetPathNodeType();
    return t == PathNodeType.Ground || t == PathNodeType.Platform; // no ledge-grab / ladder nodes
}

private bool CrtBotConnUsable(IObjectPathNodeConnection c)
{
    return c != null && !c.IsRemoved && c.GetConnectionEnabled() && !c.GetConnectionBlockedByPathZone();
}

private IObjectPathNode CrtBotFindFleeNode(IPlayer bot, Vector2 threatPos)
{
    if (bot == null || bot.IsRemoved || bot.IsFalling) return null; // don't plan while airborne

    Vector2 botPos = bot.GetWorldPosition();
    Area searchArea = new Area(botPos - new Vector2(80f, 70f), botPos + new Vector2(80f, 70f));

    // 1. Collect only safe nodes
    var usable = new Dictionary<int, IObjectPathNode>();
    foreach (IObjectPathNode n in Game.GetObjectsByArea<IObjectPathNode>(searchArea, PhysicsLayer.Background))
        if (CrtBotIsSafeFleeNode(n)) usable[n.UniqueID] = n;
    if (usable.Count == 0) return null;

    // 2. Start node = nearest safe node to the bot
    IObjectPathNode start = null; float best = float.MaxValue;
    foreach (var n in usable.Values)
    {
        float d = Vector2.Distance(n.GetWorldPosition(), botPos);
        if (d < best) { best = d; start = n; }
    }
    if (start == null || best > 22f) return null; // bot isn't actually on the path network

    // 3. Flood-fill over enabled, unblocked connections (max 10 hops) => reachable set
    var reachable = new Dictionary<int, IObjectPathNode>();
    var queue = new Queue<KeyValuePair<IObjectPathNode, int>>();
    reachable[start.UniqueID] = start;
    queue.Enqueue(new KeyValuePair<IObjectPathNode, int>(start, 0));
    while (queue.Count > 0)
    {
        var cur = queue.Dequeue();
        if (cur.Value >= 10) continue;
        foreach (IObjectPathNodeConnection c in cur.Key.GetPathNodeConnections())
        {
            if (!CrtBotConnUsable(c)) continue;
            IObjectPathNode other = c.GetPathNodeAUniqueID() == cur.Key.UniqueID ? c.GetPathNodeB() : c.GetPathNodeA();
            if (other == null || reachable.ContainsKey(other.UniqueID) || !usable.ContainsKey(other.UniqueID)) continue;
            reachable[other.UniqueID] = other;
            queue.Enqueue(new KeyValuePair<IObjectPathNode, int>(other, cur.Value + 1));
        }
    }

    // 4. Nearest obstacle node (same as before, but also honouring node-level blocking)
    IObjectPathNode blocked = null; float bd = 22f;
    foreach (IObjectPathNode P in Game.GetObjectsByArea<IObjectPathNode>(searchArea, PhysicsLayer.Background))
    {
        if (P == null || P.IsRemoved) continue;
        float d = Vector2.Distance(P.GetWorldPosition(), botPos);
        if (d > bd) continue;
        bool bad = !P.GetNodeEnabled() || P.GetNodeBlockedByPathZone();
        if (!bad) foreach (var o in P.GetPathNodeConnections())
            if (o != null && (!o.GetConnectionEnabled() || o.GetConnectionBlockedByPathZone())) { bad = true; break; }
        if (bad) { blocked = P; bd = d; }
    }

    // 5. Pick the reachable node farthest from the threat, on the correct side of the obstacle,
    //    and on roughly the same floor as the bot (no drops to a lower level)
    IObjectPathNode result = null; float bestDist = -1f;
    foreach (var n in reachable.Values)
    {
        if (n.UniqueID == start.UniqueID) continue;
        Vector2 p = n.GetWorldPosition();
        if (Math.Abs(p.Y - botPos.Y) > 25f) continue;
        if (blocked != null)
        {
            float bx = blocked.GetWorldPosition().X;
            bool botRight = botPos.X - bx >= 0;
            if (botRight != (p.X - bx >= 0)) continue;
        }
        float d = Vector2.Distance(p, threatPos);
        if (d > bestDist) { bestDist = d; result = n; }
    }
    return result; // null => caller should NOT issue a move; just stay / use another behaviour
}

/// <summary>
/// Rescue mode tick: reach for low-HP ally and lift them programmatically, then flee from enemies.
/// </summary>
private void CrtBotTickRescue(IPlayer bot, int botId, float currentTime, Vector2 botPos)
{
    bool hasAlly = cartTitanLiftedAlly.ContainsKey(botId) && cartTitanLiftedAlly[botId] != null &&
                   !cartTitanLiftedAlly[botId].IsDead && !cartTitanLiftedAlly[botId].IsRemoved;
    
    // Find closest enemy
    IPlayer closestEnemy = (from p in Game.GetPlayers()
        let pt = p.GetTeam()
        let bt = bot.GetTeam()
        where p != null && !p.IsDead && !p.IsRemoved && p.UniqueID != botId &&
              (bt == PlayerTeam.Independent ? true : pt != bt)
        orderby Vector2.Distance(p.GetWorldPosition(), botPos) ascending
        select p).FirstOrDefault();
    
    if (!hasAlly)
    {
        // Check rescue target: must reach the ally before lifting them
        if (!cartTitanBotRescueTarget.ContainsKey(botId)) return;
        IPlayer target = cartTitanBotRescueTarget[botId];
        if (target == null || target.IsDead || target.IsRemoved)
        {
            cartTitanBotRescueTarget.Remove(botId);
            return;
        }
        
        Vector2 targetPos = target.GetWorldPosition();
        float distToAlly = Vector2.Distance(botPos, targetPos);
        
        // Check if any enemy is currently aiming at the rescue ally -
        // if so, abort approach and flee to safety (mirrors Attack Titan defensive hardening).
        bool allyUnderAim = false;
        {
            PlayerTeam botTeam = bot.GetTeam();
            int allyId = target.UniqueID;
            foreach (IPlayer otherPlayer in Game.GetPlayers())
            {
                if (otherPlayer == null || otherPlayer.IsDead || otherPlayer.IsRemoved) continue;
                if (otherPlayer.UniqueID == botId || otherPlayer.UniqueID == allyId) continue;
                PlayerTeam otherTeam = otherPlayer.GetTeam();
                if (botTeam != PlayerTeam.Independent && (otherTeam == botTeam || otherTeam == PlayerTeam.Independent)) continue;
                IPlayer aimedTarget = GetAimedPlayer(otherPlayer);
                if (aimedTarget != null && aimedTarget.UniqueID == allyId)
                {
                    allyUnderAim = true;
                    break;
                }
            }
        }
        
        if (allyUnderAim)
        {
            // Ally is in an enemy's aim ray - flee to safety rather than walking into fire
            Vector2 threatPos = closestEnemy != null ? closestEnemy.GetWorldPosition() : targetPos;
            IObjectPathNode preFleeNode = CrtBotFindFleeNode(bot, threatPos);
            if (preFleeNode != null)
            {
                BotBehaviorSet bS = bot.GetBotBehaviorSet();
                bS.EliminateEnemies = false;
                bS.RangedWeaponUsage = false;
                bS.MeleeWeaponUsage = false;
                bS.MeleeUsage = false;
                bS.ChaseRange = 20;
                bS.GuardRange = 9;
                bS.ChokePointPlayerCountThreshold = 0;
                bot.SetBotBehaviorSet(bS);
                bot.SetGuardTarget(preFleeNode);
            }
            return;
        }
        
        // Reached the ally? (within 28 units)
        if (distToAlly <= 28f)
        {
            CartTitanLiftAlly(bot, botId, target, currentTime);
        }
        else
        {
            // Move toward ally
            if (!(bot.GetGuardTarget() is IPlayer) || (IPlayer)bot.GetGuardTarget() != target)
            {
                bot.SetGuardTarget(target);
            }
        }
        return;
    }
    
    // Ally is lifted onto backpack: flee from enemies until ally HP > 80%
    if (closestEnemy == null || Vector2.Distance(closestEnemy.GetWorldPosition(), botPos) > CRT_BOT_AVOID_ENEMY_RANGE)
    {
        // No nearby enemy — stay safe
        return;
    }
    
    // Enemy is close — flee to path node furthest from enemy
    IObjectPathNode fleeNode = CrtBotFindFleeNode(bot, closestEnemy.GetWorldPosition());
    if (fleeNode != null)
    {
        BotBehaviorSet bS = bot.GetBotBehaviorSet();
        bS.EliminateEnemies = false;
        bS.RangedWeaponUsage = false;
        bS.MeleeWeaponUsage = false;
        bS.MeleeUsage = false;
        bS.ChaseRange = 20;
        bS.GuardRange = 9;
        bS.ChokePointPlayerCountThreshold = 0;
        bot.SetBotBehaviorSet(bS);
        bot.SetGuardTarget(fleeNode);
    }
}

private void CrtBotFreezeForAim(IPlayer bot, int botId)
{
    // Already disabled by something else (exhaustion, QuickCommand): leave it alone
    if (!bot.IsInputEnabled) return;

    bot.SetInputEnabled(false);
    cartTitanBotAimFrozen.Add(botId);
}

private void CrtBotReleaseAimFreeze(IPlayer bot, int botId)
{
    if (!cartTitanBotAimFrozen.Remove(botId)) return;
    if (bot == null || bot.IsRemoved || bot.IsDead) return;
    if (titanExhausted.ContainsKey(botId) && titanExhausted[botId]) return; // stay exhausted

    bot.SetInputEnabled(true);
}

/// <summary>
/// Offensive mode bot tick: runs away from close enemies to keep distance while continuously aiming & firing at valid targets.
/// </summary>
private void CrtBotTickOffensive(IPlayer bot, int botId, float currentTime, Vector2 botPos)
{
    // Find all alive valid enemies (excluding enemies within 30f of former-teammate Pure Titans) ordered by distance
    List<IPlayer> enemies = (from p in Game.GetPlayers()
        let bt = bot.GetTeam()
        let pt = p.GetTeam()
        where p != null && !p.IsDead && !p.IsRemoved && p.UniqueID != botId &&
              (bt == PlayerTeam.Independent ? true : pt != bt) &&
              !IsProtectedByFormerTeammatePureTitan(bot, p)
        orderby Vector2.Distance(p.GetWorldPosition(), botPos) ascending
        select p).ToList();
    
    if (enemies.Count == 0)
    {
        CrtBotReleaseAimFreeze(bot, botId);
        BotBehaviorSet passiveBs = bot.GetBotBehaviorSet();
        if (passiveBs.EliminateEnemies)
        {
            passiveBs.EliminateEnemies = false;
            bot.SetBotBehaviorSet(passiveBs);
        }
        return;
    }
    
    IPlayer closestEnemy = enemies[0];
    
    // --- 1. Movement: Run away / kite if any enemy is within avoidance range ---
    bool enemyTooClose = Vector2.Distance(closestEnemy.GetWorldPosition(), botPos) <= CRT_BOT_AVOID_ENEMY_RANGE;
    if (enemyTooClose)
    {
        IObjectPathNode fleeNode = CrtBotFindFleeNode(bot, closestEnemy.GetWorldPosition());
        if (fleeNode != null)
        {
            BotBehaviorSet bS = bot.GetBotBehaviorSet();
            bS.EliminateEnemies = false;
            bS.RangedWeaponUsage = false;
            bS.MeleeWeaponUsage = false;
            bS.MeleeUsage = false;
            bS.ChaseRange = 20;
            bS.GuardRange = 9;
            bS.ChokePointPlayerCountThreshold = 0;
            bot.SetBotBehaviorSet(bS);
            bot.SetGuardTarget(fleeNode);
        }
    }
    else
    {
        // Enemy is at a safe distance: move normally to patrol / engage
        BotBehaviorSet firebS = bot.GetBotBehaviorSet();
        if (!firebS.EliminateEnemies)
        {
            firebS.EliminateEnemies = true;
            firebS.ChaseRange = 0;
            firebS.GuardRange = 0;
            firebS.ChokePointPlayerCountThreshold = 1;
            bot.SetBotBehaviorSet(firebS);
            bot.SetGuardTarget(null);
        }
    }
    
    // --- 2. Target Selection: Prioritize closest enemy with clear line-of-sight (fallback to closest) ---
    Vector2 gunPos = botPos + new Vector2(0f, CART_GUN_OFFSET_Y);
    RayCastInput losInput = new RayCastInput(true)
    {
        ProjectileHit = RayCastFilterMode.True
    };
    
    IPlayer targetEnemy = null;
    foreach (IPlayer e in enemies)
    {
        Vector2 ePos = e.GetWorldPosition() + new Vector2(0f, 10f);
        RayCastResult[] hits = Game.RayCast(gunPos, ePos, losInput);
        if (hits.Length == 0 || !hits[0].Hit || hits[0].IsPlayer || hits[0].ObjectID == e.UniqueID)
        {
            targetEnemy = e;
            break;
        }
    }
    if (targetEnemy == null)
        targetEnemy = closestEnemy;
    
    // Determine bullet type: always prefer Sniper unless an enemy is closer than CRT_BOT_M60_RANGE (then M60)
    bool useSniper = Vector2.Distance(closestEnemy.GetWorldPosition(), botPos) > CRT_BOT_M60_RANGE;
    
    // Switch gun if needed: each time bot wants to switch, wait CRT_BOT_GUN_SWITCH_DELAY ms first
    bool currentSniper = cartTitanGunIsSniper.ContainsKey(botId) && cartTitanGunIsSniper[botId];
    bool isSwitchingGun = false;
    if (useSniper != currentSniper)
    {
        bool pendingTarget;
        if (!cartTitanBotPendingGunTarget.TryGetValue(botId, out pendingTarget) || pendingTarget != useSniper)
        {
            cartTitanBotPendingGunTarget[botId] = useSniper;
            cartTitanBotPendingGunSwitchTime[botId] = currentTime + CRT_BOT_GUN_SWITCH_DELAY;
            isSwitchingGun = true;
        }
        else if (currentTime >= cartTitanBotPendingGunSwitchTime[botId])
        {
            CartTitanSwitchGun(botId, useSniper);
            cartTitanBotPendingGunTarget.Remove(botId);
            cartTitanBotPendingGunSwitchTime.Remove(botId);
        }
        else
        {
            isSwitchingGun = true;
        }
    }
    else
    {
        cartTitanBotPendingGunTarget.Remove(botId);
        cartTitanBotPendingGunSwitchTime.Remove(botId);
    }
    
    bool isSniper = cartTitanGunIsSniper.ContainsKey(botId) && cartTitanGunIsSniper[botId];
    
    // Turn bot to face target so gun can physically aim forward at them
    Vector2 enemyPos = targetEnemy.GetWorldPosition() + new Vector2(0f, 10f);
    Vector2 toEnemy = enemyPos - gunPos;
    if (toEnemy == Vector2.Zero)
    {
        CrtBotReleaseAimFreeze(bot, botId);
        return;
    }
    
    int targetFacing = (toEnemy.X >= 0) ? 1 : -1;
    if (bot.FacingDirection != targetFacing)
    {
        bot.SetFaceDirection(targetFacing);
    }
    
    // Calculate elevation angle relative to forward facing
    // Atan2(Y, Math.Abs(X)) gives:
    //   Y > 0 -> positive angle (aim UP)
    //   Y < 0 -> negative angle (aim DOWN)
    // This perfectly matches aimDirection = (FacingDirection * cos(angle), sin(angle))
    float forwardDist = Math.Max(1f, Math.Abs(toEnemy.X));
    float desiredElevation = (float)Math.Atan2(toEnemy.Y, forwardDist);
    float desiredAngle = MathHelper.Clamp(desiredElevation, CART_GUN_AIM_MIN_ANGLE, CART_GUN_AIM_MAX_ANGLE);
    
    // Smoothly adjust aim angle each tick like human players
    float currentAngle = cartTitanGunAimAngle.ContainsKey(botId) ? cartTitanGunAimAngle[botId] : 0f;
    float aimSpeed = isSniper ? 0.07f : 0.12f;
    float angleDiff = desiredAngle - currentAngle;

    if (cartTitanGunPipe.ContainsKey(botId) && Math.Abs(angleDiff) > CRT_BOT_AIM_DEADZONE)
    {
        // Pipe has to move: stand still, then step toward the target angle
        CrtBotFreezeForAim(bot, botId);

        if (Math.Abs(angleDiff) <= aimSpeed)
            currentAngle = desiredAngle;
        else
            currentAngle += Math.Sign(angleDiff) * aimSpeed;

        cartTitanGunAimAngle[botId] = currentAngle;
    }
    else
    {
        // Pipe is steady: the bot may move again
        CrtBotReleaseAimFreeze(bot, botId);
    }
    
    // If target's actual elevation is outside physical gun arc, skip firing (can't aim that high/low)
    if (desiredElevation < CART_GUN_AIM_MIN_ANGLE || desiredElevation > CART_GUN_AIM_MAX_ANGLE)
        return;
    
    // Wait until gun aim has smoothly aligned close to target before firing (within ~7 degrees)
    if (Math.Abs(desiredAngle - currentAngle) > 0.12f)
        return;
    
    // Do not fire current gun while switching gun modes
    if (isSwitchingGun)
        return;
    
    if (!isSniper)
    {
        if (Vector2.Distance(gunPos, enemyPos) > CART_AIR_RANGE) return;
        float c = (float)Math.Cos(currentAngle), s = (float)Math.Sin(currentAngle);
        Vector2 airDir = new Vector2(bot.FacingDirection * c, s);
        CartTitanFireAir(bot, botId, gunPos + airDir * 10f, airDir, currentTime);
        return;
    }

    // Check fire interval
    float fireInterval = 1500f;
    if (cartTitanLastBulletFireTime.ContainsKey(botId) &&
        currentTime - cartTitanLastBulletFireTime[botId] < fireInterval)
        return;
    
    // Energy check: don't fire if not enough
    PlayerModifiers crtMods = bot.GetModifiers();
    float energyCost = crtMods.MaxEnergy * CART_GUN_ENERGY_PER_BULLET_SNIPER;
    if (crtMods.CurrentEnergy < energyCost) return;
    
    // Compute current muzzle position and aim direction along the gun's physical direction
    float cosAngle = (float)Math.Cos(currentAngle);
    float sinAngle = (float)Math.Sin(currentAngle);
    Vector2 aimDir = new Vector2(bot.FacingDirection * cosAngle, sinAngle);
    Vector2 muzzlePos = gunPos + aimDir * 10f;
    
    // Check line of sight from muzzle to enemy (don't shoot into walls)
    RayCastResult[] muzzleWallHits = Game.RayCast(muzzlePos, enemyPos, losInput);
    if (muzzleWallHits.Length > 0 && muzzleWallHits[0].Hit && !muzzleWallHits[0].IsPlayer && muzzleWallHits[0].ObjectID != targetEnemy.UniqueID)
    {
        return; // Wall/ground in the way!
    }
    
    // Scale accuracy based on distance to target (closer = higher accuracy)
    float targetDist = Vector2.Distance(muzzlePos, enemyPos);
    float accT = MathHelper.Clamp((targetDist - CRT_BOT_ACC_NEAR_DIST) / (CRT_BOT_ACC_FAR_DIST - CRT_BOT_ACC_NEAR_DIST), 0f, 1f);
    float shotAccuracy = CRT_BOT_ACC_NEAR + (CRT_BOT_ACC_FAR - CRT_BOT_ACC_NEAR) * accT;
    
    // Apply accuracy spread if accuracy < 100%
    if (shotAccuracy < 1f && rnd.NextDouble() > shotAccuracy)
    {
        float spread = (float)((rnd.NextDouble() * 2.0 - 1.0) * CRT_BOT_AIM_SPREAD_MAX);
        float cosS = (float)Math.Cos(spread);
        float sinS = (float)Math.Sin(spread);
        aimDir = new Vector2(aimDir.X * cosS - aimDir.Y * sinS, aimDir.X * sinS + aimDir.Y * cosS);
    }
    
    if (CrtBotShotWouldHitAlly(bot, muzzlePos, aimDir, isSniper)) return;
    
    // Fire & play sound!
    cartTitanLastBulletFireTime[botId] = currentTime;
    IProjectile proj = Game.SpawnProjectile(ProjectileItem.SNIPER, muzzlePos, aimDir, ProjectilePowerup.Fire);
    if (proj != null)
    {
        proj.PowerupFireActive = true;
        proj.Velocity *= CART_SNIPER_BULLET_SPEED;
    }
    Game.PlaySound("Sniper", muzzlePos);
    
    crtMods.CurrentEnergy = Math.Max(0f, crtMods.CurrentEnergy - energyCost);
    bot.SetModifiers(crtMods);
}

private const float CRT_BOT_FF_RANGE = 600f;   // how far behind the muzzle target to look for allies
private const float CRT_BOT_FF_MARGIN = 4f;    // safety padding around each ally
private const float CRT_BOT_FF_LEAD_SEC = 0.15f; // where a moving ally will be shortly

private bool CrtBotShotWouldHitAlly(IPlayer bot, Vector2 muzzlePos, Vector2 aimDir, bool isSniper)
{
    // Same spread angles the gun really fires
    float[] spreads = isSniper ? new float[] { 0f } : new float[] { -0.035f, 0f, 0.035f };
    IPlayer[] players = Game.GetPlayers();

    foreach (float angle in spreads)
    {
        float c = (float)Math.Cos(angle);
        float s = (float)Math.Sin(angle);
        Vector2 dir = new Vector2(aimDir.X * c - aimDir.Y * s, aimDir.X * s + aimDir.Y * c);
        Vector2 end = muzzlePos + dir * CRT_BOT_FF_RANGE;

        // Stop the path at the first solid map tile
        RayCastInput wallInput = new RayCastInput(true)
        {
            ClosestHitOnly = true,
            MaskBits = 0x0001,
            FilterOnMaskBits = true
        };
        RayCastResult[] walls = Game.RayCast(muzzlePos, end, wallInput);
        if (walls.Length > 0 && walls[0].Hit) end = walls[0].Position;

        foreach (IPlayer ally in players)
        {
            if (ally == null || ally.IsDead || ally.IsRemoved || ally.UniqueID == bot.UniqueID) continue;

            bool carried = cartTitanLiftedAlly.ContainsKey(bot.UniqueID) &&
                           cartTitanLiftedAlly[bot.UniqueID] != null &&
                           cartTitanLiftedAlly[bot.UniqueID].UniqueID == ally.UniqueID;
            if (!carried && !IsTeammate(bot, ally)) continue;

            Area box = ally.GetAABB();
            box.Grow(CRT_BOT_FF_MARGIN);

            // Check the ally now and where they are heading
            Vector2 move = ally.GetLinearVelocity() * CRT_BOT_FF_LEAD_SEC;
            if (CrtSegmentHitsArea(muzzlePos, end, box) ||
                CrtSegmentHitsArea(muzzlePos - move, end - move, box))
                return true;
        }
    }
    return false;
}

private bool CrtSegmentHitsArea(Vector2 a, Vector2 b, Area box)
{
    float tMin = 0f, tMax = 1f;
    return CrtClipAxis(a.X, b.X - a.X, box.Left, box.Right, ref tMin, ref tMax) &&
           CrtClipAxis(a.Y, b.Y - a.Y, box.Bottom, box.Top, ref tMin, ref tMax);
}

private bool CrtClipAxis(float start, float delta, float min, float max, ref float tMin, ref float tMax)
{
    if (Math.Abs(delta) < 0.0001f) return start >= min && start <= max;

    float t1 = (min - start) / delta;
    float t2 = (max - start) / delta;
    tMin = Math.Max(tMin, Math.Min(t1, t2));
    tMax = Math.Min(tMax, Math.Max(t1, t2));
    return tMin <= tMax;
}

private void CleanupCartTitanData(int playerId)
{
    CrtBotReleaseAimFreeze(Game.GetPlayer(playerId), playerId);
    // Reset burn modifier if titan was in Offensive form
    if (cartTitanForm.ContainsKey(playerId) && cartTitanForm[playerId] == CartTitanForm.Offensive)
    {
        IPlayer cartPlayer = Game.GetPlayer(playerId);
        if (cartPlayer != null && !cartPlayer.IsDead && !cartPlayer.IsRemoved)
        {
            PlayerModifiers cMods = cartPlayer.GetModifiers();
            cMods.CanBurn = 1;
            cMods.ProjectileDamageDealtModifier = (originalModifiers.ContainsKey(playerId) && originalModifiers[playerId].ProjectileDamageDealtModifier >= 0f)
                ? originalModifiers[playerId].ProjectileDamageDealtModifier
                : -2f;
            cartPlayer.SetModifiers(cMods);
        }
    }
    
    // Release lifted ally (restore modifiers)
    if (cartTitanLiftedAlly.ContainsKey(playerId))
    {
        IPlayer ally = cartTitanLiftedAlly[playerId];
        CartRescuedAllyData data = null;
        if (cartTitanLiftedAllyData.ContainsKey(playerId))
        {
            data = cartTitanLiftedAllyData[playerId];
            cartTitanLiftedAllyData.Remove(playerId);
        }
        
        if (ally != null && !ally.IsDead && !ally.IsRemoved)
        {
            PlayerModifiers allyMods = ally.GetModifiers();
            if (data != null)
            {
                allyMods.MeleeDamageTakenModifier      = (data.OriginalMeleeDamageTaken < 0) ? -2f : data.OriginalMeleeDamageTaken;
                allyMods.ProjectileDamageTakenModifier = (data.OriginalProjDamageTaken < 0) ? -2f : data.OriginalProjDamageTaken;
                allyMods.ExplosionDamageTakenModifier  = (data.OriginalExplDamageTaken < 0) ? -2f : data.OriginalExplDamageTaken;
                allyMods.ImpactDamageTakenModifier     = (data.OriginalImpactDamageTaken < 0) ? -2f : data.OriginalImpactDamageTaken;
                allyMods.CanBurn = (data.OriginalCanBurn == 0) ? 0 : 1;
            }
            else
            {
                allyMods.MeleeDamageTakenModifier      = -2f;
                allyMods.ProjectileDamageTakenModifier = -2f;
                allyMods.ExplosionDamageTakenModifier  = -2f;
                allyMods.ImpactDamageTakenModifier     = -2f;
                allyMods.CanBurn = 1;
            }
            ally.SetModifiers(allyMods);
        }
        cartTitanLiftedAlly.Remove(playerId);
    }
    cartTitanLiftNextCostTime.Remove(playerId);
    cartTitanLiftedAllyData.Remove(playerId);
    
    // Destroy gun pipe
    CartTitanDestroyGunPipe(playerId);
    
    // Destroy crosshair
    CartTitanDestroyCrosshair(playerId);
    
    // Destroy sniper laser sight
    CartTitanDestroySniperLaser(playerId);
    
    // Destroy back object
    if (cartTitanBackObject.ContainsKey(playerId))
    {
        IObject obj = cartTitanBackObject[playerId];
        if (obj != null && !obj.IsRemoved) obj.Remove();
        cartTitanBackObject.Remove(playerId);
    }
    
    cartTitanForm.Remove(playerId);
    cartTitanGunIsSniper.Remove(playerId);
    cartTitanBlockHeld.Remove(playerId);
    cartTitanGunAimAngle.Remove(playerId);
    cartTitanAimUpHoldTime.Remove(playerId);
    cartTitanAimDownHoldTime.Remove(playerId);
    cartTitanLastBulletFireTime.Remove(playerId);
    cartAirNextSoundTime.Remove(playerId);
    
    // Cart Titan bot state
    cartTitanBotMode.Remove(playerId);
    cartTitanBotRescueTarget.Remove(playerId);
    cartTitanBotLastModeCheck.Remove(playerId);
    cartTitanBotLastBehCheck.Remove(playerId);
    cartTitanBotIsAvoiding.Remove(playerId);
    cartTitanBotLockedEnemy.Remove(playerId);
    cartTitanBotLockedIsSniper.Remove(playerId);
    cartTitanBotPendingGunTarget.Remove(playerId);
    cartTitanBotPendingGunSwitchTime.Remove(playerId);
    
    // Beast Titan state
    beastTitanRockMode.Remove(playerId);
    beastTitanFireThrows.Remove(playerId);
    beastTitanReservedShurikens.Remove(playerId);
    beastTitanTransformTime.Remove(playerId);
    
    // Beast Titan aim line
    ClearBeastAimLine(playerId);
    beastAimLastDir.Remove(playerId);
    beastAimLastTime.Remove(playerId);
    
    // Beast Titan bot state
    beastTitanBotMode.Remove(playerId);
    beastTitanBotLastThrowTime.Remove(playerId);
    beastTitanBotThrowLockUntil.Remove(playerId);
    beastTitanBotLastRockTypeCheck.Remove(playerId);
    beastTitanBotLockedEnemy.Remove(playerId);
    beastTitanBotLockedIsLarge.Remove(playerId);
    beastTitanBotLastShurikenGiveTime.Remove(playerId);
    beastTitanBotFleeTarget.Remove(playerId);
}

// ============================================================
// HUMAN-FORM BOT FEAR OF TITANS
// ============================================================

// ---- Tuning ----
private const float FEAR_TRIGGER_RANGE = 45f;
private const float FEAR_Y_TOLERANCE = 40f;
private const float FEAR_RELEASE_RANGE_MULT = 1.6f;
private const float FEAR_CHECK_INTERVAL = 600f;
private const float FEAR_START_CHANCE = 0.95f;
private const float FEAR_MIN_DURATION = 1200f;
private const float FEAR_MAX_DURATION = 2200f;
private const float FEAR_COOLDOWN = 2000f;
private const float FEAR_BRAVE_COOLDOWN = 2000f;
private const float FEAR_NO_PATH_COOLDOWN = 1000f;
private const float FEAR_REPATH_INTERVAL = 600f;
private const float FEAR_SEARCH_HALF_W = 55f;
private const float FEAR_SEARCH_HALF_H = 45f;
private const int FEAR_MAX_HOPS = 5;
private const float FEAR_MAX_NODE_DISTANCE = 45f;
private const float FEAR_FLOOR_TOLERANCE = 20f;
private const float FEAR_MIN_DISTANCE_GAIN = 8f;
private const float FEAR_CLEANUP_INTERVAL = 2000f;

// ---- State ----
private class HumanBotFearData
{
    public BotBehaviorSet Snapshot;
    public IObject PrevGuardTarget;
    public float EndTime;
    public float NextRepathTime;
    public int NodeId;
}

private Dictionary<int, HumanBotFearData> humanBotFear = new Dictionary<int, HumanBotFearData>();
private Dictionary<int, float> humanBotFearNextCheck = new Dictionary<int, float>();
private Dictionary<int, float> humanBotFearCooldownUntil = new Dictionary<int, float>();
private float humanBotFearLastCleanup = 0f;

// Former-teammate Pure Titan no-target zone (for human bots & Attack/Jaw/Armored bots)
private const float PURE_TITAN_NO_TARGET_RADIUS = 30f;
private HashSet<int> avoidingPureNoTargetBots = new HashSet<int>();
private HashSet<int> forcedAwayFromPureBots = new HashSet<int>();

private bool IsFormerTeammatePureTitan(IPlayer player, IPlayer target)
{
    if (player == null || target == null) return false;
    int targetId = target.UniqueID;
    if (!titanPlayers.ContainsKey(targetId) || titanPlayers[targetId] != TitanType.Pure) return false;
    PlayerTeam myTeam = originalTeams.ContainsKey(player.UniqueID) ? originalTeams[player.UniqueID] : player.GetTeam();
    if (myTeam == PlayerTeam.Independent || myTeam == PlayerTeam.Team4) return false;
    PlayerTeam targetOrigTeam;
    return originalTeams.TryGetValue(targetId, out targetOrigTeam) && targetOrigTeam == myTeam;
}

private bool IsProtectedByFormerTeammatePureTitan(IPlayer player, IPlayer target)
{
    if (player == null || target == null) return false;
    if (IsFormerTeammatePureTitan(player, target)) return true;

    PlayerTeam myTeam = originalTeams.ContainsKey(player.UniqueID) ? originalTeams[player.UniqueID] : player.GetTeam();
    if (myTeam == PlayerTeam.Independent || myTeam == PlayerTeam.Team4) return false;

    Vector2 targetPos = target.GetWorldPosition();
    foreach (var kv in titanPlayers)
    {
        if (kv.Value != TitanType.Pure) continue;
        IPlayer pure = Game.GetPlayer(kv.Key);
        if (pure == null || pure.IsDead || pure.IsRemoved) continue;
        PlayerTeam pureOrigTeam;
        if (!originalTeams.TryGetValue(kv.Key, out pureOrigTeam) || pureOrigTeam != myTeam) continue;

        if (Vector2.Distance(targetPos, pure.GetWorldPosition()) <= PURE_TITAN_NO_TARGET_RADIUS)
            return true;
    }
    return false;
}

private IPlayer FindClosestValidEnemy(IPlayer bot, int botId)
{
    Vector2 botPos = bot.GetWorldPosition();
    IPlayer best = null;
    float bestDist = float.MaxValue;
    foreach (IPlayer p in Game.GetPlayers())
    {
        if (p == null || p.IsDead || p.IsRemoved || p.UniqueID == botId) continue;
        if (IsTeammate(bot, p) || IsProtectedByFormerTeammatePureTitan(bot, p)) continue;
        float dist = Vector2.Distance(botPos, p.GetWorldPosition());
        if (dist < bestDist)
        {
            bestDist = dist;
            best = p;
        }
    }
    return best;
}

private void EnforcePureTitanNoTargetTick(IPlayer bot, int botId)
{
    // Quick exit if there are no living former-teammate Pure Titans for this bot
    bool anyFormerPure = false;
    foreach (var kv in titanPlayers)
    {
        if (kv.Value != TitanType.Pure) continue;
        IPlayer pure = Game.GetPlayer(kv.Key);
        if (pure != null && !pure.IsDead && !pure.IsRemoved && IsFormerTeammatePureTitan(bot, pure))
        {
            anyFormerPure = true;
            break;
        }
    }

    if (!anyFormerPure)
    {
        if (forcedAwayFromPureBots.Remove(botId))
        {
            bot.SetForcedBotTarget(null);
        }
        if (avoidingPureNoTargetBots.Remove(botId) && !humanBotFear.ContainsKey(botId))
        {
            BotBehaviorSet bS = bot.GetBotBehaviorSet();
            if (bS != null && !bS.EliminateEnemies)
            {
                bS.EliminateEnemies = true;
                bot.SetBotBehaviorSet(bS);
            }
        }
        return;
    }

    // Do not target any enemy within 30f of a former-teammate Pure Titan (nor the Pure Titan itself)
    IPlayer curTarget = bot.GetBotTarget() as IPlayer;
    if (curTarget != null && IsProtectedByFormerTeammatePureTitan(bot, curTarget))
    {
        IPlayer validEnemy = FindClosestValidEnemy(bot, botId);
        if (validEnemy != null)
        {
            bot.SetForcedBotTarget(validEnemy);
            forcedAwayFromPureBots.Add(botId);
            avoidingPureNoTargetBots.Remove(botId);
        }
        else
        {
            bot.SetForcedBotTarget(null);
            forcedAwayFromPureBots.Remove(botId);
            avoidingPureNoTargetBots.Add(botId);
            BotBehaviorSet bS = bot.GetBotBehaviorSet();
            if (bS != null && bS.EliminateEnemies)
            {
                bS.EliminateEnemies = false;
                bot.SetBotBehaviorSet(bS);
            }
        }
    }
    else if (forcedAwayFromPureBots.Contains(botId))
    {
        if (curTarget == null || curTarget.IsDead || curTarget.IsRemoved)
        {
            bot.SetForcedBotTarget(null);
            forcedAwayFromPureBots.Remove(botId);
        }
    }
    else if (avoidingPureNoTargetBots.Contains(botId) && !humanBotFear.ContainsKey(botId))
    {
        if (FindClosestValidEnemy(bot, botId) != null)
        {
            avoidingPureNoTargetBots.Remove(botId);
            BotBehaviorSet bS = bot.GetBotBehaviorSet();
            if (bS != null && !bS.EliminateEnemies)
            {
                bS.EliminateEnemies = true;
                bot.SetBotBehaviorSet(bS);
            }
        }
    }
}

private void CheckForceDetachPureTitans()
{
    if (titanPlayers.Count == 0 || nurseRespawning.Count > 0) return;

    HashSet<PlayerTeam> aliveOriginalTeams = new HashSet<PlayerTeam>();
    List<IPlayer> livingPureTitans = new List<IPlayer>();
    int nonPureAliveCount = 0;

    foreach (IPlayer p in Game.GetPlayers())
    {
        if (p == null || p.IsDead || p.IsRemoved) continue;
        int pid = p.UniqueID;
        if (nurseIds.Contains(pid)) continue;

        TitanType tType;
        if (titanPlayers.TryGetValue(pid, out tType) && tType == TitanType.Pure)
        {
            livingPureTitans.Add(p);
            PlayerTeam origTeam;
            if (originalTeams.TryGetValue(pid, out origTeam))
                aliveOriginalTeams.Add(origTeam);
        }
        else
        {
            nonPureAliveCount++;
            aliveOriginalTeams.Add(p.GetTeam());
        }
    }

    if (livingPureTitans.Count == 0) return;

    // Detach all remaining Pure Titans when only one original team remains or no non-Pure players are left
    if (aliveOriginalTeams.Count <= 1 || nonPureAliveCount == 0)
    {
        foreach (IPlayer pure in livingPureTitans)
        {
            int pureId = pure.UniqueID;
            nurseSkipCorpses.Add(pureId);
            DetachTitan(pure, pureId, true);
        }
    }
}

private void HumanBotFearTick(IPlayer bot, int botId, float currentTime)
{
    bool fleeing = humanBotFear.ContainsKey(botId);
    if (!fleeing && titanPlayers.Count == 0) return;

    if (fleeing)
    {
        HumanBotFearData data = humanBotFear[botId];

        if (currentTime >= data.EndTime || bot.IsCaughtByPlayerInGrab || !bot.IsInputEnabled)
        {
            HumanBotFearEnd(bot, botId, currentTime, true);
            return;
        }

        IPlayer stillThreat = HumanBotFindThreateningTitan(bot, botId, FEAR_TRIGGER_RANGE * FEAR_RELEASE_RANGE_MULT);
        if (stillThreat == null)
        {
            HumanBotFearEnd(bot, botId, currentTime, true);
            return;
        }

        if (currentTime >= data.NextRepathTime)
        {
            data.NextRepathTime = currentTime + FEAR_REPATH_INTERVAL;
            IObjectPathNode fearFleeNode = HumanBotFindFleeNode(bot, stillThreat.GetWorldPosition());
            if (fearFleeNode != null && fearFleeNode.UniqueID != data.NodeId)
            {
                data.NodeId = fearFleeNode.UniqueID;
                bot.SetGuardTarget(fearFleeNode);
            }
        }
        return;
    }

    float nextCheck;
    if (humanBotFearNextCheck.TryGetValue(botId, out nextCheck) && currentTime < nextCheck) return;
    humanBotFearNextCheck[botId] = currentTime + FEAR_CHECK_INTERVAL;

    float cooldownUntil;
    if (humanBotFearCooldownUntil.TryGetValue(botId, out cooldownUntil) && currentTime < cooldownUntil) return;

    if (bot.IsDead || bot.IsRemoved || bot.IsFalling || bot.IsCaughtByPlayerInGrab || !bot.IsInputEnabled) return;

    BotBehavior beh = bot.GetBotBehavior();
    if (beh == null || !beh.Active || beh.PredefinedAI == PredefinedAIType.ZombieA) return;

    IPlayer threat = HumanBotFindThreateningTitan(bot, botId, FEAR_TRIGGER_RANGE);
    if (threat == null) return;

    if (rnd.NextDouble() > FEAR_START_CHANCE)
    {
        humanBotFearCooldownUntil[botId] = currentTime + FEAR_BRAVE_COOLDOWN;
        return;
    }

    IObjectPathNode fearStartNode = HumanBotFindFleeNode(bot, threat.GetWorldPosition());
    if (fearStartNode == null)
    {
        humanBotFearCooldownUntil[botId] = currentTime + FEAR_NO_PATH_COOLDOWN;
        return;
    }

    HumanBotFearData newData = new HumanBotFearData();
    newData.Snapshot = bot.GetBotBehaviorSet();
    newData.PrevGuardTarget = bot.GetGuardTarget();
    newData.EndTime = currentTime + FEAR_MIN_DURATION + (float)(rnd.NextDouble() * (FEAR_MAX_DURATION - FEAR_MIN_DURATION));
    newData.NextRepathTime = currentTime + FEAR_REPATH_INTERVAL;
    newData.NodeId = fearStartNode.UniqueID;
    humanBotFear[botId] = newData;

    BotBehaviorSet bS = bot.GetBotBehaviorSet();
    bS.EliminateEnemies = false;
    bS.MeleeUsage = false;
    bS.MeleeWeaponUsage = false;
    bS.ChaseRange = 20;
    bS.GuardRange = 9;
    bS.ChokePointPlayerCountThreshold = 0;
    bot.SetBotBehaviorSet(bS);
    bot.SetGuardTarget(fearStartNode);
}

private void HumanBotFearEnd(IPlayer bot, int botId, float currentTime, bool applyCooldown)
{
    HumanBotFearData data;
    if (!humanBotFear.TryGetValue(botId, out data)) return;
    humanBotFear.Remove(botId);

    if (applyCooldown)
        humanBotFearCooldownUntil[botId] = currentTime + FEAR_COOLDOWN;

    if (bot == null || bot.IsRemoved || bot.IsDead) return;

    BotBehaviorSet cur = bot.GetBotBehaviorSet();
    BotBehaviorSet snap = data.Snapshot;
    if (cur != null && snap != null)
    {
        cur.EliminateEnemies = avoidingPureNoTargetBots.Contains(botId) ? false : snap.EliminateEnemies;
        cur.MeleeUsage = snap.MeleeUsage;
        cur.MeleeWeaponUsage = snap.MeleeWeaponUsage;
        cur.ChaseRange = snap.ChaseRange;
        cur.GuardRange = snap.GuardRange;
        cur.ChokePointPlayerCountThreshold = snap.ChokePointPlayerCountThreshold;
        bot.SetBotBehaviorSet(cur);
    }

    if (data.PrevGuardTarget != null && !data.PrevGuardTarget.IsRemoved)
        bot.SetGuardTarget(data.PrevGuardTarget);
    else
        bot.SetGuardTarget(null);
}

private IPlayer HumanBotFindThreateningTitan(IPlayer bot, int botId, float range)
{
    Vector2 botPos = bot.GetWorldPosition();
    foreach (var kv in titanPlayers)
    {
        IPlayer titan = Game.GetPlayer(kv.Key);
        if (titan == null || titan.IsDead || titan.IsRemoved) continue;
        if (IsTeammate(bot, titan)) continue;
        Vector2 titanPos = titan.GetWorldPosition();
        float dx = titanPos.X - botPos.X;
        float dy = titanPos.Y - botPos.Y;
        if (Math.Abs(dy) > FEAR_Y_TOLERANCE) continue;
        if (Math.Sqrt(dx * dx + dy * dy) <= range)
            return titan;
    }
    return null;
}

private IObjectPathNode HumanBotFindFleeNode(IPlayer bot, Vector2 threatPos)
{
    if (bot == null || bot.IsRemoved || bot.IsFalling) return null;

    Vector2 botPos = bot.GetWorldPosition();
    float botDistToThreat = Vector2.Distance(botPos, threatPos);

    Area searchArea = new Area(
        botPos.Y + FEAR_SEARCH_HALF_H,
        botPos.X - FEAR_SEARCH_HALF_W,
        botPos.Y - FEAR_SEARCH_HALF_H,
        botPos.X + FEAR_SEARCH_HALF_W
    );

    IObjectPathNode[] nearbyNodes = Game.GetObjectsByArea<IObjectPathNode>(searchArea, PhysicsLayer.Background);
    if (nearbyNodes == null || nearbyNodes.Length == 0) return null;

    IObjectPathNode startNode = null;
    float bestStartDist = float.MaxValue;
    foreach (IObjectPathNode n in nearbyNodes)
    {
        if (!CrtBotIsSafeFleeNode(n)) continue;
        float d = Vector2.Distance(n.GetWorldPosition(), botPos);
        if (d < bestStartDist) { bestStartDist = d; startNode = n; }
    }
    if (startNode == null || bestStartDist > 22f) return null; // bot not on the path network

    // Flood-fill up to FEAR_MAX_HOPS hops, find the node farthest from threat
    // Flood-fill using the same connection API as CrtBotFindFleeNode
    var reachable = new Dictionary<int, IObjectPathNode>();
    var bfsQueue = new Queue<KeyValuePair<IObjectPathNode, int>>();
    reachable[startNode.UniqueID] = startNode;
    bfsQueue.Enqueue(new KeyValuePair<IObjectPathNode, int>(startNode, 0));

    while (bfsQueue.Count > 0)
    {
        var cur = bfsQueue.Dequeue();
        if (cur.Value >= FEAR_MAX_HOPS) continue;
        foreach (IObjectPathNodeConnection c in cur.Key.GetPathNodeConnections())
        {
            if (!CrtBotConnUsable(c)) continue;
            IObjectPathNode other = c.GetPathNodeAUniqueID() == cur.Key.UniqueID
                ? c.GetPathNodeB() : c.GetPathNodeA();
            if (other == null || reachable.ContainsKey(other.UniqueID)) continue;
            if (!CrtBotIsSafeFleeNode(other)) continue;
            reachable[other.UniqueID] = other;
            bfsQueue.Enqueue(new KeyValuePair<IObjectPathNode, int>(other, cur.Value + 1));
        }
    }

    IObjectPathNode bestNode = null;
    float bestScore = float.MinValue;

    foreach (var kv in reachable)
    {
        if (kv.Key == startNode.UniqueID) continue;
        IObjectPathNode n = kv.Value;
        Vector2 nPos = n.GetWorldPosition();

        float distToBot = Vector2.Distance(nPos, botPos);
        float distToThreat = Vector2.Distance(nPos, threatPos);
        float floorDiff = Math.Abs(nPos.Y - botPos.Y);

        if (distToBot <= FEAR_MAX_NODE_DISTANCE &&
            floorDiff <= FEAR_FLOOR_TOLERANCE &&
            distToThreat > botDistToThreat + FEAR_MIN_DISTANCE_GAIN)
        {
            if (distToThreat > bestScore)
            {
                bestScore = distToThreat;
                bestNode = n;
            }
        }
    }

    return bestNode;
}

private void HumanBotFearCleanup(float currentTime)
{
    if (currentTime - humanBotFearLastCleanup < FEAR_CLEANUP_INTERVAL) return;
    humanBotFearLastCleanup = currentTime;

    List<int> toRemove = new List<int>();
    foreach (var kv in humanBotFear)
    {
        IPlayer bot = Game.GetPlayer(kv.Key);
        if (bot == null || bot.IsRemoved || bot.IsDead)
            toRemove.Add(kv.Key);
    }
    foreach (int id in toRemove)
    {
        humanBotFear.Remove(id);
        humanBotFearNextCheck.Remove(id);
        humanBotFearCooldownUntil.Remove(id);
    }
}

// ============================================================
// BEAST TITAN ROCK THROW MECHANICS
// ============================================================

public void OnBeastObjectCreated(IObject[] objs)
{
    foreach (IObject obj in objs)
    {
        if (obj == null) continue;
        
        // Check if this is a shuriken thrown by a Beast Titan
        if (IsShurikenThrownByBeastTitan(obj, out int beastTitanId))
        {
            ConvertShurikenToRock(obj, beastTitanId);
        }
    }
}

public void OnBeastWeaponAdded(IPlayer player, PlayerWeaponAddedArg arg)
{
    if (player == null) return;
    int playerId = player.UniqueID;
    
    // Check if player is a Beast Titan
    if (!titanPlayers.ContainsKey(playerId) || titanPlayers[playerId] != TitanType.Beast) return;
    
    // Fire ammo pickup → next 3 throws are fire rocks
    if (arg.WeaponItem == WeaponItem.FIREAMMO)
    {
        beastTitanFireThrows[playerId] = BEAST_FIRE_THROWS_PER_PICKUP;
        Game.PlayEffect(EffectName.CustomFloatText, player.GetWorldPosition(), "FIRE x" + BEAST_FIRE_THROWS_PER_PICKUP);
        return;
    }
    
    // Convert Handgun/Rifle/Melee → 2 shurikens
    if (arg.WeaponItemType == WeaponItemType.Handgun || 
        arg.WeaponItemType == WeaponItemType.Rifle || 
        arg.WeaponItemType == WeaponItemType.Melee)
    {
        // Remove the weapon
        player.RemoveWeaponItemType(arg.WeaponItemType);
        
        // Give 2 shurikens (or reserve if below throw-energy gate)
        BeastTitanAddShurikenOrReserve(player, playerId, 2);
        
        Game.PlaySound("GetAmmoHandgun", player.GetWorldPosition());
        return;
    }
    
    // Shuriken pickup from ground: also check gate
    if (arg.WeaponItemType == WeaponItemType.Thrown && arg.WeaponItem == WeaponItem.SHURIKEN)
    {
        PlayerModifiers gateMods = player.GetModifiers();
        float throwCostAbs = gateMods.MaxEnergy * BEAST_THROW_ENERGY_COST;
        bool canAfford = gateMods.CurrentEnergy >= throwCostAbs;
        if (!canAfford)
        {
            // Strip the just-added shuriken(s) and store in reserve
            int ammo = player.CurrentThrownItem.CurrentAmmo;
            if (ammo > 0)
            {
                int reserved2 = beastTitanReservedShurikens.ContainsKey(playerId) ? beastTitanReservedShurikens[playerId] : 0;
                beastTitanReservedShurikens[playerId] = reserved2 + ammo;
                player.RemoveWeaponItemType(WeaponItemType.Thrown);
            }
        }
        return;
    }
}

private static void AddShurikens(IPlayer player, int amount)
{
    ThrownWeaponItem current = player.CurrentThrownItem;
    // No throwable equipped (checked by ammo, so it doesn't depend on what an empty slot reports)
    bool hasNone = current.WeaponItem == WeaponItem.NONE || current.CurrentAmmo <= 0;
    bool hasShurikens = !hasNone && current.WeaponItem == WeaponItem.SHURIKEN;
    
    if (hasShurikens)
    {
        // Already holding shurikens: just raise the count. Capped at the item's max automatically.
        player.SetCurrentThrownItemAmmo(current.CurrentAmmo + amount);
    }
    else if (hasNone)
    {
        // Nothing equipped: give the item once, then trim to the exact amount
        if (player.GiveWeaponItem(WeaponItem.SHURIKEN))
        {
            player.SetCurrentThrownItemAmmo(amount);
        }
    }
    // else: the player holds another throwable (grenades, mines, etc.). Only one throwable
    // type fits at a time, so this deliberately does nothing. See below if you want to override.
}

private bool IsShurikenThrownByBeastTitan(IObject obj, out int beastTitanId)
{
    beastTitanId = -1;
    
    string name = obj.Name;
    if (name == null) return false;
    if (name.ToLower().IndexOf("shuriken") < 0) return false;
    
    // Shuriken lying around as pick-up is not a throw
    if (obj is IObjectWeaponItem && !obj.IsMissile) return false;
    
    // Find nearest Beast Titan
    Vector2 pos = obj.GetWorldPosition();
    float bestDist = BEAST_THROW_DETECT_RANGE * BEAST_THROW_DETECT_RANGE;
    
    foreach (var kvp in titanPlayers)
    {
        if (kvp.Value != TitanType.Beast) continue;
        
        IPlayer beastTitan = Game.GetPlayer(kvp.Key);
        if (beastTitan == null || beastTitan.IsDead) continue;
        
        float dist = Vector2.DistanceSquared(pos, beastTitan.GetWorldPosition());
        if (dist < bestDist)
        {
            bestDist = dist;
            beastTitanId = kvp.Key;
        }
    }
    
    return beastTitanId != -1;
}

private void ConvertShurikenToRock(IObject shuriken, int beastTitanId)
{
    IPlayer beastTitan = Game.GetPlayer(beastTitanId);
    if (beastTitan == null) return;
    
    Vector2 pos = shuriken.GetWorldPosition();
    Vector2 velMs = shuriken.GetLinearVelocity();
    
    // Learn the real throw speed/angle for the aim line
    CalibrateBeastAimLine(beastTitan, beastTitanId, pos, velMs);
    
    // Safety net: if no real velocity, use aim direction
    if (velMs.LengthSquared() < BEAST_MIN_REAL_THROW_MS * BEAST_MIN_REAL_THROW_MS)
    {
        Vector2 aim = beastTitan.AimVector;
        if (aim.LengthSquared() > 0.0001f) aim.Normalize();
        else aim = new Vector2(beastTitan.FacingDirection, 0f);
        velMs = new Vector2(aim.X, aim.Y + 0.2f) * BEAST_FALLBACK_THROW_MS;
    }
    
    // Convert to world units/second
    Vector2 vel = velMs * (beastRockUnitsPerMeter * BEAST_ROCK_LAUNCH_BOOST);
    
    // Delete shuriken
    shuriken.Remove();
    beastPendingShurikens.Add(shuriken);
    
    // Deduct 80% energy cost for the throw
    PlayerModifiers throwMods = beastTitan.GetModifiers();
    float throwEnergyCost = throwMods.MaxEnergy * BEAST_THROW_ENERGY_COST;
    throwMods.CurrentEnergy = Math.Max(0f, throwMods.CurrentEnergy - throwEnergyCost);
    beastTitan.SetModifiers(throwMods);
    
    // Immediately gate remaining shurikens into reserve now that energy is below threshold
    BeastTitanManageShurikenGate(beastTitan, beastTitanId);
    
    // Check if fire rock
    bool fire = false;
    if (beastTitanFireThrows.ContainsKey(beastTitanId) && beastTitanFireThrows[beastTitanId] > 0)
    {
        fire = true;
        beastTitanFireThrows[beastTitanId]--;
    }
    
    // Check rock mode
    BeastRockMode mode = beastTitanRockMode.ContainsKey(beastTitanId) ? beastTitanRockMode[beastTitanId] : BeastRockMode.Large;
    
    if (mode == BeastRockMode.Large)
    {
        // Spawn single large rock
        SpawnBeastRock(pos, vel, fire, beastTitanId, true);
    }
    else
    {
        // Spawn 9 small rocks in a spread
        SpawnBeastSmallRocks(pos, vel, fire, beastTitanId);
    }
}

private void SpawnBeastRock(Vector2 pos, Vector2 vel, bool fire, int ownerId, bool isLarge)
{
    float scale = isLarge ? BEAST_ROCK_TEXT_SCALE_LARGE : BEAST_ROCK_TEXT_SCALE_SMALL;
    BeastRockState rock = CreateBeastRockText(pos, vel, fire, scale, false, isLarge);
    rock.OwnerId = ownerId;
    beastRocks.Add(rock);
}

private void SpawnBeastSmallRocks(Vector2 pos, Vector2 vel, bool fire, int ownerId)
{
    // Spawn 9 small rocks in a spread pattern
    float baseAngle = (float)Math.Atan2(vel.Y, vel.X);
    
    for (int i = 0; i < BEAST_ROCK_SMALL_COUNT; i++)
    {
        float angle = baseAngle + BeastSmallRockAngle(i);
        float speed = vel.Length();
        
        Vector2 rockVel = new Vector2((float)Math.Cos(angle) * speed, (float)Math.Sin(angle) * speed);
        
        BeastRockState rock = CreateBeastRockText(pos, rockVel, fire, BEAST_ROCK_TEXT_SCALE_SMALL, false, false);
        rock.OwnerId = ownerId;
        beastRocks.Add(rock);
    }
}

// Angle of small rock i relative to the throw direction (used by the throw and the aim line)
private float BeastSmallRockAngle(int i)
{
    float spreadAngle = 0.5f;
    float angleStep = spreadAngle / 4f;
    return (i - 4) * angleStep;
}

private BeastRockState CreateBeastRockText(Vector2 pos, Vector2 vel, bool fire, float scale, bool isFragment, bool isLarge)
{
    IObjectText t = (IObjectText)Game.CreateObject("Text", pos);
    t.SetText(BEAST_ROCK_TEXT);
    t.SetTextAlignment(TextAlignment.Middle);
    t.SetTextScale(scale);
    
    Color c = fire ? new Color(255, 120, 20) : new Color(115, 105, 95);
    t.SetTextColor(c);
    
    BeastRockState r = new BeastRockState();
    r.Obj = t;
    r.Vel = vel;
    r.Pos = pos;
    r.Age = 0f;
    r.Fire = fire;
    r.IsFragment = isFragment;
    r.BaseScale = scale;
    r.BaseColor = c;
    r.FireTimer = 0f;
    r.IsLarge = isLarge;
    return r;
}

private void OnBeastRockUpdate(float elapsed)
{
    // Measure game time ourselves, so slow motion scales the rocks
    float now = Game.TotalElapsedGameTime;
    float gameElapsed = now - beastRockLastGameTime;
    beastRockLastGameTime = now;
    
    UpdateBeastTitanRocks(gameElapsed);
}

private void UpdateBeastTitanRocks(float elapsed)
{
    // Delete pending shurikens
    if (beastPendingShurikens.Count > 0)
    {
        foreach (IObject s in beastPendingShurikens)
        {
            if (s != null && !s.IsRemoved && !s.RemovalInitiated) s.Remove();
        }
        beastPendingShurikens.Clear();
    }
    
    Vector2 visualOffset = new Vector2(0f, BEAST_ROCK_VISUAL_OFFSET_Y);
    float stepMs = Math.Min(elapsed, BEAST_ROCK_MAX_FRAME_MS);
    float dt = stepMs / 1000f;
    
    for (int i = beastRocks.Count - 1; i >= 0; i--)
    {
        BeastRockState r = beastRocks[i];
        if (r.Obj == null || r.Obj.IsRemoved)
        {
            beastRocks.RemoveAt(i);
            continue;
        }
        
        r.Age += elapsed;
        
        Vector2 prev = r.Pos;
        r.Vel = StepBeastRockVelocity(r.Vel, dt);
        Vector2 next = prev + r.Vel * dt;
        Vector2 velNow = r.Vel;
        
        // Handle fragments (burst pieces)
        if (r.IsFragment)
        {
            float life = r.Age / BEAST_FRAGMENT_LIFETIME;
            if (life >= 1f)
            {
                r.Obj.Remove();
                beastRocks.RemoveAt(i);
                continue;
            }
            
            r.Pos = next;
            r.Obj.SetWorldPosition(next + visualOffset);
            r.Obj.SetTextScale(Math.Max(0.1f, r.BaseScale * (1f - life)));
            
            if (life > 0.5f)
            {
                float a = 1f - (life - 0.5f) / 0.5f;
                r.Obj.SetTextColor(new Color(r.BaseColor.R, r.BaseColor.G, r.BaseColor.B, (byte)(255f * a)));
            }
            
            if (r.Fire) EmitBeastFireParticles(r, velNow, false, elapsed);
            continue;
        }
        
        // Check for player hit
        IPlayer victim = FindBeastRockHitPlayer(prev, next, r.OwnerId, r.IsLarge);
        if (victim != null)
        {
            HitBeastRockPlayer(victim, r, next, velNow);
            beastRocks.RemoveAt(i);
            continue;
        }
        
        // Timeout
        if (r.Age >= BEAST_ROCK_MAX_LIFETIME)
        {
            ShatterBeastRock(r, next, velNow);
            beastRocks.RemoveAt(i);
            continue;
        }
        
        // Move
        r.Pos = next;
        r.Obj.SetWorldPosition(next + visualOffset);
        if (r.Fire) EmitBeastFireParticles(r, velNow, true, elapsed);
    }
}

private Vector2 StepBeastRockVelocity(Vector2 vel, float dt)
{
    float gravityUnits = BEAST_ROCK_GRAVITY_MS2 * beastRockUnitsPerMeter;
    vel.Y -= gravityUnits * dt;
    
    float keep = 1f - BEAST_ROCK_AIR_DRAG * dt;
    if (keep < 0f) keep = 0f;
    return vel * keep;
}

private void EmitBeastFireParticles(BeastRockState r, Vector2 vel, bool sides, float elapsed)
{
    r.FireTimer += elapsed;
    if (r.FireTimer < BEAST_FIRE_PARTICLE_INTERVAL) return;
    r.FireTimer = 0f;
    
    if (!sides)
    {
        Game.PlayEffect(EffectName.FireTrail, r.Pos);
        return;
    }
    
    Vector2 dir = vel;
    if (dir.LengthSquared() > 0.0001f) dir.Normalize();
    else dir = Vector2.UnitX;
    
    Vector2 side = new Vector2(-dir.Y, dir.X) * BEAST_FIRE_SIDE_OFFSET;
    Game.PlayEffect(EffectName.FireTrail, r.Pos + side);
    Game.PlayEffect(EffectName.FireTrail, r.Pos - side);
}

private IPlayer FindBeastRockHitPlayer(Vector2 prev, Vector2 next, int ownerId, bool isLarge)
{
    IPlayer beastTitan = Game.GetPlayer(ownerId);
    if (beastTitan == null) return null;
    
    PlayerTeam beastTeam = beastTitan.GetTeam();
    
    foreach (IPlayer pl in Game.GetPlayers())
    {
        if (pl.IsDead || pl.UniqueID == ownerId) continue;
        
        PlayerTeam plTeam = pl.GetTeam();
        // Skip teammates and independent allies
        if (beastTeam != PlayerTeam.Independent && plTeam == beastTeam) continue;
        
        Area box = pl.GetAABB();
        box.Grow(BEAST_ROCK_HIT_RADIUS);
        
        // Sample along path
        for (int s = 0; s <= 3; s++)
        {
            if (box.Contains(Vector2.Lerp(prev, next, s / 3f))) return pl;
        }
    }
    return null;
}

private void HitBeastRockPlayer(IPlayer victim, BeastRockState r, Vector2 at, Vector2 impactVel)
{
    IPlayer beastTitan = Game.GetPlayer(r.OwnerId);
    if (beastTitan == null) return;
    
    int victimId = victim.UniqueID;
    
    // Calculate damage
    PlayerModifiers beastMods = beastTitan.GetModifiers();
    float baseDamage = BEAST_ROCK_DAMAGE_BASE * beastMods.MeleeDamageDealtModifier;
    float damage = r.IsLarge ? (baseDamage * BEAST_ROCK_DAMAGE_LARGE_MULTIPLIER) : baseDamage;
    
    // Deal damage with source ID (OnPlayerDamage will handle armor blocking automatically)
    victim.DealDamage(damage, r.OwnerId);
    
    if (r.IsLarge)
    {
        // Throw effect (copied from Armored Rush)
        float beastForce = GetPlayerForce(beastTitan);
        float beastHeight = GetPlayerHeight(beastTitan);
        float beastPower = beastForce * beastHeight;
        if (beastTitan.GetStrengthBoostTime() > 0)
        {
            beastPower *= 1.4f;
        }
        
        float victimForce = GetPlayerForce(victim);
        float victimHeight = GetPlayerHeight(victim);
        float victimPower = victimForce * victimHeight;
        if (victim.GetStrengthBoostTime() > 0)
        {
            victimPower *= 1.4f;
        }
        // constant force for now
        float throwPower = 0.03f; // (beastPower - (victimPower * ARMORED_RUSH_TARGET_FORCE_WEIGHT)) * ARMORED_RUSH_BALANCER_MOD;
        throwPower = Math.Max(throwPower, 0f);
        
        // Apply throw velocity
        if (throwPower > 0)
        {
            float velocity = throwPower * ARMORED_RUSH_THROW_SCALE;
            float throwDirection = impactVel.X >= 0 ? 1f : -1f; // Direction based on rock velocity
            victim.SetLinearVelocity(new Vector2(throwDirection * velocity, velocity * ARMORED_RUSH_THROW_UP_RATIO));
            
            // Make player fall while being thrown
            QuickCommand(victim, new PlayerCommand(PlayerCommandType.Fall));
        }
        
        // Explosion sound
        Game.PlaySound("Explosion", at);
    }
    else
    {
        // Small rock: chance to fall
        if (rnd.NextDouble() < BEAST_ROCK_SMALL_FALL_CHANCE)
        {
            QuickCommand(victim, new PlayerCommand(PlayerCommandType.Fall));
        }
        
        // Metal hit sound
        Game.PlaySound("BulletHitMetal", at);
    }
    
    Game.PlayEffect(EffectName.MeleeHitBlunt, at);
    
    // Set on fire if fire rock
    if (r.Fire) victim.SetMaxFire();
    
    // Shatter rock
    ShatterBeastRock(r, at, impactVel);
}

private void ShatterBeastRock(BeastRockState r, Vector2 at, Vector2 impactVel)
{
    r.Obj.Remove();
    Game.PlayEffect(EffectName.DestroyDefault, at);
    if (r.Fire) Game.PlayEffect(EffectName.Fire, at);
    
    // Spawn fragments
    Vector2 back = -impactVel;
    float baseAngle = (back.LengthSquared() > 0.0001f) ? (float)Math.Atan2(back.Y, back.X) : MathHelper.PIOver2;
    float step = BEAST_FRAGMENT_SPREAD / (BEAST_ROCK_FRAGMENT_COUNT - 1);
    
    for (int k = 0; k < BEAST_ROCK_FRAGMENT_COUNT; k++)
    {
        float jitter = ((float)rnd.NextDouble() - 0.5f) * 0.4f;
        float ang = baseAngle - BEAST_FRAGMENT_SPREAD * 0.5f + step * k + jitter;
        float spd = BEAST_FRAGMENT_MIN_SPEED + (float)rnd.NextDouble() * (BEAST_FRAGMENT_MAX_SPEED - BEAST_FRAGMENT_MIN_SPEED);
        
        Vector2 v = new Vector2((float)Math.Cos(ang) * spd, (float)Math.Sin(ang) * spd + 40f);
        
        BeastRockState piece = CreateBeastRockText(at, v, r.Fire, r.BaseScale * BEAST_FRAGMENT_SCALE, true, false);
        piece.OwnerId = r.OwnerId;
        beastRocks.Add(piece);
    }
}

// ============================================================
// BEAST TITAN AIM LINE
// ============================================================

private void OnBeastAimLineUpdate(float elapsed)
{
    // Remove lines whose owner is no longer a Beast Titan (died, reverted, left)
    foreach (int id in new List<int>(beastAimDots.Keys))
    {
        if (!titanPlayers.ContainsKey(id) || titanPlayers[id] != TitanType.Beast) ClearBeastAimLine(id);
    }
    
    foreach (var kvp in titanPlayers)
    {
        if (kvp.Value != TitanType.Beast) continue;
        
        int id = kvp.Key;
        IPlayer p = Game.GetPlayer(id);
        
        bool aiming = p != null && !p.IsDead && !p.IsBot && p.IsManualAiming
            && p.CurrentWeaponDrawn == WeaponItemType.Thrown
            && p.CurrentThrownItem.WeaponItem == WeaponItem.SHURIKEN
            && p.CurrentThrownItem.CurrentAmmo > 0;
        
        if (!aiming)
        {
            ClearBeastAimLine(id);
            continue;
        }
        
        DrawBeastAimLine(p, id);
    }
}

private void DrawBeastAimLine(IPlayer p, int id)
{
    Vector2 aim = p.AimVector;
    if (aim.LengthSquared() < 0.0001f) return;
    aim.Normalize();
    
    beastAimLastDir[id] = aim;
    beastAimLastTime[id] = Game.TotalElapsedGameTime;
    
    float facing = aim.X >= 0f ? 1f : -1f;
    float angle = (float)Math.Atan2(aim.Y, aim.X) + beastAimAngleOffset * facing;
    float speed = beastAimThrowSpeedMs * beastRockUnitsPerMeter * BEAST_ROCK_LAUNCH_BOOST;
    Vector2 start = p.GetWorldPosition() + new Vector2(beastAimSpawnOffset.X * facing, beastAimSpawnOffset.Y);
    
    BeastRockMode mode = beastTitanRockMode.ContainsKey(id) ? beastTitanRockMode[id] : BeastRockMode.Large;
    bool fire = beastTitanFireThrows.ContainsKey(id) && beastTitanFireThrows[id] > 0;
    Color normal = fire ? new Color(255, 120, 20) : new Color(255, 255, 255);
    
    if (!beastAimDots.ContainsKey(id)) beastAimDots[id] = new List<IObjectText>();
    List<IObjectText> dots = beastAimDots[id];
    int used = 0;
    
    if (mode == BeastRockMode.Large)
    {
        used = PlotBeastPath(dots, used, start, angle, speed, BEAST_AIM_DOT_COUNT, id, true, normal);
    }
    else
    {
        // Small rocks: draw the two outer paths, the rocks fly between them
        used = PlotBeastPath(dots, used, start, angle + BeastSmallRockAngle(0), speed, BEAST_AIM_DOT_COUNT_SMALL, id, false, normal);
        used = PlotBeastPath(dots, used, start, angle + BeastSmallRockAngle(BEAST_ROCK_SMALL_COUNT - 1), speed, BEAST_AIM_DOT_COUNT_SMALL, id, false, normal);
    }
    
    // Remove leftover dots (line got shorter)
    for (int i = dots.Count - 1; i >= used; i--)
    {
        if (dots[i] != null && !dots[i].IsRemoved) dots[i].Remove();
        dots.RemoveAt(i);
    }
}

// Simulate one rock path and place dots along it. Returns the next free dot index.
private int PlotBeastPath(List<IObjectText> dots, int used, Vector2 start, float angle, float speed,
                          int dotCount, int ownerId, bool isLarge, Color normal)
{
    Vector2 pos = start;
    Vector2 vel = new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle)) * speed;
    
    for (int d = 0; d < dotCount; d++)
    {
        IPlayer victim = null;
        for (int s = 0; s < BEAST_AIM_STEPS_PER_DOT && victim == null; s++)
        {
            Vector2 prev = pos;
            vel = StepBeastRockVelocity(vel, BEAST_AIM_SIM_DT);
            pos = prev + vel * BEAST_AIM_SIM_DT;
            victim = FindBeastRockHitPlayer(prev, pos, ownerId, isLarge);
        }
        
        // Red dot where the rock would hit an enemy, and the line ends there
        Color color = victim != null ? new Color(255, 40, 40) : normal;
        SetBeastAimDot(dots, used++, pos + new Vector2(0f, BEAST_AIM_DOT_OFFSET_Y), color,
                       victim != null ? BEAST_AIM_DOT_SCALE * 2f : BEAST_AIM_DOT_SCALE);
        if (victim != null) break;
    }
    return used;
}

private void SetBeastAimDot(List<IObjectText> dots, int index, Vector2 pos, Color color, float scale)
{
    if (index >= dots.Count) dots.Add(null);
    
    IObjectText dot = dots[index];
    if (dot == null || dot.IsRemoved)
    {
        dot = (IObjectText)Game.CreateObject("Text", pos);
        dot.SetText(BEAST_AIM_DOT_TEXT);
        dot.SetTextAlignment(TextAlignment.Middle);
        dots[index] = dot;
    }
    dot.SetWorldPosition(pos);
    dot.SetTextColor(color);
    dot.SetTextScale(scale);
}

private void ClearBeastAimLine(int id)
{
    if (!beastAimDots.ContainsKey(id)) return;
    foreach (IObjectText dot in beastAimDots[id])
    {
        if (dot != null && !dot.IsRemoved) dot.Remove();
    }
    beastAimDots.Remove(id);
}

private void CalibrateBeastAimLine(IPlayer titan, int id, Vector2 spawnPos, Vector2 velMs)
{
    // Only learn from a real throw that we were just aiming
    if (titan.IsBot || velMs.LengthSquared() < BEAST_MIN_REAL_THROW_MS * BEAST_MIN_REAL_THROW_MS) return;
    if (!beastAimLastTime.ContainsKey(id) || Game.TotalElapsedGameTime - beastAimLastTime[id] > 300f) return;
    
    Vector2 aim = beastAimLastDir[id];
    float facing = aim.X >= 0f ? 1f : -1f;
    float diff = (float)(Math.Atan2(velMs.Y, velMs.X) - Math.Atan2(aim.Y, aim.X));
    diff = (float)Math.Atan2(Math.Sin(diff), Math.Cos(diff)); // Wrap to -PI..PI
    
    beastAimThrowSpeedMs = velMs.Length();
    beastAimAngleOffset = diff * facing;
    Vector2 offset = spawnPos - titan.GetWorldPosition();
    beastAimSpawnOffset = new Vector2(offset.X * facing, offset.Y);
}

// ============================================================
// BEAST TITAN BOT AI
// ============================================================

/// <summary>
/// Give Beast Titans 1 shuriken every 7 seconds (both bots and humans)
/// </summary>
private void BeastTitanShurikenRegen(IPlayer player, int playerId, float currentTime)
{
    float lastGiveTime;
    if (!beastTitanBotLastShurikenGiveTime.TryGetValue(playerId, out lastGiveTime))
    {
        // First time - initialize
        beastTitanBotLastShurikenGiveTime[playerId] = currentTime;
        return;
    }
    
    // Check if 7 seconds have passed
    if (currentTime - lastGiveTime >= BEAST_BOT_SHURIKEN_REGEN_INTERVAL)
    {
        BeastTitanAddShurikenOrReserve(player, playerId, 1);
        // 10% chance to give fire ammo (bots only)
        if (player.IsBot && rnd.Next(100) < 10)
            player.GiveWeaponItem(WeaponItem.FIREAMMO);
        beastTitanBotLastShurikenGiveTime[playerId] = currentTime;
    }
}

/// <summary>
/// Main Beast Titan bot update: lock-based throw system with native AI pickup
/// </summary>
private void BeastTitanBotUpdate(IPlayer bot, int botId, float currentTime)
{
    Vector2 botPos = bot.GetWorldPosition();
    
    // If bot is burning, cancel any active throw and release control
    bool isBurning = bot.IsBurningInferno || bot.IsBurning;
    
    // 1) A throw sequence is running: check for burning or completion
    float lockUntil;
    if (beastTitanBotThrowLockUntil.TryGetValue(botId, out lockUntil))
    {
        // If burning, cancel the throw sequence immediately
        if (isBurning)
        {
            beastTitanBotThrowLockUntil.Remove(botId);
            bot.ClearCommandQueue();
            bot.SetInputEnabled(true);
            beastTitanBotMode[botId] = BeastBotMode.None;
            bot.SetBotBehaviorActive(true);
            // Fall through to allow bot to handle burning by itself
        }
        else if (currentTime < lockUntil)
        {
            return; // Sequence still running
        }
        else
        {
            // Sequence finished - clean up once and continue to decision logic
            beastTitanBotThrowLockUntil.Remove(botId);
            bot.ClearCommandQueue();
            bot.SetInputEnabled(true);
            beastTitanBotMode[botId] = BeastBotMode.None;
            // Fall through to decision logic below
        }
    }
    
    // Don't start new actions if burning - let bot handle it naturally
    if (isBurning)
    {
        // Make sure bot is in control
        if (!bot.IsInputEnabled)
        {
            bot.SetInputEnabled(true);
            bot.SetBotBehaviorActive(true);
        }
        return;
    }
    
    // 2) Find closest valid enemy (excluding enemies within 30f of former-teammate Pure Titans)
    IPlayer closestEnemy = null;
    float closestDist = float.MaxValue;
    
    foreach (IPlayer p in Game.GetPlayers())
    {
        if (p == null || p.IsDead || p.UniqueID == botId) continue;
        if (p.GetTeam() == bot.GetTeam()) continue;
        if (IsProtectedByFormerTeammatePureTitan(bot, p)) continue;
        
        float dist = Vector2.Distance(p.GetWorldPosition(), botPos);
        if (dist < closestDist)
        {
            closestDist = dist;
            closestEnemy = p;
        }
    }
    
    // Check shuriken status
    ThrownWeaponItem thrown = bot.CurrentThrownItem;
    bool hasShurikens = thrown.WeaponItem == WeaponItem.SHURIKEN && thrown.CurrentAmmo > 0;
    bool wantsMoreShurikens = !(thrown.WeaponItem == WeaponItem.SHURIKEN && thrown.CurrentAmmo >= thrown.MaxCarriedAmmo);
    
    // 3) Decide mode - FLEE takes priority over everything when enemy is too close
    if (closestEnemy != null && closestDist <= BEAST_BOT_FLEE_RANGE)
    {
        beastTitanBotMode[botId] = BeastBotMode.Flee;
        BeastBotExecuteFlee(bot, botId, botPos);
        return;
    }
    
    // NO SHURIKENS = pickup (but flee check already happened above)
    if (!hasShurikens)
    {
        BeastBotEnterPickup(bot, botId);
        return;
    }
    
    bool enemyInThrowRange = closestEnemy != null && 
                             closestDist >= BEAST_BOT_THROW_MIN_RANGE && 
                             closestDist <= BEAST_BOT_THROW_MAX_RANGE;
    if (enemyInThrowRange)
    {
        BeastBotStartThrow(bot, botId, botPos, closestEnemy, currentTime);
        return;
    }
    
    // Has ammo but nobody in range: top up
    if (wantsMoreShurikens)
    {
        BeastBotEnterPickup(bot, botId);
    }
    else
    {
        // Idle state: has full ammo, no enemies in range - set up patrol behavior
        BeastBotMode currentMode;
        if (!beastTitanBotMode.TryGetValue(botId, out currentMode) || currentMode != BeastBotMode.None)
        {
            beastTitanBotMode[botId] = BeastBotMode.None;
            bot.SetBotBehaviorActive(true);
            bot.SetBotBehavior(new BotBehavior(true, PredefinedAIType.BotD));
            BeastBotApplyPassiveBehavior(bot);
            bot.SetGuardTarget(null);  // Clear any guard target to allow free movement
        }
    }
}

/// <summary>
/// Set Beast bot mode (only if different from current)
/// </summary>
private void BeastBotSetMode(IPlayer bot, int botId, BeastBotMode mode)
{
    BeastBotMode cur;
    if (beastTitanBotMode.TryGetValue(botId, out cur) && cur == mode) return;
    beastTitanBotMode[botId] = mode;
}

/// <summary>
/// Apply passive AI settings: no combat, always searching for items to encourage movement
/// </summary>
private void BeastBotApplyPassiveBehavior(IPlayer bot)
{
    BotBehaviorSet set = bot.GetBotBehaviorSet();
    set.EliminateEnemies = false;       // Don't seek combat
    set.MeleeUsage = true;              // Allow melee (for breaking crates)
    set.MeleeWeaponUsage = true;        // Allow melee weapon pickup
    set.PowerupUsage = false;           // Don't use powerups
    set.RangedWeaponUsage = true;       // Allow gun pickup (but won't shoot if EliminateEnemies is false)
    set.SearchForItems = true;          // Always search for items to encourage movement
    set.SearchItems = SearchItems.Throwable | SearchItems.Primary | SearchItems.Secondary | SearchItems.Melee | SearchItems.Makeshift | SearchItems.Powerups;
    set.SearchItemRange = 0f;           // Infinite range
    bot.SetBotBehaviorSet(set);
}

/// <summary>
/// Enter pickup mode: use native AI to search for and pick up items (throwables, weapons, fire ammo)
/// </summary>
private void BeastBotEnterPickup(IPlayer bot, int botId)
{
    BeastBotMode cur;
    if (beastTitanBotMode.TryGetValue(botId, out cur) && cur == BeastBotMode.Pickup) return; // Set up once
    
    beastTitanBotMode[botId] = BeastBotMode.Pickup;
    bot.ClearCommandQueue();
    bot.SetInputEnabled(true);
    bot.SetBotBehaviorActive(true);
    bot.SetBotBehavior(new BotBehavior(true, PredefinedAIType.BotD));
    
    // BeastBotApplyPassiveBehavior already sets up item searching, so just call it
    BeastBotApplyPassiveBehavior(bot);
}

/// <summary>
/// Start throw sequence: full AI control takeover with correct PrepareThrow syntax
/// </summary>
private void BeastBotStartThrow(IPlayer bot, int botId, Vector2 botPos, IPlayer enemy, float currentTime)
{
    // Don't start throw if bot is burning
    if (bot.IsBurningInferno || bot.IsBurning)
        return;
    
    // If already in Throw mode, do not restart the sequence
    BeastBotMode currentBotMode;
    if (beastTitanBotMode.TryGetValue(botId, out currentBotMode) && currentBotMode == BeastBotMode.Throw)
        return;
    
    if (!bot.IsOnGround || bot.IsStunned || bot.IsStaggering) return; // Wait a tick, state is unchanged
    
    Vector2 enemyPos = enemy.GetWorldPosition();
    
    // Decide rock type based on enemy size (same formula as Cart Titan bullet type)
    int currentEnemyId = enemy.UniqueID;
    bool lockedEnemy = beastTitanBotLockedEnemy.ContainsKey(botId) && beastTitanBotLockedEnemy[botId] == currentEnemyId;
    
    float lastRockTypeCheck = beastTitanBotLastRockTypeCheck.ContainsKey(botId) ? beastTitanBotLastRockTypeCheck[botId] : 0f;
    if (!lockedEnemy || currentTime - lastRockTypeCheck >= BEAST_BOT_ROCK_TYPE_CHECK_INTERVAL)
    {
        beastTitanBotLastRockTypeCheck[botId] = currentTime;
        
        float enemySize = 1.0f;
        if (titanSizes.ContainsKey(currentEnemyId))
            enemySize = titanSizes[currentEnemyId];
        else
        {
            PlayerModifiers em = enemy.GetModifiers();
            enemySize = em.SizeModifier;
        }
        
        // Size-based decision: larger enemies = more likely to use large rocks
        float sizeMin = 0.5f; 
        float sizeMax = 1.7f;
        float t = MathHelper.Clamp((enemySize - sizeMin) / (sizeMax - sizeMin), 0f, 1f);
        float largeRockChance = 0.05f + t * 0.90f; // 5% at size=0.5, 95% at size=1.7
        
        bool useLarge = rnd.NextDouble() < (double)largeRockChance;
        beastTitanBotLockedEnemy[botId] = currentEnemyId;
        beastTitanBotLockedIsLarge[botId] = useLarge;
    }
    
    // Set rock mode
    bool wantsLarge = beastTitanBotLockedIsLarge.ContainsKey(botId) && beastTitanBotLockedIsLarge[botId];
    BeastRockMode desiredMode = wantsLarge ? BeastRockMode.Large : BeastRockMode.Small;
    BeastRockMode currentMode = beastTitanRockMode.ContainsKey(botId) ? beastTitanRockMode[botId] : BeastRockMode.Large;
    
    if (desiredMode != currentMode)
    {
        beastTitanRockMode[botId] = desiredMode;
    }
    
    Vector2 aimPos = BeastBotCalculateThrowAim(botPos, enemyPos, enemy.GetLinearVelocity(), wantsLarge);
    int facing = (aimPos.X >= botPos.X) ? 1 : -1;
    
    // Take full control: AI off, old commands cleared, input off
    bot.SetBotBehaviorActive(false);
    bot.ClearCommandQueue();
    bot.SetInputEnabled(false);
    bot.SetFaceDirection(facing);
    
    bot.AddCommand(new PlayerCommand(PlayerCommandType.DrawThrowable, 0, 150));            // Let draw anim finish
    // bot.AddCommand(new PlayerCommand(PlayerCommandType.EnterThrowingMode));
    bot.AddCommand(new PlayerCommand(PlayerCommandType.StartAimAtPrecise, aimPos, (PlayerCommandFaceDirection)facing, 600));   // Give the arm time to rotate
    // bot.AddCommand(new PlayerCommand(PlayerCommandType.PrepareThrow, 0, 120));
    bot.AddCommand(new PlayerCommand(PlayerCommandType.Throw, 0, 50));
    // bot.AddCommand(new PlayerCommand(PlayerCommandType.EnterThrowingMode));
    bot.AddCommand(new PlayerCommand(PlayerCommandType.StopAim));
    
    beastTitanBotMode[botId] = BeastBotMode.Throw;
    beastTitanBotLastThrowTime[botId] = currentTime;
    beastTitanBotThrowLockUntil[botId] = currentTime + BEAST_BOT_THROW_SEQUENCE_TIME;
}

/// <summary>
/// Calculate throw aim for Beast Titan rocks: aim AT the predicted target, small arc only
/// </summary>
private Vector2 BeastBotCalculateThrowAim(Vector2 botPos, Vector2 targetPos, Vector2 targetVel, bool largeRock)
{
    float dx = Math.Abs(targetPos.X - botPos.X);
    
    float speed = largeRock ? 22f : 28f;                    // Keep tuned values
    float flightTime = Math.Min(0.6f, dx / speed);
    float leadTime = BEAST_AIM_WINDUP_SEC + flightTime;
    // Target keeps moving during wind-up too
    
    float leadX = MathHelper.Clamp(targetVel.X * leadTime, -45f, 45f);
    float leadY = MathHelper.Clamp(targetVel.Y * leadTime, -20f, 20f);
    Vector2 predicted = new Vector2(targetPos.X + leadX, targetPos.Y + leadY);
    
    // Only compensate gravity drop over distance. Up/down is handled by aiming at the real point
    float arc = dx * BEAST_AIM_ARC_PER_UNIT + (largeRock ? 2f : 0f);
    arc = MathHelper.Clamp(arc, 0f, 25f);
    
    return new Vector2(predicted.X, predicted.Y + arc);
}

/// <summary>
/// Execute flee action: run away from enemies using pathfinding (copied from Cart Titan)
/// </summary>
private void BeastBotExecuteFlee(IPlayer bot, int botId, Vector2 botPos)
{
    // Find nearest enemy
    IPlayer closestEnemy = null;
    float closestDist = float.MaxValue;
    
    foreach (IPlayer p in Game.GetPlayers())
    {
        if (p == null || p.IsDead || p.UniqueID == botId) continue;
        if (p.GetTeam() == bot.GetTeam()) continue;
        
        float dist = Vector2.Distance(p.GetWorldPosition(), botPos);
        if (dist < closestDist)
        {
            closestDist = dist;
            closestEnemy = p;
        }
    }
    
    if (closestEnemy == null) return;
    
    // Find flee node (reuse Cart Titan logic)
    IObjectPathNode fleeNode = CrtBotFindFleeNode(bot, closestEnemy.GetWorldPosition());
    
    if (fleeNode != null)
    {
        beastTitanBotFleeTarget[botId] = fleeNode;
        bot.SetBotBehaviorActive(true);
        bot.SetBotBehavior(new BotBehavior(true, PredefinedAIType.BotD));
        BotBehaviorSet set = bot.GetBotBehaviorSet();
        set.EliminateEnemies = false;
        set.RangedWeaponUsage = false;
        set.MeleeWeaponUsage = false;
        set.MeleeUsage = false;
        set.PowerupUsage = false;
        set.SearchForItems = false;          // Don't search while fleeing - focus on guard target
        set.ChaseRange = 20;
        set.GuardRange = 9;
        set.ChokePointPlayerCountThreshold = 0;
        bot.SetBotBehaviorSet(set);
        bot.SetGuardTarget(fleeNode);
    }
    else
    {
        // No flee node found - just enable AI with passive behavior to allow some movement
        bot.SetBotBehaviorActive(true);
        bot.SetBotBehavior(new BotBehavior(true, PredefinedAIType.BotD));
        BeastBotApplyPassiveBehavior(bot);
        bot.SetGuardTarget(null);
    }
}

private void QuickCommand(IPlayer player, PlayerCommand command)
{
    bool inputEnabled = player.IsInputEnabled;

    player.AddCommand(command);

    if (inputEnabled)
    {
        player.SetInputEnabled(false);

        Game.Events.StartUpdateCallback(dlt =>
        {
            player?.SetInputEnabled(true);
        }, 1, 1);
    }
}


// Checks if the given player is under a melee threat from ANY direction (before the hit lands) of titans.
// Only enemies count: players on a different team, or everyone if this player is Independent.
private bool IsUnderMeleeThreatOfTitan(IPlayer player)
{
    Vector2 playerPos = player.GetWorldPosition();
    PlayerTeam playerTeam = player.GetTeam();
    int playerId = player.UniqueID;

    foreach (IPlayer enemy in Game.GetPlayers())
    {
        if (enemy == null || enemy.IsDead || enemy.UniqueID == playerId || !titanPlayers.ContainsKey(enemy.UniqueID)) continue;

        // Skip teammates (Independent has no team, so everyone is an enemy)
        if (playerTeam != PlayerTeam.Independent && enemy.GetTeam() == playerTeam) continue;

        // Enemy must be in a melee attack / kick animation
        if (!enemy.IsMeleeAttacking && !enemy.IsKicking &&
            !enemy.IsJumpAttacking && !enemy.IsJumpKicking) continue;

        Vector2 d = enemy.GetWorldPosition() - playerPos;

        if (Math.Abs(d.X) <= ARMORED_MELEE_RANGE &&
            Math.Abs(d.Y) <= ARMORED_MELEE_Y_TOLERANCE)
        {
            return true;
        }
    }

    return false;
}

// ============================================================
// NURSE BOTS (from Streetsweeper crates)
// Paste this blocks at end of the relevant parts of the script.
// ============================================================

// ---- Tuning ----
private const int NURSE_COUNT = 1;                  // nurses per crate
private const float NURSE_HP_BONUS = 0.01f;
private const float NURSE_SPEED_BONUS = 0.50f;      // +50% speed
private const float NURSE_SIZE = 0.97f;             // fixed size
private const float NURSE_DANGER_RANGE = 40f;       // enemy this close = run (also cancels a revive)
private const float NURSE_DANGER_Y = 30f;
private const float NURSE_REVIVE_RANGE = 12f;       // horizontal distance to start reviving
private const float NURSE_REVIVE_Y = 10f;
private const float NURSE_APPROACH_RANGE = 40f;     // last stretch is walked with a command
private const float NURSE_REVIVE_TIME = 3000f;      // ms
private const float NURSE_REVIVE_HEALTH = 0.3f;     // 1.0 = full HP, 0.5 = half
private const float NURSE_THINK_INTERVAL = 50f;
private const float NURSE_REPATH_INTERVAL = 600f;
private const float NURSE_GIVE_UP_TIME = 5000f;     // nobody left to save for this long = nurse dies

// ---- What cancels a revive ----
private bool NURSE_CANCEL_ON_ENEMY = false;          // false = keeps reviving with enemies close
private float NURSE_CANCEL_ENEMY_RANGE = 40f;       // enemy this close cancels
private bool NURSE_CANCEL_ON_DAMAGE = false;         // false = keeps reviving when hurt or knocked down
private float NURSE_CANCEL_DAMAGE_MIN = 1f;         // HP lost during one revive that cancels it

private class NurseData
{
    public int OwnerId;          // player who opened the crate
    public int TargetId;         // corpse being approached or revived
    public bool Commanding;      // true = AI off, driven by commands
    public bool Reviving;
    public float ReviveEndTime;
    public float HealthAtStart;
    public float NextThink;
    public float NextMove;
    public float NothingSince;
}

private Dictionary<int, NurseData> nurses = new Dictionary<int, NurseData>();
private HashSet<int> nurseIds = new HashSet<int>();          // includes dead nurses
private HashSet<int> nurseSkipCorpses = new HashSet<int>();  // bodies that must never be revived

// A player gets a new ID on detach / extract / revive. These tie the IDs to one person.
private Dictionary<int, int> nursePersonOfId = new Dictionary<int, int>();   // player ID -> person
private Dictionary<int, int> nurseCurrentId = new Dictionary<int, int>();    // person -> newest player ID
private HashSet<int> nurseRespawning = new HashSet<int>();                   // persons between titan and human body

private class NurseTitanBody
{
    public TitanType Type;
    public PlayerModifiers TitanMods;   // stats right after transforming
    public float Size;
    public float StrengthBoost;
    public IProfile HumanProfile;
    public PlayerModifiers HumanMods;
    public PlayerTeam OriginalTeam;
    public BotBehavior Behavior;
    public BotBehaviorSet BehaviorSet;
    public IUser User;
}

private Dictionary<int, NurseTitanBody> nurseTitanSnapshots = new Dictionary<int, NurseTitanBody>(); // by titan ID
private Dictionary<int, NurseTitanBody> nurseTitanBodies = new Dictionary<int, NurseTitanBody>();    // by body ID
private Dictionary<int, int> nurseLastBody = new Dictionary<int, int>();                             // person -> newest body ID
private HashSet<int> nurseRecordedDeaths = new HashSet<int>();              // removing a body later must not count again
private HashSet<int> handledStreetsweeperCrates = new HashSet<int>();

private int NursePerson(int playerId)
{
    int person;
    return nursePersonOfId.TryGetValue(playerId, out person) ? person : playerId;
}

private void NurseStartRespawn(int oldId)
{
    nurseRespawning.Add(NursePerson(oldId));
}

private void NurseLink(int oldId, int newId)
{
    int person = NursePerson(oldId);
    nursePersonOfId[newId] = person;
    nurseCurrentId[person] = newId;
    nurseRespawning.Remove(person);
}

// Call right after a player becomes a titan
private void NurseSnapshotTitan(IPlayer titan, int titanId)
{
    NurseTitanBody snap = new NurseTitanBody();
    snap.Type = titanPlayers[titanId];
    snap.TitanMods = titan.GetModifiers();
    snap.Size = titanSizes.ContainsKey(titanId) ? titanSizes[titanId] : snap.TitanMods.SizeModifier;
    snap.StrengthBoost = titan.GetStrengthBoostTime();
    snap.HumanProfile = originalProfiles[titanId];
    snap.HumanMods = originalModifiers[titanId];
    snap.OriginalTeam = originalTeams.ContainsKey(titanId) ? originalTeams[titanId] : titan.GetTeam();
    snap.Behavior = originalBotBehaviors.ContainsKey(titanId) ? originalBotBehaviors[titanId] : null;
    snap.BehaviorSet = originalBotBehaviorSets.ContainsKey(titanId) ? originalBotBehaviorSets[titanId] : null;
    snap.User = titan.GetUser();
    nurseTitanSnapshots[titanId] = snap;
}

// Call for every death and detach (human or titan). The newest body replaces older ones.
private void NurseRecordTitanBody(IPlayer player)
{
    int id = player.UniqueID;
    if (nurseIds.Contains(id) || !nurseRecordedDeaths.Add(id)) return;
    nurseLastBody[NursePerson(id)] = id;

    NurseTitanBody snap;
    if (titanPlayers.ContainsKey(id) && nurseTitanSnapshots.TryGetValue(id, out snap))
    {
        nurseTitanSnapshots.Remove(id);
        nurseTitanBodies[id] = snap;
    }
}

private bool NurseCanRevive(IPlayer corpse)
{
    int id = corpse.UniqueID;
    if (nurseIds.Contains(id) || nurseSkipCorpses.Contains(id)) return false;

    int person = NursePerson(id);
    if (nurseRespawning.Contains(person)) return false;

    // Never while that person is alive in any form
    NurseTitanBody body;
    nurseTitanBodies.TryGetValue(id, out body);
    IUser user = body != null ? body.User : corpse.GetUser();
    foreach (IPlayer p in Game.GetPlayers())
    {
        if (p == null || p.IsDead || p.IsRemoved) continue;
        if (NursePerson(p.UniqueID) == person) return false;
        if (user != null && !user.IsBot && p.GetUser() != null && p.UserIdentifier == user.UserIdentifier) return false;
    }

    // Only the body from the most recent death
    int lastId;
    if (!nurseLastBody.TryGetValue(person, out lastId) || lastId != id) return false;

    if (body == null) return true; // ordinary human body

    // Never revive transformed Pure Titans
    if (body.Type == TitanType.Pure) return false;

    // Titan body: only if the person still holds that power

    int currentId = nurseCurrentId.ContainsKey(person) ? nurseCurrentId[person] : person;
    TitanType power;
    if (!assignedTitanPowers.TryGetValue(currentId, out power)) power = TitanType.Pure;
    return power == body.Type;
}

// Spawn one initial permanent nurse each for Team 1 and Team 2
private void SpawnInitialTeamNurses(IPlayer[] allPlayers)
{
    bool spawnedTeam1 = false;
    bool spawnedTeam2 = false;
    foreach (IPlayer p in allPlayers)
    {
        if (p == null || p.IsDead || p.IsRemoved) continue;
        if (nurseIds.Contains(p.UniqueID)) continue;
        PlayerTeam team = p.GetTeam();
        if (team == PlayerTeam.Team1 && !spawnedTeam1)
        {
            SpawnNurse(p.GetWorldPosition(), PlayerTeam.Team1, -1);
            spawnedTeam1 = true;
        }
        else if (team == PlayerTeam.Team2 && !spawnedTeam2)
        {
            SpawnNurse(p.GetWorldPosition(), PlayerTeam.Team2, -1);
            spawnedTeam2 = true;
        }
        if (spawnedTeam1 && spawnedTeam2) break;
    }
}

// Call once per OnUpdate
private void NurseUpdate(float currentTime)
{
    foreach (int nurseId in new List<int>(nurses.Keys))
    {
        IPlayer nurse = Game.GetPlayer(nurseId);
        if (nurse == null || nurse.IsDead || nurse.IsRemoved)
        {
            nurses.Remove(nurseId);
            continue;
        }

        NurseData data = nurses[nurseId];
        if (currentTime < data.NextThink) continue;
        data.NextThink = currentTime + NURSE_THINK_INTERVAL;

        NurseThink(nurse, data, currentTime);
    }
}

// A crate that a player has just activated becomes a nurse instead of a drone.
// The game sets the crate owner and team itself on activation.
private void CheckNurseCrates()
{
    foreach (IObjectStreetsweeperCrate crate in Game.GetObjects<IObjectStreetsweeperCrate>())
    {
        if (crate == null || crate.IsRemoved || !crate.IsActivatedAndOpening) continue;
        if (handledStreetsweeperCrates.Contains(crate.UniqueID)) continue;

        IPlayer owner = crate.GetOwnerPlayer();
        if (owner == null) continue; // opened by the map, not a player: leave it alone

        handledStreetsweeperCrates.Add(crate.UniqueID);
        Vector2 spawnPos = crate.GetWorldPosition();
        PlayerTeam team = crate.GetOwnerTeam();
        crate.Remove();

        for (int i = 0; i < NURSE_COUNT; i++)
            SpawnNurse(spawnPos, team, owner.UniqueID);
    }
}

private void SpawnNurse(Vector2 pos, PlayerTeam team, int ownerId)
{
    IPlayer nurse = Game.CreatePlayer(pos);
    if (nurse == null) return;

    nurse.SetTeam(team);
    nurse.SetProfile(GetNurseProfile(team));
    nurse.SetBotName("Nurse");

    // Deals no damage, even by accident
    PlayerModifiers mods = nurse.GetModifiers();
    int baseMaxHealth = mods.MaxHealth > 0 ? mods.MaxHealth : 100;
    int newMaxHealth = Math.Max(1, (int)(baseMaxHealth * (1f + NURSE_HP_BONUS)));
    mods.MaxHealth = newMaxHealth;
    mods.CurrentHealth = newMaxHealth;
    float baseRunSpeed = mods.RunSpeedModifier > 0f ? mods.RunSpeedModifier : 1f;
    float baseSprintSpeed = mods.SprintSpeedModifier > 0f ? mods.SprintSpeedModifier : 1f;
    mods.RunSpeedModifier = baseRunSpeed * (1f + NURSE_SPEED_BONUS);
    mods.SprintSpeedModifier = baseSprintSpeed * (1f + NURSE_SPEED_BONUS);
    mods.SizeModifier = NURSE_SIZE;
    mods.MeleeDamageDealtModifier = 0f;
    mods.MeleeForceModifier = 0f;
    mods.ProjectileDamageDealtModifier = 0f;
    mods.ItemDropMode = 1;
    nurse.SetModifiers(mods);

    nurse.SetBotBehavior(new BotBehavior(true, PredefinedAIType.BotA));
    BotBehaviorSet bS = nurse.GetBotBehaviorSet();
    bS.EliminateEnemies = false;
    bS.MeleeUsage = false;
    bS.MeleeWeaponUsage = false;
    bS.RangedWeaponUsage = false;
    bS.PowerupUsage = false;
    bS.SearchForItems = false;
    bS.SearchItems = 0;
    bS.ChaseRange = 20;
    bS.GuardRange = 9;
    bS.ChokePointPlayerCountThreshold = 0;
    BotMeleeActions melee = new BotMeleeActions();
    melee.Attack = 0;
    melee.Grab = 0;
    melee.Wait = 100;
    bS.SetMeleeActionsAll(melee);
    nurse.SetBotBehaviorSet(bS);

    nurse.SetCameraSecondaryFocusMode(CameraFocusMode.Ignore);
    nurse.SetNametagVisible(false);
    nurse.SetStatusBarsVisible(false);

    nurses[nurse.UniqueID] = new NurseData { OwnerId = ownerId };
    nurseIds.Add(nurse.UniqueID);
}

// Team 1 gets the female outfit, every other team the male one
private IProfile GetNurseProfile(PlayerTeam team)
{
    if (team == PlayerTeam.Team1)
    {
        return new IProfile()
        {
            Gender = Gender.Female,
            Skin = new IProfileClothingItem("Normal_fem", "Skin1", "ClothingLightGreen"),
            Head = new IProfileClothingItem("AviatorHat", "ClothingDarkGray", "ClothingLightGray"),
            ChestOver = new IProfileClothingItem("Robe_fem", "ClothingLightGray"),
            ChestUnder = new IProfileClothingItem("SleevelessShirt_fem", "ClothingLightGray"),
            Legs = new IProfileClothingItem("PantsBlack_fem", "ClothingDarkGray"),
            Accesory = new IProfileClothingItem("Armband_fem", "ClothingRed"),
        };
    }

    return new IProfile()
    {
        Gender = Gender.Male,
        Skin = new IProfileClothingItem("Normal", "Skin3", "ClothingLightGreen"),
        Head = new IProfileClothingItem("Buzzcut", "ClothingDarkGray"),
        ChestUnder = new IProfileClothingItem("TShirt", "ClothingLightGray"),
        Legs = new IProfileClothingItem("Shorts", "ClothingGray"),
        Feet = new IProfileClothingItem("ShoesBlack", "ClothingBrown"),
        Accesory = new IProfileClothingItem("Armband", "ClothingLightRed"),
    };
}

private bool IsNurseAlly(IPlayer nurse, NurseData data, IPlayer other)
{
    return IsTeammate(nurse, other) || NursePerson(other.UniqueID) == NursePerson(data.OwnerId);
}

private void NurseThink(IPlayer nurse, NurseData data, float currentTime)
{
    Vector2 pos = nurse.GetWorldPosition();

    // Held by someone: drop what she was doing
    if (nurse.IsCaughtByPlayerInGrab || nurse.IsCaughtByPlayerInDive)
    {
        NurseResumeAI(nurse, data);
        return;
    }

    // Look around
    IPlayer threat = null;
    IPlayer corpse = null;
    IPlayer livingAlly = null;
    float threatDist = float.MaxValue, corpseDist = float.MaxValue, allyDist = float.MaxValue;

    foreach (IPlayer p in Game.GetPlayers())
    {
        if (p == null || p.IsRemoved || p.UniqueID == nurse.UniqueID) continue;

        Vector2 otherPos = p.GetWorldPosition();
        float dist = Vector2.Distance(pos, otherPos);
        bool ally = IsNurseAlly(nurse, data, p);
        bool isNurse = nurseIds.Contains(p.UniqueID);

        if (p.IsDead)
        {
            if (ally && dist < corpseDist &&
                !NurseCorpseTaken(nurse.UniqueID, p.UniqueID) && NurseCanRevive(p))
            {
                corpse = p;
                corpseDist = dist;
            }
        }
        else if (ally)
        {
            if (!isNurse && dist < allyDist) { livingAlly = p; allyDist = dist; }
        }
        else if (!isNurse && Math.Abs(otherPos.Y - pos.Y) <= NURSE_DANGER_Y && dist < threatDist)
        {
            threat = p;
            threatDist = dist;
        }
    }

    // 1. Finish a revive in progress
    if (data.Reviving)
    {
        IPlayer target = Game.GetPlayer(data.TargetId);
        bool cancel = target == null || target.IsRemoved || !target.IsDead || !NurseCanRevive(target) ||
                      Vector2.Distance(pos, target.GetWorldPosition()) > NURSE_REVIVE_RANGE * 2f;

        if (NURSE_CANCEL_ON_ENEMY && threat != null && threatDist <= NURSE_CANCEL_ENEMY_RANGE)
            cancel = true;

        if (NURSE_CANCEL_ON_DAMAGE &&
            (nurse.IsFalling || nurse.IsStaggering || nurse.IsBurning ||
             data.HealthAtStart - nurse.GetHealth() >= NURSE_CANCEL_DAMAGE_MIN))
            cancel = true;

        if (cancel)
        {
            NurseResumeAI(nurse, data);
        }
        else
        {
            if (currentTime >= data.ReviveEndTime)
            {
                NurseResumeAI(nurse, data);
                NurseRevive(nurse, target);
            }
            else if (!nurse.IsCrouching && !nurse.IsFalling && !nurse.IsStaggering)
            {
                nurse.ClearCommandQueue(); // got up after a hit: kneel again
                nurse.AddCommand(new PlayerCommand(PlayerCommandType.StartCrouch));
            }
            return;
        }
    }

    // 2. Run from close enemies
    if (threat != null && threatDist <= NURSE_DANGER_RANGE)
    {
        NurseResumeAI(nurse, data);
        if (currentTime >= data.NextMove)
        {
            data.NextMove = currentTime + NURSE_REPATH_INTERVAL;
            Vector2 threatPos = threat.GetWorldPosition();
            IObjectPathNode node = HumanBotFindFleeNode(nurse, threatPos) ?? CrtBotFindFleeNode(nurse, threatPos);
            if (node != null) nurse.SetGuardTarget(node);
        }
        // With enemy cancelling off, she may still start reviving a body she is already beside
        bool besideBody = corpse != null &&
                          Math.Abs(corpse.GetWorldPosition().X - pos.X) <= NURSE_REVIVE_RANGE &&
                          Math.Abs(corpse.GetWorldPosition().Y - pos.Y) <= NURSE_REVIVE_Y;
        if (NURSE_CANCEL_ON_ENEMY || !besideBody) return;
    }

    // 3. Go to the nearest dead ally
    if (corpse != null)
    {
        data.NothingSince = 0f;
        Vector2 corpsePos = corpse.GetWorldPosition();
        float dx = Math.Abs(corpsePos.X - pos.X);
        float dy = Math.Abs(corpsePos.Y - pos.Y);

        if (dx <= NURSE_REVIVE_RANGE && dy <= NURSE_REVIVE_Y && nurse.IsOnGround &&
            !(NURSE_CANCEL_ON_ENEMY && threat != null && threatDist <= NURSE_CANCEL_ENEMY_RANGE))
        {
            NurseStartRevive(nurse, data, corpse, currentTime);
        }
        else if (dx <= NURSE_APPROACH_RANGE && dy <= NURSE_REVIVE_Y)
        {
            // Same floor and close: walk the last stretch precisely
            if (currentTime >= data.NextMove)
            {
                data.NextMove = currentTime + NURSE_REPATH_INTERVAL;
                data.Commanding = true;
                nurse.SetBotBehaviorActive(false);
                nurse.ClearCommandQueue();
                nurse.SetInputEnabled(false);
                nurse.AddCommand(new PlayerCommand(PlayerCommandType.StartMoveToPosition, corpsePos));
                nurse.AddCommand(new PlayerCommand(PlayerCommandType.WaitDestinationReached));
            }
        }
        else
        {
            NurseResumeAI(nurse, data);
            nurse.SetGuardTarget(corpse);
        }
        return;
    }

    // 4. Nobody to revive: stay near a living ally
    NurseResumeAI(nurse, data);
    if (livingAlly != null)
    {
        data.NothingSince = 0f;
        nurse.SetGuardTarget(livingAlly);
    }
    else if (data.NothingSince == 0f)
    {
        data.NothingSince = currentTime;
    }
    else if (currentTime - data.NothingSince >= NURSE_GIVE_UP_TIME)
    {
        nurse.Kill(); // otherwise a lone nurse would stop the round from ending
    }
}

private bool NurseCorpseTaken(int myId, int corpseId)
{
    foreach (var kv in nurses)
    {
        if (kv.Key != myId && kv.Value.Reviving && kv.Value.TargetId == corpseId) return true;
    }
    return false;
}

private void NurseStartRevive(IPlayer nurse, NurseData data, IPlayer corpse, float currentTime)
{
    data.TargetId = corpse.UniqueID;
    data.Reviving = true;
    data.Commanding = true;
    data.ReviveEndTime = currentTime + NURSE_REVIVE_TIME;
    data.HealthAtStart = nurse.GetHealth();

    nurse.SetBotBehaviorActive(false);
    nurse.ClearCommandQueue();
    nurse.SetInputEnabled(false);
    nurse.SetFaceDirection(corpse.GetWorldPosition().X >= nurse.GetWorldPosition().X ? 1 : -1);
    nurse.AddCommand(new PlayerCommand(PlayerCommandType.StartCrouch));
    nurse.AddCommand(new PlayerCommand(PlayerCommandType.Grab));
}

// Hand control back to the bot AI (safe to call every tick)
private void NurseResumeAI(IPlayer nurse, NurseData data)
{
    if (!data.Commanding) return;
    data.Commanding = false;
    data.Reviving = false;
    data.NextMove = 0f;

    nurse.ClearCommandQueue();
    nurse.SetInputEnabled(true);
    QuickCommand(nurse, new PlayerCommand(PlayerCommandType.StopCrouch));
    nurse.SetBotBehaviorActive(true);
}

// The API has no revive, so spawn a copy of the player at the body and remove the body
private void NurseRevive(IPlayer nurse, IPlayer corpse)
{
    if (!NurseCanRevive(corpse)) return;

    int bodyId = corpse.UniqueID;
    int person = NursePerson(bodyId);
    int oldId = nurseCurrentId.ContainsKey(person) ? nurseCurrentId[person] : person;
    NurseTitanBody body;
    nurseTitanBodies.TryGetValue(bodyId, out body);

    Vector2 pos = corpse.GetWorldPosition() + new Vector2(0f, 4f);
    PlayerTeam team = body != null ? body.OriginalTeam : corpse.GetTeam();
    string name = corpse.Name;
    bool isBot = corpse.IsBot;
    int facing = corpse.FacingDirection;

    // Start from the human form. A titan body is transformed again below.
    IUser user = body != null ? body.User : corpse.GetUser();
    IProfile profile = body != null ? body.HumanProfile : corpse.GetProfile();
    PlayerModifiers mods = body != null ? body.HumanMods : corpse.GetModifiers();
    BotBehavior behavior = body != null ? body.Behavior : corpse.GetBotBehavior();
    BotBehaviorSet behaviorSet = body != null ? body.BehaviorSet : corpse.GetBotBehaviorSet();
    if (body == null && humanBotFear.ContainsKey(bodyId))
        behaviorSet = humanBotFear[bodyId].Snapshot; // died while fleeing

    TitanType power;
    bool hasPower = assignedTitanPowers.TryGetValue(oldId, out power);

    IPlayer revived = Game.CreatePlayer(pos);
    if (revived == null) return;
    int newId = revived.UniqueID;

    revived.SetTeam(team);
    revived.SetProfile(profile);
    if (isBot) revived.SetBotName(name);
    if (user != null) revived.SetUser(user);

    if (mods.MaxHealth <= 0) mods.MaxHealth = 100;
    if (mods.MaxEnergy <= 0) mods.MaxEnergy = 100;
    mods.CurrentHealth = mods.MaxHealth * NURSE_REVIVE_HEALTH;
    mods.CurrentEnergy = mods.MaxEnergy;
    revived.SetModifiers(mods);
    revived.SetFaceDirection(facing);

    if (isBot)
    {
        if (behavior == null || behavior.PredefinedAI == PredefinedAIType.None)
            behavior = new BotBehavior(true, PredefinedAIType.BotA);
        revived.SetBotBehavior(new BotBehavior(true, behavior.PredefinedAI));
        if (behaviorSet != null)
        {
            behaviorSet.PowerupUsage = true;
            revived.SetBotBehaviorSet(behaviorSet);
        }
    }

    // Drop everything tied to the old IDs
    foreach (int id in new int[] { bodyId, oldId })
    {
        if (titanPlayers.ContainsKey(id)) CleanupTitanData(id);
        originalProfiles.Remove(id);
        originalModifiers.Remove(id);
        originalTeams.Remove(id);
        originalBotBehaviors.Remove(id);
        originalBotBehaviorSets.Remove(id);
        if (titanTypeLabels.ContainsKey(id))
        {
            IObjectText label = titanTypeLabels[id];
            if (label != null && !label.IsRemoved) label.Remove();
            titanTypeLabels.Remove(id);
        }
    }
    UpdateTitanPlayersStorage();

    NurseLink(oldId, newId);
    if (hasPower)
    {
        assignedTitanPowers.Remove(oldId);
        assignedTitanPowers[newId] = power;
    }
    givenStartupStrengthBoost.Add(newId); // no extra free boost
    playerNameToId[name] = newId;
    playerIdToName[newId] = name;

    if (body != null)
    {
        nurseTitanBodies.Remove(bodyId);
        if (body.Type == TitanType.Pure) assignedTitanPowers[newId] = TitanType.Pure;

        TransformToTitan(revived);

        // Same size and stats as the body had, instead of a new roll
        PlayerModifiers titanMods = body.TitanMods;
        titanMods.CurrentHealth = titanMods.MaxHealth * NURSE_REVIVE_HEALTH;
        titanMods.CurrentEnergy = titanMods.MaxEnergy;
        revived.SetModifiers(titanMods);
        titanSizes[newId] = body.Size;
        revived.SetStrengthBoostTime(body.StrengthBoost);
        NurseSnapshotTitan(revived, newId);
    }

    CreateLabelForPlayer(revived, newId, hasPower ? power : TitanType.Pure);
    nurseLastBody.Remove(person); // older bodies never become "the last one"
    nurseSkipCorpses.Add(bodyId);
    corpse.Remove();

    Game.PlayEffect(EffectName.Steam, pos);
    Game.ShowChatMessage(name + " was revived by a nurse!", Color.Green);
}
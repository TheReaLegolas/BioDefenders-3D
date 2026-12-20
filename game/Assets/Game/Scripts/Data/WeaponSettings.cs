using UnityEngine;

namespace PathogenCommander
{
    /// <summary>The commander's weapons (design doc section 8.6). None = not a weapon. Hook is the E item; the rest are gun specials.
    /// New kinds go at the end: assets store the number.</summary>
    public enum WeaponKind { None, Hook, Spray, Slam, Silencer, Budding }

    /// <summary>
    /// One of the commander's four guns (keys 1-4). Every shot uses viruses from your army (your army is your ammo),
    /// in the strain chosen with F. Each gun fires a different kind of flu particle, and right click is its special.
    /// </summary>
    [System.Serializable]
    public class GunSettings
    {
        public string displayName = "Gun";
        [Tooltip("One short line for the HUD.")]
        public string shortText = "";
        [Tooltip("The real biology behind it.")]
        [TextArea(2, 3)] public string biology = "";
        [Tooltip("Open even when Guns From Achievements is on (the first gun should always be).")]
        public bool startsUnlocked = true;
        [Tooltip("The achievement id that opens this gun (section 8.6 / 13.5), e.g. caught_red_handed. Only used when Guns From Achievements is on and Starts Unlocked is off.")]
        public string unlockAchievement = "";
        public Color color = Color.white;
        [Header("Shooting")]
        [Tooltip("Viruses fired per shot (each one is a virus from your army).")]
        public int pellets = 1;
        [Tooltip("Random spread of the pellets, in degrees.")]
        public float spread = 0f;
        public float speed = 60f;
        public float range = 45f;
        public float cooldown = 0.25f;
        [Tooltip("Damage to an immune cell hit by one virus (the virus infects it).")]
        public float damage = 20f;
        [Tooltip("How many immune cells one virus passes through (0 = stops at the first).")]
        public int pierce = 0;
        [Tooltip("Lobbed in an arc instead of flying straight.")]
        public bool lobbed;
        [Tooltip("Fires decoys: they can't infect, but immune cells chase them.")]
        public bool decoy;
        [Header("Special (right click)")]
        public WeaponKind special = WeaponKind.None;
    }

    /// <summary>
    /// The commander's guns and their specials (design doc section 8.6). Guns fire your viruses (the army is the ammo);
    /// each special is a real flu protein on its own cooldown (right click with that gun).
    /// </summary>
    [CreateAssetMenu(menuName = "Pathogen Commander/Weapon settings", fileName = "Weapon settings")]
    public class WeaponSettings : ScriptableObject
    {
        [Header("Unlocks (section 8.6)")]
        [Tooltip("Off: every gun is open (for testing, and the experiment, so everyone sees every flu protein). On: a gun with Starts Unlocked off opens with its achievement.")]
        public bool gunsFromAchievements = false;

        /// <summary>Claude's pick for which achievement opens which gun (design 8.6, Open): the setup menu fills it in where nothing is set.</summary>
        public static readonly string[] SuggestedUnlocks = { "", "caught_red_handed", "fast_and_furious", "one_of_a_kind" };

        [Header("Guns (keys 1-4)")]
        public GunSettings[] guns =
        {
            new GunSettings
            {
                displayName = "Round virions", shortText = "Rifle", color = new Color(1f, 0.55f, 0.8f),
                biology = "Most flu particles are small and round.",
                pellets = 1, speed = 70f, range = 50f, cooldown = 0.22f, damage = 20f, special = WeaponKind.Budding,
            },
            new GunSettings
            {
                displayName = "Virus clump", shortText = "Shotgun", color = new Color(1f, 0.6f, 0.3f),
                biology = "Flu particles can stick together in clumps, which burst apart.",
                pellets = 4, spread = 9f, speed = 50f, range = 18f, cooldown = 0.75f, damage = 14f, special = WeaponKind.Slam,
            },
            new GunSettings
            {
                displayName = "Filament virions", shortText = "Sniper", color = new Color(0.5f, 0.8f, 1f),
                biology = "Flu also makes long, thread-shaped particles.",
                pellets = 1, speed = 140f, range = 90f, cooldown = 1.1f, damage = 60f, pierce = 2, special = WeaponKind.Silencer,
            },
            new GunSettings
            {
                displayName = "Decoy particles", shortText = "Lobber", color = new Color(0.75f, 1f, 0.45f),
                biology = "Flu also makes broken (defective) particles that can't infect a cell.",
                pellets = 1, speed = 25f, range = 30f, cooldown = 0.9f, damage = 0f, lobbed = true, decoy = true, special = WeaponKind.Spray,
            },
        };

        [Header("Decoys (gun 4)")]
        public float decoyLifetime = 10f;
        [Tooltip("Immune cells this close to a decoy go for it instead of anything else.")]
        public float decoyLureRadius = 14f;
        [Tooltip("Decoys take this much more to destroy than a normal virus.")]
        public float decoyHealthMultiplier = 4f;

        [Header("Knife (Q)")]
        [Tooltip("The knife uses the melee numbers in Commander settings.")]
        public bool knifeShowsBlade = true;

        [Header("Budding burst (right click with gun 1)")]
        [Tooltip("How long the burst lasts, in seconds.")]
        public float buddingDuration = 1.5f;
        [Tooltip("The gun fires this many times faster during the burst. Every shot still uses a virus.")]
        public float buddingFireRate = 3f;
        public float buddingCooldown = 6f;

        [Header("Hemagglutinin hook (E, an item: works with every gun)")]
        [Tooltip("Open from the start. Off = it must be unlocked by a card first.")]
        public bool hookStartsUnlocked = true;
        public float hookRange = 32f;
        [Tooltip("Pull speed, metres per second.")]
        public float hookSpeed = 26f;
        [Tooltip("The pull stops after this long even if you haven't arrived.")]
        public float hookMaxTime = 1.4f;
        public float hookCooldown = 2.5f;

        [Header("Neuraminidase spray (right click with gun 4)")]
        public float sprayRange = 8f;
        [Tooltip("Radius of the mucus-free spot it makes.")]
        public float sprayRadius = 3.5f;
        [Tooltip("Seconds the spot stays free of mucus.")]
        public float sprayDuration = 8f;
        public float sprayCooldown = 1f;

        [Header("PB1-F2 slam (right click with gun 2)")]
        [Tooltip("Used on the ground, you leap up first and then slam down.")]
        public float slamLeapHeight = 2.5f;
        [Tooltip("Damage to bosses. Every other immune cell in the radius dies in one hit.")]
        public float slamBossDamage = 60f;
        public float slamFallSpeed = 32f;
        public float slamRadius = 6f;
        public float slamStun = 1.6f;
        public float slamKnockback = 6f;
        public float slamCooldown = 5f;

        [Header("NS1 silencer (right click with gun 3)")]
        public float silencerRange = 50f;
        [Tooltip("Warned (blue) cells this close to where it hits forget the alarm.")]
        public float silencerRadius = 7f;
        [Tooltip("Cells it hits can't be warned again for this long.")]
        public float silencerImmunity = 10f;
        public float silencerCooldown = 4f;

        public float Cooldown(WeaponKind k) => k switch
        {
            WeaponKind.Hook => hookCooldown,
            WeaponKind.Budding => buddingCooldown,
            WeaponKind.Spray => sprayCooldown,
            WeaponKind.Slam => slamCooldown,
            WeaponKind.Silencer => silencerCooldown,
            _ => 1f,
        };

        [Header("Special names (step 6: each route names them after its own microbe; empty = the flu name)")]
        public string hookName = "";
        public string buddingName = "";
        public string sprayName = "";
        public string slamName = "";
        public string silencerName = "";

        /// <summary>The special's name in this match's route (the route's weapon settings can rename it).</summary>
        public static string Name(WeaponKind k)
        {
            var w = GameSession.Instance != null ? GameSession.Instance.Weapons : null;
            if (w != null)
            {
                string o = k switch
                {
                    WeaponKind.Hook => w.hookName, WeaponKind.Budding => w.buddingName, WeaponKind.Spray => w.sprayName,
                    WeaponKind.Slam => w.slamName, WeaponKind.Silencer => w.silencerName, _ => "",
                };
                if (!string.IsNullOrEmpty(o)) return o;
            }
            return FluName(k);
        }

        public static string FluName(WeaponKind k) => k switch
        {
            WeaponKind.Hook => "HA hook",
            WeaponKind.Budding => "Budding burst",
            WeaponKind.Spray => "NA spray",
            WeaponKind.Slam => "PB1-F2 slam",
            WeaponKind.Silencer => "NS1 silencer",
            _ => "",
        };

        public static string Key(WeaponKind k) => k switch
        {
            WeaponKind.Hook => "E",
            WeaponKind.Budding => "Right click (gun 1)",
            WeaponKind.Spray => "Right click (gun 4)",
            WeaponKind.Slam => "Right click (gun 2)",
            WeaponKind.Silencer => "Right click (gun 3)",
            _ => "",
        };

        public static Color ColorOf(WeaponKind k) => k switch
        {
            WeaponKind.Hook => new Color(1f, 0.85f, 0.35f),
            WeaponKind.Budding => new Color(1f, 0.55f, 0.8f),
            WeaponKind.Spray => new Color(0.75f, 1f, 0.45f),
            WeaponKind.Slam => new Color(1f, 0.6f, 0.3f),
            WeaponKind.Silencer => new Color(0.5f, 0.8f, 1f),
            _ => Color.white,
        };

        void OnValidate()
        {
            if (guns == null) return;
            foreach (var g in guns)
                if (g != null && !string.IsNullOrEmpty(g.unlockAchievement)
                    && System.Array.Find(Achievements.All, a => a.id == g.unlockAchievement) == null)
                    Debug.LogWarning($"Weapon settings: \"{g.unlockAchievement}\" (on {g.displayName}) is not an achievement id. See Achievements.All.", this);
        }
    }
}

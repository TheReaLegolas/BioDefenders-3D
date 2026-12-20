using UnityEngine;

namespace PathogenCommander
{
    /// <summary>The commander's weapons (design doc section 8.6). None = not a weapon.</summary>
    public enum WeaponKind { None, Hook, Spray, Slam, Silencer }

    /// <summary>
    /// Numbers for the commander's weapons (design doc section 8.6). Each weapon is a real flu protein,
    /// runs on its own cooldown and never uses up your army. Weapons are unlocked with mutation cards
    /// whose "unlocks weapon" field is set.
    /// </summary>
    [CreateAssetMenu(menuName = "Pathogen Commander/Weapon settings", fileName = "Weapon settings")]
    public class WeaponSettings : ScriptableObject
    {
        [Header("Hemagglutinin hook (F)")]
        [Tooltip("Free from the start: it's how you get around.")]
        public bool hookStartsUnlocked = true;
        public float hookRange = 32f;
        [Tooltip("Pull speed, metres per second.")]
        public float hookSpeed = 26f;
        [Tooltip("The pull stops after this long even if you haven't arrived.")]
        public float hookMaxTime = 1.4f;
        public float hookCooldown = 2.5f;

        [Header("Neuraminidase spray (R)")]
        public float sprayRange = 8f;
        [Tooltip("Radius of the mucus-free spot it makes.")]
        public float sprayRadius = 3.5f;
        [Tooltip("Seconds the spot stays free of mucus.")]
        public float sprayDuration = 8f;
        public float sprayCooldown = 1f;

        [Header("PB1-F2 slam (Q in the air)")]
        public float slamFallSpeed = 32f;
        public float slamRadius = 6f;
        public float slamDamage = 45f;
        public float slamStun = 1.6f;
        public float slamKnockback = 6f;
        public float slamCooldown = 5f;

        [Header("NS1 silencer (V)")]
        public float silencerRange = 50f;
        [Tooltip("Warned (blue) cells this close to where it hits forget the alarm.")]
        public float silencerRadius = 7f;
        [Tooltip("Cells it hits can't be warned again for this long.")]
        public float silencerImmunity = 10f;
        public float silencerCooldown = 4f;

        public float Cooldown(WeaponKind k) => k switch
        {
            WeaponKind.Hook => hookCooldown,
            WeaponKind.Spray => sprayCooldown,
            WeaponKind.Slam => slamCooldown,
            WeaponKind.Silencer => silencerCooldown,
            _ => 1f,
        };

        public static string Name(WeaponKind k) => k switch
        {
            WeaponKind.Hook => "HA hook",
            WeaponKind.Spray => "NA spray",
            WeaponKind.Slam => "PB1-F2 slam",
            WeaponKind.Silencer => "NS1 silencer",
            _ => "",
        };

        public static string Key(WeaponKind k) => k switch
        {
            WeaponKind.Hook => "F",
            WeaponKind.Spray => "R",
            WeaponKind.Slam => "Q in air",
            WeaponKind.Silencer => "V",
            _ => "",
        };

        public static Color ColorOf(WeaponKind k) => k switch
        {
            WeaponKind.Hook => new Color(1f, 0.55f, 0.8f),
            WeaponKind.Spray => new Color(0.75f, 1f, 0.45f),
            WeaponKind.Slam => new Color(1f, 0.6f, 0.3f),
            WeaponKind.Silencer => new Color(0.5f, 0.8f, 1f),
            _ => Color.white,
        };
    }
}

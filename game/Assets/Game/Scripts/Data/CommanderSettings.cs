using UnityEngine;

namespace PathogenCommander
{
    /// <summary>First-person commander numbers (design doc sections 5 and 8).</summary>
    [CreateAssetMenu(menuName = "Pathogen Commander/Commander settings", fileName = "Commander settings")]
    public class CommanderSettings : ScriptableObject
    {
        [Header("Movement")]
        public float walkSpeed = 7f;
        public float sprintSpeed = 11f;
        public float jumpHeight = 1.4f;
        public float gravity = 22f;
        public float lookSensitivity = 3.5f;
        public float eyeHeight = 1.6f;

        [Header("Life")]
        public float maxHealth = 100f;
        [Tooltip("Health regained per second when nothing hit you for 4 seconds.")]
        public float regenPerSecond = 4f;
        public float respawnDelay = 4f;

        [Header("Fire (left click)")]
        public float fireCooldown = 0.18f;
        public float maxFireDistance = 60f;
        [Tooltip("Height of the arc when a unit is fired, in metres.")]
        public float arcHeight = 3f;

        [Header("Recall (hold right click)")]
        public float recallRange = 22f;
        public float recallHalfAngle = 30f;
        [Tooltip("E: calls back every unit within this distance, in any direction.")]
        public float recallAllRange = 45f;

        [Header("Melee (Q)")]
        public float meleeDamage = 20f;
        public float meleeRange = 3f;
        public float meleeHalfAngle = 50f;
        public float meleeCooldown = 0.45f;
        [Tooltip("A hit immune cell drops what it was doing for this long (it can't eat your units).")]
        public float meleeStun = 0.9f;
        [Tooltip("How far a hit pushes the immune cell back, in metres.")]
        public float meleeKnockback = 2.5f;
        [Tooltip("Every 3rd hit in a row (each within this many seconds) is a heavy hit.")]
        public float comboWindow = 1.2f;
        public float comboDamageMultiplier = 2f;
        public float comboKnockbackMultiplier = 2f;

        [Header("Army around you")]
        [Tooltip("How far behind you the following swarm stays.")]
        public float followDistance = 3f;
        public float followSpread = 2.5f;
    }
}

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
        public float eyeHeight = 2.2f;
        [Tooltip("How fast you reach full speed on the ground (m/s per second).")]
        public float groundAcceleration = 70f;
        [Tooltip("How fast you stop on the ground when you let go of the keys.")]
        public float groundDeceleration = 45f;
        [Tooltip("How much you can steer in the air. You keep your speed in the air when you let go of the keys.")]
        public float airAcceleration = 16f;
        [Tooltip("A jump still works this long after walking off an edge (seconds).")]
        public float coyoteTime = 0.12f;
        [Tooltip("A jump pressed this long before landing still happens when you land (seconds).")]
        public float jumpBuffer = 0.15f;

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
        [Tooltip("R: calls back every unit within this distance, in any direction.")]
        public float recallAllRange = 45f;

        [Header("Knife (Q)")]
        public float meleeDamage = 35f;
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

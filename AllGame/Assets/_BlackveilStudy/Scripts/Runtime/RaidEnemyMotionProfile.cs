using System;
using UnityEngine;

namespace BlackveilStudy.Gameplay
{
    /// <summary>Values decoded from Build 24202833, not inferred from the study prototype.</summary>
    public sealed class RaidEnemyMotionProfile : ScriptableObject
    {
        public RaidEnemy.Kind kind;
        public string displayName;
        public int sourceId;
        public GameObject visualPrefab;
        public float capsuleRadius, capsuleHeight;
        public Vector3 capsuleCenter;
        public Tuning tuning;

        [Serializable]
        public sealed class Strike
        {
            public float windup, attackTime, lungeDistance, lungeDuration, angle, damageMultiplier;
        }

        [Serializable]
        public sealed class Tuning
        {
            public float speed, health, moveTurn, prepareTurn, idleTime, preSpawnTime, spawnTime, deathTime;
            public float repositionDistance, animDampTime, damage, cooldown, range, angle, aimSpeed;
            public bool startCooldown, hitBox;
            public int hitNode;
            public float windup, activeTime, recovery, damageInterval, spinSpeedMultiplier;
            public float homingDegrees, stopDistance, resumeDistance;
            public int projectileCount;
            public float orbitRadius, orbitHeight, orbitDegrees, orbitOrientation, orbitSpeed, projectileRadius;
            public Strike[] strikes;
        }

        public static RaidEnemyMotionProfile Load(RaidEnemy.Kind kind)
        {
            return Resources.Load<RaidEnemyMotionProfile>("BlackveilEnemies/" + kind);
        }
    }
}

using UnityEngine;

namespace BlackveilStudy.Gameplay
{
    /// <summary>Coordinate and turn rules recovered from the source game's input controller.</summary>
    public static class RaidControlMath
    {
        // NetworkCharacterInputController.ControlRotation in the supplied Mono build.
        public const float ControlRotation = 45f;

        public static Vector3 Movement(Vector2 input)
        {
            Vector2 clamped = Vector2.ClampMagnitude(input, 1f);
            return Quaternion.Euler(0f, ControlRotation, 0f) *
                new Vector3(clamped.x, 0f, clamped.y);
        }

        public static bool TryGroundAim(Ray ray, float groundHeight, out Vector3 point)
        {
            point = default;
            if (Mathf.Abs(ray.direction.y) < 0.00001f)
                return false;
            float distance = (groundHeight - ray.origin.y) / ray.direction.y;
            if (distance < 0f || float.IsNaN(distance) || float.IsInfinity(distance))
                return false;
            point = ray.GetPoint(distance);
            point.y = groundHeight;
            return true;
        }

        public static Vector3 TargetWithinRange(Vector3 groundOrigin, Vector3 aim, float range)
        {
            Vector3 offset = aim - groundOrigin;
            offset.y = 0f;
            return groundOrigin + Vector3.ClampMagnitude(offset, Mathf.Max(0f, range));
        }

        public static Vector3 Facing(Vector3 previous, Vector3 movement, Vector3 aim,
            bool aiming, bool dashing, Vector3 dashDirection)
        {
            if (dashing && dashDirection.sqrMagnitude > 0.01f)
                return dashDirection.normalized;
            if (aiming && aim.sqrMagnitude > 0.01f)
                return aim.normalized;
            if (movement.sqrMagnitude > 0.01f)
                return movement.normalized;
            return previous;
        }

        public static float TurnYaw(float current, Vector3 facing, float speed, float deltaTime)
        {
            if (facing.sqrMagnitude < 0.0001f)
                return current;
            float target = Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg;
            float delta = Mathf.DeltaAngle(current, target);
            // NetworkChampionBase.FixedUpdateMovement scales turn rate by angle error.
            float limit = Mathf.Abs(delta) / 180f * Mathf.Max(0f, speed) *
                Mathf.Max(0f, deltaTime);
            return current + Mathf.Clamp(delta, -limit, limit);
        }
    }
}

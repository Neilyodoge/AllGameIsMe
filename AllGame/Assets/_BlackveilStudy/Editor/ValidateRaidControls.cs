using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BlackveilStudy.Gameplay;
using UnityEditor;
using UnityEngine;

namespace BlackveilStudy
{
    /// <summary>Checks source input orientation and targeting in translated, raised rooms.</summary>
    public static class ValidateRaidControls
    {
        [Serializable]
        private sealed class Report
        {
            public bool passed;
            public int assertions;
            public bool screenAlignedMovement;
            public bool elevatedGroundAim;
            public bool translatedSkillRange;
            public bool movementAttackDashFacing;
            public bool sourceTurnResponse;
            public bool sceneSpawnHeight;
            public bool dashChargeRecovery;
            public bool translatedWorldSpawns;
            public bool summonedGroundHeight;
            public string error;
        }

        [MenuItem("Blackveil Study/Validate Original Control Coordinates")]
        public static void Run()
        {
            var report = new Report();
            GameObject cameraObject = null;
            GameObject playerObject = null;
            try
            {
                var origin = new Vector3(135f, 24f, -210f);
                cameraObject = new GameObject("Control Coordinate Audit Camera");
                Camera camera = cameraObject.AddComponent<Camera>();
                camera.fieldOfView = 30f;
                camera.aspect = 16f / 9f;
                camera.transform.position = origin + new Vector3(-27f, 50.71f, -27f);
                camera.transform.LookAt(origin);
                Vector3 center = camera.WorldToViewportPoint(origin);
                Vector3 up = camera.WorldToViewportPoint(origin + RaidControlMath.Movement(Vector2.up));
                Vector3 right = camera.WorldToViewportPoint(origin + RaidControlMath.Movement(Vector2.right));
                Require(report, up.y > center.y && Mathf.Abs(up.x - center.x) < 0.0001f,
                    "W does not move toward screen top in the source 45-degree camera");
                Require(report, right.x > center.x && Mathf.Abs(right.y - center.y) < 0.0001f,
                    "D does not move toward screen right in the source 45-degree camera");
                Require(report, Mathf.Abs(RaidControlMath.Movement(Vector2.one).magnitude - 1f) < 0.0001f,
                    "Diagonal keyboard movement is faster than cardinal movement");
                report.screenAlignedMovement = true;

                Vector3 desired = origin + new Vector3(3f, 0f, 5f);
                Ray ray = new Ray(camera.transform.position, desired - camera.transform.position);
                Require(report, RaidControlMath.TryGroundAim(ray, origin.y, out Vector3 aim) &&
                    Vector3.Distance(aim, desired) < 0.0001f,
                    "Mouse aim does not land on the elevated character ground plane");
                Require(report, !RaidControlMath.TryGroundAim(new Ray(origin, Vector3.right), origin.y, out _),
                    "A parallel aim ray produced a ground target");
                Require(report, !RaidControlMath.TryGroundAim(new Ray(origin + Vector3.up, Vector3.up), origin.y, out _),
                    "A ground plane behind the ray produced a target");
                report.elevatedGroundAim = true;

                Vector3 limited = RaidControlMath.TargetWithinRange(origin,
                    origin + new Vector3(40f, 0f, 20f), 9f);
                var translation = new Vector3(-480f, -37f, 910f);
                Vector3 shifted = RaidControlMath.TargetWithinRange(origin + translation,
                    origin + translation + new Vector3(40f, 0f, 20f), 9f);
                Require(report, Mathf.Abs(Vector3.Distance(origin, limited) - 9f) < 0.0001f,
                    "Skill target exceeds the caster-relative range");
                Require(report, Vector3.Distance(shifted, limited + translation) < 0.0001f &&
                    Mathf.Abs(limited.y - origin.y) < 0.0001f && limited.x > 12f,
                    "Skill targeting still depends on the old arena's world bounds or floor");
                report.translatedSkillRange = true;

                Require(report, RaidControlMath.Facing(Vector3.forward, Vector3.zero, Vector3.right,
                    false, false, Vector3.zero) == Vector3.forward,
                    "An idle character turns just because the cursor moved");
                Require(report, RaidControlMath.Facing(Vector3.forward, Vector3.left, Vector3.right,
                    false, false, Vector3.zero) == Vector3.left,
                    "Movement without an attack does not face the travel direction");
                Require(report, RaidControlMath.Facing(Vector3.forward, Vector3.left, Vector3.right,
                    true, false, Vector3.zero) == Vector3.right,
                    "An aimed attack does not face the aim direction");
                Require(report, RaidControlMath.Facing(Vector3.forward, Vector3.left, Vector3.right,
                    true, true, Vector3.back) == Vector3.back,
                    "Mouse aim overrides dash travel orientation");
                report.movementAttackDashFacing = true;

                Require(report, Mathf.Abs(RaidControlMath.TurnYaw(0f, Vector3.right, 2000f, 1f / 64f) - 15.625f) < 0.0001f,
                    "Normal turning differs from the source 64 Hz response for a 90-degree error");
                Require(report, Mathf.Abs(RaidControlMath.TurnYaw(0f, Vector3.right, 3000f, 1f / 64f) - 23.4375f) < 0.0001f,
                    "Ability turning differs from the source 64 Hz response for a 90-degree error");
                report.sourceTurnResponse = true;

                playerObject = new GameObject("Control Coordinate Audit Player");
                CharacterController motor = playerObject.AddComponent<CharacterController>();
                motor.height = 2.4f;
                motor.center = new Vector3(0f, 0.2f, 0f);
                RaidPlayer player = playerObject.AddComponent<RaidPlayer>();
                var serializedPlayer = new SerializedObject(player);
                Require(report, serializedPlayer.FindProperty("movementTurnSpeed").floatValue == 2000f &&
                    serializedPlayer.FindProperty("abilityTurnSpeed").floatValue == 3000f,
                    "Player turning defaults differ from the original champion prefab values");
                Require(report, serializedPlayer.FindProperty("abilityGracePeriod").floatValue == 3f,
                    "Aim grace period uses the source-code default instead of the champion prefab override");
                player.TeleportToSceneSpawn(origin);
                Require(report, Vector3.Distance(player.GroundPosition, origin) < 0.0001f,
                    "Scene spawn does not place the capsule feet at the source marker height");
                player.TeleportToSceneSpawn(origin + translation);
                Require(report, Vector3.Distance(player.GroundPosition, origin + translation) < 0.0001f,
                    "Teleporting into another biome resets height or world coordinates");
                report.sceneSpawnHeight = true;
                ValidateDashRecharge(report, player);
                ValidateWorldSpawns(report, player, origin);
                report.passed = true;
            }
            catch (Exception error)
            {
                report.error = error.ToString();
                throw;
            }
            finally
            {
                if (playerObject != null) UnityEngine.Object.DestroyImmediate(playerObject);
                if (cameraObject != null) UnityEngine.Object.DestroyImmediate(cameraObject);
                string path = "Assets/_BlackveilStudy/Documentation/controls_validation.json";
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, JsonUtility.ToJson(report, true));
                AssetDatabase.ImportAsset(path);
            }
            Debug.Log("Original control coordinate validation passed: " + report.assertions + " assertions");
        }

        private static void ValidateWorldSpawns(Report report, RaidPlayer player, Vector3 origin)
        {
            RaidOriginalArt.RequireCatalog();
            var fixture = new GameObject("Translated World Spawn Audit");
            try
            {
                RaidRunController owner = fixture.AddComponent<RaidRunController>();
                owner.SetReferences(player, null, null);
                RaidEnemy servant = RaidEnemy.Spawn(owner, RaidEnemy.Kind.Servant, origin);
                servant.transform.SetParent(fixture.transform, true);
                RaidEnemy boss = RaidEnemy.Spawn(owner, RaidEnemy.Kind.QuincyBoss, origin + Vector3.right * 5f);
                boss.transform.SetParent(fixture.transform, true);
                Require(report, Vector3.Distance(servant.GroundPosition, origin) < 0.0001f,
                    "An actual normal enemy spawn lost the room's world position or floor height");
                Require(report, Vector3.Distance(boss.GroundPosition, origin + Vector3.right * 5f) < 0.0001f,
                    "An actual boss spawn lost the floor height for its taller capsule");
                RaidHazard hazard = RaidHazard.Spawn(owner, origin, 2f, 5f, Color.red);
                hazard.transform.SetParent(fixture.transform, true);
                Vector3 hazardOffset = hazard.transform.position - origin;
                Require(report, Mathf.Abs(hazardOffset.x) < 0.0001f &&
                    Mathf.Abs(hazardOffset.z) < 0.0001f && hazardOffset.y > 0f && hazardOffset.y < 0.1f,
                    "An actual hazard spawn returned to the prototype world floor");
                report.translatedWorldSpawns = true;

                RaidLotusFlower lotus = RaidLotusFlower.Spawn(owner, player, origin);
                lotus.transform.SetParent(fixture.transform, true);
                RaidPlantSummon plant = RaidPlantSummon.Spawn(owner, player, origin + Vector3.left * 5f);
                plant.transform.SetParent(fixture.transform, true);
                Require(report, Vector3.Distance(lotus.transform.position, origin) < 0.0001f &&
                    Vector3.Distance(plant.transform.position, origin + Vector3.left * 5f) < 0.0001f,
                    "Beatrice's actual summons lost their elevated, translated cast position");
                report.summonedGroundHeight = true;
            }
            finally
            {
                // These runtime spawners own transient materials. Dispose them before the
                // edit-mode fixture, so their OnDestroy methods do not schedule delayed Destroy.
                var materials = new HashSet<Material>();
                foreach (Renderer renderer in fixture.GetComponentsInChildren<Renderer>(true))
                    foreach (Material material in renderer.sharedMaterials)
                        if (material != null && !EditorUtility.IsPersistent(material)) materials.Add(material);
                foreach (Material material in materials) UnityEngine.Object.DestroyImmediate(material);
                UnityEngine.Object.DestroyImmediate(fixture);
            }
        }

        private static void ValidateDashRecharge(Report report, RaidPlayer player)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            Type type = typeof(RaidPlayer);
            FieldInfo endsAt = type.GetField("dashEndsAt", flags);
            FieldInfo pending = type.GetField("dashChargePending", flags);
            MethodInfo advance = type.GetMethod("UpdateDashRecharge", flags);
            Require(report, player.DashCharges == 2, "A new character does not have two source dash charges");
            // Advance the real player's charge clock without depending on editor frame timing.
            endsAt.SetValue(player, 0.5f);
            pending.SetValue(player, true);
            advance.Invoke(player, new object[] { 0.25f });
            Require(report, player.DashCharges == 2, "Dash charge was consumed before leaving InAction");
            advance.Invoke(player, new object[] { 0.5f });
            Require(report, player.DashCharges == 1, "Finishing the first dash consumed the wrong charge count");
            endsAt.SetValue(player, 1f);
            pending.SetValue(player, true);
            advance.Invoke(player, new object[] { 1f });
            Require(report, player.DashCharges == 0, "A second dash cannot consume the remaining charge");
            advance.Invoke(player, new object[] { 4.49f });
            Require(report, player.DashCharges == 0, "Dash charge recharged before four seconds after completion");
            advance.Invoke(player, new object[] { 4.5f });
            Require(report, player.DashCharges == 1, "Second dash reset the first charge's recovery timer");
            advance.Invoke(player, new object[] { 8.5f });
            Require(report, player.DashCharges == 2, "Dash charges did not recover sequentially to two");
            advance.Invoke(player, new object[] { 20f });
            Require(report, player.DashCharges == 2, "Dash charges exceeded the source capacity");
            report.dashChargeRecovery = true;
        }

        private static void Require(Report report, bool condition, string message)
        {
            report.assertions++;
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}

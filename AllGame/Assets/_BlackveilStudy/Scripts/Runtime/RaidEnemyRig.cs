using UnityEngine;

namespace BlackveilStudy.Gameplay
{
    /// <summary>Original prefab transform indices retained for hit volumes and animation bindings.</summary>
    public sealed class RaidEnemyRig : MonoBehaviour
    {
        public Transform[] nodes;
        public Animator animator;
        public SkinnedMeshRenderer body;
    }
}

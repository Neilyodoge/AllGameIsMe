using UnityEngine;

namespace DuckovStudy
{
    [CreateAssetMenu(menuName = "鸭科夫/原版武器参数")]
    public sealed class DuckovWeaponDefinition : ScriptableObject
    {
        public string displayName;
        public int sourcePathId;
        public GameObject graphic;
        public GameObject muzzleEffect;
        public GameObject projectileGraphic;
        public int capacity = 30;
        public int initialReserve = 120;
        public float damage = 16f;
        public float shotsPerSecond = 10f;
        public float reloadTime = 3f;
        public float bulletSpeed = 118f;
        public float range = 23f;
        public float moveMultiplier = .85f;
        public float adsMoveMultiplier = .45f;
        public float scatter = .301f;
        public float maxScatter = .96f;
        public float scatterGrow = .261f;
        public float scatterRecover = .22f;
        public float scatterFactor = 37.5f;
        public float adsScatter = .324f;
        public float adsMaxScatter = .945f;
        public float adsScatterFactor = 10.79f;
        public bool automatic = true;
    }
}

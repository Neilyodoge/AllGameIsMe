using Spine.Unity;
using UnityEngine;

namespace CultOfTheLambStudy
{
    [ExecuteAlways, DefaultExecutionOrder(-9000)]
    public sealed class CultSpineOriginalMaterial : MonoBehaviour
    {
        public string group;
        private void OnEnable() { if (!string.IsNullOrEmpty(group)) Apply(); }
        public void Apply()
        {
            var skeleton = GetComponentInChildren<SkeletonAnimation>(true);
            if (skeleton == null || skeleton.skeletonDataAsset == null) return;
            skeleton.Initialize(false);
            if (group == "Player")
            {
                // PlayerFarming.SetSkin: initial fleece, normal weapon and first mop.
                var skin = new Spine.Skin("原版圣羊组合皮肤");
                foreach (var name in new[] { "Lamb_0", "Weapons/Normal", "Mops/1" })
                    skin.AddSkin(skeleton.Skeleton.Data.FindSkin(name));
                skeleton.Skeleton.SetSkin(skin);
                skeleton.Skeleton.SetSlotsToSetupPose();
            }
            var original = CultOriginalMaterials.GetSpine(group);
            foreach (var atlas in skeleton.skeletonDataAsset.atlasAssets)
                foreach (var placeholder in atlas.Materials)
                    skeleton.CustomMaterialOverride[placeholder] = original;
        }
    }
}

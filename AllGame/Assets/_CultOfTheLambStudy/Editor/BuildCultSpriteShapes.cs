using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.U2D;
using UnityEngine.Rendering;

namespace CultOfTheLambStudy
{
    [Serializable] internal sealed class SourceShape { public string key, sourceComponent, json; }
    [Serializable] internal sealed class SourceShapeProfiles { public SourceShapeProfile[] profiles; }
    [Serializable] internal sealed class SourceShapeProfile
    {
        public string key, name, fillTexture;
        public float fillOffset;
        public bool useSpriteBorders;
        public SourceShapeAngle[] angles;
        public SourceShapeCorner[] corners;
    }
    [Serializable] internal sealed class SourceShapeAngle { public float start, end; public int order; public string[] sprites; }
    [Serializable] internal sealed class SourceShapeCorner { public int cornerType; public string[] sprites; }

    internal static class BuildCultSpriteShapes
    {
        private const string Root = "Assets/_CultOfTheLambStudy/";
        private static readonly Dictionary<string, SpriteShape> Profiles = new Dictionary<string, SpriteShape>();
        public static void Prepare(Dictionary<string, SourceArt> art)
        {
            Profiles.Clear();
            string folder = Root + "Art/SpriteShapeProfiles/";
            Directory.CreateDirectory(folder);
            var profiles = JsonUtility.FromJson<SourceShapeProfiles>(File.ReadAllText(
                Root + "Documentation/Source/spriteshape_profiles.json"));
            foreach (var entry in profiles.profiles)
            {
                string path = folder + entry.key + ".asset";
                var profile = AssetDatabase.LoadAssetAtPath<SpriteShape>(path);
                if (profile == null)
                {
                    profile = ScriptableObject.CreateInstance<SpriteShape>();
                    AssetDatabase.CreateAsset(profile, path);
                }
                profile.name = entry.name;
                profile.fillTexture = string.IsNullOrEmpty(entry.fillTexture) ? null :
                    Resources.Load<Texture2D>("CultShapeTextures/" + entry.fillTexture);
                profile.fillOffset = entry.fillOffset;
                profile.useSpriteBorders = entry.useSpriteBorders;
                profile.angleRanges = new List<AngleRange>();
                foreach (var angle in entry.angles)
                    profile.angleRanges.Add(new AngleRange { start = angle.start, end = angle.end,
                        order = angle.order, sprites = LoadSprites(angle.sprites, art) });
                profile.cornerSprites = new List<CornerSprite>();
                foreach (var corner in entry.corners)
                    profile.cornerSprites.Add(new CornerSprite { cornerType = (CornerType)corner.cornerType,
                        sprites = LoadSprites(corner.sprites, art) });
                EditorUtility.SetDirty(profile);
                Profiles[entry.key] = profile;
            }
        }
        private static List<Sprite> LoadSprites(string[] keys, Dictionary<string, SourceArt> art)
        {
            var result = new List<Sprite>();
            foreach (var key in keys)
                result.Add(string.IsNullOrEmpty(key) ? null : AssetDatabase.LoadAssetAtPath<Sprite>(art[key].output));
            return result;
        }
        public static CultRendererBinding Add(GameObject go, SourceShape shape, SourceMeshRenderer source)
        {
            if (shape == null || string.IsNullOrEmpty(shape.key) || source == null || source.materials == null) return null;
            var controller = go.AddComponent<SpriteShapeController>();
            JsonUtility.FromJsonOverwrite(shape.json, controller);
            controller.spriteShape = Profiles[shape.key];
            var renderer = go.GetComponent<SpriteShapeRenderer>();
            renderer.enabled = source.enabled;
            renderer.sortingLayerID = unchecked((int)source.sortingLayerId);
            renderer.sortingOrder = source.sortingOrder;
            renderer.shadowCastingMode = (ShadowCastingMode)source.shadowCastingMode;
            renderer.receiveShadows = source.receiveShadows;
            controller.RefreshSpriteShape();
            controller.BakeMesh().Complete();
            return new CultRendererBinding { renderer = renderer, materialKeys = source.materials,
                sourceEnabled = source.enabled };
        }
    }
}

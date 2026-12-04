using System;
using System.Linq;
using UnityEngine;

namespace RiskOfRainStudy
{
    /// <summary>Source SceneObjectToggleGroup selection; seed is local to layout, not a Run seed.</summary>
    public sealed class RorLayoutRandomizer : MonoBehaviour
    {
        [Serializable] public class Group { public string label; public int min, max; public GameObject[] objects; }
        [Serializable] public class Activation { public GameObject owner, target; public bool active; }
        public Activation[] enableEvents;
        public int seed = 42;
        public Group[] groups;
        public Vector3[] groundNodes, airNodes;
        public bool showNodes;
        public string selection;
        void Awake() => Apply();
        [ContextMenu("应用布局种子")]
        public void Apply()
        {
            var rng = new SourceRng(unchecked((ulong)(uint)seed));
            selection = "";
            foreach (var group in groups)
            {
                int count = group.min + rng.Range(group.max - group.min + 1);
                int[] order = Enumerable.Range(0, group.objects.Length).ToArray();
                for (int i = order.Length - 1; i > 0; --i)
                { int j = rng.Range(i + 1); int t = order[i]; order[i] = order[j]; order[j] = t; }
                for (int i = 0; i < order.Length; i++) group.objects[order[i]].SetActive(i < count);
                string description = count + "/" + order.Length;
                if (group.label.StartsWith("桥梁")) description = group.objects[0].activeSelf ? "连通" : "断开";
                if (group.label.StartsWith("下层")) description = group.objects[0].activeSelf ? "开启" : "关闭";
                selection += group.label + "：" + description + "\n";
            }
            if (enableEvents != null) foreach (var e in enableEvents) if (e.owner.activeInHierarchy) e.target.SetActive(e.active);
        }
        public string Signature() => string.Join("/", groups.Select(g => string.Concat(g.objects.Select(o => o.activeSelf ? "1" : "0"))));
        void OnDrawGizmosSelected()
        {
            if (!showNodes) return;
            Gizmos.color = Color.green;
            foreach (var p in groundNodes) Gizmos.DrawWireSphere(p, .6f);
            Gizmos.color = Color.cyan;
            foreach (var p in airNodes) Gizmos.DrawWireSphere(p, .35f);
        }
    }

    // Algorithm transcribed from this build's HGCSharpUtils, including rejection sampling.
    public sealed class SourceRng
    {
        ulong a, b;
        static ulong Mix(ref ulong x)
        {
            unchecked { ulong z = (x += 0x9e3779b97f4a7c15UL); z = (z ^ (z >> 30)) * 0xbf58476d1ce4e5b9UL;
                z = (z ^ (z >> 27)) * 0x94d049bb133111ebUL; return z ^ (z >> 31); }
        }
        public SourceRng(ulong seed) { a = Mix(ref seed); b = Mix(ref seed); }
        static ulong Rot(ulong x, int n) => (x << n) | (x >> (64 - n));
        public ulong Next()
        { unchecked { ulong r = a + b, s = a; b ^= s; a = Rot(s, 24) ^ b ^ (b << 16); b = Rot(b, 37); return r; } }
        public int Range(int max)
        {
            if (max <= 0) throw new ArgumentOutOfRangeException(nameof(max));
            int bits = 0; for (uint v = (uint)max; v != 0; v >>= 1) bits++;
            uint r; do { r = (uint)Next() >> (32 - bits); } while (r >= (uint)max);
            return (int)r;
        }
    }
}

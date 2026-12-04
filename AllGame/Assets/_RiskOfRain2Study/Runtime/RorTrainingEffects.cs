using UnityEngine;

namespace RiskOfRainStudy
{
    /// <summary>Small bounded pool of the original muzzle, impact and tracer prefab renderers.</summary>
    public sealed class RorTrainingEffects : MonoBehaviour
    {
        public GameObject muzzlePrefab, hitPrefab, tracerPrefab;
        public int poolSize = 16;
        public float impactLifetime = 1, tracerLifetime = .09f;
        private sealed class Slot
        {
            public GameObject muzzle, hit, tracer;
            public ParticleSystem[] muzzleParticles, hitParticles;
            public LineRenderer[] lines;
            public Transform socket;
            public float expires, lineExpires;
        }
        private Slot[] slots;
        private int cursor;
        public int Emitted { get; private set; }
        private void Awake()
        {
            slots = new Slot[poolSize];
            for (int i = 0; i < slots.Length; i++)
            {
                var s = new Slot { muzzle = Instantiate(muzzlePrefab, transform), hit = Instantiate(hitPrefab, transform), tracer = Instantiate(tracerPrefab, transform) };
                s.muzzleParticles = s.muzzle.GetComponentsInChildren<ParticleSystem>(true); s.hitParticles = s.hit.GetComponentsInChildren<ParticleSystem>(true); s.lines = s.tracer.GetComponentsInChildren<LineRenderer>(true);
                s.muzzle.SetActive(false); s.hit.SetActive(false); s.tracer.SetActive(false); slots[i] = s;
            }
        }
        public void Emit(Vector3 start, Vector3 end, Vector3 normal, bool hit, Transform socket)
        {
            var s = slots[cursor++ % slots.Length]; Emitted++;
            s.socket = socket; s.expires = Time.time + impactLifetime; s.lineExpires = Time.time + tracerLifetime;
            s.muzzle.transform.SetPositionAndRotation(start, socket.rotation); s.muzzle.SetActive(true);
            foreach (var p in s.muzzleParticles) { p.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear); p.Play(false); }
            s.hit.SetActive(hit);
            if (hit)
            {
                s.hit.transform.SetPositionAndRotation(end, Quaternion.LookRotation(normal));
                foreach (var p in s.hitParticles) { p.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear); p.Play(false); }
            }
            s.tracer.SetActive(true);
            foreach (var line in s.lines) { line.useWorldSpace = true; line.positionCount = 2; line.SetPosition(0, start); line.SetPosition(1, end); }
        }
        private void LateUpdate()
        {
            foreach (var s in slots)
            {
                if (s.muzzle.activeSelf && s.socket) s.muzzle.transform.SetPositionAndRotation(s.socket.position, s.socket.rotation);
                if (Time.time >= s.lineExpires) s.tracer.SetActive(false);
                if (Time.time >= s.expires) { s.muzzle.SetActive(false); s.hit.SetActive(false); }
            }
        }
    }
}

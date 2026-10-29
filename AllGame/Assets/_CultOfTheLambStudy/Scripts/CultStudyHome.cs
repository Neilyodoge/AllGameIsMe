using System;
using System.Collections;
using System.Collections.Generic;
using Spine.Unity;
using UnityEngine;

namespace CultOfTheLambStudy
{
    public sealed class CultStudyHome : MonoBehaviour
    {
        public int wood;
        public int devotion;
        public int day = 1;
        public float dayDurationSeconds = 480f;
        private readonly List<Transform> trees = new List<Transform>();
        private Transform shrine;
        private float elapsed;

        private void Awake()
        {
            foreach (var transform in GetComponentsInChildren<Transform>(true))
            {
                if (transform.name.StartsWith("TreeDark", StringComparison.Ordinal) &&
                    transform.gameObject.activeInHierarchy) trees.Add(transform);
                if (shrine == null && transform.name == "Shrine Base") shrine = transform;
            }
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            if (elapsed >= dayDurationSeconds) { elapsed -= dayDurationSeconds; day++; }
        }

        public void Interact(CultStudyPlayer player)
        {
            if (shrine != null && Vector2.Distance(shrine.position, player.transform.position) < 2f)
            {
                devotion++;
                player.PlayAction("pray", 0.8f);
                return;
            }
            Transform nearest = null;
            float distance = 1.6f;
            foreach (var tree in trees)
            {
                if (tree == null || !tree.gameObject.activeInHierarchy) continue;
                float current = Vector2.Distance(tree.position, player.transform.position);
                if (current < distance) { nearest = tree; distance = current; }
            }
            if (nearest == null) return;
            player.PlayAction("actions/chop-wood", 0.8f);
            StartCoroutine(FinishChop(nearest));
        }

        private IEnumerator FinishChop(Transform tree)
        {
            yield return new WaitForSeconds(0.7f);
            if (tree != null && tree.gameObject.activeSelf)
            {
                tree.gameObject.SetActive(false);
                wood += 5;
            }
        }
    }
}

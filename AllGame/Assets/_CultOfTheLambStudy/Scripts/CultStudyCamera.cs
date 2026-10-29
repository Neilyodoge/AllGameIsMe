using System;
using System.Collections;
using System.Collections.Generic;
using Spine.Unity;
using UnityEngine;

namespace CultOfTheLambStudy
{
    public sealed class CultStudyCamera : MonoBehaviour
    {
        public Transform target;
        public float distance = 12f;
        public float angle = -45f;
        public float followSpeed = 5f;
        private Vector3 Offset => new Vector3(0, distance * Mathf.Sin(angle * Mathf.Deg2Rad),
            -distance * Mathf.Cos(angle * Mathf.Deg2Rad));
        public void SnapToTarget()
        {
            if (target == null) return;
            transform.rotation = Quaternion.Euler(angle, 0, 0);
            transform.position = target.position + Offset;
        }
        private void Start() => SnapToTarget();
        private void LateUpdate()
        {
            if (target == null) return;
            transform.position = Vector3.Lerp(transform.position, target.position + Offset,
                                              followSpeed * Time.unscaledDeltaTime);
            Shader.SetGlobalVector("_PlayerPosition", target.position);
            Shader.SetGlobalFloat("_GlobalTimeUnscaled", Time.unscaledTime);
        }
    }
}

using UnityEngine;

namespace FormulaRacer
{
    /// <summary>Lightweight motion for the procedural 3D grandstand crowd and flags.</summary>
    public sealed class CrowdAnimator : MonoBehaviour
    {
        private Transform[] _arms;
        private Transform[] _flags;
        private Quaternion[] _armRest;
        private Quaternion[] _flagRest;
        private float _phase;

        public void Initialize(Transform[] arms, Transform[] flags)
        {
            _arms = arms ?? new Transform[0];
            _flags = flags ?? new Transform[0];
            _armRest = new Quaternion[_arms.Length];
            _flagRest = new Quaternion[_flags.Length];
            for (int i = 0; i < _arms.Length; i++)
                if (_arms[i] != null) _armRest[i] = _arms[i].localRotation;
            for (int i = 0; i < _flags.Length; i++)
                if (_flags[i] != null) _flagRest[i] = _flags[i].localRotation;
            _phase = Random.value * 6.28f;
        }

        private void Update()
        {
            float time = Time.time * 3.2f + _phase;
            for (int i = 0; i < _arms.Length; i++)
            {
                Transform arm = _arms[i];
                if (arm == null) continue;
                float wave = Mathf.Sin(time + i * 0.73f) * 24f;
                float cheer = Mathf.Sin(time * 0.43f + i * 1.91f) > 0.1f ? 1f : 0.45f;
                arm.localRotation = _armRest[i] * Quaternion.Euler(0f, 0f, wave * cheer);
            }
            for (int i = 0; i < _flags.Length; i++)
            {
                Transform flag = _flags[i];
                if (flag == null) continue;
                float flutter = Mathf.Sin(time * 1.8f + i * 2.4f) * 13f;
                flag.localRotation = _flagRest[i] * Quaternion.Euler(0f, flutter, Mathf.Sin(time + i) * 5f);
            }
        }
    }
}
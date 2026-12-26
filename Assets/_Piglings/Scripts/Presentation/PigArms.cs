using UnityEngine;

namespace Piglings.Presentation
{
    /// <summary>
    /// The barn room's pig throws his arms up when he cheers. Its own component only because of when it runs: after the Animator, which puts
    /// the arms back every frame, and before the 2D skinning, which reads the bones early in LateUpdate. MaterialsPileView has to run late (order 100, its
    /// glow is made from what the others drew), so arms it moved were never seen. It makes this one at play.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public sealed class PigArms : MonoBehaviour
    {
        private Transform _right, _left;
        private Quaternion _rightRest, _leftRest;      // his idle doesn't move the arms, so their rest is fixed
        private float _since = float.NegativeInfinity, _seconds = 1f, _degrees;
        private bool _moved;

        /// <summary>0..1: how far up they are.</summary>
        public float Up { get; private set; }

        public void Find(Transform pig)
        {
            foreach (var part in pig.GetComponentsInChildren<Transform>(true))
            {
                if (part.name == "arm_R_upper_1") { _right = part; _rightRest = part.localRotation; }
                else if (part.name == "arm_L_upper_1") { _left = part; _leftRest = part.localRotation; }
            }
        }

        public void Raise(float seconds, float degrees) { _since = Time.unscaledTime; _seconds = Mathf.Max(0.01f, seconds); _degrees = degrees; }

        private void LateUpdate()
        {
            float since = Time.unscaledTime - _since, t = since / _seconds;
            bool on = t >= 0f && t < 1f;      // before the first touch 'since' is infinite: not on, and no sine is taken of it
            Up = on ? Mathf.SmoothStep(0f, 1f, t / 0.2f) * Mathf.SmoothStep(0f, 1f, (1f - t) / 0.15f) : 0f;
            if (!on && !_moved) return;
            _moved = on;                      // one more time after the end: exactly at rest
            float wave = on ? Up * (_degrees + 12f * Mathf.Sin(since * 22f)) : 0f;
            if (_right != null) _right.localRotation = _rightRest * Quaternion.Euler(0f, 0f, -wave);
            if (_left != null) _left.localRotation = _leftRest * Quaternion.Euler(0f, 0f, wave);
        }
    }
}

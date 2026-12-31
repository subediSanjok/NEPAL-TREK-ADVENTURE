using UnityEngine;

namespace NepalTrek.Character
{
    /// <summary>
    /// Drives procedural walk/run/sprint/jump animations on the Stage 1 trekker rig,
    /// and forwards locomotion parameters to a Unity Animator when an FBX humanoid rig is attached.
    /// </summary>
    public class TrekkerAnimator : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");

        private TrekkerVisualBuilder _visuals;
        private Animator _unityAnimator;
        private float _cycleTime;

        public void Initialize(TrekkerVisualBuilder visuals)
        {
            _visuals = visuals;
            _unityAnimator = GetComponentInChildren<Animator>();
        }

        public void UpdateLocomotion(float horizontalSpeed, bool isGrounded, bool isSprinting, float dt)
        {
            if (_unityAnimator != null && _unityAnimator.runtimeAnimatorController != null)
            {
                _unityAnimator.SetFloat(SpeedHash, horizontalSpeed, 0.1f, dt);
                _unityAnimator.SetBool(IsGroundedHash, isGrounded);
            }

            if (_visuals == null || _visuals.LeftLegPivot == null) return;

            float normalizedSpeed = Mathf.Clamp01(horizontalSpeed / 7.5f);
            float swingRate = Mathf.Lerp(2.2f, isSprinting ? 13.5f : 9.5f, normalizedSpeed);
            _cycleTime += dt * swingRate;

            float legSwing = isGrounded ? Mathf.Sin(_cycleTime) * Mathf.Lerp(0f, isSprinting ? 48f : 34f, normalizedSpeed) : 28f;
            float armSwing = isGrounded ? -legSwing * 0.8f : -110f;

            _visuals.LeftLegPivot.localRotation = Quaternion.Euler(legSwing, 0f, 0f);
            _visuals.RightLegPivot.localRotation = Quaternion.Euler(-legSwing, 0f, 0f);
            _visuals.LeftArmPivot.localRotation = Quaternion.Euler(armSwing, 0f, 0f);
            _visuals.RightArmPivot.localRotation = Quaternion.Euler(-armSwing, 0f, 0f);

            float forwardLean = isGrounded ? Mathf.Lerp(0f, isSprinting ? 12f : 5f, normalizedSpeed) : 8f;
            float bob = isGrounded
                ? (normalizedSpeed > 0.05f ? Mathf.Abs(Mathf.Sin(_cycleTime)) * 0.05f * normalizedSpeed : Mathf.Sin(Time.time * 2f) * 0.01f)
                : 0f;

            _visuals.Torso.localRotation = Quaternion.Euler(forwardLean, 0f, 0f);
            _visuals.Torso.localPosition = new Vector3(0f, 1.22f + bob, 0f);
        }
    }
}

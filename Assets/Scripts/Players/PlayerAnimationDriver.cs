using UnityEngine;

namespace UnholyTrinity.Players
{
    // drives the locomotion blend from how fast the player actually moves, so anything that
    // moves the transform (steps, bounces, knockback) animates without telling the driver
    public class PlayerAnimationDriver : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private float dampTime = 0.1f;

        [SerializeField, Min(0.01f), Tooltip("Ground speed in world units per second that plays the full run.")]
        private float fullRunSpeed = 1f;

        [SerializeField, Min(0.01f), Tooltip("Moving further than this in one frame counts as a teleport " +
                                             "(portal, respawn, plan preview) and is ignored.")]
        private float teleportDistance = 0.5f;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");

        private Vector3 _lastPosition;

        private void OnEnable()
        {
            _lastPosition = transform.position;
        }

        private void Update()
        {
            Vector3 delta = transform.position - _lastPosition;
            _lastPosition = transform.position;
            delta.y = 0f;

            float targetSpeed = 0f;
            float distance = delta.magnitude;

            if (distance < teleportDistance && Time.deltaTime > 0f)
            {
                targetSpeed = Mathf.Clamp01(distance / Time.deltaTime / fullRunSpeed);
            }

            // Damped SetFloat only moves toward the target while it's called every frame.
            animator.SetFloat(SpeedHash, targetSpeed, dampTime, Time.deltaTime);
        }
    }
}

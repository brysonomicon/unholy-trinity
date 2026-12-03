using UnityEngine;

namespace UnholyTrinity.Audio
{
    public class FootstepAudio : MonoBehaviour
    {
        public void PlayFootstep(AnimationEvent animationEvent)
        {
            if (animationEvent.animatorClipInfo.weight < 0.5)
            {
                return;
            }
            Debug.Log($"{transform.parent.name}: Playing Footstep");
            AudioManager.PlayOneShot(FmodEvents.Instance.Step, transform.position);
        }
    }
}

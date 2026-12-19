using System.Collections;
using UnityEngine;

namespace MeowMeow
{
    [RequireComponent(typeof(CatController))]
    public class CatSounds : MonoBehaviour
    {
        [SerializeField] float walkStepVolume = 0.55f;
        [SerializeField] float sprintStepVolume = 1.3f;
        [SerializeField] Vector2 pawGap = new Vector2(0.045f, 0.075f);
        [SerializeField] float startSpeed = 0.3f;
        [SerializeField] float minStepInterval = 0.2f;

        CatController cat;
        CatProceduralAnimator animator;
        bool wasMoving;
        float lastStep = -1f;

        void Awake()
        {
            cat = GetComponent<CatController>();
            animator = GetComponent<CatProceduralAnimator>();
        }

        void OnEnable()
        {
            if (animator != null) animator.Footfall += OnFootfall;
        }

        void OnDisable()
        {
            if (animator != null) animator.Footfall -= OnFootfall;
        }

        void OnFootfall()
        {
            if (Time.time - lastStep < minStepInterval) return;
            PlayStep();
        }

        void PlayStep()
        {
            lastStep = Time.time;
            bool sprinting = cat.PlanarSpeed > cat.WalkSpeed + 0.5f;
            float volume = sprinting ? sprintStepVolume : walkStepVolume;
            MeowAudio.PlayAt("cat_step", transform.position, volume);
            StartCoroutine(SecondPaw(volume * Random.Range(0.6f, 0.8f), Random.Range(pawGap.x, pawGap.y)));
        }

        IEnumerator SecondPaw(float volume, float delay)
        {
            yield return new WaitForSeconds(delay);
            MeowAudio.PlayAt("cat_step", transform.position, volume, 0.94f);
        }

        void Update()
        {
            bool moving = cat.IsGrounded && cat.PlanarSpeed > startSpeed && !cat.IsDancing;
            if (moving && !wasMoving && Time.time - lastStep >= minStepInterval) PlayStep();
            wasMoving = moving;
        }
    }
}

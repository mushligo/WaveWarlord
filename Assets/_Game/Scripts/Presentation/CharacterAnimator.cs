using System;
using UnityEngine;
using WaveWarlord.Characters;
using WaveWarlord.Interaction;

namespace WaveWarlord.Presentation
{
    [RequireComponent(typeof(CharacterMotor))]
    [DefaultExecutionOrder(200)]
    public class CharacterAnimator : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int InteractHash = Animator.StringToHash("Interact");
        private static readonly int AttackHash = Animator.StringToHash("Attack");

        [SerializeField, Min(0f), Tooltip("Speed 参数阻尼时间（秒），防轻点 WASD 时混合树抽搐")]
        private float speedDampTime = 0.1f;

        [SerializeField, Tooltip("Animator 组件所在的子物体")]
        private Animator animator;
        private CharacterMotor motor;
        private InteractionDetector interactionDetector;
        private bool hitWindowOpen;

        public event Action HitWindowOpened;
        public event Action HitWindowClosed;


        private void Awake()
        {
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }
            
            motor = GetComponent<CharacterMotor>();
            interactionDetector = GetComponent<InteractionDetector>();

            if (animator == null)
            {
                Debug.LogError("Animator component not found on " + gameObject.name);
            }
        }

        private void OnEnable()
        {
            if (interactionDetector != null)
            {
                interactionDetector.Interacted += OnInteracted;
            }
        }

        private void Update()
        {
            if (animator == null || motor == null) return;

            float normalizedSpeed = NormalizeSpeed(motor.PlanarVelocity.magnitude);
            animator.SetFloat(SpeedHash, normalizedSpeed, speedDampTime, Time.deltaTime);
            animator.SetBool(IsGroundedHash, motor.IsGrounded);
        }

        public void TriggerInteract()
        {
            if (animator == null) return;
            animator.SetTrigger(InteractHash);
        }

        public void TriggerAttack()
        {
            if (animator == null) return;
            animator.SetTrigger(AttackHash);
        }

        public void OnHitWindowOpen()
        {
            if(hitWindowOpen) return;
            hitWindowOpen = true;
            HitWindowOpened?.Invoke();
        }

        public void OnHitWindowClose()
        {
            if (!hitWindowOpen) return;
            hitWindowOpen = false;
            HitWindowClosed?.Invoke();
        }

        private void OnDisable()
        {
            if (interactionDetector != null)
            {
                interactionDetector.Interacted -= OnInteracted;
            }

            OnHitWindowClose();
            if(animator != null && animator.isActiveAndEnabled)
            {
                animator.SetFloat(SpeedHash, 0f);
            }
        }

        private void OnInteracted(IInteractable _)
        {
            TriggerInteract();
        }


        private float NormalizeSpeed(float metersPerSecond)
        {
            float walk = motor.WalkSpeed;
            float sprint = motor.SprintSpeed;

            if (walk <= 0f && sprint <= 0f)
                return 0f;

            if (sprint <= walk)
                return 0.5f * Mathf.InverseLerp(0f, walk, metersPerSecond);

            if (metersPerSecond <= walk)
                return 0.5f * Mathf.InverseLerp(0f, walk, metersPerSecond);            // [0, walk] → [0, 0.5]

            return 0.5f + 0.5f * Mathf.InverseLerp(walk, sprint, metersPerSecond);     // [walk, sprint] → [0.5, 1.0]
        }

    }

}

using UnityEngine;

namespace WaveWarlord.Characters
{
    /// <summary>
    /// 角色执行层：持有身体能力（行走／奔跑速度、转身时间），接收大脑给出的意图（移动方向、步态、目标朝向），
    /// 每帧完成转向、重力与移动；deltaTime 只在这里乘。
    /// 碰撞阻挡与沿墙滑动由 CharacterController.Move 完成；本组件不关心意图来自玩家还是 AI。
    /// 执行顺序排在默认脚本之后，保证同一帧内先收到意图、再执行。
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [DefaultExecutionOrder(100)]
    public class CharacterMotor : MonoBehaviour
    {
        /// <summary>朝向输入长度的平方低于此值时忽略，保持当前朝向。</summary>
        private const float MinFacingSqr = 0.0001f;

        /// <summary>落地时保持的竖直速度（米/秒）：每帧向下压一点，使 isGrounded 稳定；为 0 会在 true/false 间闪烁。</summary>
        private const float GroundVerticalSpeed = -2f;

        /// <summary>剩余角度低于此值（度）时直接对齐：指数平滑只会无限接近目标。</summary>
        private const float SnapAngle = 0.5f;

        [SerializeField, Min(0f), Tooltip("行走速度（米/秒）")]
        private float walkSpeed = 5f;

        [SerializeField, Min(0f), Tooltip("奔跑速度（米/秒）")]
        private float sprintSpeed = 15f;

        [SerializeField, Min(0.01f), Tooltip("转身到位时间（秒，约转完95%）")]
        private float turnTime = 0.15f;

        [SerializeField, Min(0f), Tooltip("重力倍率：相对 Physics.gravity，1 为真实重力")]
        private float gravityScale = 1f;

        private CharacterController controller;
        private Vector3 moveDirection;    // 长度 0～1
        private Vector3 facingDirection;  // 水平、单位长度
        private Gait currentGait;
        private float verticalSpeed;      // 米/秒，向上为正
        
        /// <summary>本帧水平期望速度向量（米/秒，y 恒为 0），供表现层只读消费。</summary>
        public Vector3 PlanarVelocity { get; private set; }

        /// <summary>行走速度（米/秒），供表现层做速度归一化。</summary>
        public float WalkSpeed => walkSpeed;

        /// <summary>奔跑速度（米/秒），供表现层做速度归一化。</summary>
        public float SprintSpeed => sprintSpeed;

        /// <summary>是否着地。注意：反映的是上一次 Move 时底部是否发生碰撞，不是实时探测。</summary>
        public bool IsGrounded => controller.isGrounded;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            facingDirection = transform.forward;  // 避免开局为零向量导致 LookRotation 警告
        }

        private void OnDisable()
        {
            moveDirection = Vector3.zero;
            PlanarVelocity = Vector3.zero;
            verticalSpeed = 0f;
        }

        /// <summary>设置移动意图：只取水平分量并限制长度在 1 以内，速度由步态决定。</summary>
        public void SetMoveIntent(Vector3 direction, Gait gait)
        {
            direction.y = 0f;
            moveDirection = Vector3.ClampMagnitude(direction, 1f);
            currentGait = gait;
        }

        /// <summary>设置目标朝向：只取水平分量；长度接近零时忽略，保持当前朝向。</summary>
        public void SetFacingDirection(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < MinFacingSqr)
            {
                return;
            }
            facingDirection = direction.normalized;
        }

        private void Update()
        {
            TurnTowardsFacing();
            float verticalSpeedThisFrame = IntegrateGravity();
            Move(verticalSpeedThisFrame);
        }

        /// <summary>当前步态对应的速度（米/秒）。</summary>
        private float CurrentSpeed => currentGait == Gait.Sprint ? sprintSpeed : walkSpeed;

        private void TurnTowardsFacing()
        {
            Quaternion target = Quaternion.LookRotation(facingDirection, Vector3.up);

            // 指数平滑：每帧转掉剩余角度的固定比例，收敛时间与角度无关。
            // 剩余比例为 e^(-锐度·时间)，e^-3 ≈ 5%，所以锐度 = 3 / turnTime 时约 turnTime 秒转完 95%。
            // 用 1 - e^(-锐度·dt) 而不是 锐度·dt，比例才与帧率无关。
            float turnSharpness = 3f / turnTime;
            float t = 1f - Mathf.Exp(-turnSharpness * Time.deltaTime);

            transform.rotation = Quaternion.Slerp(transform.rotation, target, t);
            if (Quaternion.Angle(transform.rotation, target) < SnapAngle)
            {
                transform.rotation = target;
            }
        }

        private float IntegrateGravity()
        {
            if (IsGrounded && verticalSpeed < 0f)
            {
                verticalSpeed = GroundVerticalSpeed;
                return verticalSpeed;
            }
            float acceleration = Physics.gravity.y * gravityScale;
            float midStepSpeed = verticalSpeed + acceleration * 0.5f * Time.deltaTime;
            verticalSpeed += acceleration * Time.deltaTime;
            return midStepSpeed;
        }

        private void Move(float verticalSpeedThisFrame)
        {
            PlanarVelocity = moveDirection * CurrentSpeed;
            Vector3 velocity = PlanarVelocity + Vector3.up * verticalSpeedThisFrame;
            controller.Move(velocity * Time.deltaTime);
        }
    }
}

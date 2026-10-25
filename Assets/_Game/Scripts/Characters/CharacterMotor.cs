using UnityEngine;

namespace WaveWarlord.Characters
{
    /// <summary>
    /// 角色执行层：持有身体能力（行走／奔跑速度、转身时间），接收大脑给出的意图（移动方向、步态、目标朝向），
    /// 每帧完成转向与移动；deltaTime 只在这里乘。
    /// 碰撞阻挡与沿墙滑动由 CharacterController.Move 完成；本组件不关心意图来自玩家还是 AI。
    /// 执行顺序排在默认脚本之后，保证同一帧内先收到意图、再执行。
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [DefaultExecutionOrder(100)]
    public class CharacterMotor : MonoBehaviour
    {
        /// <summary>朝向输入长度的平方低于此值时忽略，保持当前朝向。</summary>
        private const float MinFacingSqr = 0.0001f;

        /// <summary>剩余角度低于此值（度）时直接对齐：指数平滑只会无限接近目标。</summary>
        private const float SnapAngle = 0.5f;

        [SerializeField, Min(0f), Tooltip("行走速度（米/秒）")]
        private float walkSpeed = 5f;

        [SerializeField, Min(0f), Tooltip("奔跑速度（米/秒）")]
        private float sprintSpeed = 15f;

        [SerializeField, Min(0.01f), Tooltip("转身到位时间（秒，约转完95%）")]
        private float turnTime = 0.15f;

        private CharacterController controller;
        private Vector3 moveDirection;    // 长度 0～1
        private Vector3 facingDirection;  // 水平、单位长度
        private Gait currentGait;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            facingDirection = transform.forward;  // 避免开局为零向量导致 LookRotation 警告
        }

        /// <summary>设置移动意图：方向长度会被限制在 1 以内（Motor 是唯一保证者），速度由步态决定。</summary>
        public void SetMoveIntent(Vector3 direction, Gait gait)
        {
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
            TurnTowardsFacing();  // 1. 转向目标朝向
            Move();               // 2. 按步态移动（每帧只调用一次 CharacterController.Move）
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

        private void Move()
        {
            if (moveDirection == Vector3.zero)
            {
                return;
            }

            controller.Move(moveDirection * CurrentSpeed * Time.deltaTime);
        }
    }
}

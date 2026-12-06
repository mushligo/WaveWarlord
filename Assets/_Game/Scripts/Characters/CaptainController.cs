using UnityEngine;
using WaveWarlord.Input;
using WaveWarlord.Interaction;

namespace WaveWarlord.Characters
{
    /// <summary>
    /// 船长控制器（玩家的大脑）：按参考系（通常是相机）把输入转换为移动意图——方向、步态与朝向，交给 CharacterMotor 执行。
    /// 奔跑为切换模式：按一下进入、再按一下退出；停止输入超过宽限时间后自动退出。
    /// 不持有速度等身体能力，不直接移动角色，也不处理 deltaTime。
    /// 交互键由这里转发：收到 InteractPressed 后调用 InteractionDetector.TryInteract（Detector 不认识输入层）。
    /// </summary>
    [RequireComponent(typeof(PlayerInputReader), typeof(CharacterMotor), typeof(InteractionDetector))]
    public class CaptainController : MonoBehaviour
    {
        /// <summary>输入长度的平方低于此值视为停止（容忍摇杆回中后的微小漂移）。</summary>
        private const float StopThresholdSqr = 0.01f;

        [SerializeField, Min(0f), Tooltip("停止输入持续超过该时长（秒）才退出奔跑，容忍换向时的按键空隙")]
        private float sprintExitDelay = 0.2f;

        [SerializeField, Tooltip("移动参考系，通常拖入主相机；为空时使用世界坐标轴")]
        private Transform viewReference;

        private float stopTimer;   // 输入持续为零的累计时长（秒）
        private bool isSprinting;

        private PlayerInputReader inputReader;
        private CharacterMotor motor;
        private InteractionDetector detector;

        private void Awake()
        {
            inputReader = GetComponent<PlayerInputReader>();
            motor = GetComponent<CharacterMotor>();
            detector = GetComponent<InteractionDetector>();
        }

        private void OnEnable()
        {
            inputReader.SprintPressed += OnSprintPressed;
            inputReader.InteractPressed += OnInteractPressed;
        }

        private void OnDisable()
        {
            inputReader.SprintPressed -= OnSprintPressed;
            inputReader.InteractPressed -= OnInteractPressed;
        }

        private void Update()
        {
            Vector2 moveInput = inputReader.Move;

            UpdateSprintState(moveInput);                      // 1. 更新奔跑状态（含宽限计时）
            Vector3 direction = ToPlanarDirection(moveInput);  // 2. 输入 → 参考系水平方向
            DriveMotor(direction);                             // 3. 把意图交给执行层
        }

        /// <summary>当前步态：奔跑状态下为 Sprint，否则为 Walk。</summary>
        private Gait CurrentGait => isSprinting ? Gait.Sprint : Gait.Walk;

        private void OnInteractPressed()
        {
            if (detector.TryInteract(out Vector3 targetPosition))
            {
                motor.SetFacingDirection(targetPosition - transform.position);
            }
        }

        private void OnSprintPressed()
        {
            isSprinting = !isSprinting;
            stopTimer = 0f;
        }

        /// <summary>输入停止超过宽限时间时退出奔跑。</summary>
        private void UpdateSprintState(Vector2 moveInput)
        {
            if (isSprinting && moveInput.sqrMagnitude < StopThresholdSqr)
            {
                stopTimer += Time.deltaTime;
                if (stopTimer >= sprintExitDelay)
                {
                    isSprinting = false;
                }
            }
            else
            {
                stopTimer = 0f;
            }
        }

        /// <summary>
        /// 把输入平面 (x, y) 映射到参考系的水平面：参考系的前、右方向去掉竖直分量后归一化，
        /// 避免相机俯角缩短水平速度。参考系为空时使用世界坐标轴。长度限制由 Motor 负责。
        /// </summary>
        private Vector3 ToPlanarDirection(Vector2 input)
        {
            Vector3 forward, right;
            if (viewReference != null)
            {
                forward = Vector3.ProjectOnPlane(viewReference.forward, Vector3.up).normalized;
                right = Vector3.ProjectOnPlane(viewReference.right, Vector3.up).normalized;
            }
            else
            {
                forward = Vector3.forward;
                right = Vector3.right;
            }

            return right * input.x + forward * input.y;
        }

        /// <summary>船长朝移动方向看；停止时方向为零，Motor 会保持当前朝向。</summary>
        private void DriveMotor(Vector3 direction)
        {
            motor.SetMoveIntent(direction, CurrentGait);
            motor.SetFacingDirection(direction);
        }
    }
}

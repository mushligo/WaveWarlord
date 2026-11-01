using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace WaveWarlord.Input
{
    /// <summary>
    /// 玩家输入读取器：唯一直接访问 Input System 的组件。
    /// 管理 GameInput 的生命周期；连续输入以属性轮询提供，离散按键以事件通知。
    /// 只报告输入事实，不解释其玩法含义。
    /// 输入模式：同一时刻只启用一个模式的动作表（Gameplay→Player，UI→UI）；模式由别人决定（InputModeSwitcher），
    /// 这里只提供 SetMode 这个机制。未启用动作表的按键不会触发事件，轮询值为零。
    /// </summary>
    public class PlayerInputReader : MonoBehaviour
    {
        private GameInput input;

        /// <summary>奔跑键按下时触发（每次按下触发一次，按住不重复）。</summary>
        public event Action SprintPressed;

        /// <summary>交互键按下时触发（每次按下触发一次，按住不重复）。</summary>
        public event Action InteractPressed;

        /// <summary>取消键（ESC）按下时触发；只有 UI 模式下才会触发。</summary>
        public event Action CancelPressed;

        /// <summary>当前输入模式。</summary>
        public InputMode Mode { get; private set; }

        /// <summary>当前移动输入，分量范围 [-1, 1]；键盘斜向已由组合绑定归一化。</summary>
        public Vector2 Move => input.Player.Move.ReadValue<Vector2>();

        private void Awake() => input = new GameInput();

        private void OnEnable()
        {
            input.Player.Sprint.performed += OnSprintPerformed;
            input.Player.Interact.performed += OnInteractPerformed;
            input.UI.Cancel.performed += OnCancelPerformed;
            SetMode(InputMode.Gameplay);
        }

        private void OnDisable()
        {
            input.Player.Sprint.performed -= OnSprintPerformed;
            input.Player.Interact.performed -= OnInteractPerformed;
            input.UI.Cancel.performed -= OnCancelPerformed;
            input.Disable();  // 所有动作表一起停用
        }

        /// <summary>切换输入模式：启用该模式的动作表，停用其余的。</summary>
        public void SetMode(InputMode mode)
        {
            // TODO(你写):
            //   1. 记下 Mode。
            //   2. Gameplay → 启用 input.Player、停用 input.UI；UI → 反过来。
            //   提示：Enable()/Disable() 重复调用没有副作用，不需要先判断“是否已经是这个模式”
            //   （想一想：OnEnable 里第一次 SetMode(Gameplay)，而 Mode 的默认值就是 Gameplay）。
            Mode = mode;
            if (mode == InputMode.Gameplay)
            {
                input.Player.Enable();
                input.UI.Disable();
            }
            else if (mode == InputMode.UI)
            {
                input.Player.Disable();
                input.UI.Enable();
            }
        }

        private void OnDestroy() => input.Dispose();

        private void OnSprintPerformed(InputAction.CallbackContext context) => SprintPressed?.Invoke();

        private void OnInteractPerformed(InputAction.CallbackContext context) => InteractPressed?.Invoke();

        private void OnCancelPerformed(InputAction.CallbackContext context) => CancelPressed?.Invoke();
    }
}

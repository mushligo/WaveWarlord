using UnityEngine;
using WaveWarlord.Events;

namespace WaveWarlord.Input
{
    /// <summary>
    /// 输入模式切换器（决策）：听总线上的面板事件，决定“有面板打开就进入 UI 模式、面板关闭就回到港口行走”，
    /// 再调用 PlayerInputReader.SetMode 执行。
    /// Reader 只提供机制（启用／停用动作表），不知道什么情况下该切；面板也不知道输入系统的存在。
    ///
    /// 结构：
    ///   OnEnable/OnDisable  成对订阅／退订总线上的 PanelOpened、PanelClosed
    ///   OnPanelOpened       → UI 模式
    ///   OnPanelClosed       → Gameplay 模式
    ///
    /// 两态够用；以后加战斗、对话、多个面板叠加时，这里会演变成状态机（模式卡05）。
    /// 设计依据：Documentation/设计/R1-W3_交互与输入模式.md（B3）。
    /// </summary>
    [RequireComponent(typeof(PlayerInputReader))]
    public class InputModeSwitcher : MonoBehaviour
    {
        private PlayerInputReader inputReader;

        private void Awake() => inputReader = GetComponent<PlayerInputReader>();

        private void OnEnable()
        {
            // TODO(你写): EventBus.Subscribe<PanelOpened>(OnPanelOpened); 以及 PanelClosed 的订阅
            EventBus.Subscribe<PanelOpened>(OnPanelOpened);
            EventBus.Subscribe<PanelClosed>(OnPanelClosed);
        }

        private void OnDisable()
        {
            // TODO(你写): 与 OnEnable 成对退订
            EventBus.Unsubscribe<PanelOpened>(OnPanelOpened);
            EventBus.Unsubscribe<PanelClosed>(OnPanelClosed);
        }

        private void OnPanelOpened(PanelOpened evt)
        {
            // TODO(你写): 切到 UI 模式
            inputReader.SetMode(InputMode.UI);

        }

        private void OnPanelClosed(PanelClosed evt)
        {
            // TODO(你写): 切回 Gameplay 模式
            inputReader.SetMode(InputMode.Gameplay);
        }
    }
}

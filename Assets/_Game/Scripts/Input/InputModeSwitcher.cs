using UnityEngine;
using WaveWarlord.Events;

namespace WaveWarlord.Input
{
    /// <summary>
    /// 输入模式切换器：订阅面板开关事件，统一驱动 <see cref="PlayerInputReader.SetMode"/> 在 Gameplay 与 UI 动作表间切换。
    /// </summary>
    [RequireComponent(typeof(PlayerInputReader))]
    public class InputModeSwitcher : MonoBehaviour
    {
        private PlayerInputReader inputReader;

        private void Awake() => inputReader = GetComponent<PlayerInputReader>();

        private void OnEnable()
        {
            EventBus.Subscribe<PanelOpened>(OnPanelOpened);
            EventBus.Subscribe<PanelClosed>(OnPanelClosed);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<PanelOpened>(OnPanelOpened);
            EventBus.Unsubscribe<PanelClosed>(OnPanelClosed);
        }

        private void OnPanelOpened(PanelOpened evt) => inputReader.SetMode(InputMode.UI);

        private void OnPanelClosed(PanelClosed evt) => inputReader.SetMode(InputMode.Gameplay);
    }
}

using UnityEngine;
using WaveWarlord.Events;
using WaveWarlord.Interaction;

namespace WaveWarlord.UI
{
    /// <summary>
    /// 交互提示占位视图（表现层）：监听 <see cref="InteractionDetector.FocusChanged"/> 绘制按键提示，面板打开期间自动隐藏。
    /// </summary>
    public class InteractionPromptView : MonoBehaviour
    {
        private const string KeyHint = "E";

        [SerializeField, Tooltip("要监听的检测器，通常是场景里的 Captain")]
        private InteractionDetector detector;

        private string currentPrompt;  // 为空表示不显示
        private int openPanelCount;    // 当前打开的面板数；大于 0 时隐藏提示
        private GUIStyle style;        // GUI.skin 只能在 OnGUI 里访问，所以延迟创建

        private void OnEnable()
        {
            EventBus.Subscribe<PanelOpened>(OnPanelOpened);
            EventBus.Subscribe<PanelClosed>(OnPanelClosed);
            if (detector == null)
            {
                Debug.LogError("InteractionPromptView 没有指定 detector，提示不会显示。", this);
                return;
            }
            detector.FocusChanged += OnFocusChanged;
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<PanelOpened>(OnPanelOpened);
            EventBus.Unsubscribe<PanelClosed>(OnPanelClosed);
            if (detector != null)
            {
                detector.FocusChanged -= OnFocusChanged;
            }
            currentPrompt = null;
            openPanelCount = 0;
        }

        private void OnPanelOpened(PanelOpened evt) => openPanelCount++;

        private void OnPanelClosed(PanelClosed evt) => openPanelCount = Mathf.Max(0, openPanelCount - 1);

        private void OnFocusChanged(IInteractable focus)
        {
            currentPrompt = focus == null ? null : $"[{KeyHint}] {focus.PromptText}";
        }

        private void OnGUI()
        {
            if (openPanelCount > 0 || string.IsNullOrEmpty(currentPrompt))
            {
                return;
            }

            style ??= CreateStyle();
            Rect area = new Rect(0f, Screen.height - 120f, Screen.width, 60f);
            GUI.Label(area, currentPrompt, style);
        }

        private static GUIStyle CreateStyle()
        {
            return new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 28,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
        }
    }
}

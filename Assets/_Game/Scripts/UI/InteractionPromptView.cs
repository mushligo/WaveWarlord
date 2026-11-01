using UnityEngine;
using WaveWarlord.Events;
using WaveWarlord.Interaction;

namespace WaveWarlord.UI
{
    /// <summary>
    /// 交互提示的显示（表现层，最简版）：订阅 InteractionDetector 的焦点变化，有焦点时在屏幕下方显示“[E] 提示文字”。
    /// 只读取焦点，不触发交互、不处理输入；用 OnGUI 绘制，正式 UI 阶段可整体替换为 uGUI，订阅方式不变。
    ///
    /// 事件走 C# event（不用总线）：听众只有这一个、位置固定、能拿到 Detector 引用（总图规则4，A5第1行）；
    /// 表现层持有玩法层的引用，依赖方向符合总图规则1。
    ///
    /// 结构：
    ///   OnEnable/OnDisable  成对订阅／退订 FocusChanged；退订时清空当前提示
    ///   OnFocusChanged      记下焦点（或清空）
    ///   OnPanelOpened/Closed  有面板打开时暂时隐藏提示（听总线：面板事件的听众多，走总线）
    ///   OnGUI               有焦点且没有面板打开时才绘制一条文字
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

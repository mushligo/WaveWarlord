using UnityEngine;
using WaveWarlord.Events;
using WaveWarlord.Framework;
using WaveWarlord.Input;

namespace WaveWarlord.UI
{
    /// <summary>
    /// 出航告示板面板（表现层，最简版，OnGUI 绘制）：总线上出现自己对应的 NoticeBoardUsed 时打开，ESC 关闭。
    /// 打开和关闭时在总线上宣布 PanelOpened／PanelClosed，输入模式切换、交互提示等听众各自反应——
    /// 面板不知道输入系统，也不直接切输入模式。
    ///
    /// 结构：
    ///   OnEnable/OnDisable  成对订阅总线的 NoticeBoardUsed 与 inputReader.CancelPressed；停用时若还开着要先关闭
    ///   Open / Close        改状态 → 在总线上宣布；重复调用无副作用
    ///   OnCancelPressed     响应关闭键；忽略“刚打开的同一帧”（预防性，见下）
    ///   OnGUI               打开时绘制面板
    /// </summary>
    public class NoticeBoardPanelView : MonoBehaviour
    {
        private const string PanelId = "NoticeBoard";

        [SerializeField, Tooltip("对应的告示板编号，要与场景里告示板上的 Board Id 一致")]
        private string boardId = "Departure";

        [SerializeField, Tooltip("用来接收 ESC 的输入读取器，通常是 Captain 上的")]
        private PlayerInputReader inputReader;

        private bool isOpen;
        private int openedFrame = -1;  // 面板打开时的帧号，用来忽略同一帧的关闭键

        private SessionStatsModule stats;
        private void Awake()
        {
            stats = GameBootstrap.Services.Get<SessionStatsModule>();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<NoticeBoardUsed>(OnBoardUsed);
            if (inputReader == null)
            {
                Debug.LogError("NoticeBoardPanelView 缺少 inputReader 引用，ESC 将无法关闭面板。", this);
                return;
            }
            inputReader.CancelPressed += OnCancelPressed;
        }

        private void OnDisable()
        {
            Close();  // 面板还开着就被停用：必须宣布关闭，否则输入会一直停在 UI 模式
            EventBus.Unsubscribe<NoticeBoardUsed>(OnBoardUsed);
            if (inputReader != null)
            {
                inputReader.CancelPressed -= OnCancelPressed;
            }
        }

        private void OnBoardUsed(NoticeBoardUsed evt)
        {
            if (evt.BoardId == boardId)
            {
                Open();
            }
        }

        /// <summary>
        /// 打开键和关闭键相同（E）时，防止同一次按键刚打开就被关闭。
        /// 预防性措施：2026-11-01 实测未复现（见 R1-W3 设计文档 C2）；日志出现过一次就说明隐患是真的，从未出现可考虑删除。
        /// </summary>
        private void OnCancelPressed()
        {
            if (Time.frameCount == openedFrame)
            {
                Debug.Log("[NoticeBoardPanel] 忽略了开启同一帧的关闭键", this);
                return;
            }
            Close();
        }

        private void Open()
        {
            if (isOpen)
            {
                return;
            }
            isOpen = true;
            openedFrame = Time.frameCount;
            EventBus.Publish(new PanelOpened(PanelId));
            Debug.Log($"[SessionStats] 本局面板累计打开：{stats.PanelOpenCount} 次", this);
        }

        private void Close()
        {
            if (!isOpen)
            {
                return;
            }
            isOpen = false;
            EventBus.Publish(new PanelClosed(PanelId));
        }

        private void OnGUI()
        {
            if (!isOpen)
            {
                return;
            }

            Rect area = new Rect(Screen.width * 0.5f - 300f, Screen.height * 0.5f - 180f, 600f, 360f);
            GUI.Box(area, GUIContent.none);
            GUI.Label(new Rect(area.x + 24f, area.y + 20f, area.width - 48f, 40f), "出航告示板");
            GUI.Label(new Rect(area.x + 24f, area.y + 80f, area.width - 48f, 200f), "（占位内容）\n今天没有出航委托。");
            GUI.Label(new Rect(area.x + 24f, area.yMax - 50f, area.width - 48f, 30f), "按 ESC 或 E 关闭");
        }
    }
}

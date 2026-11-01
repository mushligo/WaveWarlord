using UnityEngine;

namespace WaveWarlord.Interaction
{
    /// <summary>
    /// 占位交互物：提示文字和被交互时打印的日志都在 Inspector 里填，用来先把“检测→提示→按键触发”的链路跑通。
    /// 仓库用它到最后；告示板在 R1-W3 的 B 部分换成会打开面板的专用组件。
    /// 不认识玩家：只实现 IInteractable，actor 只用来写进日志。
    /// </summary>
    public class PlaceholderInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField, Tooltip("靠近时显示的提示文字")]
        private string promptText = "交互";

        [SerializeField, Tooltip("被交互时打印的日志内容")]
        private string logMessage = "交互触发";

        public string PromptText => promptText;

        public void Interact(GameObject actor)
        {
            Debug.Log($"[{name}] {logMessage}（交互者：{actor.name}）", this);
        }
    }
}

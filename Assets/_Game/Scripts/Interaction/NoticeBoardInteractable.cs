using UnityEngine;
using WaveWarlord.Events;

namespace WaveWarlord.Interaction
{
    /// <summary>
    /// 出航告示板（玩法层）：被交互时只在总线上宣布“某块告示板被使用了”，不知道有没有面板、面板长什么样、还有谁在听。
    /// 选总线而不是 C# event（R1-W3 B2，用户决定）：以后会有面板之外的听众（任务系统、音效等），且不知道会有谁，
    /// 不想让它们逐个认识每块告示板。多块告示板用 boardId 区分。
    /// </summary>
    public class NoticeBoardInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField, Tooltip("靠近时显示的提示文字")]
        private string promptText = "查看出航告示板";

        [SerializeField, Tooltip("告示板编号；对应的面板填同一个编号")]
        private string boardId = "Departure";

        public string PromptText => promptText;

        public void Interact(GameObject actor) => EventBus.Publish(new NoticeBoardUsed(boardId));
    }
}

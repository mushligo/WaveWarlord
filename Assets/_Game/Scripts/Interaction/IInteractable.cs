using UnityEngine;

namespace WaveWarlord.Interaction
{
    /// <summary>
    /// 可交互物的契约：物体只回答“提示什么文字”和“被交互时做什么”，
    /// 不认识玩家，也不负责检测与提示（检测由 InteractionDetector 负责，提示由 UI 订阅焦点变化显示）。
    /// 仓库、告示板、以后的 NPC 都实现这个接口；行动者可以是玩家，也可以是 AI 船员。
    ///
    /// 结构：
    ///   PromptText  只读属性，提示 UI 用它显示文字（如“按 E 查看告示板”）
    ///   Interact    被选中的物体在行动者按键时执行自己的业务；actor 是发起交互的对象
    /// </summary>
    public interface IInteractable
    {


        public string PromptText { get; }

        public void Interact(GameObject actor);


    }
}

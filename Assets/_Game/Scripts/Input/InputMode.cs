namespace WaveWarlord.Input
{
    /// <summary>
    /// 输入模式：同一时刻只有一个模式的动作表启用。
    /// 当前两态：港口行走（Player 动作表）与界面（UI 动作表）；以后会加战斗、对话（见模式卡05状态机）。
    /// </summary>
    public enum InputMode
    {
        Gameplay,
        UI
    }
}

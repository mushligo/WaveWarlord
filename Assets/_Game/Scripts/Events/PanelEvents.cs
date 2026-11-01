namespace WaveWarlord.Events
{
    // UI 面板相关的事件（离散事实，过去式命名）。发布者：面板自己；听众：输入模式切换、交互提示、以后的音效等。
    // 听众多、互相不认识，所以走全局总线（总图规则4）。

    /// <summary>某个面板已经打开。</summary>
    public readonly struct PanelOpened
    {
        public readonly string PanelId;

        public PanelOpened(string panelId) => PanelId = panelId;
    }

    /// <summary>某个面板已经关闭。</summary>
    public readonly struct PanelClosed
    {
        public readonly string PanelId;

        public PanelClosed(string panelId) => PanelId = panelId;
    }
}

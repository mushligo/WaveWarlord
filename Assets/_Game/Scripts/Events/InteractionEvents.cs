namespace WaveWarlord.Events
{
    // 交互相关的事件（离散事实，过去式命名）。发布者：可交互物；听众：对应的面板、以后的任务系统、音效等。
    // 事件是纯数据，不带 Unity 对象，用字符串 ID 区分是哪一个物体。

    /// <summary>出航告示板被使用了。</summary>
    public readonly struct NoticeBoardUsed
    {
        public readonly string BoardId;

        public NoticeBoardUsed(string boardId) => BoardId = boardId;
    }
}

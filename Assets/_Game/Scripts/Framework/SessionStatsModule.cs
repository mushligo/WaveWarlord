using System;
using WaveWarlord.Events;

namespace WaveWarlord.Framework
{
    /// <summary>
    /// 本局统计模块（纯 C#，不引用 UnityEngine）。
    /// 依赖 EventBusModule：统计本次游玩期间面板打开的次数。
    /// </summary>
    public sealed class SessionStatsModule : IModule
    {

        public int PanelOpenCount { get; private set; }

        public void Initialize()
        {
            PanelOpenCount = 0;
            EventBus.Subscribe<PanelOpened>(OnPanelOpened);
        }

        public void Shutdown()
        {
            EventBus.Unsubscribe<PanelOpened>(OnPanelOpened);
            PanelOpenCount = 0;
        }

        private void OnPanelOpened(PanelOpened opened)
        {
            PanelOpenCount++;
        }
    }
}

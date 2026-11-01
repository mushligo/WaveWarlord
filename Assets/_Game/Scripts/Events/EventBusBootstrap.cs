using UnityEngine;

namespace WaveWarlord.Events
{
    /// <summary>
    /// EventBus 的 Unity 侧启动钩子（EventBus 本身是纯 C#，不能带 Unity 特性）：
    /// 每次进入 Play 前清空订阅（防止关闭 Domain Reload 时上一次运行的订阅残留），并在开发期接上日志。
    /// </summary>
    public static class EventBusBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Initialize()
        {
            EventBus.Clear();
            EventBus.LogSink = Debug.Log;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            EventBus.LogEnabled = true;
#endif
        }
    }
}

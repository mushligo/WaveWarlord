using System;
using WaveWarlord.Framework;

namespace WaveWarlord.Events
{
    /// <summary>
    /// 把 EventBus 纳入框架的初始化与关闭流程。纯 C#：日志开关与输出口由创建者（GameBootstrap）传入。
    /// </summary>
    public sealed class EventBusModule : IModule
    {
        private readonly bool logEnabled;
        private readonly Action<string> logSink;

        public EventBusModule(bool logEnabled, Action<string> logSink)
        {
            this.logEnabled = logEnabled;
            this.logSink = logSink;
        }

        public void Initialize()
        {
            EventBus.Reset(); // 以干净的状态开始，丢掉任何残留订阅
            EventBus.LogSink = logSink;
            EventBus.LogEnabled = logEnabled;
        }

        public void Shutdown()
        {
            EventBus.Reset();
        }
    }
}
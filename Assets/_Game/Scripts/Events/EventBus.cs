using System;
using System.Collections.Generic;

namespace WaveWarlord.Events
{
    /// <summary>
    /// 全局事件总线（总图规则4、5：跨系统、听众多或不知道会有谁的离散事件走这里；这是“默认不用单例”的唯一例外）。
    /// 纯 C#，不引用 UnityEngine：规则层也能发事件，也能做 EditMode 测试。
    ///
    /// 规范（总图规则4，降低“调用关系看不见”的代价）：
    ///   1. 事件是集中定义的 readonly struct（见 PanelEvents.cs），在 IDE 里对事件类型“查找所有引用”即可列出所有发布者和订阅者。
    ///   2. 只发离散的事实，过去式命名（PanelOpened），不发命令（OpenPanel）。
    ///   3. 开发期可开日志：LogEnabled / LogSink（由 EventBusBootstrap 接到 Debug.Log），每次 Publish 打印类型与订阅数。
    ///
    /// 使用：OnEnable 里 Subscribe，OnDisable 里 Unsubscribe（成对）；Publish 是同步的，返回时所有订阅者已执行完。
    /// 注意：某个订阅者抛异常会中断后面的订阅者；订阅者之间不要依赖执行顺序。
    /// </summary>
    public static class EventBus
    {
        /// <summary>是否打印每次 Publish；开发期默认由 EventBusBootstrap 打开。</summary>
        public static bool LogEnabled;

        /// <summary>日志输出口；Unity 侧接到 Debug.Log，纯 C# 测试里可不设。</summary>
        public static Action<string> LogSink;

        private static readonly List<Action> clearers = new List<Action>();

        public static void Subscribe<T>(Action<T> handler) where T : struct => Channel<T>.Handlers += handler;

        public static void Unsubscribe<T>(Action<T> handler) where T : struct => Channel<T>.Handlers -= handler;

        public static void Publish<T>(T evt) where T : struct
        {
            LogPublish<T>();
            Channel<T>.Handlers?.Invoke(evt);
        }

        /// <summary>清空所有订阅。关闭 Domain Reload 时静态字段不会重置，进入 Play 前必须调用。</summary>
        public static void Clear()
        {
            foreach (Action clear in clearers)
            {
                clear();
            }
        }

        private static void LogPublish<T>() where T : struct
        {
            if (!LogEnabled || LogSink == null)
            {
                return;
            }
            int count = Channel<T>.Handlers?.GetInvocationList().Length ?? 0;
            LogSink($"[EventBus] {typeof(T).Name} → {count} 个订阅者");
        }

        /// <summary>每种事件类型一个通道（泛型静态类：按类型分发，无需字典查找）。</summary>
        private static class Channel<T> where T : struct
        {
            public static Action<T> Handlers;

            static Channel() => clearers.Add(() => Handlers = null);
        }
    }
}

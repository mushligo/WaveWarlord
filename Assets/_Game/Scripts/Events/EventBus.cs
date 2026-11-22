using System;
using System.Collections.Generic;

namespace WaveWarlord.Events
{
    /// <summary>
    /// 全局事件总线（总图规则4、5：跨系统、听众多或不确定的离散事件走这里；“默认不用单例”的唯一例外之一）。
    /// 纯 C#，不引用 UnityEngine，规则层也能发布事件并做 EditMode 测试。
    ///
    /// 约定：
    ///   1. 事件是集中定义的 readonly struct，对事件类型“查找所有引用”即可列出发布者与订阅者。
    ///   2. 只发离散的事实，过去式命名（PanelOpened），不发命令（OpenPanel）。
    ///   3. OnEnable 订阅、OnDisable 退订，成对出现。
    ///
    /// 行为：
    ///   - Publish 同步执行，返回时所有订阅者已执行完，且不产生 GC。
    ///   - 发布时使用订阅名单的快照：订阅者在回调里订阅或退订，不影响本次发布。
    ///   - 某个订阅者抛异常会中断后面的订阅者（当前阶段不做异常隔离）。
    ///   - 订阅者之间不要依赖执行顺序。
    /// </summary>
    public static class EventBus
    {
        /// <summary>是否记录每次 Publish；开发期由 EventBusModule 打开。</summary>
        public static bool LogEnabled { get; set; }

        /// <summary>普通日志输出口；Unity 侧接到 Debug.Log。</summary>
        public static Action<string> LogSink { get; set; }

        // 每个通道把自己的清空方法登记到这里，Reset 时统一执行。
        private static readonly List<Action> resetters = new List<Action>();

        public static void Subscribe<T>(Action<T> handler) where T : struct
        {
            if (handler == null)
                throw new ArgumentNullException(nameof(handler));

            Channel<T>.Add(handler);
        }

        public static void Unsubscribe<T>(Action<T> handler) where T : struct
        {
            if (handler == null)
                return;

            Channel<T>.Remove(handler);
        }

        public static void Publish<T>(in T evt) where T : struct
        {
            Action<T>[] snapshot = Channel<T>.Handlers;

            if (LogEnabled)
                LogSink?.Invoke($"[EventBus] {typeof(T).Name} → {snapshot.Length} 个订阅者");

            for (int i = 0; i < snapshot.Length; i++)
                snapshot[i](evt);
        }

        /// <summary>
        /// 清空所有订阅，并恢复日志的默认值。
        /// 关闭 Domain Reload 时静态字段不会自动重置，所以进入 Play 前和模块关闭时都要调用。
        /// </summary>
        public static void Reset()
        {
            for (int i = 0; i < resetters.Count; i++)
                resetters[i]();

            LogEnabled = false;
            LogSink = null;
        }

        /// <summary>每种事件类型一个通道；订阅名单采用写时复制，发布时无需加锁或拷贝。</summary>
        private static class Channel<T> where T : struct
        {
            private static readonly Action<T>[] Empty = new Action<T>[0];

            public static Action<T>[] Handlers = Empty;

            static Channel()
            {
                resetters.Add(() => Handlers = Empty);
            }

            public static void Add(Action<T> handler)
            {
                var next = new Action<T>[Handlers.Length + 1];
                Array.Copy(Handlers, next, Handlers.Length);
                next[next.Length - 1] = handler;
                Handlers = next;
            }

            public static void Remove(Action<T> handler)
            {
                int index = Array.LastIndexOf(Handlers, handler);
                if (index < 0)
                    return;

                if (Handlers.Length == 1)
                {
                    Handlers = Empty;
                    return;
                }

                var next = new Action<T>[Handlers.Length - 1];
                Array.Copy(Handlers, 0, next, 0, index);
                Array.Copy(Handlers, index + 1, next, index, Handlers.Length - index - 1);
                Handlers = next;
            }
        }
    }
}

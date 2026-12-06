using System;
using System.Collections.Generic;

namespace WaveWarlord.Framework
{
    /// <summary>
    /// 纯 C# 服务定位与模块生命周期管理器：负责模块登记、依赖断言、顺序初始化、失败回滚与倒序关闭。
    /// 不依赖 UnityEngine，支持在单元测试中独立实例化；运行时全局入口由 <see cref="GameBootstrap"/> 持有。
    /// 非线程安全，仅限主线程调用。
    /// </summary>
    public sealed class ServiceRegistry
    {
        private enum State
        {
            Registering,
            Initializing,
            Running,
            Stopped
        }

        private readonly Dictionary<Type, IModule> modulesByType = new Dictionary<Type, IModule>();
        private readonly List<IModule> orderedModules = new List<IModule>();
        private State state = State.Registering;
        private int initializedCount;

        /// <summary>
        /// 登记模块。注册顺序即初始化顺序，被依赖的模块必须先登记。
        /// </summary>
        /// <typeparam name="TService">对外暴露的查询类型（具体类或接口）。</typeparam>
        /// <param name="module">受生命周期管理的模块实例。</param>
        /// <param name="requires">前置依赖的模块类型列表，任一未登记则立即抛异常。</param>
        public void Register<TService>(TService module, params Type[] requires)
            where TService : class, IModule
        {
            if (state != State.Registering)
                throw new InvalidOperationException($"只能在 Registering 状态登记模块，当前状态：{state}。");

            if (module == null)
                throw new ArgumentNullException(nameof(module));

            if (requires == null)
                throw new ArgumentNullException(nameof(requires));

            Type serviceType = typeof(TService);
            if (modulesByType.ContainsKey(serviceType))
                throw new InvalidOperationException($"{serviceType.Name} 已经登记过，不能重复登记。");

            for (int i = 0; i < orderedModules.Count; i++)
            {
                if (ReferenceEquals(orderedModules[i], module))
                    throw new InvalidOperationException($"{serviceType.Name} 使用的模块实例已经登记过。");
            }

            foreach (Type dependency in requires)
            {
                if (dependency == null)
                    throw new ArgumentException("依赖类型不能为空。", nameof(requires));

                if (!modulesByType.ContainsKey(dependency))
                    throw new InvalidOperationException(
                        $"{serviceType.Name} 依赖 {dependency.Name}，请先登记 {dependency.Name}。");
            }

            modulesByType.Add(serviceType, module);
            orderedModules.Add(module);
        }

        /// <summary>获取必需模块；未处于 Running 状态或未登记时立即抛异常。可选依赖请使用 <see cref="TryGet{TService}"/>。</summary>
        public TService Get<TService>() where TService : class, IModule
        {
            if (TryGet(out TService module)) return module;

            if (state != State.Running)
                throw new InvalidOperationException(
                    $"注册中心当前状态为 {state}，只有 Running 状态才允许取用模块（请求类型：{typeof(TService).Name}）。");

            throw new InvalidOperationException(
                $"注册中心处于 Running 状态，但 {typeof(TService).Name} 没有登记。");
        }

        /// <summary>尝试获取已就绪模块；仅在 Running 状态且目标类型已登记时返回 true。</summary>
        public bool TryGet<TService>(out TService module) where TService : class, IModule
        {
            if (state == State.Running && modulesByType.TryGetValue(typeof(TService), out IModule registered))
            {
                module = (TService)registered;
                return true;
            }

            module = null;
            return false;
        }

        /// <summary>
        /// 按注册顺序初始化全部模块。若中途异常，已成功初始化的模块将倒序回滚关闭，随后抛出包含原异常的启动错误。
        /// </summary>
        public void InitializeAll()
        {
            if (state != State.Registering)
                throw new InvalidOperationException($"只能在 Registering 状态初始化，当前状态：{state}。");

            state = State.Initializing;
            foreach (IModule module in orderedModules)
            {
                try
                {
                    module.Initialize();
                    initializedCount++;
                }
                catch (Exception error)
                {
                    var startupError = new InvalidOperationException(
                        $"初始化 {module.GetType().Name} 失败。", error);

                    List<Exception> errors = StopAll();
                    if (errors.Count == 0)
                        throw startupError;

                    errors.Insert(0, startupError);
                    throw new AggregateException("模块初始化失败，回滚时也出现了错误。", errors);
                }
            }

            state = State.Running;
        }

        /// <summary>倒序关闭所有已初始化模块。重复调用安全；单个模块关闭异常不会阻断其余模块关闭。</summary>
        public void ShutdownAll()
        {
            if (state != State.Running)
                return;

            List<Exception> errors = StopAll();
            if (errors.Count > 0)
                throw new AggregateException("关闭模块时出现错误。", errors);
        }

        private List<Exception> StopAll()
        {
            // 先切换状态封闭入口，防止模块 Shutdown 内部重入触发二次关闭。
            state = State.Stopped;
            var errors = new List<Exception>();

            for (int i = initializedCount - 1; i >= 0; i--)
            {
                IModule module = orderedModules[i];
                try
                {
                    module.Shutdown();
                }
                catch (Exception error)
                {
                    errors.Add(new InvalidOperationException($"关闭 {module.GetType().Name} 失败。", error));
                }
            }

            initializedCount = 0;
            orderedModules.Clear();
            modulesByType.Clear();
            return errors;
        }
    }
}

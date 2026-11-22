using System;
using System.Collections.Generic;

namespace WaveWarlord.Framework
{
    /// <summary>
    /// 服务定位器：登记模块、按类型取用，并统一安排初始化与关闭。
    /// 普通类，不引用 UnityEngine，可直接 new 出来做测试；全局入口由 <see cref="GameBootstrap"/> 持有。
    /// 非线程安全，只在主线程使用。
    ///
    /// 设计依据：Documentation/设计/R1-W4_框架层起步.md 第1～6题（B1～B4）。
    /// 当前阶段不含每帧更新（ITickable）和日志，后面需要时再加。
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
        private readonly List<IModule> orderedModules = new List<IModule>(); // 注册顺序 = 初始化顺序
        private State state = State.Registering;
        private int initializedCount; // 已经成功初始化的模块个数（关闭时只关这些）

        /// <summary>
        /// 登记模块。注册顺序就是初始化顺序，所以被依赖的模块必须先登记。
        /// </summary>
        /// <typeparam name="TService">取用时使用的类型（具体类或接口）。</typeparam>
        /// <param name="module">要交给注册中心管理的模块实例。</param>
        /// <param name="requires">本模块依赖的类型；任何一个还没登记就立即报错。</param>
        public void Register<TService>(TService module, params Type[] requires)
            where TService : class, IModule
        {
            //  1. 只有 Registering 状态才允许登记（讲解稿第3题的“启动时就报错”思路）。
            //  2. 拒绝：module 为 null；同一类型登记两次；同一个实例登记两次。
            //  3. 依赖断言：requires 里的每一个类型都必须已经登记，否则抛异常，
            //     信息要写明“谁依赖谁、谁没登记”。
            //  4. 通过后：放进 modulesByType 和 orderedModules（先查后写）。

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

            // 所有检查都通过后，同一个实例才进入两份集合。
            modulesByType.Add(serviceType, module);
            orderedModules.Add(module);
        }

        /// <summary>取必需的模块；没登记就立即抛异常。可有可无的依赖用 <see cref="TryGet{TService}"/>。</summary>
        public TService Get<TService>() where TService : class, IModule
        {
            if (TryGet(out TService module))
                return module;

            throw new InvalidOperationException($"{typeof(TService).Name} 没有登记（或注册中心已关闭）。");
        }

        public bool TryGet<TService>(out TService module) where TService : class, IModule
        {
            // 按 typeof(TService) 在 modulesByType 里查；
            // 找到返回 true 并给 module 赋值，找不到 module 置 null 并返回 false。

            if (modulesByType.TryGetValue(typeof(TService), out IModule registered))
            {
                module = (TService)registered;
                return true;
            }

            module = null;
            return false;
        }

        /// <summary>
        /// 按注册顺序初始化。任一模块失败：倒序关闭已成功的模块，再抛出带模块名的异常。
        /// </summary>
        public void InitializeAll()
        {
            //  1. 只有 Registering 状态能调用，否则抛异常；开始时切到 Initializing。
            //  2. 按 orderedModules 顺序逐个 Initialize，每成功一个 initializedCount 加一。
            //  3. 某个模块抛异常：先把已成功的倒序关闭（调用 StopAll，它会返回关闭过程中的错误），
            //     再抛出一个带“失败模块名”的异常，原异常作为 InnerException；
            //     如果回滚时也有错误，用 AggregateException 把它们一起带上，不能盖掉最初的错误（讲解稿第6题）。
            //  4. 全部成功后切到 Running。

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

        /// <summary>倒序关闭所有已初始化的模块。多次调用是安全的；某个模块关闭失败不影响其余。</summary>
        public void ShutdownAll()
        {
            // 非 Running 状态直接返回（保证重复调用安全）；
            // 否则调用 StopAll，如果它返回了错误，用 AggregateException 抛出。

            if (state != State.Running)
                return;

            List<Exception> errors = StopAll();
            if (errors.Count > 0)
                throw new AggregateException("关闭模块时出现错误。", errors);
        }

        /// <summary>关闭已初始化的模块并清空内部状态，返回关闭过程中收集到的异常。</summary>
        private List<Exception> StopAll()
        {
            //  1. 从 initializedCount-1 倒着到 0，逐个 Shutdown；
            //     每个模块单独 try/catch，出错只收集进 errors，不影响其余
            //  2. 结束后：initializedCount 归零，清空 orderedModules、modulesByType，状态切到 Stopped。
            //  3. 返回 errors。

            // 先关掉生命周期入口，避免模块关闭时又触发一轮 ShutdownAll。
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

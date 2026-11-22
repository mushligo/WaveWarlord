using System;
using UnityEngine;
using WaveWarlord.Events;

namespace WaveWarlord.Framework
{
    /// <summary>
    /// 框架层在 Unity 中的唯一入口：创建注册中心、登记模块、退出时关闭。
    /// 放在场景里的一个空物体上；执行顺序最早，保证其他脚本在 Awake / OnEnable 时模块已就绪。
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        /// <summary>全局唯一入口（总图规则5的第二个例外）。使用者在 Awake 里 Get 一次并缓存。</summary>
        public static ServiceRegistry Services { get; private set; }

        private ServiceRegistry registry; // 本组件创建并负责关闭的那一个

        // 关闭 Domain Reload 时静态字段不会自动重置：进入 Play、场景加载之前，
        // 把全局入口和 EventBus 的订阅名单都清掉，免得上一轮的残留被带进来。
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            Services = null;
            EventBus.Reset();
        }

        private void Awake()
        {
            //  1. 防重复：如果 Services 已经不是 null，说明场景里有第二个 GameBootstrap，
            //     用 Debug.LogError 提示、停用自己并返回。
            //  2. 创建并启动：new ServiceRegistry() → RegisterModules → InitializeAll，放在 try/catch 里；
            //     失败时 Debug.LogException，停用自己并返回（不要把半成品暴露给别人）。
            //  3. 成功后：把注册中心存进 registry 字段，并赋给 Services。
            //  注意：先别急着给 Services 赋值，想想“成功之后”才赋值的原因。
            if(Services != null)
            {
                Debug.LogError("GameBootstrap: Services 已经被赋值，说明场景里有第二个 GameBootstrap，停用自己。", this);
                enabled = false;
                return;
            }
            ServiceRegistry created = null;

            try
            {
                created = new ServiceRegistry();
                RegisterModules(created);
                created.InitializeAll();
            }
            catch (Exception ex)
            {
                Debug.LogException(ex, this);
                enabled = false;
                return;
            }


            registry = created;
            Services = created;


        }

        private void OnDestroy()
        {
            //  - registry 为空直接返回；
            //  - 调用 ShutdownAll，用 try/catch 兜住，异常用 Debug.LogException 报告；
            //  - 无论成功与否（finally），如果 Services 指向的正是自己的 registry 就置空，
            //    并把 registry 字段置空。
            if (registry == null)
            {
                return;
            }

            try
            {
                registry.ShutdownAll();
            }
            catch (Exception ex)
            {
                Debug.LogException(ex, this);
            }
            finally
            {
                if (ReferenceEquals(Services, registry))
                {
                    Services = null;
                }
                registry = null;
            }
        }

        // 登记顺序就是初始化顺序；依赖其他模块的，用 requires 声明。
        private static void RegisterModules(ServiceRegistry services)
        {
            // 登记 EventBusModule。
            // 它的构造函数是 (bool logEnabled, Action<string> logSink)。
            // 开关要求（任务卡打包验证项）：开发构建和编辑器里开日志（输出口用 Debug.Log），正式构建里关；
            // 用 #if UNITY_EDITOR || DEVELOPMENT_BUILD 决定。
            // 以后每加一个模块，都在这里按“被依赖的在前”的顺序登记。
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var eventModule = new EventBusModule(true, Debug.Log);

#else
    var eventModule = new EventBusModule(false, null);
#endif

            services.Register(eventModule);
            services.Register(new SessionStatsModule(), typeof(EventBusModule));
        }
    }
}

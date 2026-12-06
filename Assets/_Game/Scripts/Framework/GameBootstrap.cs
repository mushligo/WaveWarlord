using System;
using UnityEngine;
using WaveWarlord.Events;

namespace WaveWarlord.Framework
{
    /// <summary>
    /// 框架层在 Unity 场景中的启动宿主：最早执行，负责创建注册中心、完成模块初始化并在销毁时统一关闭。
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        /// <summary>运行期服务注册中心唯一入口；全部模块初始化成功后才对外暴露。</summary>
        public static ServiceRegistry Services { get; private set; }

        private ServiceRegistry registry;

        // 兼容关闭 Domain Reload：在进入 Play 加载场景前清理静态状态，防止跨轮次订阅残留。
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            Services = null;
            EventBus.Reset();
        }

        private void Awake()
        {
            if (Services != null)
            {
                Debug.LogError("GameBootstrap: Services 已存在实例，当前重复的 GameBootstrap 将停用。", this);
                enabled = false;
                return;
            }

            ServiceRegistry created;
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
            if (registry == null)
                return;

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

        private static void RegisterModules(ServiceRegistry services)
        {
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

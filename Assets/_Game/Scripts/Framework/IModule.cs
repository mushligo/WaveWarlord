namespace WaveWarlord.Framework
{
    /// <summary>
    /// 框架模块的统一约定：由 <see cref="ServiceRegistry"/> 按注册顺序初始化、按相反顺序关闭。
    /// 模块是纯 C# 类，不依赖 UnityEngine，便于脱离编辑器做测试。
    /// </summary>
    public interface IModule
    {
        /// <summary>
        /// 启动模块。若中途抛出异常，模块自己撤销已经取得的资源；
        /// 注册中心只会关闭“已经成功初始化”的模块，不会对失败的模块调用 <see cref="Shutdown"/>。
        /// </summary>
        void Initialize();

        /// <summary>关闭模块并释放资源。应当可以安全执行，不依赖其他模块仍在运行以外的条件。</summary>
        void Shutdown();
    }
}

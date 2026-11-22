using System;
using UnityEngine;

namespace WaveWarlord.Interaction
{
    /// <summary>
    /// 交互检测器（挂在行动者身上）：每帧找出附近最近的可交互物作为“焦点”，焦点变化时通知外界；
    /// 大脑（决策层）在收到按键后调用 TryInteract，由它对当前焦点执行 Interact。
    /// 不认识输入层、不认识 UI、不处理交互的具体业务，所以玩家和 AI 船员都能复用。
    ///
    /// 结构：
    ///   对外：event FocusChanged（焦点变了才触发，无焦点时参数为 null）；TryInteract()
    ///   每帧（Update，组合方法）：FindNearest → UpdateFocus
    ///   停用（OnDisable）：清空焦点并通知
    ///   数据：检测半径、LayerMask（序列化）；预分配的碰撞体缓冲数组；当前焦点
    ///
    /// 设计依据：Documentation/设计/R1-W3_交互与输入模式.md（A2、A3、A4、A6）。
    /// </summary>
    public class InteractionDetector : MonoBehaviour
    {
        /// <summary>同时参与比较的候选上限；超出的会被忽略（港口里同时靠近的可交互物很少）。</summary>
        private const int MaxCandidates = 8;

        [SerializeField, Min(0f), Tooltip("检测半径（米），以行动者位置为球心")]
        private float detectRadius = 3f;

        [SerializeField, Tooltip("只检测这些层；应只勾选 Interactable，避免查出地面和墙")]
        private LayerMask interactableMask;

        [SerializeField, Min(0f), Tooltip("两次交互之间的最短间隔（秒）；冷却期内按交互键无效")]
        private float interactCooldown = 0.5f;

        private readonly Collider[] buffer = new Collider[MaxCandidates];  // 预分配，避免每帧产生垃圾
        private IInteractable focus;                                       // 当前焦点，无则为 null
        private float nextInteractTime;                                    // 下一次允许交互的时刻（Time.time），0 表示随时可以

        /// <summary>焦点变化时触发（含“变为无焦点”，此时参数为 null）；焦点没变不触发。</summary>
        public event Action<IInteractable> FocusChanged;

        /// <summary>对当前焦点执行交互；没有焦点则什么也不做。由决策层在收到交互键后调用。</summary>
        public void TryInteract()
        {
            // TODO(你写·独立变化1 冷却): 冷却期内（Time.time 还没到 nextInteractTime）直接返回；
            //   交互成功后把 nextInteractTime 设为 Time.time + interactCooldown。
            //   想一想：没有焦点时按 E，要不要也开始冷却？
            if (focus != null)
            {
                if(Time.time >= nextInteractTime)
                {
                    nextInteractTime = Time.time + interactCooldown;
                    focus.Interact(gameObject);
                }
                
            }
        }

        private void Update()
        {
            IInteractable nearest = FindNearest();  // 1. 找出范围内最近的可交互物
            UpdateFocus(nearest);                   // 2. 与上一帧比较，变了才通知
        }

        

        /// <summary>
        /// 停用时清空焦点并通知：否则提示会停在最后一个焦点上，停用期间 TryInteract 也还能对它交互；
        /// 重新启用后下一帧 Update 会重新找焦点并照常通知。
        /// </summary>
        private void OnDisable() => UpdateFocus(null);

        /// <summary>找出半径内最近的可交互物；没有则返回 null。</summary>
        private IInteractable FindNearest()
        {
            int count = Physics.OverlapSphereNonAlloc(transform.position, detectRadius, buffer, interactableMask);
            IInteractable nearest = null;
            if (count > 0)
            {
                float minDistanceValue = float.MaxValue;
                for (int i = 0; i < count; i++)
                {
                    Collider collider = buffer[i];
                    IInteractable interactable = collider.GetComponentInParent<IInteractable>();
                    if (interactable != null && interactable != this.GetComponentInParent<IInteractable>())
                    {
                        Vector3 dist = collider.ClosestPoint(transform.position) - transform.position;
                        if (dist.sqrMagnitude < minDistanceValue)
                        {
                            nearest = interactable;
                            minDistanceValue = dist.sqrMagnitude;
                        }
                    }
                }
            }

            return nearest;
        }

        /// <summary>与当前焦点比较；变了才更新并触发 FocusChanged（含变为 null）。</summary>
        private void UpdateFocus(IInteractable nearest)
        {
            if (nearest != focus)
            {
                focus = nearest;
                FocusChanged?.Invoke(focus);
            }
        }
    }
}

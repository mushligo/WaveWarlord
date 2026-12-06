using System;
using UnityEngine;

namespace WaveWarlord.Interaction
{
    /// <summary>
    /// 交互检测器：每帧利用预分配缓冲检测范围内最近的可交互对象，焦点变化时发出通知，并带冷却门禁触发交互。
    /// 不直接依赖输入层与 UI，供玩家与 AI 复用。
    /// </summary>
    public class InteractionDetector : MonoBehaviour
    {
        private const int MaxCandidates = 8;

        [SerializeField, Min(0f), Tooltip("检测半径（米），以行动者位置为球心")]
        private float detectRadius = 3f;

        [SerializeField, Tooltip("只检测这些层；应只勾选 Interactable，避免查出地面和墙")]
        private LayerMask interactableMask;

        [SerializeField, Min(0f), Tooltip("两次交互之间的最短间隔（秒）；冷却期内按交互键无效")]
        private float interactCooldown = 0.5f;

        private readonly Collider[] buffer = new Collider[MaxCandidates];
        private IInteractable focus;
        private float nextInteractTime;

        /// <summary>焦点变化时触发（变为无焦点时参数为 null）；焦点未变不触发。</summary>
        public event Action<IInteractable> FocusChanged;

        /// <summary>成功触发交互时发出（供表现层订阅播放交互动画，玩法层不反向依赖表现层）。</summary>
        public event Action<IInteractable> Interacted;

        public void TryInteract()
        {
            TryInteract(out _);
        }

        public bool TryInteract(out Vector3 targetPosition)
        {
            targetPosition = transform.position;
            if (focus == null || Time.time < nextInteractTime)
            {
                return false;
            }

            nextInteractTime = Time.time + interactCooldown;
            if (focus is Component targetComponent)
            {
                targetPosition = targetComponent.transform.position;
            }

            IInteractable target = focus;
            Interacted?.Invoke(target);
            target.Interact(gameObject);
            return true;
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

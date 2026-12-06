using UnityEngine;

namespace WaveWarlord.Presentation
{
    /// <summary>
    /// 挂在持有 Animator 的 Visual 子节点上，将 Unity AnimationEvent 转发至父节点的 CharacterAnimator，
    /// 保持模型换皮与根物体表现层组件解耦。
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class AnimationEventRelay : MonoBehaviour
    {
        private CharacterAnimator target;

        private void Awake()
        {
            target = GetComponentInParent<CharacterAnimator>();
            if (target == null)
            {
                Debug.LogWarning($"[AnimationEventRelay] 未在父层级找到 CharacterAnimator：{name}", this);
            }
        }

        public void OnHitWindowOpen()
        {
            target?.OnHitWindowOpen();
        }

        public void OnHitWindowClose()
        {
            target?.OnHitWindowClose();
        }
    }
}

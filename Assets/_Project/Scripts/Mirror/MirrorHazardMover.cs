using UnityEngine;

namespace Dissociation.Mirror
{
    /// <summary>
    /// 移动销毁物：在起点与终点之间往返，并让星体缓慢自转。
    /// 挂在 Kinematic Rigidbody2D 上，用 MovePosition 推进；静态碰撞体直接改 transform
    /// 不会被 2D 物理正确同步，触发器容易漏掉经过的玩家。
    /// </summary>
    public sealed class MirrorHazardMover : MonoBehaviour
    {
        public Vector2 From;
        public Vector2 To;
        public float Speed = 0.5f;
        public float Phase;
        public float Spin = 38f;
        public Transform Visual;

        private Rigidbody2D _body;

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
        }

        private void FixedUpdate()
        {
            float progress = Mathf.PingPong(Time.time * Speed + Phase, 1f);
            Vector2 target = Vector2.Lerp(From, To, progress);

            if (_body != null)
            {
                _body.MovePosition(target);
            }
            else
            {
                transform.position = target;
            }

            if (Visual != null)
            {
                Visual.localRotation = Quaternion.Euler(0f, 0f, Time.time * Spin + Phase * 90f);
            }
        }
    }
}

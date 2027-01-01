using UnityEngine;

namespace Dissociation.Mirror
{
    /// <summary>
    /// 自动升降平台：使用 Kinematic Rigidbody2D 与 MovePosition 在两点间往返，
    /// 玩家站在上方时可随平台一起升降。
    /// </summary>
    public sealed class MirrorElevator : MonoBehaviour
    {
        public Vector2 From;
        public Vector2 To;
        public float Speed = 0.7f;
        public float Phase;

        private Rigidbody2D _body;

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
        }

        private void FixedUpdate()
        {
            if (_body == null)
            {
                return;
            }

            float progress = Mathf.PingPong(Time.time * Speed + Phase, 1f);
            _body.MovePosition(Vector2.Lerp(From, To, progress));
        }
    }
}

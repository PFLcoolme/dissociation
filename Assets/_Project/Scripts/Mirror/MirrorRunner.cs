using Dissociation.Core;
using UnityEngine;

namespace Dissociation.Mirror
{
    /// <summary>
    /// 镜像关卡角色控制器。水平输入可镜像，跳跃由章节统一派发。
    /// 使用 Unity 6 官方 Rigidbody2D.linearVelocity 与 Physics2D.OverlapCircle，
    /// 并加入跳跃缓冲与土狼时间改善操作手感。
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public sealed class MirrorRunner : MonoBehaviour
    {
        private const int GroundLayer = 8;
        private const float Speed = 5.5f;
        private const float JumpSpeed = 11.6f;
        private const float DoubleJumpSpeed = 10.4f;
        private const float GroundCheckRadius = 0.16f;
        private const float GroundCheckOffset = 0.42f;
        private const float JumpBufferTime = 0.12f;
        private const int MaxJumps = 2;

        private Rigidbody2D _body;
        private bool _mirrored;
        private float _jumpBuffer;
        private int _jumpsUsed;

        public int RunnerId { get; private set; }
        public bool IsGrounded { get; private set; }

        /// <summary>刚体当前世界坐标，供互换机制读取，避免受插值影响。</summary>
        public Vector2 BodyPosition
        {
            get
            {
                if (_body == null)
                {
                    _body = GetComponent<Rigidbody2D>();
                }

                return _body != null ? _body.position : (Vector2)transform.position;
            }
        }

        /// <summary>刚体当前速度，互换时用于保留双方动量。</summary>
        public Vector2 BodyVelocity
        {
            get
            {
                if (_body == null)
                {
                    _body = GetComponent<Rigidbody2D>();
                }

                return _body != null ? _body.linearVelocity : Vector2.zero;
            }
        }

        public void Initialize(int runnerId, bool mirrored)
        {
            RunnerId = runnerId;
            _mirrored = mirrored;
            IsGrounded = true;
        }

        public void Step(float moveInput, bool jump)
        {
            if (_body == null)
            {
                _body = GetComponent<Rigidbody2D>();
            }

            Vector2 velocity = _body.linearVelocity;
            velocity.x = (_mirrored ? -moveInput : moveInput) * Speed;

            bool wasGrounded = IsGrounded;
            IsGrounded = CheckGrounded();
            if (IsGrounded && velocity.y <= 0.01f)
            {
                _jumpsUsed = 0;
            }

            _jumpBuffer = jump ? JumpBufferTime : _jumpBuffer - Time.fixedDeltaTime;

            // 真正的二段跳：第一下用起跳速度，离开地面后第二下用略低的二段速度。
            if (_jumpBuffer > 0f && _jumpsUsed < MaxJumps)
            {
                velocity.y = _jumpsUsed == 0 ? JumpSpeed : DoubleJumpSpeed;
                _jumpsUsed++;
                _jumpBuffer = 0f;
                if (RunnerId == 0)
                {
                    SfxPlayer.PlayJump();
                }
            }

            if (!wasGrounded && IsGrounded && RunnerId == 0)
            {
                SfxPlayer.PlayLand();
            }

            _body.linearVelocity = velocity;
        }

        private bool CheckGrounded()
        {
            Vector2 origin = (Vector2)transform.position + Vector2.down * GroundCheckOffset;
            return Physics2D.OverlapCircle(origin, GroundCheckRadius, 1 << GroundLayer) != null;
        }

        public void ResetTo(Vector2 position)
        {
            if (_body == null)
            {
                _body = GetComponent<Rigidbody2D>();
            }

            transform.position = position;
            _body.linearVelocity = Vector2.zero;
            _jumpBuffer = 0f;
            _jumpsUsed = 0;
        }

        /// <summary>
        /// 位置互换专用传送：直接设置刚体坐标并保留传入速度，
        /// 同时清空跳跃缓冲，避免传送瞬间触发上一帧残留的跳跃。
        /// </summary>
        public void TeleportTo(Vector2 position, Vector2 velocity)
        {
            if (_body == null)
            {
                _body = GetComponent<Rigidbody2D>();
            }

            _body.position = position;
            _body.linearVelocity = velocity;
            _jumpBuffer = 0f;
            _jumpsUsed = 1;
            IsGrounded = false;
        }
    }
}

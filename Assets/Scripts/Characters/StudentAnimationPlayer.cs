using UnityEngine;

namespace University.Characters
{
    public enum StudentMotion { Idle, Walk, Run }
    public enum StudentFacing { Front, Back, Left, Right }

    /// <summary>Visual animation only. The caller owns input, movement, collision and time scale.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator), typeof(SpriteRenderer))]
    public sealed class StudentAnimationPlayer : MonoBehaviour
    {
        [SerializeField] bool topDown;
        [SerializeField] StudentMotion motion;
        [SerializeField] StudentFacing facing = StudentFacing.Front;
        [SerializeField, Min(0f)] float playbackSpeed = 1f;

        Animator _animator;
        SpriteRenderer _renderer;
        bool _paused;
        int _stateHash;

        public StudentMotion Motion => motion;
        public StudentFacing Facing => facing;
        public bool IsTopDown => topDown;
        public bool IsPaused => _paused;

        void Awake() => Cache();
        void OnEnable() => Apply(true);
        void OnValidate()
        {
            playbackSpeed = Mathf.Max(0f, playbackSpeed);
            if (Application.isPlaying) Apply(false);
        }

        void Cache()
        {
            if (!_animator) _animator = GetComponent<Animator>();
            if (!_renderer) _renderer = GetComponent<SpriteRenderer>();
        }

        /// <summary>Repeated calls with unchanged arguments preserve the current animation phase.
        /// The top-down set has no run frames: Run deliberately falls back to Walk.
        /// Facing is ignored by the top-down set; it has only one authored orientation.</summary>
        public void SetMotion(StudentMotion value, StudentFacing direction)
        {
            motion = topDown && value == StudentMotion.Run ? StudentMotion.Walk : value;
            facing = direction;
            Apply(false);
        }

        public void SetPaused(bool paused)
        {
            _paused = paused;
            Cache();
            _animator.speed = paused ? 0f : playbackSpeed;
        }

        public void SetPlaybackSpeed(float speed)
        {
            playbackSpeed = Mathf.Max(0f, speed);
            Cache();
            _animator.speed = _paused ? 0f : playbackSpeed;
        }

        public void Restart() => Apply(true);

        void Apply(bool restart)
        {
            Cache();
            if (!_animator.runtimeAnimatorController) return;
            if (topDown && motion == StudentMotion.Run) motion = StudentMotion.Walk;
            string direction = facing == StudentFacing.Right ? "Left" : facing.ToString();
            string state = topDown ? "TopDown_" + motion : direction + "_" + motion;
            int hash = Animator.StringToHash("Base Layer." + state);
            _renderer.flipX = !topDown && facing == StudentFacing.Right;
            _animator.speed = _paused ? 0f : playbackSpeed;
            if (restart || _stateHash != hash)
            {
                _stateHash = hash;
                _animator.Play(hash, 0, 0f);
            }
        }
    }
}

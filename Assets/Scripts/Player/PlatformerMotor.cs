using UnityEngine;

namespace JumpToven.Player
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlatformerMotor : MonoBehaviour
    {
        [Header("Horizontal Movement")]
        [SerializeField] private float moveSpeed = 7.5f;
        [SerializeField] private float groundAcceleration = 95f;
        [SerializeField] private float groundDeceleration = 110f;
        [SerializeField] private float airAcceleration = 55f;
        [SerializeField] private float airDeceleration = 35f;
        [SerializeField] private float turnBoostMultiplier = 1.6f;

        [Header("Jump & Feel (Party Platformer Tuning)")]
        [SerializeField] private float jumpVelocity = 7.4f;
        [SerializeField] private float coyoteTime = 0.1f;
        [SerializeField] private float jumpBufferTime = 0.12f;
        [SerializeField] private float apexHangThreshold = 1.2f;
        [SerializeField] private float apexGravityMultiplier = 0.65f;
        [SerializeField] private float fallGravityMultiplier = 2.3f;
        [SerializeField] private float lowJumpCutMultiplier = 0.35f;
        [SerializeField] private float maxFallSpeed = -18f;
        [SerializeField] private float jumpTakeoffLockTime = 0.08f;

        [Header("Wall Slide & Wall Jump")]
        [SerializeField] private bool enableWallSlide = true;
        [SerializeField] private bool enableWallJump = true;
        [SerializeField] private float wallSlideMaxFallSpeed = -3.5f;
        [SerializeField] private float wallCoyoteTime = 0.12f;
        [SerializeField] private float wallJumpHorizontalVelocity = 7.2f;
        [SerializeField] private float wallJumpVerticalVelocity = 6.0f;
        [SerializeField] private float wallJumpInputLockTime = 0.10f;
        [SerializeField] private Transform wallCheckOrigin;
        [SerializeField] private Vector2 wallCheckSize = new Vector2(0.12f, 0.55f);
        [SerializeField] private LayerMask wallLayer;

        [Header("Ground Check")]
        [SerializeField] private Transform groundCheckOrigin;
        [SerializeField] private Vector2 groundCheckSize = new Vector2(0.45f, 0.08f);
        [SerializeField] private LayerMask groundLayer;

        [Header("Game Feel / Visual Juice")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private float maxMoveTiltAngle = 10f;
        [SerializeField] private float tiltLerpSpeed = 14f;
        [SerializeField] private Vector2 jumpStretchScale = new Vector2(0.78f, 1.28f);
        [SerializeField] private Vector2 landSquashScale = new Vector2(1.30f, 0.72f);
        [SerializeField] private float scaleRecoverSpeed = 14f;
        [SerializeField] private ParticleSystem jumpDustPrefab;

        private Rigidbody2D rb;
        private float horizontalInput;
        private float coyoteTimer;
        private float wallCoyoteTimer;
        private float jumpBufferTimer;
        private float takeoffLockTimer;
        private float wallInputLockTimer;
        private int lastWallDirection;

        private bool isGrounded;
        private bool wasGrounded;
        private bool isTouchingWall;
        private bool isWallSliding;
        private bool hasJumpedInCurrentCycle;
        private bool jumpReleasedWhileRising;
        private int facingDirection = 1;

        private Vector3 baseVisualScale = Vector3.one;
        private Vector3 currentVisualScale = Vector3.one;

        public bool IsGrounded => isGrounded;
        public bool IsWallSliding => isWallSliding;
        public int FacingDirection => facingDirection;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            if (visualRoot != null)
            {
                baseVisualScale = visualRoot.localScale;
                currentVisualScale = baseVisualScale;
            }
        }

        private void OnDisable()
        {
            ResetTransientInputState();
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
            }
        }

        public void SetMotorEnabled(bool isEnabled)
        {
            enabled = isEnabled;
            if (!isEnabled)
            {
                ResetTransientInputState();
                if (rb != null)
                {
                    rb.linearVelocity = Vector2.zero;
                }
            }
        }

        private void ResetTransientInputState()
        {
            horizontalInput = 0f;
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
            wallCoyoteTimer = 0f;
            takeoffLockTimer = 0f;
            wallInputLockTimer = 0f;
            isWallSliding = false;
            jumpReleasedWhileRising = false;
        }

        private void Update()
        {
            horizontalInput = Input.GetAxisRaw("Horizontal");

            if (wallInputLockTimer <= 0f)
            {
                if (horizontalInput > 0.01f) facingDirection = 1;
                else if (horizontalInput < -0.01f) facingDirection = -1;
            }

            if (Input.GetButtonDown("Jump"))
            {
                jumpBufferTimer = jumpBufferTime;
                jumpReleasedWhileRising = false;
            }
            else if (jumpBufferTimer > 0f)
            {
                jumpBufferTimer -= Time.deltaTime;
            }

            if (Input.GetButtonUp("Jump"))
            {
                jumpReleasedWhileRising = true;
            }

            UpdateVisualJuice();
        }

        private void FixedUpdate()
        {
            if (takeoffLockTimer > 0f)
            {
                takeoffLockTimer -= Time.fixedDeltaTime;
            }

            if (wallInputLockTimer > 0f)
            {
                wallInputLockTimer -= Time.fixedDeltaTime;
            }

            UpdateGroundAndCoyoteTimers();
            UpdateWallState();
            ApplyHorizontalMovement();
            TryConsumeJump();
            ApplyJumpCutAndGravity();
            ClampFallSpeed();
        }

        private void UpdateGroundAndCoyoteTimers()
        {
            wasGrounded = isGrounded;

            if (takeoffLockTimer > 0f)
            {
                isGrounded = false;
                if (coyoteTimer > 0f) coyoteTimer -= Time.fixedDeltaTime;
                return;
            }

            Vector2 checkPos = GetGroundCheckPosition();
            bool rawGrounded = groundLayer.value != 0 &&
                               Physics2D.OverlapBox(checkPos, groundCheckSize, 0f, groundLayer) != null;

            isGrounded = rawGrounded && rb.linearVelocity.y <= 0.05f;

            if (isGrounded && !wasGrounded)
            {
                TriggerSquash(landSquashScale);
                SpawnDust();
            }

            if (isGrounded)
            {
                coyoteTimer = coyoteTime;
                hasJumpedInCurrentCycle = false;
            }
            else if (coyoteTimer > 0f)
            {
                coyoteTimer -= Time.fixedDeltaTime;
            }
        }

        private void UpdateWallState()
        {
            Vector2 checkPos = GetWallCheckPosition();
            LayerMask candidateMask = wallLayer.value != 0 ? wallLayer : groundLayer;

            bool foundValidWall = false;
            if (candidateMask.value != 0)
            {
                Collider2D[] hits = Physics2D.OverlapBoxAll(checkPos, wallCheckSize, 0f, candidateMask);
                for (int i = 0; i < hits.Length; i++)
                {
                    Collider2D hit = hits[i];
                    if (hit == null || hit.isTrigger) continue;
                    if (hit.CompareTag("Hazard")) continue;

                    foundValidWall = true;
                    break;
                }
            }

            isTouchingWall = foundValidWall;

            if (isTouchingWall)
            {
                lastWallDirection = facingDirection;
                wallCoyoteTimer = wallCoyoteTime;
            }
            else if (wallCoyoteTimer > 0f)
            {
                wallCoyoteTimer -= Time.fixedDeltaTime;
            }

            bool pushingIntoWall = Mathf.Abs(horizontalInput) > 0.01f &&
                                   Mathf.Approximately(Mathf.Sign(horizontalInput), facingDirection);

            isWallSliding = enableWallSlide &&
                             !isGrounded &&
                             isTouchingWall &&
                             pushingIntoWall &&
                             rb.linearVelocity.y < 0f;

            if (isWallSliding)
            {
                hasJumpedInCurrentCycle = false;
            }
        }

        private void ApplyHorizontalMovement()
        {
            if (wallInputLockTimer > 0f)
            {
                return;
            }

            if (!isGrounded && isTouchingWall && Mathf.Abs(horizontalInput) > 0.01f &&
                Mathf.Approximately(Mathf.Sign(horizontalInput), facingDirection))
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                return;
            }

            float targetVx = horizontalInput * moveSpeed;
            bool hasInput = Mathf.Abs(horizontalInput) > 0.01f;
            bool isTurning = hasInput && Mathf.Sign(horizontalInput) != Mathf.Sign(rb.linearVelocity.x) && Mathf.Abs(rb.linearVelocity.x) > 0.2f;

            float accel;
            if (isGrounded)
            {
                accel = hasInput ? groundAcceleration : groundDeceleration;
            }
            else
            {
                accel = hasInput ? airAcceleration : airDeceleration;
            }

            if (isTurning)
            {
                accel *= turnBoostMultiplier;
            }

            float nextVx = Mathf.MoveTowards(rb.linearVelocity.x, targetVx, accel * Time.fixedDeltaTime);
            rb.linearVelocity = new Vector2(nextVx, rb.linearVelocity.y);
        }

        private void TryConsumeJump()
        {
            if (jumpBufferTimer <= 0f) return;

            // 1. 지상 / 코요테 점프
            if (!hasJumpedInCurrentCycle && coyoteTimer > 0f)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpVelocity);
                ConsumeJumpState(lockTakeoff: true);
                TriggerSquash(jumpStretchScale);
                SpawnDust();
                return;
            }

            // 2. 벽 점프 (기본 점프보다 약한 값 적용)
            if (enableWallJump && !isGrounded && (isTouchingWall || wallCoyoteTimer > 0f))
            {
                int awayDir = -lastWallDirection;
                facingDirection = awayDir;
                wallInputLockTimer = wallJumpInputLockTime;
                wallCoyoteTimer = 0f;
                isWallSliding = false;

                rb.linearVelocity = new Vector2(awayDir * wallJumpHorizontalVelocity, wallJumpVerticalVelocity);
                ConsumeJumpState(lockTakeoff: true);
                TriggerSquash(jumpStretchScale);
                SpawnDust();
            }
        }

        private void ConsumeJumpState(bool lockTakeoff)
        {
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
            isGrounded = false;
            hasJumpedInCurrentCycle = true;
            jumpReleasedWhileRising = false;
            if (lockTakeoff)
            {
                takeoffLockTimer = jumpTakeoffLockTime;
            }
        }

        private void ApplyJumpCutAndGravity()
        {
            if (jumpReleasedWhileRising && rb.linearVelocity.y > 0f)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * lowJumpCutMultiplier);
                jumpReleasedWhileRising = false;
            }

            if (isWallSliding)
            {
                return;
            }

            float vy = rb.linearVelocity.y;

            if (!isGrounded && Mathf.Abs(vy) < apexHangThreshold)
            {
                rb.linearVelocity += Vector2.up * Physics2D.gravity.y * (apexGravityMultiplier - 1f) * Time.fixedDeltaTime;
            }
            else if (vy < 0f)
            {
                rb.linearVelocity += Vector2.up * Physics2D.gravity.y * (fallGravityMultiplier - 1f) * Time.fixedDeltaTime;
            }
        }

        private void ClampFallSpeed()
        {
            float floorLimit = isWallSliding ? wallSlideMaxFallSpeed : maxFallSpeed;
            if (rb.linearVelocity.y < floorLimit)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, floorLimit);
            }
        }

        private Vector2 GetGroundCheckPosition()
        {
            if (groundCheckOrigin != null) return groundCheckOrigin.position;
            return (Vector2)transform.position + Vector2.down * 0.52f;
        }

        private Vector2 GetWallCheckPosition()
        {
            if (wallCheckOrigin != null)
            {
                float offsetX = Mathf.Abs(wallCheckOrigin.localPosition.x) * facingDirection;
                return new Vector2(transform.position.x + offsetX, transform.position.y + wallCheckOrigin.localPosition.y);
            }

            return (Vector2)transform.position + Vector2.right * (facingDirection * 0.35f);
        }

        private void UpdateVisualJuice()
        {
            if (visualRoot == null) return;

            currentVisualScale = Vector3.Lerp(currentVisualScale, baseVisualScale, Time.deltaTime * scaleRecoverSpeed);
            visualRoot.localScale = new Vector3(
                currentVisualScale.x * facingDirection,
                currentVisualScale.y,
                currentVisualScale.z
            );

            float speedRatio = Mathf.Clamp(rb.linearVelocity.x / Mathf.Max(0.1f, moveSpeed), -1f, 1f);
            float targetZAngle = isWallSliding ? 0f : -speedRatio * maxMoveTiltAngle;
            Quaternion targetRot = Quaternion.Euler(0f, 0f, targetZAngle);
            visualRoot.localRotation = Quaternion.Lerp(visualRoot.localRotation, targetRot, Time.deltaTime * tiltLerpSpeed);
        }

        private void TriggerSquash(Vector2 multiplier)
        {
            if (visualRoot == null) return;
            currentVisualScale = new Vector3(
                baseVisualScale.x * multiplier.x,
                baseVisualScale.y * multiplier.y,
                baseVisualScale.z
            );
        }

        private void SpawnDust()
        {
            if (jumpDustPrefab == null) return;
            Instantiate(jumpDustPrefab, GetGroundCheckPosition(), Quaternion.identity);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = isGrounded ? Color.green : Color.red;
            Gizmos.DrawWireCube(GetGroundCheckPosition(), groundCheckSize);

            Gizmos.color = isWallSliding ? Color.cyan : (isTouchingWall ? Color.yellow : Color.magenta);
            Gizmos.DrawWireCube(GetWallCheckPosition(), wallCheckSize);
        }
    }
}
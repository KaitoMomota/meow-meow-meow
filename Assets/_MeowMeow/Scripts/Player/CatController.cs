using UnityEngine;
using UnityEngine.InputSystem;

namespace MeowMeow
{
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public class CatController : MonoBehaviour
    {
        [SerializeField] float walkSpeed = 3.5f;
        [SerializeField] float sprintSpeed = 6f;
        [SerializeField] float acceleration = 25f;
        [SerializeField] float deceleration = 30f;
        [Range(0f, 1f)]
        [SerializeField] float airControl = 0.4f;
        [SerializeField] float turnSpeed = 12f;

        [SerializeField] float jumpHeight = 1f;
        [SerializeField] float coyoteTime = 0.1f;
        [SerializeField] float jumpBufferTime = 0.1f;

        [SerializeField] bool faceCameraWhenDancing = false;

        [SerializeField] LayerMask groundMask = ~0;
        [SerializeField] float groundCheckDistance = 0.1f;

        [SerializeField] Transform cameraTransform;

        public bool IsGrounded { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool IsDancing { get; private set; }
        public event System.Action<bool> DancingChanged;
        public bool FacesCameraWhenDancing => faceCameraWhenDancing;
        public float PlanarSpeed { get; private set; }
        public float PlanarSpeedNormalized => sprintSpeed > 0f ? PlanarSpeed / sprintSpeed : 0f;
        public float WalkSpeed => walkSpeed;
        public float SprintSpeed => sprintSpeed;
        public float VerticalSpeed => rb != null ? rb.linearVelocity.y : 0f;

        Rigidbody rb;
        CapsuleCollider capsule;

        InputAction moveAction;
        InputAction jumpAction;
        InputAction sprintAction;
        InputAction danceAction;

        Vector2 moveInput;
        float coyoteCounter;
        float jumpBufferCounter;

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            capsule = GetComponent<CapsuleCollider>();

            rb.constraints = RigidbodyConstraints.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            moveAction = MeowInput.Move;
            jumpAction = MeowInput.Jump;
            sprintAction = MeowInput.Sprint;
            danceAction = MeowInput.Dance;
        }

        void Start()
        {
            if (cameraTransform == null && Camera.main != null)
                cameraTransform = Camera.main.transform;
        }

        void OnEnable()
        {
            moveAction.Enable();
            jumpAction.Enable();
            sprintAction.Enable();
            danceAction.Enable();
        }

        void OnDisable()
        {
            moveAction.Disable();
            jumpAction.Disable();
            sprintAction.Disable();
            danceAction.Disable();
            SetDancing(false);
        }

        public void StopDancing() => SetDancing(false);

        void SetDancing(bool dancing)
        {
            if (IsDancing == dancing) return;
            IsDancing = dancing;
            DancingChanged?.Invoke(dancing);
        }

        void Update()
        {
            moveInput = moveAction.ReadValue<Vector2>();
            IsSprinting = sprintAction.IsPressed();

            if (jumpAction.WasPressedThisFrame())
                jumpBufferCounter = jumpBufferTime;

            if (danceAction.WasPressedThisFrame() && IsGrounded)
                SetDancing(!IsDancing);

            if (IsDancing && (moveInput.sqrMagnitude > 0.01f || jumpBufferCounter > 0f || !IsGrounded))
                SetDancing(false);
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;

            UpdateGrounded(dt);
            Vector3 moveDir = GetCameraRelativeDirection();

            float targetSpeed = (IsSprinting ? sprintSpeed : walkSpeed) * Mathf.Min(1f, moveInput.magnitude);
            Vector3 targetVelocity = moveDir * targetSpeed;

            Vector3 velocity = rb.linearVelocity;
            Vector3 planar = new Vector3(velocity.x, 0f, velocity.z);

            float rate = moveInput.sqrMagnitude > 0.01f ? acceleration : deceleration;
            if (!IsGrounded) rate *= airControl;
            planar = Vector3.MoveTowards(planar, targetVelocity, rate * dt);

            jumpBufferCounter -= dt;
            if (jumpBufferCounter > 0f && coyoteCounter > 0f)
            {
                velocity.y = Mathf.Sqrt(2f * -Physics.gravity.y * jumpHeight);
                jumpBufferCounter = 0f;
                coyoteCounter = 0f;
            }

            rb.linearVelocity = new Vector3(planar.x, velocity.y, planar.z);
            PlanarSpeed = planar.magnitude;

            Vector3 faceDir = moveDir;
            if (IsDancing && faceCameraWhenDancing && cameraTransform != null)
                faceDir = -Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;

            if (faceDir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(faceDir, Vector3.up);
                float t = 1f - Mathf.Exp(-turnSpeed * dt);
                rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRotation, t));
            }
        }

        Vector3 GetCameraRelativeDirection()
        {
            Vector3 forward = Vector3.forward;
            Vector3 right = Vector3.right;

            if (cameraTransform != null)
            {
                forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
                right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
            }

            Vector3 dir = forward * moveInput.y + right * moveInput.x;
            return Vector3.ClampMagnitude(dir, 1f);
        }

        void UpdateGrounded(float dt)
        {
            float radius = capsule.radius * 0.9f;
            Vector3 origin = transform.TransformPoint(capsule.center);
            float distance = capsule.center.y - radius + groundCheckDistance;

            IsGrounded = Physics.SphereCast(origin, radius, Vector3.down, out _, distance,
                groundMask, QueryTriggerInteraction.Ignore);

            if (IsGrounded) coyoteCounter = coyoteTime;
            else coyoteCounter -= dt;
        }
    }
}

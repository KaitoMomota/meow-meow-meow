using UnityEngine;
using UnityEngine.InputSystem;

namespace MeowMeow
{
    public class ThirdPersonCamera : MonoBehaviour
    {
        [SerializeField] Transform target;
        [SerializeField] float pivotHeight = 0.5f;

        [SerializeField] float distance = 2.5f;
        [SerializeField] float minDistance = 0.4f;

        [SerializeField] float followSmoothTime = 0.06f;
        [SerializeField] float zoomOutSmoothTime = 0.25f;

        [SerializeField] float mouseSensitivity = 0.12f;
        [SerializeField] float stickSensitivity = 140f;
        [SerializeField] float minPitch = -15f;
        [SerializeField] float maxPitch = 65f;
        [SerializeField] float startPitch = 25f;

        [SerializeField] bool behindWhenDancing = true;
        [SerializeField] float danceAlignSmoothTime = 0.35f;

        [SerializeField] float collisionRadius = 0.15f;
        [SerializeField] LayerMask obstructionMask = ~0;

        InputAction lookMouse;
        InputAction lookStick;

        float yaw;
        float yawVelocity;
        float pitch;
        CatController cat;
        float currentDistance;
        float distanceVelocity;
        Vector3 smoothedPivot;
        Vector3 pivotVelocity;

        readonly RaycastHit[] hits = new RaycastHit[8];

        public Vector3 ShakeOffset { get; set; }
        public float ShakeRoll { get; set; }

        public float SensitivityScale { get; set; } = 1f;

        void Awake()
        {
            lookMouse = MeowInput.LookMouse;
            lookStick = MeowInput.LookStick;
        }

        void OnEnable()
        {
            lookMouse.Enable();
            lookStick.Enable();
        }

        void OnDisable()
        {
            lookMouse.Disable();
            lookStick.Disable();
        }

        void Start()
        {
            if (target == null) return;

            cat = target.GetComponentInParent<CatController>();
            yaw = target.eulerAngles.y;
            pitch = startPitch;
            currentDistance = distance;
            smoothedPivot = GetPivot();
            SetCursorLocked(true);
        }

        void Update()
        {
            HandleCursorLock();
        }

        void LateUpdate()
        {
            if (target == null) return;

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 mouse = lookMouse.ReadValue<Vector2>();
                yaw += mouse.x * mouseSensitivity * SensitivityScale;
                pitch -= mouse.y * mouseSensitivity * SensitivityScale;
            }
            Vector2 stick = lookStick.ReadValue<Vector2>();
            yaw += stick.x * stickSensitivity * SensitivityScale * Time.deltaTime;
            pitch -= stick.y * stickSensitivity * SensitivityScale * Time.deltaTime;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

            if (behindWhenDancing && cat != null && cat.IsDancing && !cat.FacesCameraWhenDancing)
                yaw = Mathf.SmoothDampAngle(yaw, target.eulerAngles.y, ref yawVelocity, danceAlignSmoothTime);
            else
                yawVelocity = 0f;

            smoothedPivot = Vector3.SmoothDamp(smoothedPivot, GetPivot(), ref pivotVelocity, followSmoothTime);

            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 backDirection = rotation * Vector3.back;

            float allowedDistance = GetObstructedDistance(smoothedPivot, backDirection);
            if (allowedDistance < currentDistance)
            {
                currentDistance = allowedDistance;
                distanceVelocity = 0f;
            }
            else
            {
                currentDistance = Mathf.SmoothDamp(currentDistance, allowedDistance, ref distanceVelocity, zoomOutSmoothTime);
            }

            Vector3 position = smoothedPivot + backDirection * currentDistance + rotation * ShakeOffset;
            transform.SetPositionAndRotation(position, rotation * Quaternion.Euler(0f, 0f, ShakeRoll));
        }

        public void SnapToTarget()
        {
            if (target == null) return;

            smoothedPivot = GetPivot();
            pivotVelocity = Vector3.zero;
            currentDistance = distance;
            distanceVelocity = 0f;
        }

        Vector3 GetPivot() => target.position + Vector3.up * pivotHeight;

        float GetObstructedDistance(Vector3 origin, Vector3 direction)
        {
            int count = Physics.SphereCastNonAlloc(origin, collisionRadius, direction, hits, distance,
                obstructionMask, QueryTriggerInteraction.Ignore);

            float closest = distance;
            for (int i = 0; i < count; i++)
            {
                if (hits[i].collider.attachedRigidbody != null) continue;
                if (hits[i].distance < closest) closest = hits[i].distance;
            }
            return Mathf.Max(minDistance, closest);
        }

        void HandleCursorLock()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                SetCursorLocked(false);
            else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame
                     && Cursor.lockState != CursorLockMode.Locked)
                SetCursorLocked(true);
        }

        static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}

using UnityEngine;

namespace MeowMeow
{
    [RequireComponent(typeof(Rigidbody))]
    public class KnockableItem : MonoBehaviour
    {
        [SerializeField] ItemData data;
        [SerializeField] float armDelay = 0.5f;

        public ItemData Data => data;
        public bool IsBroken { get; private set; }

        Rigidbody rb;
        float armedAt;

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            armedAt = Time.time + armDelay;
        }

        void OnCollisionEnter(Collision collision)
        {
            if (IsBroken || data == null || Time.time < armedAt) return;

            if (collision.collider.GetComponentInParent<CatController>() != null) return;

            float impactSpeed = collision.impulse.magnitude / Mathf.Max(0.0001f, rb.mass);
            if (impactSpeed < data.BreakSpeed) return;

            Vector3 point = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
            Break(point, impactSpeed);
        }

        void Break(Vector3 point, float impactSpeed)
        {
            IsBroken = true;

            ChaosEvents.RaiseItemBroken(new ItemBrokenInfo(data, point, impactSpeed));
            NoiseBus.Emit(point, data.NoiseRadius, gameObject);

            if (data.DestroyOnBreak)
                Destroy(gameObject);
        }

        void OnDrawGizmosSelected()
        {
            if (data == null) return;
            Gizmos.color = new Color(1f, 0.6f, 0.1f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, data.NoiseRadius);
        }
    }
}

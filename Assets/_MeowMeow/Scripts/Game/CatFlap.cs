using UnityEngine;

namespace MeowMeow
{
    [RequireComponent(typeof(BoxCollider))]
    public class CatFlap : MonoBehaviour
    {
        [Min(0f)]
        [SerializeField] float hideSeconds = 2.5f;
        [Min(0f)]
        [SerializeField] float cooldown = 6f;

        float nextUseTime;

        void Reset() => GetComponent<BoxCollider>().isTrigger = true;

        void OnTriggerEnter(Collider other)
        {
            if (Time.time < nextUseTime) return;
            if (other.GetComponentInParent<CatController>() == null) return;

            nextUseTime = Time.time + cooldown;
            foreach (OwnerPerception perception in FindObjectsByType<OwnerPerception>(FindObjectsSortMode.None))
                perception.SuppressCatDetection(hideSeconds);
        }

        void OnDrawGizmos()
        {
            var box = GetComponent<BoxCollider>();
            if (box == null) return;

            Gizmos.color = new Color(0.96f, 0.60f, 0.24f, 0.9f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(box.center, box.size);
        }
    }
}

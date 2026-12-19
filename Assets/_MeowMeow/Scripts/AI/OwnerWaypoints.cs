using UnityEngine;

namespace MeowMeow
{
    public class OwnerWaypoints : MonoBehaviour
    {
        [SerializeField] Transform[] points;

        [SerializeField] Color gizmoColor = new Color(0.96f, 0.60f, 0.24f);
        [Min(0.05f)]
        [SerializeField] float gizmoRadius = 0.2f;

        public int Count => points != null ? points.Length : 0;

        public Vector3 GetPoint(int index) => points[index].position;

        public int GetNextIndex(int index) => (index + 1) % Count;

        public int GetNearestIndex(Vector3 position)
        {
            int best = 0;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < Count; i++)
            {
                if (points[i] == null) continue;

                float sqr = (points[i].position - position).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = i;
                }
            }
            return best;
        }

        [ContextMenu("Fill From Children")]
        void FillFromChildren()
        {
            points = new Transform[transform.childCount];
            for (int i = 0; i < points.Length; i++)
                points[i] = transform.GetChild(i);

#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }

        void OnDrawGizmos()
        {
            if (points == null) return;

            Gizmos.color = gizmoColor;
            for (int i = 0; i < points.Length; i++)
            {
                if (points[i] == null) continue;

                Vector3 here = points[i].position + Vector3.up * 0.05f;
                Gizmos.DrawSphere(here, gizmoRadius);

                Transform next = points[(i + 1) % points.Length];
                if (next != null)
                    Gizmos.DrawLine(here, next.position + Vector3.up * 0.05f);

#if UNITY_EDITOR
                UnityEditor.Handles.Label(here + Vector3.up * 0.35f, i.ToString());
#endif
            }
        }
    }
}

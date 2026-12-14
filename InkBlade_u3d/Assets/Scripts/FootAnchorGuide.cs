using UnityEngine;

namespace InkBlade
{
    public sealed class FootAnchorGuide : MonoBehaviour
    {
#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Color previousColor = Gizmos.color;
            Gizmos.color = Color.cyan;
            Vector3 anchor = transform.position;
            Gizmos.DrawLine(anchor - Vector3.right * 0.45f, anchor + Vector3.right * 0.45f);
            Gizmos.DrawLine(anchor - Vector3.up * 0.1f, anchor + Vector3.up * 0.1f);
            Gizmos.color = previousColor;
        }
#endif
    }
}

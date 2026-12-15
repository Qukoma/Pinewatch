using UnityEngine;

public sealed class Waypoints : MonoBehaviour
{
    // Порядок дочерних объектов в Hierarchy задаёт направление движения.
    public int Count => transform.childCount;
    public Vector3 GetPoint(int index) => transform.GetChild(index).position;

    private void OnDrawGizmos()
    {
        for (int i = 0; i < Count; i++)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawSphere(GetPoint(i), 0.15f);
            Gizmos.color = Color.cyan;
            if (i > 0) Gizmos.DrawLine(GetPoint(i - 1), GetPoint(i));
        }
    }
}

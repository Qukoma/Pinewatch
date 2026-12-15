using UnityEngine;

[ExecuteAlways, RequireComponent(typeof(Camera))]
public sealed class FitMap : MonoBehaviour
{
    Camera view;
    void OnEnable() => view = GetComponent<Camera>();

    void LateUpdate()
    {
        if (view && view.aspect > 0)
            view.orthographicSize = Mathf.Max(7.6f, 10.65f / view.aspect);
    }
}

// FollowLabel.cs
// 挂在 3D 文字（Text - TextMeshPro）上：让文字一直跟着目标（比如杠铃杆），
// 浮在它上方，并且始终正面朝向镜头，方便阅读。
// 文字不用放进杠铃的子物体里，避免被杠铃的缩放拉变形。

using UnityEngine;

public class FollowLabel : MonoBehaviour
{
    [Tooltip("要跟着的物体（杠铃杆）")]
    public Transform target;

    [Tooltip("相对目标的偏移（世界坐标，米），Y = 往上")]
    public Vector3 offset = new Vector3(0f, 0.3f, 0f);

    [Tooltip("勾上：文字始终面向镜头")]
    public bool faceCamera = true;

    Camera cam;

    void LateUpdate()
    {
        if (target == null) return;

        transform.position = target.position + offset;

        if (faceCamera)
        {
            if (cam == null) cam = Camera.main;
            if (cam != null)
                transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position, cam.transform.up);
        }
    }
}

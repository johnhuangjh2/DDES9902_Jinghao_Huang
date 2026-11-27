// DumbbellLift.cs
// 挂在哑铃上，配合 EZPZ 的 Holdable 使用：拿在手里时按 F 举起 / 放下哑铃。
// 绑定方法：Holdable 组件 → On Secondary Interact () → 哑铃物体 → DumbbellLift.ToggleLift
// 不需要改 RaycastInteractor.cs。

using System.Collections;
using UnityEngine;

public class DumbbellLift : MonoBehaviour
{
    [Header("举到最高点时的位置/角度（相对于手持点，本地坐标）")]
    [Tooltip("X 左右，Y 向上，Z 前后（负数 = 往镜头方向靠近）")]
    public Vector3 liftOffset = new Vector3(0f, 0.4f, -0.5f);

    [Tooltip("举到最高点时额外的旋转（欧拉角），X 负数一般是往上翘")]
    public Vector3 liftRotation = new Vector3(-45f, 0f, 0f);

    [Header("动作轨迹")]
    [Tooltip("勾上：先往上、后往镜头收（像弯举的弧线）。不勾：直线移动")]
    public bool useArc = true;

    [Header("动作参数")]
    [Tooltip("从最低点举到最高点需要多少秒")]
    public float duration = 0.6f;

    [Header("状态（只读）")]
    public bool isUp = false;
    [Range(0f, 1f)] public float progress = 0f; // 0 = 最低点，1 = 最高点

    Vector3 basePos;
    Quaternion baseRot;
    Transform heldParent;
    Coroutine moveRoutine;

    // 按一下举起，再按一下放下；动作途中按也会立刻反向
    public void ToggleLift()
    {
        if (isUp) Lower();
        else Lift();
    }

    public void Lift()
    {
        if (transform.parent == null) return; // 没拿在手里就不动

        // 只在刚拿起时记录一次最低点
        if (heldParent != transform.parent)
        {
            basePos = transform.localPosition;
            baseRot = transform.localRotation;
            heldParent = transform.parent;
            progress = 0f;
        }

        isUp = true;
        Play(1f);
    }

    public void Lower()
    {
        if (heldParent == null) return;
        isUp = false;
        Play(0f);
    }

    void Update()
    {
        // 哑铃被丢掉/换了父物体：停止动画并重置
        if (heldParent != null && transform.parent != heldParent)
        {
            if (moveRoutine != null) StopCoroutine(moveRoutine);
            moveRoutine = null;
            isUp = false;
            progress = 0f;
            heldParent = null;
        }
    }

    void Play(float target)
    {
        if (moveRoutine != null) StopCoroutine(moveRoutine);
        moveRoutine = StartCoroutine(MoveTo(target));
    }

    IEnumerator MoveTo(float target)
    {
        float speed = 1f / Mathf.Max(0.01f, duration);

        // 进度匀速推进，中途反向时从当前进度直接往回走，不会跳
        while (!Mathf.Approximately(progress, target))
        {
            progress = Mathf.MoveTowards(progress, target, speed * Time.deltaTime);
            ApplyPose(progress);
            yield return null;
        }

        moveRoutine = null;
    }

    void ApplyPose(float p)
    {
        float e = Mathf.SmoothStep(0f, 1f, p); // 两头慢、中间快

        Vector3 offset;
        if (useArc)
        {
            // 把动作看成绕手肘转 90 度：
            // 前半段主要往上抬，后半段主要往镜头方向收
            float angle = e * Mathf.PI * 0.5f;
            float up = Mathf.Sin(angle);
            float toward = 1f - Mathf.Cos(angle);
            offset = new Vector3(liftOffset.x * e, liftOffset.y * up, liftOffset.z * toward);
        }
        else
        {
            offset = liftOffset * e;
        }

        transform.localPosition = basePos + offset;
        transform.localRotation = baseRot * Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(liftRotation), e);
    }
}

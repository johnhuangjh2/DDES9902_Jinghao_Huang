// BarbellLoader.cs
// 挂在【杠铃杆】上。负责把杠铃片成对地挂到杆的左右两端，并计算总重量。
// 架子上的杠铃片用 BarbellPlateItem.cs，点击后会调用这里的 AddPair / RemovePair。

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using TMPro;

public class BarbellLoader : MonoBehaviour
{
    [Header("杆的设置")]
    [Tooltip("空杆重量（kg），奥杆一般 20")]
    public float barWeight = 20f;

    [Tooltip("每边可以挂片的长度（米），奥杆约 0.4")]
    public float sleeveLength = 0.4f;

    [Tooltip("可选：放在左右两边挂片起点（卡扣内侧）的空物体。留空则根据杆的模型自动计算")]
    public Transform leftSleeveStart;
    public Transform rightSleeveStart;

    [Header("显示 / 物理（可选）")]
    [Tooltip("显示总重量的 TextMeshPro 文本，可留空")]
    public TMP_Text weightText;
    public string weightFormat = "{0} kg";

    [Tooltip("勾上：杆上的 Rigidbody 质量跟着总重量变")]
    public bool updateRigidbodyMass = false;

    public UnityEvent<float> onWeightChanged;

    [Header("碰撞")]
    [Tooltip("勾上：给挂上去的片加碰撞体（加在杆上），放下杠铃时片会落在地上，而不是穿过地面")]
    public bool addPlateColliders = true;

    [Tooltip("勾上：杆的 Rigidbody 用连续碰撞检测，防止细杆掉得快时穿过地面")]
    public bool continuousCollision = true;

    [Header("状态（只读）")]
    public float totalWeight;

    class LoadedPlate
    {
        public float kg;
        public float thickness;
        public Vector3 axis;          // 杠铃片模型自己的厚度方向（本地坐标）
        public float diameter;
        public Transform left, right;
    }

    readonly List<LoadedPlate> plates = new List<LoadedPlate>(); // 从里到外的顺序

    BoxCollider leftBox, rightBox;
    Collider mainCollider;   // 杆原本的碰撞体

    void Start()
    {
        mainCollider = GetComponent<Collider>();
        if (continuousCollision)
        {
            var rb = GetComponent<Rigidbody>();
            if (rb != null) rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        }
        RefreshWeight();
    }

    // ---------------- 对外接口 ----------------

    // 两边各加一片，和 source（架子上的那片）长得一样
    public bool AddPair(BarbellPlateItem source)
    {
        float used = 0f;
        foreach (var p in plates) used += p.thickness;

        float t = source.GetThickness(out Vector3 axis);
        if (used + t > sleeveLength + 0.0001f)
        {
            Debug.Log("杠铃杆已经挂满了，挂不下 " + source.kg + "kg 的片");
            return false;
        }

        var lp = new LoadedPlate
        {
            kg = source.kg,
            thickness = t,
            axis = axis,
            diameter = source.GetDiameter(),
            left = source.CreateVisualCopy("Loaded_" + source.kg + "kg_L"),
            right = source.CreateVisualCopy("Loaded_" + source.kg + "kg_R"),
        };
        plates.Add(lp);
        UpdatePlatePoses();
        RebuildColliders();
        RefreshWeight();
        return true;
    }

    // 拿掉最外面一对指定重量的片（kg < 0 表示不管重量，拿掉最外面一对）
    public bool RemovePair(float kg = -1f)
    {
        for (int i = plates.Count - 1; i >= 0; i--)
        {
            if (kg < 0f || Mathf.Approximately(plates[i].kg, kg))
            {
                Destroy(plates[i].left.gameObject);
                Destroy(plates[i].right.gameObject);
                plates.RemoveAt(i);
                UpdatePlatePoses();
                RebuildColliders();
                RefreshWeight();
                return true;
            }
        }
        return false;
    }

    public void RemoveOuterPair() { RemovePair(-1f); }

    public void ClearAll()
    {
        foreach (var p in plates)
        {
            Destroy(p.left.gameObject);
            Destroy(p.right.gameObject);
        }
        plates.Clear();
        RebuildColliders();
        RefreshWeight();
    }

    // ---------------- 内部 ----------------

    // 杠铃片不放在杆的子物体下（杆通常是被缩放过的圆柱，子物体会被拉变形），
    // 所以每帧跟随杆的位置
    void LateUpdate()
    {
        UpdatePlatePoses();

        // 拿在手里时 EZPZ 可能把杆的碰撞体设成 Trigger，片的碰撞体跟着同步
        bool trig = mainCollider != null && mainCollider.isTrigger;
        if (leftBox != null) leftBox.isTrigger = trig;
        if (rightBox != null) rightBox.isTrigger = trig;
    }

    // 在杆上加两个盒子碰撞体，分别包住左右两边的片
    // （碰撞体放在杆自己身上，才会和杆的 Rigidbody 一起掉落、一起被地面挡住）
    void RebuildColliders()
    {
        if (!addPlateColliders) return;

        if (plates.Count == 0)
        {
            if (leftBox != null) leftBox.enabled = false;
            if (rightBox != null) rightBox.enabled = false;
            return;
        }

        if (leftBox == null) leftBox = gameObject.AddComponent<BoxCollider>();
        if (rightBox == null) rightBox = gameObject.AddComponent<BoxCollider>();

        float stack = 0f, dia = 0f;
        foreach (var p in plates) { stack += p.thickness; dia = Mathf.Max(dia, p.diameter); }

        SetupBox(leftBox, false, stack, dia);
        SetupBox(rightBox, true, stack, dia);
    }

    void SetupBox(BoxCollider box, bool right, float stack, float dia)
    {
        GetSleeve(right, out Vector3 start, out Vector3 outward);
        Vector3 centerW = start + outward * stack * 0.5f;

        Vector3 dirLocal = transform.InverseTransformDirection(outward); // 只算旋转
        Vector3 axis = LongestAxis(Abs(dirLocal));
        Vector3 sc = Abs(transform.lossyScale);

        Vector3 size = Vector3.zero;
        for (int i = 0; i < 3; i++)
        {
            float world = axis[i] > 0.5f ? stack : dia;
            size[i] = world / Mathf.Max(0.0001f, sc[i]);  // 抵消杆本身的缩放
        }

        box.center = transform.InverseTransformPoint(centerW);
        box.size = size;
        box.enabled = true;
        if (mainCollider != null) box.sharedMaterial = mainCollider.sharedMaterial;
    }

    void UpdatePlatePoses()
    {
        if (plates.Count == 0) return;
        GetSleeve(false, out Vector3 lStart, out Vector3 lOut);
        GetSleeve(true, out Vector3 rStart, out Vector3 rOut);

        float offset = 0f;
        foreach (var p in plates)
        {
            float d = offset + p.thickness * 0.5f;
            p.left.SetPositionAndRotation(lStart + lOut * d, Quaternion.FromToRotation(p.axis, lOut));
            p.right.SetPositionAndRotation(rStart + rOut * d, Quaternion.FromToRotation(p.axis, rOut));
            offset += p.thickness;
        }
    }

    void RefreshWeight()
    {
        totalWeight = barWeight;
        foreach (var p in plates) totalWeight += p.kg * 2f;

        if (weightText != null) weightText.text = string.Format(weightFormat, totalWeight);
        if (updateRigidbodyMass)
        {
            var rb = GetComponent<Rigidbody>();
            if (rb != null) rb.mass = totalWeight;
        }
        onWeightChanged?.Invoke(totalWeight);
    }

    // 得到一边挂片的起点和朝外方向（世界坐标）
    void GetSleeve(bool right, out Vector3 start, out Vector3 outward)
    {
        if (leftSleeveStart != null && rightSleeveStart != null)
        {
            Vector3 a = right ? rightSleeveStart.position : leftSleeveStart.position;
            Vector3 b = right ? leftSleeveStart.position : rightSleeveStart.position;
            outward = (a - b).normalized;
            start = a;
            return;
        }

        // 自动：取杆模型最长的轴作为杆的方向，两端往里 sleeveLength 作为起点
        var mf = GetComponent<MeshFilter>();
        Bounds b2 = mf != null && mf.sharedMesh != null ? mf.sharedMesh.bounds : new Bounds(Vector3.zero, Vector3.right * 2.2f);
        Vector3 size = Vector3.Scale(b2.size, Abs(transform.lossyScale));
        Vector3 axisLocal = LongestAxis(size);

        float halfLocal = Vector3.Dot(b2.extents, axisLocal);
        Vector3 endR = transform.TransformPoint(b2.center + axisLocal * halfLocal);
        Vector3 endL = transform.TransformPoint(b2.center - axisLocal * halfLocal);

        outward = right ? (endR - endL).normalized : (endL - endR).normalized;
        Vector3 end = right ? endR : endL;
        start = end - outward * sleeveLength;
    }

    static Vector3 Abs(Vector3 v) { return new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z)); }

    static Vector3 LongestAxis(Vector3 s)
    {
        if (s.x >= s.y && s.x >= s.z) return Vector3.right;
        if (s.y >= s.z) return Vector3.up;
        return Vector3.forward;
    }

    // 在 Scene 视图里选中杆时，用绿线画出两边可以挂片的区域
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        GetSleeve(false, out Vector3 ls, out Vector3 lo);
        GetSleeve(true, out Vector3 rs, out Vector3 ro);
        Gizmos.DrawLine(ls, ls + lo * sleeveLength);
        Gizmos.DrawLine(rs, rs + ro * sleeveLength);
        Gizmos.DrawWireSphere(ls, 0.03f);
        Gizmos.DrawWireSphere(rs, 0.03f);
    }
}

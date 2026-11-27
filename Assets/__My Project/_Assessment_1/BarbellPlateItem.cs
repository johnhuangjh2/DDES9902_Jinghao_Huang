// BarbellPlateItem.cs
// 挂在【架子上的每一片杠铃片】上（和 InteractableGeneral 放在同一个物体上，不要用 Holdable）。
// 点击（鼠标左键）：杠铃杆左右各加一片同样的片。
// 按 F：从杆上拿掉一对这个重量的片。
// 架子上的这片本身不会动，可以一直点、一直加。

using UnityEngine;

public class BarbellPlateItem : MonoBehaviour
{
    [Tooltip("（kg）")]
    public float kg = 20f;

    [Tooltip("要挂到哪根杠铃杆上。留空则自动找场景里的 BarbellLoader")]
    public BarbellLoader barbell;

    [Tooltip("厚度（米）。填 0 则根据模型自动计算（取模型最薄的方向）")]
    public float thicknessOverride = 0f;

    [Tooltip("press F to reduce this plate")]
    public bool removeWithSecondary = true;

    [Tooltip("勾上：如果悬停文字是空的，自动填上提示")]
    public bool autoHoverText = true;

    void Awake()
    {
        if (barbell == null) barbell = FindAnyObjectByType<BarbellLoader>();

        var ig = GetComponent<InteractableGeneral>();
        if (ig == null)
        {
            Debug.LogWarning(name + "：需要和 InteractableGeneral 放在同一个物体上，点击才会生效");
            return;
        }
        if (ig is Holdable)
            Debug.LogWarning(name + "：用的是 Holdable，点击会把片拿起来。建议换成 InteractableGeneral");

        ig.onPrimaryInteract.AddListener(AddToBar);
        if (removeWithSecondary)
        {
            ig.restrictSecondaryToHeldOnly = false; // 不用拿在手里，看着按 F 就行
            ig.onSecondaryInteract.AddListener(RemoveFromBar);
        }

        if (autoHoverText && string.IsNullOrEmpty(ig.hoverText))
        {
            ig.hoverText = kg + " kg Plate\nClick: Add one to each side" +
                           (removeWithSecondary ? "\n" + "%USE_KEY%：Remove one from each side" : "");
        }
    }

    public void AddToBar()
    {
        if (barbell == null) { Debug.LogWarning("场景里没有 BarbellLoader"); return; }
        barbell.AddPair(this);
    }

    public void RemoveFromBar()
    {
        if (barbell == null) return;
        barbell.RemovePair(kg);
    }

    // 厚度 + 模型自己的厚度方向（本地坐标）
    public float GetThickness(out Vector3 localAxis)
    {
        var mf = GetComponent<MeshFilter>();
        Vector3 size = mf != null && mf.sharedMesh != null
            ? Vector3.Scale(mf.sharedMesh.bounds.size, Abs(transform.lossyScale))
            : new Vector3(0.45f, 0.05f, 0.45f);

        // 最薄的方向就是厚度方向（Unity 自带圆柱做的片一般是 Y）
        if (size.x <= size.y && size.x <= size.z) { localAxis = Vector3.right; return Pick(size.x); }
        if (size.y <= size.z) { localAxis = Vector3.up; return Pick(size.y); }
        localAxis = Vector3.forward; return Pick(size.z);
    }

    // 直径：模型最大的那个尺寸
    public float GetDiameter()
    {
        var mf = GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null) return 0.45f;
        Vector3 size = Vector3.Scale(mf.sharedMesh.bounds.size, Abs(transform.lossyScale));
        return Mathf.Max(size.x, Mathf.Max(size.y, size.z));
    }

    float Pick(float auto) { return thicknessOverride > 0f ? thicknessOverride : auto; }

    static Vector3 Abs(Vector3 v) { return new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z)); }

    // 复制一个只有外观的片（去掉碰撞体、刚体和所有脚本），挂到杆上用
    public Transform CreateVisualCopy(string copyName)
    {
        bool wasActive = gameObject.activeSelf;
        gameObject.SetActive(false);                 // 先关掉再复制，避免复制体的脚本运行
        GameObject copy = Instantiate(gameObject);
        gameObject.SetActive(wasActive);

        copy.name = copyName;
        copy.transform.SetParent(null);
        copy.transform.localScale = Abs(transform.lossyScale);

        // 多轮删除：脚本 → 关节 → 刚体 → 碰撞体（有依赖关系时需要按顺序删）
        for (int pass = 0; pass < 3; pass++)
        {
            // 倒序删除：后加的组件通常依赖先加的（例如 ProBuilderShape 依赖 ProBuilderMesh）
            var comps = copy.GetComponentsInChildren<Component>(true);
            for (int i = comps.Length - 1; i >= 0; i--)
            {
                var c = comps[i];
                if (c == null || c is Transform || c is MeshFilter || c is Renderer) continue;
                if (c is Rigidbody && pass == 0) continue;
                if (c is Collider && pass < 2) continue;
                DestroyImmediate(c);
            }
        }

        copy.SetActive(true);
        return copy.transform;
    }
}

// SceneReset.cs
// 重新加载当前场景，一切恢复到刚进 Play 时的状态
// （杠铃片、哑铃位置、动画、玩家位置……全部复原）。
//
// 用法 A：做一个 3D 按钮（比如一个方块）+ InteractableGeneral，
//         On Primary Interact () → 拖这个物体 → SceneReset.ResetScene
// 用法 B：勾上 Use Key，按键盘上的键（默认 R）直接重置

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class SceneReset : MonoBehaviour
{
    [Tooltip("勾上：按下面的键也能重置")]
    public bool useKey = false;
    public Key resetKey = Key.R;

    [Tooltip("重置前等待的秒数（0 = 立刻）")]
    public float delay = 0f;

    void Update()
    {
        if (useKey && Keyboard.current != null && Keyboard.current[resetKey].wasPressedThisFrame)
            ResetScene();
    }

    public void ResetScene()
    {
        if (delay > 0f) Invoke(nameof(DoReset), delay);
        else DoReset();
    }

    void DoReset()
    {
        Time.timeScale = 1f; // 防止之前暂停过
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}

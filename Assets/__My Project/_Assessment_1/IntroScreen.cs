// IntroScreen.cs
// 开始游戏时显示一个提示画面（例如训练原则），玩家按键后关闭并开始操作。
// 显示期间会暂时关掉玩家输入，人物不会走动或转视角。

using UnityEngine;
using UnityEngine.InputSystem;

public class IntroScreen : MonoBehaviour
{
    [Tooltip("提示画面的面板（Canvas 下的 Panel）")]
    public GameObject panel;

    [Tooltip("玩家的 PlayerInput。留空则自动查找")]
    public PlayerInput playerInput;

    [Tooltip("勾上：按 Reset 重新加载场景后不再显示（只在第一次进入时显示）")]
    public bool showOnlyOnce = true;

    [Tooltip("勾上：点击鼠标左键也可以关闭")]
    public bool closeWithClick = false;

    static bool alreadyShown = false; // 场景重新加载后仍然保留
    bool showing = false;

    void Start()
    {
        if (panel == null) panel = gameObject;
        if (playerInput == null) playerInput = FindAnyObjectByType<PlayerInput>();

        if (showOnlyOnce && alreadyShown)
        {
            panel.SetActive(false);
            return;
        }

        panel.SetActive(true);
        if (playerInput != null) playerInput.enabled = false;
        showing = true;
    }

    void Update()
    {
        if (!showing) return;

        var kb = Keyboard.current;
        bool pressed = kb != null && (kb.enterKey.wasPressedThisFrame ||
                                      kb.numpadEnterKey.wasPressedThisFrame ||
                                      kb.spaceKey.wasPressedThisFrame);
        if (closeWithClick && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            pressed = true;

        if (pressed) Close();
    }

    // 也可以绑到 UI 按钮的 On Click 上
    public void Close()
    {
        showing = false;
        alreadyShown = true;
        panel.SetActive(false);
        if (playerInput != null) playerInput.enabled = true;
    }
}

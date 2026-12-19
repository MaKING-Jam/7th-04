using System.Collections.Generic;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using System.Runtime.InteropServices;
#endif
using UnityEngine;

/// <summary>
/// 키보드 입력을 한/영 상태와 상관없이 읽는다. 미니게임 조작은 Input.GetKey 대신 이걸 쓰면 된다.
///
/// 왜 필요한가: Windows에서 한글 입력기가 켜져 있으면 Unity의 Input.GetKey(KeyCode.A)가
/// 문자 'ㅁ'으로 처리되어 키가 안 눌린 것으로 나온다. (Mac은 한글 상태에서도 정상 동작)
/// 그래서 Windows에서는 user32.dll의 GetAsyncKeyState로 "물리 키가 눌렸는지"를 직접 확인한다.
/// 입력기와 상관없는 같은 자리의 키를 보기 때문에 A 자리를 누르면 한글 상태에서도 A로 인식된다.
/// </summary>
public static class GameInput
{
    /// <summary>키를 누르고 있는 동안 true</summary>
    public static bool GetKey(KeyCode key)
    {
        if (Input.GetKey(key)) return true;
        return IsPhysicallyDown(key);
    }

    /// <summary>둘 중 하나라도 누르고 있으면 true (예: D 또는 ↑)</summary>
    public static bool GetKey(KeyCode key, KeyCode alternative) => GetKey(key) || GetKey(alternative);

    /// <summary>
    /// 키를 누른 그 프레임에만 true.
    /// Windows 물리 키 확인은 직전 프레임 상태와 비교하므로, 매 프레임(Update) 호출하는 것을 전제로 한다.
    /// </summary>
    public static bool GetKeyDown(KeyCode key)
    {
        if (Input.GetKeyDown(key)) return true;
        return PhysicalEdge(key, down: true);
    }

    /// <summary>키를 뗀 그 프레임에만 true (GetKeyDown과 같은 전제)</summary>
    public static bool GetKeyUp(KeyCode key)
    {
        if (Input.GetKeyUp(key)) return true;
        return PhysicalEdge(key, down: false);
    }

    private struct KeyState
    {
        public int Frame;
        public bool Now;
        public bool Before;
    }

    private static readonly Dictionary<KeyCode, KeyState> States = new Dictionary<KeyCode, KeyState>();

    private static bool PhysicalEdge(KeyCode key, bool down)
    {
        int frame = Time.frameCount;
        bool now = IsPhysicallyDown(key);
        if (!States.TryGetValue(key, out KeyState state) || state.Frame < frame - 1)
        {
            // 처음 묻거나 몇 프레임 건너뛰었으면 이번 상태를 기준으로 삼는다 (가짜 '눌림' 방지)
            state = new KeyState { Frame = frame, Now = now, Before = now };
        }
        else if (state.Frame != frame)
        {
            state = new KeyState { Frame = frame, Now = now, Before = state.Now };
        }
        States[key] = state;
        return down ? state.Now && !state.Before : !state.Now && state.Before;
    }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int virtualKey);

    private static bool IsPhysicallyDown(KeyCode key)
    {
        if (!Application.isFocused) return false; // 다른 창을 쓰는 중에는 무시
        int vk = ToVirtualKey(key);
        return vk != 0 && (GetAsyncKeyState(vk) & 0x8000) != 0;
    }

    /// <summary>Unity KeyCode → Windows 가상 키 코드 (게임에서 쓰는 키만)</summary>
    private static int ToVirtualKey(KeyCode key)
    {
        if (key >= KeyCode.A && key <= KeyCode.Z) return 0x41 + (key - KeyCode.A);
        if (key >= KeyCode.Alpha0 && key <= KeyCode.Alpha9) return 0x30 + (key - KeyCode.Alpha0);
        return key switch
        {
            KeyCode.Space => 0x20,
            KeyCode.Return => 0x0D,
            KeyCode.Escape => 0x1B,
            KeyCode.LeftArrow => 0x25,
            KeyCode.UpArrow => 0x26,
            KeyCode.RightArrow => 0x27,
            KeyCode.DownArrow => 0x28,
            KeyCode.LeftShift => 0xA0,
            KeyCode.RightShift => 0xA1,
            _ => 0
        };
    }
#else
    // Mac·기타 플랫폼은 Input.GetKey가 한글 상태에서도 동작한다
    private static bool IsPhysicallyDown(KeyCode key) => false;
#endif
}

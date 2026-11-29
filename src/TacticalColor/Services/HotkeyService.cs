using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using TacticalColor.Native;

namespace TacticalColor.Services
{
    /// <summary>Raccourcis globaux via RegisterHotKey (API Windows documentée, aucun hook clavier).</summary>
    public sealed class HotkeyService : IDisposable
    {
        readonly HwndSource _src;
        readonly Dictionary<int, Action> _actions = new();
        readonly List<int> _registered = new();

        public HotkeyService(Window window)
        {
            var handle = new WindowInteropHelper(window).EnsureHandle();
            _src = HwndSource.FromHwnd(handle);
            _src.AddHook(WndProc);
        }

        IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == NativeMethods.WM_HOTKEY && _actions.TryGetValue(wParam.ToInt32(), out var a))
            {
                handled = true;
                a();
            }
            return IntPtr.Zero;
        }

        public bool Register(int id, HotkeyBinding b, Action action)
        {
            if (b.Key == "None" || !Enum.TryParse<Key>(b.Key, out var key)) return false;
            uint mods = NativeMethods.MOD_NOREPEAT;
            if (b.Ctrl) mods |= NativeMethods.MOD_CONTROL;
            if (b.Alt) mods |= NativeMethods.MOD_ALT;
            if (b.Shift) mods |= NativeMethods.MOD_SHIFT;
            if (b.Win) mods |= NativeMethods.MOD_WIN;
            uint vk = (uint)KeyInterop.VirtualKeyFromKey(key);
            NativeMethods.UnregisterHotKey(_src.Handle, id);
            if (!NativeMethods.RegisterHotKey(_src.Handle, id, mods, vk)) return false;
            _actions[id] = action;
            if (!_registered.Contains(id)) _registered.Add(id);
            return true;
        }

        public void Unregister(int id)
        {
            NativeMethods.UnregisterHotKey(_src.Handle, id);
            _actions.Remove(id); _registered.Remove(id);
        }

        public void Dispose()
        {
            foreach (var id in _registered.ToArray()) NativeMethods.UnregisterHotKey(_src.Handle, id);
            _registered.Clear();
            _src.RemoveHook(WndProc);
        }
    }
}

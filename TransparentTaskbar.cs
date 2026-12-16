using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

class TransparentTaskbar {
    [StructLayout(LayoutKind.Sequential)] struct Policy { public int state, flags, color, animation; }
    [StructLayout(LayoutKind.Sequential)] struct Data { public int attribute; public IntPtr pointer; public UIntPtr size; }
    [DllImport("user32", CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);
    [DllImport("user32")] static extern bool SetWindowCompositionAttribute(IntPtr window, ref Data data);
    [DllImport("user32", CharSet=CharSet.Unicode)] static extern bool PostMessage(IntPtr window, uint message, IntPtr w, IntPtr l);
    static int Apply(int state) {
        int size = Marshal.SizeOf(typeof(Policy)), count = 0;
        IntPtr ptr = Marshal.AllocHGlobal(size);
        try {
            Marshal.StructureToPtr(new Policy { state = state, flags = state == 2 ? 2 : 0, color = 0x00000000 }, ptr, false);
            Data data = new Data { attribute = 19, pointer = ptr, size = (UIntPtr)(uint)size };
            foreach (string cls in new string[] { "Shell_TrayWnd", "Shell_SecondaryTrayWnd" }) {
                IntPtr h = IntPtr.Zero;
                while ((h = FindWindowEx(IntPtr.Zero, h, cls, null)) != IntPtr.Zero) {
                    if (SetWindowCompositionAttribute(h, ref data)) count++;
                    if (state == 0) PostMessage(h, 0x031E, IntPtr.Zero, IntPtr.Zero); // Ask Explorer to reapply its DWM theme.
                }
            }
        } finally { Marshal.FreeHGlobal(ptr); }
        return count;
    }
    [STAThread] static void Main() {
        bool first;
        using (Mutex instance = new Mutex(true, @"Local\TransparentTaskbar_631A", out first)) {
            if (!first) return;
            Application.EnableVisualStyles();
            using (NotifyIcon icon = new NotifyIcon()) using (ContextMenuStrip menu = new ContextMenuStrip()) using (System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer()) {
                try {
                    if (Apply(2) == 0) { MessageBox.Show("未找到可设置透明效果的任务栏。", "透明任务栏"); return; }
                    menu.Items.Add("恢复系统外观并退出", null, delegate { Application.ExitThread(); });
                    icon.Icon = SystemIcons.Application; icon.Text = "透明任务栏"; icon.ContextMenuStrip = menu; icon.Visible = true;
                    timer.Interval = 1500; timer.Tick += delegate { Apply(2); }; timer.Start();
                    try { Application.Run(); } finally { timer.Stop(); icon.Visible = false; Apply(0); }
                } catch (EntryPointNotFoundException) { MessageBox.Show("此系统不支持所需的任务栏接口。", "透明任务栏"); }
            }
        }
    }
}

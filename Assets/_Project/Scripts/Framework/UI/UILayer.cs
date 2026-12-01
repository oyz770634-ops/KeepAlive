namespace KeepAlive.Framework.UI
{
    public enum UILayer
    {
        Normal = 0,   // 普通层（大厅、背包）
        HUD = 1,       // 游戏内层（血条、摇杆，在3D场景之上但在系统UI之下）
        Popup = 2,    // 弹窗层（确认框、提示框）
        System = 3,   // 系统层（Loading、断线重连）
       
    }
}

using UnityEngine;

// 将状态枚举移出 Controller，变成全局通用的状态
public enum PlayerState
{
    /// <summary>
    /// 待机
    /// </summary>
    Idle,
    /// <summary>
    /// 移动
    /// </summary>
    Move,
    /// <summary>
    /// 冲刺
    /// </summary>
    Sprint,
    /// <summary>
    /// 下蹲
    /// </summary>
    Crouch,
    /// <summary>
    /// 倒地
    /// </summary>
    Downed,

    /// <summary>
    /// 死亡
    /// </summary>
    Dead
}

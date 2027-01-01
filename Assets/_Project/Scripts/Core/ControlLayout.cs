using UnityEngine;

namespace Dissociation.Core
{
    /// <summary>
    /// 触屏控件布局：以 1920×1080 画布中心为原点保存锚定坐标，
    /// 主界面设置页与章节 HUD 共用，保证拖动调整后位置一致。
    /// </summary>
    public static class ControlLayout
    {
        private const string MoveXKey = "dissociation.control.move.x";
        private const string MoveYKey = "dissociation.control.move.y";
        private const string JumpXKey = "dissociation.control.jump.x";
        private const string JumpYKey = "dissociation.control.jump.y";
        private const string SwitchXKey = "dissociation.control.switch.x";
        private const string SwitchYKey = "dissociation.control.switch.y";

        public const float DefaultMoveX = -720f;
        public const float DefaultMoveY = -420f;
        public const float DefaultJumpX = 790f;
        public const float DefaultJumpY = -400f;
        public const float DefaultSwitchX = 640f;
        public const float DefaultSwitchY = -400f;

        public static Vector2 MovePosition =>
            new Vector2(
                PlayerPrefs.GetFloat(MoveXKey, DefaultMoveX),
                PlayerPrefs.GetFloat(MoveYKey, DefaultMoveY));

        public static Vector2 JumpPosition =>
            new Vector2(
                PlayerPrefs.GetFloat(JumpXKey, DefaultJumpX),
                PlayerPrefs.GetFloat(JumpYKey, DefaultJumpY));

        public static Vector2 SwitchPosition =>
            new Vector2(
                PlayerPrefs.GetFloat(SwitchXKey, DefaultSwitchX),
                PlayerPrefs.GetFloat(SwitchYKey, DefaultSwitchY));

        public static void SaveMove(Vector2 position)
        {
            PlayerPrefs.SetFloat(MoveXKey, position.x);
            PlayerPrefs.SetFloat(MoveYKey, position.y);
            PlayerPrefs.Save();
        }

        public static void SaveJump(Vector2 position)
        {
            PlayerPrefs.SetFloat(JumpXKey, position.x);
            PlayerPrefs.SetFloat(JumpYKey, position.y);
            PlayerPrefs.Save();
        }

        public static void SaveSwitch(Vector2 position)
        {
            PlayerPrefs.SetFloat(SwitchXKey, position.x);
            PlayerPrefs.SetFloat(SwitchYKey, position.y);
            PlayerPrefs.Save();
        }
    }
}

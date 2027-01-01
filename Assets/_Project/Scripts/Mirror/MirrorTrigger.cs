using UnityEngine;

namespace Dissociation.Mirror
{
    public enum MirrorTriggerKind
    {
        Hazard,
        Exit
    }

    /// <summary>
    /// 尖刺与出口共用的触发器。出口按角色编号分别记录进入状态。
    /// </summary>
    public sealed class MirrorTrigger : MonoBehaviour
    {
        public MirrorTriggerKind Kind;
        public int RunnerId;
        public MirrorChapter Chapter;

        private void OnTriggerEnter2D(Collider2D other)
        {
            MirrorRunner runner = other.GetComponent<MirrorRunner>();
            if (runner == null || Chapter == null)
            {
                return;
            }

            if (Kind == MirrorTriggerKind.Hazard)
            {
                // 回响影子由历史输入驱动，无法主动躲避；
                // 若参与销毁物判定，会让玩家的既往操作频繁导致关卡重开。
                if (Chapter.EchoAvailable && runner.RunnerId != Chapter.ActiveRunner)
                {
                    return;
                }

                Chapter.OnRunnerHurt();
                return;
            }

            Chapter.SetExitState(RunnerId, true);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            MirrorRunner runner = other.GetComponent<MirrorRunner>();
            if (runner == null || Chapter == null || Kind != MirrorTriggerKind.Exit)
            {
                return;
            }

            Chapter.SetExitState(RunnerId, false);
        }
    }
}

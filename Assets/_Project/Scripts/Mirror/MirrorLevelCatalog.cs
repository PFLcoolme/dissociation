namespace Dissociation.Mirror
{
    /// <summary>
    /// 单关的叙事记录：标题、情节、场景背景与关卡寓意。
    /// 同时供关卡内 HUD 与标题页「回忆」面板读取，避免文案分散。
    /// </summary>
    public sealed class MirrorLevelRecord
    {
        public string Title;
        public string Story;
        public string Scene;
        public string Meaning;
    }

    /// <summary>
    /// 九关叙事目录。索引与 MirrorChapter 的关卡顺序一一对应。
    /// </summary>
    public static class MirrorLevelCatalog
    {
        public const int Count = 9;
        public const string AchievementTitle = "与自我重逢";

        public static readonly MirrorLevelRecord[] Levels =
        {
            new MirrorLevelRecord
            {
                Title = "镜中的你",
                Story = "你在镜前醒来。镜中的自己和你一模一样，却总慢半拍。你向前，它向后，你们必须先学会同时抵达同一处。",
                Scene = "一整块安静的浅灰地面，中央只有一条几乎看不见的镜面轴。",
                Meaning = "解离不是要被消灭的怪物，而是曾经保护过你的另一种存在。"
            },
            new MirrorLevelRecord
            {
                Title = "同步跳跃",
                Story = "地面裂开，尖刺从两侧升起。你跳，它也跳；但你们脚下的障碍并不相同。一次起跳，要同时照顾两边。",
                Scene = "对称的尖刺与深坑，像被镜子复制过的伤口。",
                Meaning = "照顾自己，也照顾那个被你留在镜中的部分。"
            },
            new MirrorLevelRecord
            {
                Title = "共同的落点",
                Story = "尖刺一左一右，位置错开。你们必须找到同一个起跳点，让两条不同的轨迹在同一刻成立。",
                Scene = "完整地面，两侧尖刺错位排列，没有一条完全对称的路。",
                Meaning = "和解不是谁说服谁，而是找到能一起走下去的节奏。"
            },
            new MirrorLevelRecord
            {
                Title = "各管一边",
                Story = "左边是深坑，右边是尖刺。没有人能替对方跨过去，你们只能各自面对，却在同一秒起跳。",
                Scene = "左侧地面断开成坑，右侧地面竖起尖刺。",
                Meaning = "有些路只能自己走，但不必独自走。"
            },
            new MirrorLevelRecord
            {
                Title = "台阶之上",
                Story = "右侧多了一级台阶。你越过尖刺，镜中的自己踏上台阶——第一次，你们落在不同的高度。",
                Scene = "右侧高出一级台阶，左侧只留一枚尖刺。",
                Meaning = "允许对方先站上高一点的地方，不代表你输了。"
            },
            new MirrorLevelRecord
            {
                Title = "错位的坑",
                Story = "两个坑，一前一后地出现。你以为跳过了，镜中的自己却还在坑边。时间在两个人身上走得不一样快。",
                Scene = "地面被挖出两个宽度不同的坑，一边先到，一边后到。",
                Meaning = "创伤在两个人身上有不同的时差，等待也是修复的一部分。"
            },
            new MirrorLevelRecord
            {
                Title = "交换位置",
                Story = "这次轮到你站上台阶，镜中的自己越过尖刺。位置交换，恐惧却没有交换。",
                Scene = "左侧抬起一级台阶，右侧地面藏着尖刺。",
                Meaning = "换位不是交换痛苦，而是承认对方也在承担。"
            },
            new MirrorLevelRecord
            {
                Title = "落点不同",
                Story = "左边是深坑，右边是台阶。你们同时起跳，却落在完全不同的地方。",
                Scene = "深坑与台阶分别位于两侧，落点被刻意拉开。",
                Meaning = "和解不是变成同一个人，而是接受彼此落在不同的位置。"
            },
            new MirrorLevelRecord
            {
                Title = "重新拼合",
                Story = "尖刺、深坑、台阶依次出现。你们要跳两次：一次为对方，一次为自己。最后，在镜面两侧同时停下。",
                Scene = "尖刺、深坑与台阶同时出现，镜面两侧的路在最后一关汇合。",
                Meaning = "重新拼合，不是回到从前，而是带着裂缝继续向前。"
            }
        };
    }
}

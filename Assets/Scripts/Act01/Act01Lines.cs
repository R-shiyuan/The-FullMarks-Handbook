using UnityEngine;

namespace University.Act01
{
    // 本幕所有台词集中在这里。每页投影和它的主持词一起维护。
    public static class Act01Lines
    {
        public readonly struct Slide
        {
            public readonly string Year, Title, Detail, Narration;
            public readonly Color Background;

            public Slide(string year, string title, string detail, string narration, Color background)
            {
                Year = year;
                Title = title;
                Detail = detail;
                Narration = narration;
                Background = background;
            }
        }

        public static readonly Slide[] Slides =
        {
            new Slide("大一", "《满分宝典》", "大学伊始 · 方向明确",
                "他在大学伊始便明确了自己的发展方向，从第一学期开始就做好了充分规划。", new Color32(24, 40, 69, 255)),
            new Slide("大二", "成长进度表", "★ ★ ★ ☆ ☆",
                "面对丰富多样的校园机会，他始终清楚自己的目标，并且懂得如何作出最有利的选择。", new Color32(18, 64, 62, 255)),
            new Slide("大三", "项目 · 实践 · 获奖", "持续积累，巩固优势",
                "他不断巩固已有优势，将此前积累转化为更具竞争力的成果。", new Color32(78, 44, 52, 255)),
            new Slide("大四", "人生规划匹配度：100%", "四年成长路径：验证完成",
                "如今，他终于凭借四年来坚定不移的努力，走到了理想的终点。", new Color32(66, 50, 30, 255))
        };

        public const string Host = "主持人";
        public const string Speaker = "台上的人";
        public const string HostIntro = "接下来，由我来介绍一下，我们本届优秀毕业生代表。";
        public const string Doubt = "……真的有这么顺利吗？";
        public const string HostAnnounce = "接下来，让他来给我们分享经验。";
        public const string GuideMove = "W A S D　走向舞台中央的讲台";
        public const string PromptE = "按 E 开始发言";

        public const string Question = "大学四年，你认为最重要的是什么？";
        public static readonly string[] Choices =
        {
            "不断努力，把握每一次机会", "尽早规划，始终坚持目标", "在重要的时候作出合适的选择"
        };
        public const string SpokenLine = "我之所以走到今天，是因为从一开始就坚定选择，并始终沿着正确的道路前进。";
        public const string Surprise = "等等……";
        public const string Protest = "我刚才明明不是想这么说。";
        public const string NextQuestion = "那么，毕业之后，你打算怎样继续发展？";
        public const string Hesitate = "我还想再考虑一下";
        public const string Overwritten = "继续沿既定路线发展";
        public const string Plan = "大学四年的积累，为我未来的发展打下了坚实基础。";
        public const string Promise = "我将继续沿着既定方向前进，不辜负过去的每一份努力。";
        public const string Denial = "不是……";
        public const string Refusal = "这不是我想说的。";
        public const string Script = "回望这四年，我从未后悔过自己的选择。";
        public const string Interrupted = "回望这四年，我……";
        public const string Skip = "跳过这句话";
        public const string Thanks = "……谢谢大家。";
        public const string Closing = "感谢这位同学的精彩分享。";
        public const string Score = "人生规划匹配度：99%";
    }
}

using System;
using UnityEngine;

namespace University.Factory
{
    public sealed partial class FactoryUI
    {
        // Text and section order from the active `manuals` object in JuniorFactory-v9.html.
        static readonly string[] ReplicaManualTitles={"现场操作","物料规格","供料与扫描","分流与组合","运输设备","验收规范"};
        static readonly string[][] ReplicaManualSections={
            new[]{
                "移动与观察","WASD / 方向键移动。M 切换全景与近景；近景点击边缘箭头观察相邻区域，R 返回人物。异区观察不允许远程操作；移动时返回人物。",
                "供电","靠近总电闸按 F 接通或断开。断电保留在途物料、库存、程序和累计验收数量；各机台开关独立。",
                "终端","靠近区域终端按 F 进入。模拟暂停，退出后恢复；机台切换及启停按原程序保存规则执行。",
                "现场清理","靠近带段、料槽、组合台或回收箱按 F，仅清理对应对象。已驶向料槽的物品仍会继续进入。",
                "生产倍率","×1、×2、×4 只影响生产模拟，不改变人物移动速度。P 暂停 / 继续。点击移动中的物料查看实际属性、已扫描数据与追踪记录。"},
            new[]{"玻璃件","2 kg / 件，易碎。","金属件","1 kg / 件，非易碎。","成品","每份实验套件玻璃件×2、金属件×1，完整无破损。"},
            new[]{
                "供料机","每周期 2.1 秒，投料数量为 1～4 的整数。进料带上限 16 件，满时等待。关闭只停止新物品产生。",
                "扫描器","仅输出所选字段：类型、重量、易碎。已离开扫描位的货物保留原扫描数据；选择字段不会限制分拣机的可选字段。",
                "字段规范","类型与易碎只允许等于、不等于；重量可使用等于、不等于、大于、小于，比较值为数字。"},
            new[]{
                "分拣","只读取已扫描数据。字段缺失时停在入口，不执行否则分支。已确定去向的货物不重新分流。",
                "料槽","A/B 槽均不预设物料类型，每槽容量 10 件。槽满时等待。",
                "组合","两条取料语句顺序执行，每条取 1～4 件；缺料停在当前行，保留已取物料。装箱后送往运输区，再返回第一行。",
                "更新","已开始取料的批次使用原程序；修改从下一箱生效。可在现场清理组合台当前工作。"},
            new[]{
                "设备规格","带速设置范围为 80～360 单位/秒，必须为整数。",
                "易碎物料运输","含玻璃件的套件安全带速 ≤ 180 单位/秒；超过 180 时转弯出现震动，验收时破损 1 件玻璃。金属件无此易碎限制。",
                "生效时机","每箱进入运输带时取得本次速度；已进入的箱子保持原速度。关闭运输机后，带上物料停止、交接处排队。"},
            new[]{
                "验收","固定要求：每箱玻璃件×2、金属件×1，完整无破损。关闭验收机时箱子在末端等待，重新开启继续验收。",
                "累计","仅合格套件计入进度；累计 30 份合格后供料自动停止，前往04终端确认交付。",
                "记录","验收日志保留实际配比、破损数、原料编号和通过状态。"}
        };
        void RenderSectionedManual(int page,bool local)
        {
            float width=_scrollClip.rect.width;
            Copy(ReplicaManualTitles[page],0,12,width,42,24,Hi);
            float y=68;var sections=ReplicaManualSections[page];
            for(int i=0;i<sections.Length;i+=2)
            {
                if(local&&page==4&&sections[i]=="易碎物料运输")continue;
                Copy(sections[i],0,y,width,28,16);y+=29;
                var body=Copy(sections[i+1],0,y,width,100,16,Dim);
                float height=Mathf.Max(28,body.GetPreferredValues(sections[i+1],width,0).y);
                body.rectTransform.sizeDelta=new Vector2(width,height+6);y+=height+22;
                CopyPanel(0,y-9,width,1,new Color32(173,66,84,82));
            }
            if(local&&page==4){Visible("spec",true);Caption("spec","查阅完整设备规范");}
            SetScrollHeight(y+10);
        }
        void RenderCompletionPaper(FactorySession s)
        {
            _surface.gameObject.SetActive(false);var paper=Sheet.GetComponent<UnityEngine.UI.Image>();paper.enabled=true;paper.color=new Color32(240,240,244,255);
            Place(Sheet,390,257,820,386);Place(OrderCard,0,0,820,386);
            _kicker.font=_skin.Body;_kicker.color=Red;_kicker.text="订单验收 / 001";Place(_kicker.rectTransform,37,39,746,24);
            _title.font=_skin.BodyBold;_title.fontSize=42;_title.color=Ink;_title.text="订单已完成";Place(_title.rectTransform,37,64,746,62);
            Place(_scrollClip,37,125,746,177);Place(_content,0,0,746,177);Place(_replicaCopy,0,0,746,177);
            var count=Copy("30/30",0,0,746,150,145,Red);count.font=_skin.Display;count.alignment=TMPro.TextAlignmentOptions.MidlineLeft;
            var text=Copy("30份实验套件已完整交付。共验收 "+(s.Model.Accepted+s.Model.Rejected)+" 份，其中 "+s.Model.Rejected+" 份未通过。",0,151,746,26,14,Ink);text.font=_skin.Body;
            _footer.gameObject.SetActive(true);Place(_footer,37,312,746,38);
            foreach(Transform child in _footer)if(child.name=="Rule")child.gameObject.SetActive(false);
            Visible("action",true);Visible("secondary",true);Visible("close",false);
            PositionButton("action",622,0,124,37,14);PositionButton("secondary",490,0,124,37,14);
            Caption("action","继续观察");Caption("secondary","重新调试");
            foreach(var id in new[]{"action","secondary"}){_captions[id].font=_skin.Body;_captions[id].color=id=="action"?Color.white:Ink;}
            SetScrollHeight(177);
        }
    }
}

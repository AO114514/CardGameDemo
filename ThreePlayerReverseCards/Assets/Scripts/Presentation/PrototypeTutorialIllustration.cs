using UnityEngine;
using UnityEngine.UI;
using static ReverseCards.Presentation.GreyboxLayout;

namespace ReverseCards.Presentation
{
    internal static class PrototypeTutorialIllustration
    {
        /// <summary>按原型九页规则说明生成独立的图示，不读取或修改实际对局。</summary>
        /// <param name="root">教程图示区域。</param><param name="font">界面字体。</param><param name="page">从一开始的教程页码。</param>
        public static void Render(RectTransform root,Font font,int page)
        {
            for(int i=root.childCount-1;i>=0;i--)
            {
                GameObject old=root.GetChild(i).gameObject;old.SetActive(false);Object.Destroy(old);
            }
            Image backdrop=Background(Rect(root,"TutorialBackdrop",Vector2.zero,Vector2.one),Color.white);
            PrototypeArtCatalog.Apply(backdrop,"Backgrounds/table");
            switch(page)
            {
                case 1:
                    Group(root,font,.08f,.34f,.51f,.97f,PrototypeLocale.Text("left")+" · "+PrototypeLocale.Text("handCount",5),"Avatars/fox");
                    Group(root,font,.37f,.63f,.51f,.97f,PrototypeLocale.Text("human")+" · "+PrototypeLocale.Text("t1Goal"),"Avatars/cat");
                    Group(root,font,.66f,.92f,.51f,.97f,PrototypeLocale.Text("right")+" · "+PrototypeLocale.Text("handCount",5),"Avatars/bear");
                    Group(root,font,.15f,.58f,.075f,.51f,PrototypeLocale.Text("t1Slots"),"UI/slot_empty","UI/slot_empty","UI/slot_empty");
                    Group(root,font,.63f,.88f,.075f,.51f,PrototypeLocale.Text("t1Deck"),"Cards/back");break;
                case 2:
                    Group(root,font,.04f,.25f,.13f,.86f,PrototypeLocale.Text("t2Draw"),"Cards/back");
                    Arrow(root,font,.27f,.34f);
                    Group(root,font,.36f,.55f,.13f,.86f,PrototypeLocale.Text("t2Deploy")+"\n"+PrototypeLocale.Text("t2DeployDetail"),"UI/slot_deploy");
                    Group(root,font,.56f,.75f,.13f,.86f,PrototypeLocale.Text("t2Attack")+"\n"+PrototypeLocale.Text("t2AttackDetail"),"Cards/spades_K","Cards/hearts_7");
                    Group(root,font,.76f,.96f,.13f,.86f,PrototypeLocale.Text("t2Pass")+"\n"+PrototypeLocale.Text("t2PassDetail"),"UI/button_primary");break;
                case 3:
                    Group(root,font,.06f,.29f,.08f,.92f,PrototypeLocale.Text("t3Select"),"Cards/hearts_8");Arrow(root,font,.29f,.36f);
                    Group(root,font,.36f,.67f,.08f,.92f,PrototypeLocale.Text("t3Slot"),"UI/slot_deploy","UI/slot_deploy");Arrow(root,font,.67f,.74f);
                    Group(root,font,.74f,.94f,.08f,.92f,PrototypeLocale.Text("t3Done"),"Cards/hearts_8");break;
                case 4:
                    Group(root,font,.04f,.24f,.19f,.94f,PrototypeLocale.Text("t4Own"),"Cards/spades_K");Arrow(root,font,.24f,.31f);
                    Group(root,font,.32f,.53f,.19f,.94f,PrototypeLocale.Text("t4Valid"),"Cards/hearts_7");
                    Group(root,font,.54f,.74f,.19f,.94f,PrototypeLocale.Text("t4Same"),"Cards/clubs_5");
                    Group(root,font,.75f,.95f,.19f,.94f,PrototypeLocale.Text("t4Stronger"),"Cards/diamonds_A");
                    Caption(root,font,PrototypeLocale.Text("t4Caption"),.06f,.20f);break;
                case 5:
                    Group(root,font,.05f,.28f,.23f,.90f,"2 < … < A", "UI/order_normal");Arrow(root,font,.28f,.35f);
                    Group(root,font,.35f,.65f,.23f,.90f,PrototypeLocale.Text("t5Equal"),"Cards/hearts_8","Cards/clubs_8");Arrow(root,font,.65f,.72f);
                    Group(root,font,.72f,.95f,.23f,.90f,"2 > … > A","UI/order_reversed");
                    Caption(root,font,"↻　"+PrototypeLocale.Text("reversal"),.06f,.22f);break;
                case 6:
                    Group(root,font,.04f,.34f,.08f,.92f,PrototypeLocale.Text("t6Ordinary")+"\n"+PrototypeLocale.Text("t6NoReverse"),"Cards/joker","Cards/diamonds_A");
                    Group(root,font,.35f,.65f,.08f,.92f,PrototypeLocale.Text("t6Jokers")+"\n"+PrototypeLocale.Text("t6Reverse"),"Cards/joker","Cards/joker");
                    Group(root,font,.66f,.96f,.08f,.92f,PrototypeLocale.Text("t6Forbidden")+"\n× "+PrototypeLocale.Text("t6Invalid"),"Cards/spades_A","Cards/joker");break;
                case 7:
                    Group(root,font,.08f,.32f,.21f,.95f,PrototypeLocale.Text("left")+" · "+PrototypeLocale.Text("t7Pass",1),"Avatars/fox");Arrow(root,font,.32f,.38f);
                    Group(root,font,.38f,.62f,.21f,.95f,PrototypeLocale.Text("right")+" · "+PrototypeLocale.Text("t7Pass",2),"Avatars/bear");Arrow(root,font,.62f,.68f);
                    Group(root,font,.68f,.92f,.21f,.95f,PrototypeLocale.Text("human")+" · "+PrototypeLocale.Text("skipLimit"),"Avatars/cat","UI/button_disabled");
                    Caption(root,font,PrototypeLocale.Text("t7Caption"),.06f,.21f);break;
                case 8:
                    Group(root,font,.035f,.34f,.20f,.92f,PrototypeLocale.Text("t8Full",PrototypeLocale.Text("left")),"Cards/hearts_3","Cards/diamonds_6","Cards/hearts_9");
                    Group(root,font,.35f,.65f,.20f,.92f,"× "+PrototypeLocale.Text("t8Almost"),"Cards/diamonds_2","Cards/hearts_7","Cards/diamonds_8");
                    Group(root,font,.66f,.965f,.20f,.92f,PrototypeLocale.Text("t8Full",PrototypeLocale.Text("right")),"Cards/hearts_4","Cards/diamonds_5","Cards/hearts_Q");
                    Caption(root,font,PrototypeLocale.Text("t8Caption"),.06f,.20f);break;
                case 9:
                    Group(root,font,.09f,.46f,.07f,.94f,PrototypeLocale.Text("t9Empty")+"\n"+PrototypeLocale.Text("t9Hand")+" 0　"+PrototypeLocale.Text("t9Field")+" 0","UI/slot_empty","Symbols/joker");
                    Group(root,font,.54f,.91f,.07f,.94f,PrototypeLocale.Text("t9Survivor")+"\n"+PrototypeLocale.Text("t9Active")+" 1","Avatars/cat","UI/turn_tag");break;
            }
        }

        /// <summary>在图示区域放置同组原型图片和本地化说明。</summary>
        /// <param name="root">区域根节点。</param><param name="font">字体。</param><param name="left">左边界。</param><param name="right">右边界。</param><param name="bottom">下边界。</param><param name="top">上边界。</param><param name="caption">说明文字。</param><param name="keys">美术资源键列表。</param>
        private static void Group(RectTransform root,Font font,float left,float right,float bottom,float top,string caption,params string[] keys)
        {
            RectTransform group=Rect(root,"DiagramGroup",new Vector2(left,bottom),new Vector2(right,top),3);
            for(int i=0;i<keys.Length;i++)
            {
                float width=1f/keys.Length;
                var icon=Background(Rect(group,"DiagramImage",new Vector2(i*width,.28f),new Vector2((i+1)*width,1),4),Color.white);
                PrototypeArtCatalog.Apply(icon,keys[i],true);
                // 原型导出的按钮和牌序底图不含文字，按当前语言补齐示意内容。
                string label = null;
                switch (keys[i])
                {
                    case "UI/button_primary": label = PrototypeLocale.Text("t2Pass"); break;
                    case "UI/button_disabled": label = "×"; break;
                    case "UI/order_normal": label = PrototypeLocale.Text("ascending"); break;
                    case "UI/order_reversed": label = PrototypeLocale.Text("descending"); break;
                    case "UI/turn_tag": label = "✓"; break;
                }
                if (label != null)
                {
                    var bounds = Rect(icon.transform, "DiagramBadge", new Vector2(.1f,.38f), new Vector2(.9f,.62f));
                    Text(bounds, font, label, 16).color = keys[i] == "UI/button_disabled" ? Paper : Ink;
                }
            }
            Text text=Text(Rect(group,"DiagramLabel",Vector2.zero,new Vector2(1,.30f),1),font,caption,17);text.color=Paper;text.resizeTextMinSize=10;
        }

        /// <summary>根据两个示意组之间的空间绘制流程箭头。</summary>
        /// <param name="root">区域根节点。</param><param name="font">字体。</param><param name="left">左边界。</param><param name="right">右边界。</param>
        private static void Arrow(RectTransform root,Font font,float left,float right)
        { Text arrow=Text(Rect(root,"DiagramArrow",new Vector2(left,.37f),new Vector2(right,.75f)),font,"➜",38);arrow.color=Selected; }

        /// <summary>在示意图底部呈现原型规则强调文字。</summary>
        /// <param name="root">区域根节点。</param><param name="font">字体。</param><param name="value">说明。</param><param name="bottom">下边界。</param><param name="top">上边界。</param>
        private static void Caption(RectTransform root,Font font,string value,float bottom,float top)
        { Text caption=Text(Rect(root,"DiagramCaption",new Vector2(.05f,bottom),new Vector2(.95f,top)),font,value,18);caption.color=Selected; }
    }
}

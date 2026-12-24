using UnityEngine;
using UnityEngine.UI;

namespace ReverseCards.Presentation
{
    public sealed class PlayerArea : MonoBehaviour
    {
        [SerializeField] private Image panel;
        [SerializeField] private Image avatar;
        [SerializeField] private Text status;

        /// <summary>绑定玩家区域的面板、头像与公开状态文字。</summary>
        /// <param name="background">玩家背景图像。</param>
        /// <param name="portrait">玩家头像。</param>
        /// <param name="label">公开状态文字。</param>
        public void Configure(Image background, Image portrait, Text label)
        { panel = background; avatar = portrait; status = label; }

        /// <summary>应用回合高亮和淘汰状态，而不改变玩家逻辑状态。</summary>
        /// <param name="value">公开的玩家状态文字。</param>
        /// <param name="current">是否为当前行动座位。</param>
        /// <param name="eliminated">是否已经判负。</param>
        public void Render(string value, bool current, bool eliminated)
        {
            panel.color = gameObject.name=="Player_Human" ? new Color32(32,56,75,255) : GreyboxLayout.Panel;
            var outline = panel.GetComponent<Outline>();
            if(outline==null)outline=panel.gameObject.AddComponent<Outline>();
            outline.effectColor=current?GreyboxLayout.Selected:new Color32(83,123,131,255); outline.effectDistance=new Vector2(3,-3);
            var group=GetComponent<CanvasGroup>(); if(group==null)group=gameObject.AddComponent<CanvasGroup>(); group.alpha=eliminated ? .56f : 1f;
            avatar.color = eliminated ? new Color(0.45f, 0.45f, 0.45f) : Color.white;
            status.text = value;
        }
    }
}

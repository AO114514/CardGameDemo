using UnityEngine;
using UnityEngine.UI;

namespace ReverseCards.Presentation
{
    public sealed class ActionPanel : MonoBehaviour
    {
        [SerializeField] private Button skip;
        [SerializeField] private Button cancel;
        [SerializeField] private Text hint;

        /// <summary>关联操作按钮和上阵、攻击提示文字。</summary>
        /// <param name="skipButton">跳过按钮。</param>
        /// <param name="cancelButton">取消按钮。</param>
        /// <param name="hintLabel">当前操作提示。</param>
        public void Configure(Button skipButton, Button cancelButton, Text hintLabel)
        { skip = skipButton; cancel = cancelButton; hint = hintLabel; }

        /// <summary>同步当前合法操作及文字反馈。</summary>
        /// <param name="canSkip">是否允许跳过。</param>
        /// <param name="canCancel">是否允许取消选择。</param>
        /// <param name="skipText">跳过按钮的文字。</param>
        /// <param name="hintText">上阵或攻击等操作提示。</param>
        public void Render(bool canSkip, bool canCancel, string skipText, string hintText)
        {
            skip.interactable = canSkip;
            cancel.interactable = canCancel;
            PrototypeArtCatalog.Apply(skip.image,canSkip?"UI/button_primary":"UI/button_disabled");
            ColorBlock colors=skip.colors; colors.disabledColor=Color.white; skip.colors=colors;
            Text label = skip.GetComponentInChildren<Text>();
            label.text = skipText;
            label.color = canSkip ? GreyboxLayout.Ink : Color.white;
            hint.text = hintText;
        }
    }
}

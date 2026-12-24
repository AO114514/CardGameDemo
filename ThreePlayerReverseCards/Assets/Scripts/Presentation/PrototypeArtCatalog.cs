using System;
using System.Collections.Generic;
using ReverseCards.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ReverseCards.Presentation
{
    public sealed class PrototypeArtCatalog : ScriptableObject
    {
        [Serializable] private sealed class Entry { public string key; public Sprite sprite; }
        [SerializeField] private Entry[] entries;
        private static Dictionary<string,Sprite> lookup;

        /// <summary>查询原型美术资源，缺失时立即报告具体资源名。</summary>
        /// <param name="key">资源目录相对路径，不含扩展名。</param><returns>对应精灵。</returns>
        public static Sprite Get(string key)
        {
            if(lookup==null)
            {
                var catalog=Resources.Load<PrototypeArtCatalog>("PrototypeArtCatalog");
                if(catalog==null)throw new InvalidOperationException("缺少原型美术目录。");
                lookup=new Dictionary<string,Sprite>();
                foreach(Entry entry in catalog.entries)lookup.Add(entry.key,entry.sprite);
            }
            if(!lookup.TryGetValue(key,out Sprite sprite)||sprite==null)throw new InvalidOperationException($"缺少原型美术：{key}");
            return sprite;
        }

        /// <summary>按公开牌面属性查找完整牌面图，两张 Joker 共用同一资源。</summary>
        /// <param name="card">允许显示的实体牌。</param><returns>完整牌面精灵。</returns>
        public static Sprite CardFace(Card card)
        {
            if(card.IsJoker)return Get("Cards/joker");
            string rank=card.Rank==Rank.Jack?"J":card.Rank==Rank.Queen?"Q":card.Rank==Rank.King?"K":card.Rank==Rank.Ace?"A":((int)card.Rank).ToString();
            return Get($"Cards/{card.Suit.ToString().ToLowerInvariant()}_{rank}");
        }

        /// <summary>设置原型 PNG 精灵，保留其原始颜色、透明度与可选的宽高比例。</summary>
        /// <param name="image">目标图像。</param><param name="key">资源键。</param><param name="preserveAspect">是否保持原始比例。</param>
        public static void Apply(Image image,string key,bool preserveAspect=false)
        { image.sprite=Get(key); image.type=Image.Type.Simple; image.color=Color.white; image.preserveAspect=preserveAspect; }
    }
}

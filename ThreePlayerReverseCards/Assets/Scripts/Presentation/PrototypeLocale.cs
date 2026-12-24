using System;
using System.Collections.Generic;
using UnityEngine;

namespace ReverseCards.Presentation
{
    public static class PrototypeLocale
    {
        [Serializable] private sealed class Entry { public string key; public string[] values; }
        [Serializable] private sealed class Catalog { public Entry[] entries; }
        private static Dictionary<string,string[]> entries;
        public static int Current { get; private set; }

        /// <summary>切换原型已有的三种语言。</summary><param name="index">语言索引。</param>
        public static void Select(int index) => Current=Mathf.Clamp(index,0,2);

        /// <summary>从原型翻译表获取当前语言的格式化文本。</summary>
        /// <param name="key">原型翻译键。</param><param name="values">文本占位符。</param><returns>当前语言文本。</returns>
        public static string Text(string key,params object[] values)
        {
            if(entries==null)
            {
                entries=new Dictionary<string,string[]>();
                TextAsset source=Resources.Load<TextAsset>("PrototypeTranslations");
                if(source!=null) foreach(Entry entry in JsonUtility.FromJson<Catalog>(source.text).entries)entries[entry.key]=entry.values;
            }
            return entries.TryGetValue(key,out string[] row)?string.Format(row[Current],values):key;
        }

        /// <summary>翻译原型中没有的菜单固定文字。</summary><param name="chinese">中文。</param><param name="english">英文。</param><param name="japanese">日文。</param><returns>当前语言文字。</returns>
        public static string Choose(string chinese,string english,string japanese)=>Current==1?english:Current==2?japanese:chinese;
    }
}

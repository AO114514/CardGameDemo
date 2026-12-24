using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ReverseCards.Debugging
{
    internal static class TableArtBuilder
    {
        /// <summary>生成可九宫格拉伸的圆角面板与卡片底图。</summary>
        /// <returns>导入后的圆角精灵。</returns>
        public static Sprite Rounded()
        {
            return Save("Assets/Art/UI/Rounded.png", 96, 96, (x, y) =>
            {
                float dx = Mathf.Max(Mathf.Abs(x) - 0.69f, 0);
                float dy = Mathf.Max(Mathf.Abs(y) - 0.69f, 0);
                float edge = Mathf.Sqrt(dx * dx + dy * dy);
                if (edge > 0.30f) return Color.clear;
                return edge > 0.24f || Mathf.Abs(x) > 0.94f || Mathf.Abs(y) > 0.94f ? new Color(0.72f, 0.76f, 0.82f) : Color.white;
            }, new Vector4(18, 18, 18, 18));
        }

        /// <summary>生成深青色桌布与低对比度菱形纹理。</summary>
        /// <returns>桌面背景精灵。</returns>
        public static Sprite Table()
        {
            return Save("Assets/Art/Backgrounds/Table.png", 512, 288, (x, y) =>
            {
                float distance = Mathf.Clamp01(Mathf.Sqrt(x*x*.55f+(y-.44f)*(y-.44f)*.38f));
                Color color = Color.Lerp(new Color32(46,120,109,255),new Color32(32,76,87,255),distance);
                float edge=Mathf.Max(Mathf.Abs(x),Mathf.Abs(y));
                if(edge>.955f&&edge<.966f&&Mathf.Repeat((Mathf.Abs(x)>.955f?y:x)*18,1)<.52f)
                    color=Color.Lerp(color,new Color32(178,210,180,255),.26f);
                return color;
            });
        }

        /// <summary>制作带金色边框、对称花纹的卡背。</summary>
        /// <returns>不含任何牌面信息的卡背精灵。</returns>
        public static Sprite CardBack()
        {
            return Save("Assets/Art/Cards/CardBack.png", 128, 176, (x, y) =>
            {
                float edge = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y));
                if (Mathf.Sqrt(Mathf.Pow(Mathf.Max(Mathf.Abs(x) - 0.81f, 0), 2) + Mathf.Pow(Mathf.Max(Mathf.Abs(y) - 0.86f, 0), 2)) > 0.15f) return Color.clear;
                if (edge > 0.88f || (edge>.74f && edge<.78f)) return new Color32(245,219,164,255);
                if (Mathf.Sqrt(Mathf.Abs(x)/.58f)+Mathf.Sqrt(Mathf.Abs(y)/.58f)<1) return new Color32(255,227,161,255);
                return Mathf.Repeat((x+y)*4,1)<.5f ? new Color32(128,113,184,255) : new Color32(118,101,173,255);
            });
        }

        /// <summary>制作网页原型的半透明虚线空场位。</summary><returns>空位精灵。</returns>
        public static Sprite EmptySlot()
        {
            return Save("Assets/Art/Cards/EmptySlot.png",82,114,(x,y)=>
            {
                float edge=Mathf.Max(Mathf.Abs(x),Mathf.Abs(y));
                float dx=Mathf.Max(Mathf.Abs(x)-.77f,0),dy=Mathf.Max(Mathf.Abs(y)-.82f,0);
                if(Mathf.Sqrt(dx*dx+dy*dy)>.20f)return Color.clear;
                if(edge>.88f&&Mathf.Repeat((Mathf.Abs(x)>.88f?y:x)*9,1)<.63f)return new Color32(140,179,170,140);
                return new Color32(22,63,75,99);
            });
        }

        /// <summary>绘制与原型语言入口一致的地球仪轮廓。</summary><returns>透明背景的地球仪精灵。</returns>
        public static Sprite Globe()
        {
            return Save("Assets/Art/UI/Globe.png",64,64,(x,y)=>
            {
                float circle=Mathf.Sqrt(x*x+y*y),meridian=Mathf.Sqrt(x*x/.28f+y*y);
                return (Mathf.Abs(circle-.78f)<.045f||Mathf.Abs(meridian-.78f)<.04f||Mathf.Abs(y)<.04f&&Mathf.Abs(x)<.78f)?Color.white:Color.clear;
            });
        }

        /// <summary>生成黑桃、梅花、红桃、方块和 Joker 的五枚独立图标。</summary>
        /// <returns>与卡牌花色枚举一致顺序的精灵数组。</returns>
        public static Sprite[] Suits()
        {
            string[] names = { "Spade", "Club", "Heart", "Diamond", "Joker" };
            var sprites = new Sprite[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                sprites[i] = Save($"Assets/Art/Cards/{names[i]}.png", 96, 96, (x, y) => IsSuit(index, x, y) ? Color.white : Color.clear);
            }
            return sprites;
        }

        /// <summary>以基础几何曲线定义五枚图标的轮廓。</summary>
        /// <param name="index">图标序号。</param>
        /// <param name="x">归一化横坐标。</param>
        /// <param name="y">归一化纵坐标。</param>
        /// <returns>像素是否落在图标内部。</returns>
        private static bool IsSuit(int index, float x, float y)
        {
            if (index == 3) return Mathf.Abs(x) + Mathf.Abs(y) < 0.83f;
            if (index == 4)
            {
                float angle = Mathf.Atan2(y, x);
                return Mathf.Sqrt(x * x + y * y) < 0.47f + 0.24f * Mathf.Cos(5 * angle - Mathf.PI / 2);
            }
            if (index == 1) return Circle(x, y, 0, 0.34f, 0.34f, 0.34f) || Circle(x, y, -0.31f, -0.05f, 0.34f, 0.34f) ||
                Circle(x, y, 0.31f, -0.05f, 0.34f, 0.34f) || (y < -0.11f && y > -0.73f && Mathf.Abs(x) < 0.10f + (-y) * 0.20f);
            float vertical = index == 0 ? -y + 0.08f : y;
            bool heart = Circle(x, vertical, -0.30f, 0.26f, 0.39f, 0.39f) || Circle(x, vertical, 0.30f, 0.26f, 0.39f, 0.39f) ||
                (vertical < 0.25f && vertical > -0.78f && Mathf.Abs(x) < (vertical + 0.78f) * 0.67f);
            return heart || (index == 0 && y < -0.13f && y > -0.72f && Mathf.Abs(x) < 0.08f + (-y) * 0.25f);
        }

        /// <summary>制作猫、狐狸与熊三个圆形卡通头像。</summary>
        /// <returns>按真人、左侧及右侧排列的头像精灵。</returns>
        public static Sprite[] Avatars()
        {
            string[] names = { "Cat", "Fox", "Bear" };
            Color[] fur = { new Color32(255, 184, 95, 255), new Color32(237, 118, 64, 255), new Color32(157, 101, 81, 255) };
            Color[] backgrounds = { new Color32(173, 231, 211, 255), new Color32(255, 214, 145, 255), new Color32(216, 196, 251, 255) };
            var sprites = new Sprite[3];
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                sprites[i] = Save($"Assets/Art/Avatars/{names[i]}.png", 128, 128, (x, y) => Avatar(index, x, y, fur[index], backgrounds[index]));
            }
            return sprites;
        }

        /// <summary>按动物特征绘制耳朵、脸部、眼睛和口鼻。</summary>
        /// <param name="index">动物类型。</param>
        /// <param name="x">横坐标。</param>
        /// <param name="y">纵坐标。</param>
        /// <param name="fur">毛色。</param>
        /// <param name="background">头像底色。</param>
        /// <returns>头像像素颜色。</returns>
        private static Color Avatar(int index, float x, float y, Color fur, Color background)
        {
            if (!Circle(x, y, 0, 0, 0.98f, 0.98f)) return Color.clear;
            bool ear = index == 2 ? Circle(x, y, 0.51f, 0.48f, 0.27f, 0.27f) || Circle(x, y, -0.51f, 0.48f, 0.27f, 0.27f) :
                y > 0.18f && y < 0.83f && Mathf.Abs(Mathf.Abs(x) - 0.48f) < (0.83f - y) * 0.49f;
            bool head = Circle(x, y, 0, -0.10f, 0.68f, 0.57f);
            if (!head && !ear) return background;
            if (head && (Circle(x, y, -0.25f, 0.03f, 0.077f, 0.11f) || Circle(x, y, 0.25f, 0.03f, 0.077f, 0.11f))) return new Color32(49, 37, 45, 255);
            if (head && Circle(x, y, 0, -0.24f, 0.12f, 0.07f)) return new Color32(91, 54, 63, 255);
            if (head && Circle(x, y, 0, -0.31f, 0.34f, 0.20f)) return new Color32(255, 232, 201, 255);
            return fur;
        }

        /// <summary>判断坐标是否位于指定椭圆内部。</summary>
        /// <param name="x">横坐标。</param><param name="y">纵坐标。</param>
        /// <param name="cx">中心横坐标。</param><param name="cy">中心纵坐标。</param>
        /// <param name="rx">横向半径。</param><param name="ry">纵向半径。</param>
        /// <returns>位于轮廓内部时为真。</returns>
        private static bool Circle(float x, float y, float cx, float cy, float rx, float ry) =>
            Mathf.Pow((x - cx) / rx, 2) + Mathf.Pow((y - cy) / ry, 2) <= 1;

        /// <summary>将程序化图形保存为 Unity 可引用的精灵并保留既有资源编号。</summary>
        /// <param name="path">资源路径。</param><param name="width">宽度。</param><param name="height">高度。</param>
        /// <param name="pixel">计算归一化坐标颜色的函数。</param><param name="border">九宫格边界。</param>
        /// <returns>已经导入的精灵。</returns>
        private static Sprite Save(string path, int width, int height, Func<float, float, Color> pixel, Vector4 border = default)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var colors = new Color[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++) colors[y * width + x] = pixel(2f * x / (width - 1) - 1, 2f * y / (height - 1) - 1);
            texture.SetPixels(colors);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = border;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}

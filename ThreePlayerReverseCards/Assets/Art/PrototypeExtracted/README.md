# Prototype 美术拆分资源

界面、图标和卡背由 `Prototype/export-art.cjs` 基于仓库原型渲染。52 张普通牌与通用 Joker 来自用户提供的 `a684f-main.zip`。现有 Unity 场景和玩法说明通过 `Assets/Resources/PrototypeArtCatalog.asset` 引用这些精灵。

原始 PNG 尺寸为 500 × 726，导入时更名并按比例缩放到带透明边距的 298 × 410 画布。两张实体 Joker 共用包内 black_joker 图案。压缩包没有卡背，恢复本项目原有卡背及小卡背。随包提供的 MIT 许可证及来源声明位于 `Assets/StreamingAssets/ThirdPartyNotices/PlayingCards-MIT.txt` 与 `PlayingCards-NOTICE.txt`。原许可证版权年份及姓名仍为占位符，需确认权利来源后公开发布。重新导出时会保留这些普通牌和 Joker PNG。

| 类别 | PNG 数量 | 内容 |
|---|---:|---|
| Cards | 55 | 52 张普通牌、1 张通用 Joker、完整卡背及小卡背 |
| Symbols | 5 | 四种花色及 Joker 图标 |
| Avatars | 3 | 猫、狐狸、熊头像，含原型头像框 |
| UI | 21 | 品牌、地球仪、场位及高亮、按钮、玩家面板、牌序、提示标记、弹窗、弃牌槽与冲击环 |
| Backgrounds | 2 | 带花色装饰的完整牌桌、外围背景 |
| 合计 | 86 | `manifest.json` 列出文件及像素尺寸 |

两个实体 Joker 共用同一张美术，普通牌不需要制作不同规则逻辑。除外围背景外，PNG 均保留透明像素及原型阴影边距。动画为静态素材拆分，时序仍由表现层实现。部分图标和头像来自本机浏览器使用的系统字体（包括彩色 Emoji）；这些是原型视觉参考，不应未经字体许可核验直接作为可商用美术发布。

重新导出：在项目根目录执行 `node --experimental-websocket Prototype/export-art.cjs`，再在 Unity 中选择 `Reverse Cards > Import Prototype Art`。可设置 `CHROME_PATH` 指定 Chromium 可执行文件。

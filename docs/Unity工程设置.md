# Unity 工程设置

## 工程信息

- 工程目录：`ThreePlayerReverseCards`
- Unity：`2022.3.62f3`
- 模板：2D Core
- 渲染管线：Built-in Render Pipeline
- 首发验证平台：Windows 桌面端
- 设计分辨率：1920 × 1080，横屏

Unity 2022.3 是 LTS 系列。开发期间应固定使用 `2022.3.62f3`，不要由不同成员自行升级小版本。需要升级时，应单独提交升级产生的 `Packages` 和 `ProjectSettings` 变更，并重新执行规则及场景测试。

## 已确认设置

在 Unity 中通过 `Edit > Project Settings` 检查以下设置。

### Editor

- Version Control Mode：`Visible Meta Files`
- Asset Serialization Mode：`Force Text`
- Line Endings For New Scripts：`OS Native`

前两项当前已经正确。移动或删除 Unity 资源时必须同时处理对应的 `.meta` 文件；在 Unity 编辑器内操作资源最稳妥。

### Player / Resolution and Presentation

- Default Screen Width：`1920`
- Default Screen Height：`1080`
- Fullscreen Mode：`Windowed`
- Resizable Window：开启
- Run In Background：Demo 阶段可关闭

窗口模式便于开发时同时查看 Console、测试日志和规则文档。正式发布前可再决定默认全屏方式。

### Player / Other Settings

- Active Input Handling：`Input Manager (Old)`
- Api Compatibility Level：保持项目默认值
- Scripting Backend：Windows Demo 保持 `Mono`
- Target Architectures：`x86_64`

当前工程使用旧 Input Manager。首版只有 uGUI 点击交互，不需要为了鼠标和按钮操作引入新 Input System。若以后加入手柄或复杂快捷键，再迁移并单独测试 EventSystem。

### Quality

卡牌 Demo 不需要多个质量档位。开发期保留一个桌面质量档即可，并关闭不使用的高成本效果。不要在规则原型阶段引入后处理。

### Graphics

当前使用 Built-in Render Pipeline，符合以 Canvas/uGUI 为主的项目需求。不需要切换到 URP；切换渲染管线会带来材质转换和额外项目配置，但不会改善规则 Demo 的核心功能。

## Canvas 基准

创建游戏界面 Canvas 后设置：

- Render Mode：`Screen Space - Overlay`
- Canvas Scaler / UI Scale Mode：`Scale With Screen Size`
- Reference Resolution：`1920 × 1080`
- Screen Match Mode：`Match Width Or Height`
- Match：`0.5`

所有主要区域使用 Anchor 布局，不以绝对坐标适配不同窗口尺寸。

## 场景规划

第四阶段已将模板场景整理为 `Assets/Scenes/Game.unity`：

1. 已通过 Unity 资源管理接口重命名，保留原 `.meta` GUID。
2. 首个 Demo 暂时只维护这一张场景。
3. `Game.unity` 是 Build Settings 中第 0 个启用场景。
4. 等需要主菜单或全局初始化时，再增加 `Bootstrap.unity`。

## 包管理建议

当前模板已经包含首版所需的：

- `com.unity.ugui`
- `com.unity.textmeshpro`
- `com.unity.test-framework`
- Visual Studio 和 Rider IDE 集成

模板同时包含 Visual Scripting、Timeline、2D Animation、Tilemap、SpriteShape、PSD Importer 等功能。目前不依赖这些功能。第一阶段先不删除，等灰盒 Demo 可以稳定构建后，再通过 Package Manager 逐项移除并验证，避免一次性改变包依赖。

首版不安装 DOTween、Addressables、联网框架、依赖注入框架或 AI 插件。

## 版本控制范围

应提交：

- `Assets/` 及全部 `.meta`
- `Packages/manifest.json`
- `Packages/packages-lock.json`
- `ProjectSettings/`
- 根目录 `docs/`

不应提交：

- `Library/`
- `Temp/`
- `Logs/`
- `UserSettings/`
- 自动生成的 `.csproj` 和 `.sln`

根目录 `.gitignore` 已配置这些规则。

## 下一步工程工作

纯 C# 规则核心、AI 策略、主 Canvas、EventSystem、三人桌面及正式卡牌表现、事件动画和基础对局交互已经完成。打开 `Game.unity` 进入 Play Mode 后，从主菜单选择“新游戏”即可体验真人与两名 AI 的完整对局；局中可返回菜单暂停并继续。

第五阶段的音效播放接口已接入，实际音效剪辑仍待导入；完成后按制作手册第六阶段开发日志、调试和本地设置，继续维护 EditMode 与 PlayMode 测试。


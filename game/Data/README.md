# 图鉴数据

本目录的数据由旧版 `vue3-ts-game` 原型迁移而来，并转换为 Godot 可直接读取的 JSON：

- `sects.json`：15 个门派。
- `gongfa.json`：923 门功法。
- `wiki/shaolin-gongfa-parameters.json`：少林派 47 门功法的灰机 Wiki 参数校准层，包含发挥需求、占格、修炼与战斗参数；其中 46 门已由当前版详情页或 `Data:CombatSkill` 原始字段校准，`大翻腾术` 暂保留为待校准项。
- `items.json`：1444 件物品。
- `crafts.json`：16 类技艺、144 本技艺书。

游戏中的“江湖图鉴”直接读取这些文件。后续可以继续补充来源、解锁条件和版本字段，而无需改动界面结构。

旧原型的大部分资料整理自[太吾绘卷灰机 Wiki](https://taiwu.huijiwiki.com/)，门派字段主要参考其[门派页面](https://taiwu.huijiwiki.com/wiki/门派)。JSON 顶层保留了 `reference` 字段，方便后续校对来源与版本差异。

少林派参数已于 2026-09-12 依据[功法一览](https://taiwu.huijiwiki.com/wiki/功法一览?filter-gongfa=v1:少林派)及各功法当前版详情页重新校准。`gongfa.json` 保存游戏运行需要的正确占格和发挥需求，校准层保留图鉴展示所需的更多原始参数与来源链接。

# 图鉴数据

本目录的数据由旧版 `vue3-ts-game` 原型迁移而来，并转换为 Godot 可直接读取的 JSON：

- `sects.json`：15 个门派。
- `gongfa.json`：923 门功法。
- `items.json`：1444 件物品。
- `crafts.json`：16 类技艺、144 本技艺书。

游戏中的“江湖图鉴”直接读取这些文件。后续可以继续补充来源、解锁条件和版本字段，而无需改动界面结构。

旧原型的大部分资料整理自[太吾绘卷灰机 Wiki](https://taiwu.huijiwiki.com/)，门派字段主要参考其[门派页面](https://taiwu.huijiwiki.com/wiki/门派)。JSON 顶层保留了 `reference` 字段，方便后续校对来源与版本差异。

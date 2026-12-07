# 美术源文件（ArtSource）

衣服、头饰、建筑、道具、人物的 512×512 母版与 PSD 源文件，供整合进 `Textures/` 使用。

## 目录

| 目录 | 内容 |
| --- | --- |
| `衣服道具/` | 15 件衣服 + 道具图标，512×512 母版，附 `衣服.psd`、`道具.psd`（33 个文件） |
| `衣服头饰侧后视图/` | 12 件衣服/头饰的**侧面与背面**视图（后 / 左），附 `衣服.psd`（25 个文件） |
| `建筑武器/` | 12 座建筑 + 人物各部位（身体/头发/脸），附 `建筑.psd`、`人物.psd`（27 个文件） |
| `金属锭/` | 精灵钢 / 秘银 / 精金 三档金属锭，各 3 级（9 个文件） |

> 游戏内实际使用的贴图在 `Textures/`，多为 128×128 并按体型/朝向拆分；这里放的是母版，方便后续裁切与改色。

## 已整合进 Textures/ 的文件

| 源文件 | 对应游戏贴图 |
| --- | --- |
| `建筑武器/建筑_10魔导传送门.png` | `Textures/Buildings/TeleportGate.png` |
| `建筑武器/建筑_11入定蒲团.png` | `Textures/Buildings/TranceCushion.png` |
| `建筑武器/建筑_12灵木灯台.png` | `Textures/Buildings/RitualLivingwoodLamp.png` |
| `建筑武器/建筑_13精灵仪式雕像.png` | `Textures/Buildings/RitualElvenStatue.png` |
| `建筑武器/建筑_14残破的传送门.png` | `Textures/Buildings/TeleportGateBroken.png` |
| `建筑武器/建筑_1魔源电池.png` | `Textures/Buildings/ManaBattery.png` |
| `建筑武器/建筑_2燃木魔源炉（拆.png` | `Textures/Buildings/ManaFurnace.png` |
| `建筑武器/建筑_3灵木共鸣石阵.png` | `Textures/Buildings/ManaGrove.png` |
| `建筑武器/建筑_5T1 木石祭坛.png` | `Textures/Buildings/RitualAltar.png` |
| `建筑武器/建筑_6T2 活木祭坛.png` | `Textures/Buildings/RitualAltarLivingWood.png` |
| `建筑武器/建筑_7T3 星辉祭坛.png` | `Textures/Buildings/RitualAltarStarlight.png` |

共 94 个源文件，其中 11 个与 `Textures/` 中现有贴图完全一致（已整合），其余为新增或待裁切母版。

## 说明

- 服装母版为 512×512 单张，游戏内需要按 `_Male/_Female/_Thin/_Hulk/_Fat` × `_south/_north/_east` 拆分缩放（见 `AGENTS.md` 服装贴图规则）。
- `衣服头饰侧后视图/` 里的 `后` / `左` 分别对应 `_north` / `_east`（`_west` 由 `_east` 镜像）。
- `屏幕截图 2026-11-29 *.png` 是临时截图，仅作参考，可直接删除。
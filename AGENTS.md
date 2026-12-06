# Whisper of the Forest · 开发规则

设定与施工路线以 Obsidian `环世界模组-森林的低语/` 为准；原版 RimWorld 1.7 行为先查 `../Graphify/native/source/`（图谱 `project_path=…/Moddev/Graphify`）。

## 范围与边界

- 只实现用户明确批准的内容；修一个缺陷只改该缺陷，不得通过隐藏或删除已有功能/视效“修好”缺陷。
- 存档兼容：删功能或改类名/换实现做干净破坏性变更（不留旧路径 fallback）；仅扩展已有组件字段时补齐读档兼容。废弃功能连同 Def、代码、贴图、词条一起删。
- 数值与符文兼容规则（`compatibleAugments`/`excludesAugments`）只在 XML 定义，统一走 `SpellCompiler.CanAppend`；仅在真实输入边界（`ConfigErrors`、UI/命令、读档、第三方回调）校验与容错，内部信任契约、禁止 `??` 静默回退或无依据判空。
- 法术只发视效请求，表现归视效 Def；1.7 带 `{0}` 文本用 `string.Format(key.Translate(), args)`；日志统一走 `WotfLog`（已由 `check-defs` 强检）。
- `build.ps1` / `check-defs.ps1` 报错须查根因，严禁放宽或删规则；不自发 commit、push、发布，不启动或关闭 RimWorld 进程（用户要求启动时禁用 `-mod=`，终端用 `Invoke-CimMethod Win32_Process Create`）。

## 验证与汇报

按顺序执行（RimWorld 运行中改跑 `Tools/build.ps1 -Verify` 并注明 DLL 未更新、离线测试未运行）：

- `pwsh -File Tools/build.ps1` → `0 警告 0 错误`
- `pwsh -File Tools/check-defs.ps1` → `Summary: 0 failed`
- `pwsh -File Tools/test-offline.ps1` → `SUMMARY ... failed=0`（只用真实 `DefDatabase` 测跨模块交接与纯规则，不写 Mock/Shims/游戏内探针）

汇报须含：一句话结果、改动文件清单、三条命令原始输出摘要；实机表现写「未验证，待用户看」。

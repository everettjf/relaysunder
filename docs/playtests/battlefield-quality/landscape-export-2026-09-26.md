# 景观实际资源包加载 — 2026-09-26

macOS Local Test 预设导出 PCK 后，在空白项目中挂载并读取景观资源成功，退出码 0。此项证明当前导出包的景观依赖完整；不代表完整 `.app`、Windows 可执行文件、前台画面或性能通过。

## 修改与验证范围

- macOS、Windows 的 include_filter 显式列出运行时 FileAccess 读取的 `trees.json` 和 `buildings.json`。
- `verify_landscape_assets.py` 检查各预设包含两份元数据且未排除；原有 18 树木帧、128 建筑帧与原始 alpha 遮挡校验全部通过。
- 新增 `tools/verify_landscape_pack.gd`。启动目录只含空白 project.godot，挂载前确认景观资源不存在，再加载 PCK 中的 JSON、纹理与 BitMap，核对尺寸及非空遮挡。
- 负向检查：在源码项目运行检查器，按预期退出 1，报告源码回退会使检查失效。

未运行修改前的导出对照。显式筛选补强打包契约，但不能据此断言旧预设必定漏包；Godot 的资源导入也可能收录 JSON。

## 实际命令与结果

引擎：Godot 4.7.2 stable mono。仓库根目录执行：

```sh
/Applications/Godot_mono.app/Contents/MacOS/Godot --headless --path . --export-pack 'macOS Local Test' .build-cache/landscape-export-check.pck
mkdir -p .build-cache/landscape-pack-isolated
touch .build-cache/landscape-pack-isolated/project.godot
/Applications/Godot_mono.app/Contents/MacOS/Godot --headless --path .build-cache/landscape-pack-isolated --script /Users/xnu/game/ra7/tools/verify_landscape_pack.gd -- /Users/xnu/game/ra7/.build-cache/landscape-export-check.pck
```

导出和隔离加载均退出 0；导出日志无 ERROR/Error/FAILED。加载结果：

| 资源 | 读取结果 | 元数据 SHA-256（与源码一致） |
| --- | --- | --- |
| trees | 1536×768 纹理及 JSON | acf69b4fdc85d3b9a23c740dcb446beffd7cf415cf58aadf09be64c63a557e9d |
| buildings | 2048×4096 纹理及 JSON | 3d98de972a8a651e40df12bb4e3373fe892c2377b1071f4eea34ba5ab9950a31 |
| buildings-mask | 2048×4096 非空 BitMap | 原始掩码来源由景观素材校验器另行检查 |

PCK SHA-256：`be18c1673006e1152fcaeb1721c268a774510dbd059c391ae8f60a00f4616e64`。此临时包约 117 MiB，不纳入源码，也不是已签名/公证的应用候选包。没有执行签名、公证或上传。

日志：`.build-cache/landscape-export-check.log`、`.build-cache/landscape-pack-load.log`、`.build-cache/landscape-pack-source-rejection.log`。头两个是成功证据，最后一个是预期失败的负向检查。

Windows 仅检查当前预设筛选，未导出或运行 Windows 包。完整本地应用候选包与前台验收仍待完成。

# 项目 Git 版本控制

本地仓库位于 Unity 项目根目录。2026-11-23首次纳入当前可玩的七关及已验证的庭院第一关，初始分支为 `codex/project-baseline`，基线标签为 `baseline-2026-11-23`。此设置仅建立本地历史；远程仓库单独配置。

## 跟踪范围

- 保留 Assets（包含所有.meta）、Packages及锁文件、ProjectSettings、Scripts、Docs、项目规范和CI配置。
- 忽略Library、Temp、Logs、UserSettings、生成的IDE文件、系统文件、崩溃转储、本地环境与签名凭据。忽略只影响Git，不删除磁盘文件。
- 保留Packages中的蓝湖本地tgz依赖和内嵌Spine包，确保已有插件依赖一并进入基线。
- 当前单文件小于10MiB，直接使用普通Git；尚未使用LFS指针。将来加入大视频或大型二进制资源时，再统一引入Git LFS。

## 日常使用

在项目根目录执行：

```sh
git status
git diff
git switch -c codex/任务名称
git add Assets/Scripts/Game Docs
git diff --cached
git commit -m "说明这次修改"
git log --oneline --decorate -10
```

空资源目录用隐藏的.gitkeep保留，不影响Unity导入。新增或移动Unity资源时连同.meta一起提交。代码、场景、配置和对应美术应在同一逻辑提交内；每次任务开始先查看工作区状态。基线之后的修改都应保留为独立提交，方便比较和回退。

## Unity 设置与合并

项目已使用Visible Meta Files与Force Text。`.gitattributes`将PNG、字体、加密.bytes和归档标为二进制，对Unity场景、预制体等调用`unityyamlmerge`。本机Git合并驱动已指向当前Unity2022.3.62f3c1的UnityYAMLMerge；这是本地Git配置，不写入全局设置。换机器后，需要把本地`merge.unityyamlmerge.driver`设置为该机器Unity安装目录下对应的工具路径。二进制美术冲突需要选择或重新生成正确版本。

## 基线检查

```sh
git show --stat baseline-2026-11-23
git status --short
git fsck --full
```

首个提交是初始化时的完整快照，无法重建此前没有Git记录的历史版本；此前的独立验收与备份记录仍保留在Docs及原外部备份位置。

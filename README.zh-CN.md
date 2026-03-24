# OpenGame

语言 / Language: [简体中文](README.zh-CN.md) | [English](README.md)

OpenGame 是一个开源、本地优先的中文棋类/牌类游戏合集。

当前目标是 MVP Alpha：三款游戏具备可玩的核心循环，并具有可测试的规则引擎。

## 1. MVP 范围

- 平台：Windows + Android（Unity C# 目标）
- 模式：离线单机
- MVP 游戏：斗地主、象棋、升级
- 当前阶段非目标：账号系统、在线匹配、支付/商城、赛事后端

## 2. 当前实现状态

### 2.1 核心框架

已实现：
- 统一游戏生命周期接口：Init、StartMatch、ApplyAction、GetState、JudgeResult、Reset
- 通用运行时模型：action/snapshot/result/state machine
- 大厅导航循环：进入游戏 -> 游玩 -> 退出回大厅

主要文件：
- [src/Core/Interfaces/IGameModule.cs](src/Core/Interfaces/IGameModule.cs)
- [src/Core/State/GameStateMachine.cs](src/Core/State/GameStateMachine.cs)
- [src/Lobby/LobbyNavigationService.cs](src/Lobby/LobbyNavigationService.cs)

### 2.2 斗地主

已实现：
- 54 张牌模型 + 洗牌/发牌
- 牌型分类器（单张/对子/三张/顺子/炸弹/火箭等）
- 出牌校验与压制逻辑
- 完整对局循环（叫分、地主分配、出牌、计分）
- AI 难度：Easy / Normal / Hard

主要文件：
- [src/GameModules/DouDizhu/DouDizhuModule.cs](src/GameModules/DouDizhu/DouDizhuModule.cs)
- [src/AI/DouDizhu/DouDizhuEasyAi.cs](src/AI/DouDizhu/DouDizhuEasyAi.cs)
- [src/AI/DouDizhu/DouDizhuNormalAi.cs](src/AI/DouDizhu/DouDizhuNormalAi.cs)
- [src/AI/DouDizhu/DouDizhuHardAi.cs](src/AI/DouDizhu/DouDizhuHardAi.cs)

### 2.3 象棋

已实现：
- 完整棋盘模型与初始布局
- 全棋子合法走法生成
- 将军 / 将死 / 困毙 / 对脸检测
- 模块级动作处理：走子 + 认输

主要文件：
- [src/GameModules/XiangQi/XiangQiModule.cs](src/GameModules/XiangQi/XiangQiModule.cs)
- [src/GameModules/XiangQi/MoveGenerator.cs](src/GameModules/XiangQi/MoveGenerator.cs)
- [src/GameModules/XiangQi/CheckDetector.cs](src/GameModules/XiangQi/CheckDetector.cs)

### 2.4 升级

已实现：
- 108 张双副牌模型
- 主牌上下文与牌类序关系
- 出牌分类（单张/对子/拖拉机/混合）
- 跟牌与墩赢家校验
- 完整回合流程：亮主 -> 换底牌 -> 25 墩 -> 计分

主要文件：
- [src/GameModules/ShengJi/ShengJiModule.cs](src/GameModules/ShengJi/ShengJiModule.cs)
- [src/GameModules/ShengJi/ShengJiPlayClassifier.cs](src/GameModules/ShengJi/ShengJiPlayClassifier.cs)
- [src/GameModules/ShengJi/ShengJiPlayValidator.cs](src/GameModules/ShengJi/ShengJiPlayValidator.cs)

## 3. 测试状态与验证

当前基线：
- 68/68 测试通过
- 测试运行器：自定义轻量回放运行器（不依赖外部测试框架）

运行测试：

```powershell
cd tests
dotnet run
```

主要测试套件：
- [tests/DouDizhuTests.cs](tests/DouDizhuTests.cs)
- [tests/XiangQiTests.cs](tests/XiangQiTests.cs)
- [tests/ShengJiTests.cs](tests/ShengJiTests.cs)
- [tests/Week4RegressionTests.cs](tests/Week4RegressionTests.cs)

Week4 回归包含：
- 难度配置梯度检查
- Hard AI 完局能力与叫分质量回归
- 多随机种子矩阵运行
- 大厅进出稳定性循环
- 象棋合法走子压力检查

## 4. 如何记录进度（推荐）

为了后续开发更顺畅，建议采用两层记录：

1. README 作为高层状态唯一来源
- 只更新里程碑级事实：
  - 已实现模块
  - 当前测试数量（例如 68/68）
  - 最新稳定命令与基线

2. 按变更提交，保证可追溯
- 每个功能/修复一个聚焦提交
- 提交信息格式：
  - feat: 游戏/模块能力
  - test: 覆盖扩展
  - fix: 行为或回归修复

每次提交前的实用检查清单：
- 在 [tests](tests) 下运行全量用例
- 确认 [README.md](README.md) 状态数字仍然准确
- 仅提交与当前改动相关的文件

## 5. 建议的持续验证流程

在提 PR 或打版本标签前：

1. 运行全量测试：在 [tests](tests) 执行 dotnet run
2. 对 [src/Lobby/LobbyBootstrap.cs](src/Lobby/LobbyBootstrap.cs) 做大厅循环冒烟运行
3. 验证三款游戏的最小完整流程：
- 斗地主：完整 AI 对局到结束
- 象棋：合法走子循环 + 认输兜底
- 升级：完整 25 墩回合
4. 在本 README 记录最新通过数量与日期

## 6. 仓库结构

- [references](references)：外部规则链接与来源笔记
- [docs](docs)：架构与规则文档
- [src](src)：核心运行时、游戏模块、AI
- [tests](tests)：独立测试运行器与测试套件

## 7. 法律边界

本项目仅引用公开可获得的规则信息。

不复用任何商业产品的专有美术资源、Logo、音乐或源代码。

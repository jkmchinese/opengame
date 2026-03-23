# 中国象棋 Rule Spec v0.1

## 1. Game Identity

- Game name: 中国象棋
- Version: v0.1
- Source links:
  - https://www.jj.cn/news/320/20110926143400018450.shtml

## 2. Terms and Definitions

- 将军、应将、将死
- 长将、长捉

## 3. Setup

- Players: 2
- Board: 9x10
- Initial state: 标准开局摆子

## 4. Turn Flow

- 红先黑后
- 每回合一步合法走子
- 检查将军状态

## 5. Legal Actions

- Move(from, to)
- Surrender()

## 6. Win/Loss and Scoring

- 将死、困毙、认输
- 和棋规则待 v0.2 细化

## 7. Edge Cases

- 长将判和/判负策略
- 重复局面处理

## 8. Data Model Mapping

- Snapshot: 棋盘、行棋方、回合计数、将军标记
- Action payload: 起点终点坐标、吃子信息
- Result payload: 胜方、结束类型

## 9. Test Checklist

- 各子走法边界
- 将军检测
- 将死检测
- 非法走子回滚

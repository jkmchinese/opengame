# 斗地主 Rule Spec v0.1

## 1. Game Identity

- Game name: 斗地主（经典三人）
- Version: v0.1
- Source links:
  - https://www.jj.cn/news/320/20110920103700018196.shtml
  - https://www.jj.cn/news/320/20110921180600018313.shtml
  - https://www.jj.cn/news/320/20110926162400018456.shtml

## 2. Terms and Definitions

- 地主、农民
- 叫分/抢地主
- 牌型（单张、对子、顺子、炸弹、王炸等）

## 3. Setup

- Players: 3
- Cards: 54
- Initial state: 发牌后 17x3 + 3 底牌

## 4. Turn Flow

- 发牌
- 叫分/抢地主
- 地主确定 + 底牌并入
- 轮流出牌
- 结算

## 5. Legal Actions

- CallScore(score)
- Play(cards)
- Pass()

## 6. Win/Loss and Scoring

- 任一方先出完牌即结束
- 计分细则待 v0.2 细化

## 7. Edge Cases

- 无人叫分处理
- 连续 pass 轮次重置

## 8. Data Model Mapping

- Snapshot: 手牌数、上家牌型、当前轮领出者、倍数
- Action payload: 牌列表、牌型、是否 pass
- Result payload: 胜方、分数变化

## 9. Test Checklist

- 基础牌型合法性
- 跟牌合法性
- 炸弹与王炸优先级
- 地主/农民胜负判定

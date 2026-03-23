# 升级 Rule Spec v0.1

## 1. Game Identity

- Game name: 升级
- Version: v0.1
- Source links:
  - https://www.jj.cn/news/320/20110926111200018434.shtml
  - https://www.jj.cn/news/320/20110926111300018435.shtml

## 2. Terms and Definitions

- 主牌、副牌
- 庄家、闲家
- 抠底

## 3. Setup

- Players: 4
- Team: 2v2
- Deck: 按玩法配置（默认双副牌）

## 4. Turn Flow

- 发牌
- 叫主/反主
- 扣底
- 按轮出牌
- 抓分与结算升级

## 5. Legal Actions

- BidTrump(cardSet)
- Play(cards)
- Follow(cards)

## 6. Win/Loss and Scoring

- 按抓分与目标分比较判定
- 升降级规则待 v0.2 细化

## 7. Edge Cases

- 跟牌不全时合法性
- 甩牌失败处理

## 8. Data Model Mapping

- Snapshot: 主牌信息、当前轮领出、各方抓分
- Action payload: 出牌列表、牌组结构
- Result payload: 升级结果、分差

## 9. Test Checklist

- 叫主合法性
- 跟牌约束
- 甩牌判定
- 结算升级正确性

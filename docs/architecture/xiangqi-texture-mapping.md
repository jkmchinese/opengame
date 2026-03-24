# XiangQi Inspector Texture Mapping

`XiangQiUI.cs` exposes Godot `[Export]` properties so you can drag PNG / SVG assets
straight into the Inspector without touching code.

## Board background

| Export property | Slot purpose | Recommended file |
|---|---|---|
| `BoardTexture` | Full 9×10 board image (SVG or PNG) | `res://assets/xiangqi/board.png` |

When `BoardTexture` is **not** assigned the board background falls back to solid colour `#a48a63`.

## Piece tokens (fallback / side colour)

These are used for any piece whose per-piece texture below is left empty.

| Export property | Slot purpose | Recommended file |
|---|---|---|
| `RedPieceTokenTexture` | Generic red-side disc | `res://assets/xiangqi/red_token.png` |
| `BlackPieceTokenTexture` | Generic black-side disc | `res://assets/xiangqi/black_token.png` |

## Per-piece textures (Red side)

| Export property | Piece (Chinese) | Recommended file |
|---|---|---|
| `RedGeneralTexture` | 将 / 帅 (General) | `res://assets/xiangqi/red_general.png` |
| `RedAdvisorTexture` | 士 / 仕 (Advisor) | `res://assets/xiangqi/red_advisor.png` |
| `RedElephantTexture` | 象 / 相 (Elephant) | `res://assets/xiangqi/red_elephant.png` |
| `RedChariotTexture` | 车 / 車 (Chariot) | `res://assets/xiangqi/red_chariot.png` |
| `RedHorseTexture` | 马 / 馬 (Horse) | `res://assets/xiangqi/red_horse.png` |
| `RedCannonTexture` | 炮 / 砲 (Cannon) | `res://assets/xiangqi/red_cannon.png` |
| `RedPawnTexture` | 兵 / 卒 (Pawn) | `res://assets/xiangqi/red_pawn.png` |

## Per-piece textures (Black side)

| Export property | Piece (Chinese) | Recommended file |
|---|---|---|
| `BlackGeneralTexture` | 将 (General) | `res://assets/xiangqi/black_general.png` |
| `BlackAdvisorTexture` | 士 (Advisor) | `res://assets/xiangqi/black_advisor.png` |
| `BlackElephantTexture` | 象 (Elephant) | `res://assets/xiangqi/black_elephant.png` |
| `BlackChariotTexture` | 车 (Chariot) | `res://assets/xiangqi/black_chariot.png` |
| `BlackHorseTexture` | 马 (Horse) | `res://assets/xiangqi/black_horse.png` |
| `BlackCannonTexture` | 炮 (Cannon) | `res://assets/xiangqi/black_cannon.png` |
| `BlackPawnTexture` | 卒 (Pawn) | `res://assets/xiangqi/black_pawn.png` |

## Resolution priority

```
GetPieceTexture(piece)
  └─ per-piece texture (e.g. RedGeneralTexture)   ← highest priority
       └─ side token (RedPieceTokenTexture / Black…)
            └─ null  →  Board cell shows text label only
```

## Recommended asset size

Piece images: **80×80 px** (or higher DPI multiples), square, transparent background.  
Board image: **540×600 px** (9 columns × 10 rows at 60 px/cell), or any aspect-correct SVG.

## How to assign in Editor

1. Open `opengame-godot` in the Godot editor.
2. Select the **XiangQiScene** root node in the Scene panel.
3. In the **Inspector**, expand the *XiangQi UI* section.
4. Drag your PNG from the **FileSystem** dock into each slot.
5. Save the scene — no code changes required.

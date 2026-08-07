# MLE-015 Udon Target ID Binding

## 目的

Udon側でも、タイムラインと対象をInspector上の直接ペアではなくTarget IDで対応付ける。

## 移行方法

既存の直接参照モードは残す。`Use Target Id Binding` をオンにした場合だけ、次の配列を使う。

- `Binder Targets`
- `Binder Position Timelines`
- `Binder Rotation Timelines`

各TargetとTimelineには同じ `Target Id` を設定する。

## 検証

- Target IDはTarget一覧の中で一意でなければならない。
- 位置TimelineのTarget IDは一意でなければならない。
- 回転TimelineのTarget IDは一意でなければならない。
- すべてのTimelineは、対応するTargetを持たなければならない。

条件を満たさない場合、再生は開始しない。

## 注意

これはネットワーク同期ではない。Target IDは、同一ワールド内で再生データをどのオブジェクトへ適用するかを決めるためだけに使う。

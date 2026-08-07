# Mepp Live Engine ロードマップ v0.2

更新日: 2026-07-18

## 最短で証明すること

最初の到達点は、**別々の2つのVRChatインスタンスが、同じ外部データを受信し、同じ時刻に2つのワールド内オブジェクトを再生すること**である。

人体IK、表情、音声、100インスタンス対応は、この実証が通るまで着手しない。

## 現在地

| 項目 | 状態 |
|---|---|
| 2ターゲットの位置・回転再生 | Unity / VRChatで確認済み |
| Target IDによるバインド | Unity / VRChatで確認済み |
| 意図的な遅延開始 | Unityで3秒の短縮試験に合格 |
| Version 1 JSONの解析 | Unityで確認済み |
| JSON内の姿勢を直接表示 | Unity / VRChatで確認済み（Gate 1合格） |
| 外部URLからJSONを取得 | 実装済み・実機未検証 |
| 別インスタンス間の共通時計 | 実装済み・別インスタンス未検証 |
| 継続配信・欠落回復 | 未実装 |

現在までに作ったローカル再生基盤は有効だが、マルチインスタンス配信そのものはまだ証明していない。工程番号の多さを進捗率として扱わない。

## 設計の整理

1. 既存の `MleUdonPositionPlaybackController` はローカル回帰試験用として凍結する。
2. 配信経路では、受信JSONの位置・回転を直接補間してTarget IDへ適用する。
3. 同一インスタンス内だけに届くManual Syncは、マルチインスタンス実証の必須工程から外す。
4. `showStartMs + delayMs` は、Version 2で `presentationStartUnixMs` 1つへ統合する。
5. 意図的な遅延は廃止しない。送信側が `取得開始時刻 + 遅延` から表示開始時刻を決める。
6. 5秒の取得枠をManifestとChunkの2回に分けず、初期版は1回で完結する表示Windowを取得する。
7. Coreの汎用化より、VRChat内で動く端から端までの実証を優先する。

## クリティカルパス

### Gate 1 — MLE-026: JSON姿勢の直接再生（2026-07-18 合格）

目安: 1〜2開発日

- Version 2 JSONを定義する。
- JSON内の位置を線形補間し、回転を球面補間する。
- 2ターゲットをTarget IDで一度だけ解決し、毎フレーム検索しない。
- Inspectorタイムラインを無効にしてもJSONだけで動くようにする。
- 不正な新JSONを受けても、直前の有効データを破棄しない。

合格条件:

- JSONの座標・回転を書き換えると、表示結果も対応して変わる。
- 既存Inspectorタイムラインへの依存がない。
- UnityとVRChat Build & Testで赤エラーがない。

### Gate 2 — MLE-027: 1回の外部取得と2インスタンス開始時刻

目安: 2〜4開発日

- 許可済み配信元に不変のテストJSONを1つ置く。
- `VRCStringDownloader` で1回だけ取得する。
- `Networking.GetNetworkDateTime()` を共通UTC時計の候補として使う。
- 同じ未来の `presentationStartUnixMs` を2つの別インスタンスで再生する。
- 実際の最初の表示時刻をログに残す。

暫定合格条件:

- 同じ `streamId`、`generation`、`sequence` を両方が受信する。
- 2回連続で再生開始できる。
- 開始時刻差が250ms以内である。
- 赤エラーが0件である。

これは最初のGo / No-Go判定である。別インスタンス間の時計が成立しなければ、継続配信を作る前に時刻方式を変更する。

### Gate 3 — MLE-028: 継続取得方式の実機スパイク

目安: 2〜5開発日

- 5秒以上の間隔で、更新された小さなJSONを繰り返し取得する。
- 同一URLの更新とHTTPキャッシュ挙動を実機で測る。
- 実行時にURLを組み立てない前提で、Editor設定済みURLプールが必要か判断する。
- 観客設定を要求しない配信元を選べるか確認する。

合格条件:

- 20回以上の更新で、新しい `sequence` を継続して取得できる。
- 取得失敗・重複・順不同をログで区別できる。
- 採用するURL運用と配信元が決まる。

公式仕様は同一URLの更新反映時間を保証していない。ここで失敗した場合は、配信元またはURL割り当て方式を変更し、再生エンジンへ回避処理を増やさない。

### Gate 4 — MLE-029: Rolling Window再生

目安: 3〜7開発日

- 1回のレスポンスに、現在の表示に必要な自己完結型Windowを入れる。
- 初期値は20秒遅延、5秒取得周期、取得失敗1回分以上の余裕を持つ25〜30秒Windowとする。
- 新しいWindowは完全検証後にだけ原子的に差し替える。
- 重複・古いSequenceは無視する。
- データ不足時は最後の姿勢で停止し、新しいWindowで現在時刻を再びカバーしたら復帰する。
- 15分の1インスタンス連続試験を行う。

合格条件:

- 15分間、致命的停止なしで再生する。
- 1回の意図的な取得失敗から復帰する。
- 毎フレームのTarget検索と不要な配列生成がない。

### Gate 5 — MLE-030: 2インスタンス継続配信PoC

目安: 3〜7開発日

- 2つの別インスタンスが同じRolling Windowを受信する。
- 20秒の意図的な遅延で10分以上再生する。
- 開始差、表示中のフレーム差、欠落、復帰時間を記録する。
- 片方だけ1回取得失敗する条件を作り、共通時刻へ復帰できるか確認する。

暫定合格条件:

- 開始時刻差が250ms以内である。
- 定常時の表示差が20Hzデータの1サンプル以内である。
- 取得失敗後に過去の続きから遅れて再生せず、共通現在時刻へ復帰する。
- 赤エラーと回復不能停止が0件である。

Gate 1〜5の合計目安は、**11〜25開発日、通常は3〜5週間**である。2クライアント・2アカウントの検証環境、外部配信元、VRChat側の未保証挙動により前後する。

## PoC合格後の順番

1. 録画済み人体モーションを固定リグへ適用する。
2. 頭・両手・腰・ルートから始め、必要な骨だけ段階的に追加する。
3. ライブ取得・20Hz変換・公開ツールを作る。
4. IK、足接地、表情、リップシンクを追加する。
5. 音声とモーションのオフセットを運営側で調整できるようにする。
6. 5〜10インスタンス、30〜60分のリハーサルを行う。
7. 10、25、50、100インスタンスの順に負荷試験する。

小規模イベントMVPはGate 5後さらに3〜6か月、本番100インスタンス品質は現状から9〜18か月以上を想定する。これは保証ではなく、実証結果ごとに更新する見積もりである。

## Gate 5まで着手しないもの

- IK、足、表情、リップシンク、音声同期
- 任意アバター対応
- Quest最適化
- BOT、P2P、クライアント改造
- 高度な圧縮、暗号化、課金、管理画面
- 100インスタンス対応済みという表現
- 汎用ライブエディタや汎用ゲームエンジン化

## 開発工程の高速化

- MLE番号ごとの小さな説明書を毎回増やさない。
- 正本を `ROADMAP_V0_2.md`、`ARCHITECTURE_V0_2.md`、`PROTOCOL_V0_2.md`、`DECISION_LOG_V0_1.md`、`VERIFICATION_LOG.md` に集約する。
- Coreテストは変更ごとに自動実行する。
- Unityの手動確認は各Gateの最後にまとめる。
- CoreとUdonで同じJSON fixtureを使う。
- 1 Gateを原則1ブランチ・1レビュー単位にする。
- 実測前の抽象化・圧縮・スケール設計を禁止する。

## 参照する公式仕様

- [VRChat String Loading](https://creators.vrchat.com/worlds/udon/string-loading/)
- [VRChat External URLs](https://creators.vrchat.com/worlds/udon/external-urls/)
- [VRChat Network Variables](https://creators.vrchat.com/worlds/udon/networking/variables/)
- [VRChat Networking Specs](https://creators.vrchat.com/worlds/udon/networking/network-details/)
- [VRChat Time Global](https://creators.vrchat.com/worlds/udon/vrc-graphics/vrchat-shader-globals/)
- [UdonSharp VRChat API](https://udonsharp.docs.vrchat.com/vrchat-api/)

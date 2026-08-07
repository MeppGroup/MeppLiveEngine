# Mepp Live Engine

Mepp Live Engine（MLE）は、VRChatの複数インスタンスで、遅延バッファを使った3Dパフォーマンス再生を検証する研究開発プロジェクトです。

公開されている技術情報とVRChat公式仕様を基に、独立して設計・実装しています。

## 現在の到達点

- 時刻基準の位置・回転タイムライン再生
- 複数ターゲットの同時制御
- モーションデータのJSON化
- 共通開始時刻と遅延バッファによる再生制御
- UdonSharp受信アダプター
- Gate 1のUnity内検証完了、Gate 2の実インスタンス検証準備

演者は複製プレイヤーではなく、ワールド内の3Dオブジェクトとして再生します。

## 安全方針

- VRChat SDKとUdon/UdonSharpの対応機能だけを使用
- VRChatクライアントを改造しない
- 実測前に大規模対応を断定しない
- 通信方式、データ量、遅延は実験結果を基に決定

## 構成

- `Source/`: Unity非依存の再生・シリアライズ処理
- `Tests/`: コンソール型回帰テスト
- `MLE-VRChat-Test/Assets/MeppLiveEngine/`: 自作Unity/UdonSharpアダプター
- `Docs/`: 設計、仕様、検証記録
- `Scripts/`: Gate 2試験データ生成

## テスト

```powershell
dotnet run --project Tests/TimelineClockTests/TimelineClockTests.csproj
```

## 公開範囲

この公開スナップショットには独自実装と依存関係マニフェストだけを収録しています。
Unityの生成物、VRChat SDK本体、認証情報、ワールドID、音源、再配布条件を確認できない第三者素材は含めていません。

## 主な資料

- [Architecture v0.2](Docs/ARCHITECTURE_V0_2.md)
- [Protocol v0.2](Docs/PROTOCOL_V0_2.md)
- [Roadmap v0.2](Docs/ROADMAP_V0_2.md)
- [Gate 2 test](Docs/MLE_027_GATE2_TEST.md)
- [Project AI rules](AI/PROJECT_RULES.md)

## ライセンス

現時点では再利用ライセンスを設定していません。閲覧・検証目的で公開しています。

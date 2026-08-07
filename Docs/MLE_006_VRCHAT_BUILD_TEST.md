# MLE-006：VRChat Build & Test

## 目的

Unity Editor内だけでなく、VRChatクライアント内でもローカル位置再生が動作するか確認します。

## テスト前の確認

- UnityのConsoleに赤いエラーがないこと
- `MLE Performer` にCubeが子として置かれていること
- `MLE Performer` に `MleUdonPositionTarget` が付いていること
- `MLE Playback Controller` に `MleUdonPositionPlaybackController` が付いていること
- コントローラーの `Position Target` が `MLE Performer` を参照していること
- MLEの2つのコンポーネントの同期方式が `None` であること

## 実行手順

1. VCCから `MLE-VRChat-Test` を開きます。
2. Unity上部の `VRChat SDK` を開きます。
3. `Show Control Panel` を選びます。
4. Control Panel内の `Builder` を開きます。
5. `Build & Test` を押します。
6. VRChatが起動したら、テスト用ワールドへ入ります。
7. Cubeが右へ動いて元へ戻ることを確認します。

## 成功条件

- VRChatクライアント内でCubeが同じ動きをする
- MLE関連の赤いエラーが発生しない

## 失敗時に送るもの

- Unity Consoleの赤いエラー全文
- VRChat SDKのBuilder画面
- VRChat内で見えた状態のスクリーンショット

## このテストで証明できること

VRChat SDKとUdonSharpの公式機能の範囲で、ワールド内オブジェクトのローカル位置再生が動くこと。

## このテストで証明できないこと

- 複数インスタンス同期
- 外部データ受信
- 演者アバターの複製
- 大規模配信

# MLE-025 Udon表示チャンクJSON受信

> **Version 1履歴資料:** JSON解析までの検証記録であり、JSON内の姿勢を直接表示する実装ではない。次工程は [ROADMAP_V0_2.md](ROADMAP_V0_2.md) のGate 1を参照する。

## 目的

MLE-024で定義したJSONをUdonSharpの `VRCJson` で解析し、共通開始時刻・遅延・モーション配列をVRChatワールド内へ取り込む。

## 実装

`MleUdonPresentationChunkReceiver` を追加した。

- JSONルートがオブジェクトであることを確認する。
- Version 1だけを受け入れる。
- JSONの数値がUdonではDoubleになることを前提に、安全にint/floatへ変換する。
- 必須項目、配列長、時刻順、Target ID重複を検証する。
- 正常時だけ既存再生コントローラーへ開始時刻と遅延を渡す。
- 不正JSONでは既存の有効データを上書きしない。
- ローカル受信処理にはUdon変数同期を使用しない。
- Editor補助処理がProgram Assetを生成・修復し、シーン内の再生コントローラーが1つだけなら自動接続する。

公式資料:

- https://creators.vrchat.com/worlds/udon/data-containers/vrcjson/
- https://creators.vrchat.com/worlds/udon/data-containers/data-dictionaries/
- https://creators.vrchat.com/worlds/udon/data-containers/data-lists/

## 最初のUnity確認

受信コンポーネントには、3秒遅延の組み込みテストJSONが設定されている。

1. `MLE Presentation Receiver` に受信コンポーネントがあり、`Playback Controller` が自動接続されていることを確認する。
2. Playを押す。
3. Consoleに `MLE presentation chunk loaded` が1件表示されることを確認する。
4. 約3秒後に既存の2ターゲットが動くことを確認する。

## 検証結果

2026-07-18にUnity Play modeで確認した。

- Program Asset生成とシーン上の受信機への接続に成功した。
- 組み込みJSONを正常に解析し、`mle-local-test`、Sequence 0、2フレーム、2ターゲットとして受信した。
- 既存のTarget IDタイムラインを3秒遅延で開始できた。
- Play中にEditor補助処理がシーンを変更しないようガードした。

## 現在の範囲

この段階ではJSON内のモーション配列を正常に読み込んで保持するところまでで、表示には既存Inspectorタイムラインを使う。次段階で受信配列から直接姿勢を評価する。

# MLE-018 VRChat内データ受け渡しの設計判断

> **履歴資料:** 2026-07-18のロードマップv0.2で一部を置き換えた。Manual Syncは同一インスタンスの診断には使えるが、別インスタンスを結べないためクリティカルパスから外した。現在の正本は [ROADMAP_V0_2.md](ROADMAP_V0_2.md) と [ARCHITECTURE_V0_2.md](ARCHITECTURE_V0_2.md) を参照する。

## 結論

ライブモーションの直接入口としてVRChat String Loadingは採用しない。

最初のネットワーク検証は、**1つのVRChatインスタンス内**で、所有者がManual同期する小さなモーションチャンクを受信側がバッファ再生する方式にする。

## 公式仕様からの判断

### String Loading

VRChatはJSONを含むテキストをダウンロードできるが、ダウンロードは5秒に1回までであり、超過分はランダム順にキューされる。したがって初期設定・曲目情報・低頻度更新には使えても、20fps級のライブモーションには使えない。 [VRChat String Loading](https://creators.vrchat.com/worlds/udon/string-loading/)

### Network Event

Network Eventは一時的な通知向けであり、遅れて入室した参加者へ状態を再現しない。イベント単体をモーション状態の正本にはしない。 [VRChat Network Events](https://creators.vrchat.com/worlds/udon/networking/events/)

### Network Variable

同期変数は遅れて入室した参加者へ最新値を送れる。Manual同期は状態チャンク、Continuous同期は小さな頻繁更新向けとして使い分ける。 [VRChat Network Variables](https://creators.vrchat.com/worlds/udon/networking/variables/) [VRChat Late Joiners](https://creators.vrchat.com/worlds/udon/networking/late-joiners/)

### 帯域

Udonは概ね毎秒11KB、Continuous同期は1回あたり約200バイト、Manual同期は1回あたり約280KBが上限とされる。これらは変わり得る値なので、実測を必須とする。 [VRChat Networking Specs](https://creators.vrchat.com/worlds/udon/networking/network-details/)

## 採用する段階

```text
制作ツール / 将来の中継層
  -> JSON Timeline Document
  -> Compact Motion Chunk
  -> Manual Sync（単一VRChatインスタンス）
  -> ローカルBuffer
  -> MLE再生
```

## 今回は採用しないもの

- String Loadingによる高頻度モーション取得
- Network Eventだけによる状態再現
- Continuous同期での全身モーション送信
- VRChatクライアント改変
- 複数インスタンスへの送信

## 次の検証

1. Udonで扱える固定長のCompact Motion Chunkを定義する。
2. Manual同期で1つのチャンクを送受信する。
3. 受信側でチャンクをローカル再生する。
4. 実測したバイト数・遅延・欠落を記録する。

複数インスタンスへの配信は、この単一インスタンス検証を通過してから扱う。

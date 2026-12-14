# LiveStage

ブラウザ（スマホ）から観客が参加できる、**ファン参加型の3Dバーチャルライブ会場**です。
観客が送った「ペンライトの色」と「歓声」が、Unityのライブ演出にリアルタイムで反映されます。

## デモ

デモ動画（カメラワーク、観客の操作が演出に反映される様子）は、応募書類と一緒に提出しています。リポジトリには含めていません。

![客席の後ろから](docs/images/cam_wide.png)
![アバターに寄ったカメラ](docs/images/cam_close.png)
![ステージからの見渡し](docs/images/cam_stage.png)

## 特長

- スマホのブラウザから、**ペンライトの色**と**歓声**を送れる（アプリのインストール不要）
- 5,000本規模のペンライトを、**GPU Instancing**で軽快に描画
- **曲の再生位置に合わせて**ライトとビームが明滅し、観客の**盛り上がり度**で演出が変化
- Timelineで**3台のカメラ**を切り替えるライブ演出
- 擬似観客と本物の観客を混在させられる、**差し替え可能な入力設計**

## 開発環境

- Unity 6（6000.6.10f1、URP）、C#
- 中継サーバー: Node.js（ws）
- 計測環境: RTX 3060 Ti

## 技術的な見どころ

### 1. 描画の最適化：計測 → 仮説 → 設計変更 → 検証

5,000本のペンライトを素朴に描くと、約7,000回の描画命令が発生して重くなります。
Statsで計測し、原因が「GameObjectを1つずつ処理する設計」にあると考えて、GPU Instancingに切り替えました。

| 方式 | 1フレーム | Batches | SetPass calls |
|---|---|---|---|
| ① GameObject + MaterialPropertyBlock | 24.8〜52.3 ms | 6,982 | 約5,940 |
| ② 各ペンライトに個別マテリアル（SRP Batcher） | 43.3〜53.0 ms | 6,982 | 50 |
| ③ **GPU Instancing**（専用シェーダー） | **約5.2 ms** | **36** | **27** |

- 条件: ペンライト5,000本、Unityエディタ（Gameビュー800×450）、Unity 2022.3.62f3で計測（Unity 6への移行前）。③は3回計測の中央値（4.6〜7.4 ms）。
- ①と②は、同じ条件でも測定がぶれたため、範囲で示しています。1回の計測で結論を出さず、条件をそろえた再計測で確かめました。
- ②では、SetPass calls は減りましたが、メインスレッドの時間は変わりませんでした。GameObjectを1つずつ処理する設計そのものが限界だと判断しました。
- ③では、500本のとき、三角形の数が半分（80k → 40k）になりました。標準のUnlitシェーダーにあった深度用の描画が、専用シェーダーでは1つ減ったためです。
- Unity 6とビルドでの再計測は、今後の予定です。

### 2. 入力元の抽象化

観客の入力は `IAudienceInputSource` で抽象化しています。
擬似観客（`MockAudienceInputSource`）、通信（`WebSocketAudienceInputSource`）、
それらを束ねる `CompositeAudienceInput` を、演出側のコードを変えずに差し替えられます。

### 3. 通信

- 中継サーバー（Node.js + ws）と、スマホ向けの参加ページ
- 受信は**別スレッド**で行い、`ConcurrentQueue`経由でメインスレッドへ渡す
- メッセージは**バイト列を直接解析**し、受信のたびの文字列生成（GC Alloc）を避けた
- サーバー側で、**連打の制限**と**想定外の入力の破棄**を行う

### 4. 演出

- **拍の時計**: 経過時間から拍の位置を直接計算し、誤差が積み重ならないようにした。`IBeatSource` で抽象化しており、BPMだけで動く `BpmBeatClock` と、曲の再生位置から拍を計算する `AudioBeatClock` を、演出側のコードを変えずに差し替えられる
- **曲との同期**: `AudioSource.PlayScheduled` で鳴り始めの時刻をオーディオの時計（`AudioSettings.dspTime`）上で決め、そこからの経過で再生位置を求める。`dspTime` は音の処理単位（数十ミリ秒）ごとにしか進まないため、その間はフレームの経過時間で補い、ずれは少しずつ直す。補正で時間を戻さないようにして、拍の境目で光が二重に見えるのを防いだ
- **光の筋（ビーム）**: URPには標準のボリュメトリックライトがないため、スポットライトの角度と長さから円すいメッシュを生成し、加算合成のシェーダーで擬似的に表現。拍で光ったときだけ見える
- **盛り上がり度**: 歓声を指数的に減衰させながら集計し、ライトの強さ・アバターの跳ね・ビームの揺れに反映

## アーキテクチャ

```mermaid
flowchart LR
    Fan["ファンのブラウザ"] -->|WebSocket| Server["中継サーバー（Node.js）"]
    Server -->|WebSocket| Net["WebSocketAudienceInputSource"]
    Mock["MockAudienceInputSource"] --> Mix["CompositeAudienceInput"]
    Net --> Mix
    Mix --> Pen["InstancedPenlightField"]
    Mix --> Exc["ExcitementMeter"]
    Clock["BpmBeatClock / AudioBeatClock"] --> Light["BeatLightPulse"]
    Exc --> Light
    Light --> Beam["SpotLightBeam"]
    Exc --> Sway["LightSway"]
    Clock --> Sway
    Clock --> Bounce["AvatarBounce"]
    Exc --> Bounce
```

## 動かし方

前提: Unity 6（6000.6.10f1）、Node.js（LTS）

1. サーバーを起動する

```bash
cd server
npm install
node server.js
```

Windowsでは、`server/start-server.bat` をダブルクリックしても起動できます（初回は `npm install` が必要です）。

2. Unityでプロジェクトを開き、`Assets/Scenes/LiveStage_Main.unity` を開いて再生する
3. ブラウザで `http://localhost:8080` を開き、色のボタンや「歓声を送る！」を押す
4. スマホから参加する場合は、同じWi-Fiにつなぎ、`http://（PCのIPアドレス）:8080` を開く

注意: サーバーには認証がありません。自宅などの、信頼できるネットワーク内だけで使ってください。

## フォルダ構成

```
Assets/
  Scenes/LiveStage_Main.unity   メインのシーン
  Scripts/
    Audience/   観客の入力（入力元の抽象化、擬似観客、WebSocket、盛り上がり度）
    Beat/       拍の時計（BPM版、曲の再生位置に合わせる版）
    Stage/      演出（ペンライト、ビーム、ライト、アバターの動き）
  Shaders/      PenlightInstanced（インスタンス描画）、LightBeam（光の筋）
  Timelines/    カメラ切り替えのTimeline
  Audio/        テスト用のビート（120 BPM、自作）
server/         中継サーバーと、ファン用のWebページ
docs/images/    スクリーンショット
```

## 設計上の判断とトレードオフ

- **個別の視錐台カリングをしていません。** 画面の外のペンライトも描きますが、描画命令の数を減らすことを優先しました。
- **ビームのシェーダーには、深度用の描画がありません。** 被写界深度のように深度を使う画面効果を入れるときは、追加が必要です。
- **ファンのペンライトは、専用の12席を割り当てています。** 13人目以降は、席を共有します。擬似観客は、この席を動かしません。
- **通信の認証はありません。** 小規模なデモ用の想定です。

## 今後の予定

- ビルドしたアプリでの、性能の再計測と、表の更新
- VRMアバターの読み込み
- 権利を確認した楽曲への差し替え（曲に合わせて光る `AudioBeatClock` は、テスト用の音源で動作確認済み）

## クレジット

現時点で、第三者の素材（モデル、音源など）は使っていません。
テスト用のビート（`Assets/Audio/TestBeat_120bpm.wav`）は、スクリプトで合成した自作の音源です。

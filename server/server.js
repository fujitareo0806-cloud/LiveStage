// LiveStage 用の中継サーバー。
// ファン（ブラウザ）からの入力を受け取り、ステージ（Unity）へ転送する。

const http = require('http');
const fs = require('fs');
const path = require('path');
const { WebSocketServer, WebSocket } = require('ws');

const PORT = 8080;
const WEB_DIR = path.join(__dirname, 'web');

// 1人あたり、この間隔（ミリ秒）より短い送信は無視する。連打やいたずら対策。
const MIN_INTERVAL_MS = 100;

// デモ用の工夫: 最初のファンのペンライトを、Unityの客席の見やすい位置から割り当てる。
// （26列×20行の客席で、13行目の中央あたり。カメラに映りやすい）
const FIRST_FAN_ID = 350;

// ---------- HTTP: ファン用のWebページを配る ----------
const server = http.createServer((req, res) => {
  // トップページだけを配る。それ以外のファイルは公開しない。
  if (req.url === '/' || req.url.startsWith('/?')) {
    fs.readFile(path.join(WEB_DIR, 'index.html'), (err, data) => {
      if (err) {
        res.writeHead(500);
        res.end('web/index.html が見つかりません');
        return;
      }
      res.writeHead(200, { 'Content-Type': 'text/html; charset=utf-8' });
      res.end(data);
    });
  } else {
    res.writeHead(404);
    res.end('Not found');
  }
});

// ---------- WebSocket: リアルタイムの通信 ----------
const wss = new WebSocketServer({ server });
const stages = new Set(); // ステージ（Unity）の接続の一覧
let nextFanId = FIRST_FAN_ID;

wss.on('connection', (ws, req) => {
  ws.on('error', console.error); // エラーでサーバーが落ちないようにする

  // 接続するときのURL（例: ws://localhost:8080/?role=stage）から、役割を読み取る
  const role = new URL(req.url, 'http://localhost').searchParams.get('role');

  if (role === 'stage') {
    stages.add(ws);
    console.log(`[stage] 接続 (現在 ${stages.size} 台)`);
    ws.on('close', () => {
      stages.delete(ws);
      console.log('[stage] 切断');
    });
    return;
  }

  // それ以外は、ファンとして扱う
  const fanId = nextFanId++;
  let lastSentAt = 0;
  console.log(`[fan] #${fanId} 接続`);

  ws.on('message', (data) => {
    // 連打対策
    const now = Date.now();
    if (now - lastSentAt < MIN_INTERVAL_MS) return;
    lastSentAt = now;

    // ファンからは「種類 値」の形で届く。例: "0 3"（種類0 = 色の変更、値3 = 4番目の色）
    const parts = data.toString().trim().split(' ');
    const type = Number.parseInt(parts[0], 10);
    const value = Number.parseInt(parts[1] ?? '0', 10);

    // ★重要: ブラウザから届く値は信用しない。想定外のものは捨てる。
    if (!Number.isInteger(type) || type < 0 || type > 2) return;
    if (!Number.isInteger(value) || value < 0 || value > 255) return;

    // ステージへ「種類 ファンID 値」の形で転送する。ファンIDは、サーバーが付ける。
    const message = `${type} ${fanId} ${value}`;
    for (const stage of stages) {
      if (stage.readyState === WebSocket.OPEN) stage.send(message);
    }

    // 確認用のログ（人数が増えたら、この行は消してよい）
    console.log(`[fan] #${fanId} → ${message}  (ステージ ${stages.size} 台に転送)`);
  });

  ws.on('close', () => console.log(`[fan] #${fanId} 切断`));
});

server.listen(PORT, () => {
  console.log(`LiveStage サーバー起動: http://localhost:${PORT}`);
});
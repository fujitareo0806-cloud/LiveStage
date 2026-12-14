using System;
using UnityEngine;

namespace LiveStage.Audience
{
    /// 擬似観客。通信なしで観客の入力を自動生成する。
    /// ★重要: IAudienceInputSource を実装しているので、
    ///   後でWebSocket版に差し替えても演出側は変更不要。
    public sealed class MockAudienceInputSource : MonoBehaviour, IAudienceInputSource
    {
        [Header("観客数と入力頻度")]
        [SerializeField, Min(1)] private int audienceCount = 520;         // 擬似観客の人数（ペンライトの本数に合わせる）
        [SerializeField, Min(0.1f)] private float eventsPerSecond = 50f;  // 1秒あたりの入力数
        [SerializeField, Min(1)] private int colorCount = 6;              // ペンライトの色数

        [Header("入力の内訳")]
        // 入力のうち、歓声の割合。残りは、ペンライトの色の変更。
        // 本物のファンと混ぜるときは、小さくする（0.03など）。
        [SerializeField, Range(0f, 1f)] private float cheerRatio = 0.2f;

        [Header("本物のファン専用の席（擬似観客は、この席を動かさない）")]
        // サーバー（server.js）の FAN_SEAT_START / FAN_SEAT_COUNT と同じ数字にする
        [SerializeField, Min(0)] private int reservedSeatStart = 344;
        [SerializeField, Min(0)] private int reservedSeatCount = 12;

        public event Action<AudienceEvent> OnEventReceived;

        private bool _connected;
        private float _accumulator; // 端数を次フレームに持ち越すための積算値

        public void Connect() => _connected = true;
        public void Disconnect() => _connected = false;

        private void OnEnable() => Connect();
        private void OnDisable() => Disconnect();

        private void Update()
        {
            if (!_connected) return;

            // deltaTimeを積算して、今フレームで出す件数を決める。
            // フレームレートに依存しない入力頻度になる。
            _accumulator += eventsPerSecond * Time.deltaTime;
            int count = (int)_accumulator;
            _accumulator -= count;

            for (int i = 0; i < count; i++)
            {
                int id = UnityEngine.Random.Range(0, audienceCount);

                // ★今回の追加: 本物のファン専用の席は、擬似観客が上書きしないように飛ばす
                if (id >= reservedSeatStart && id < reservedSeatStart + reservedSeatCount) continue;

                // cheerRatio の確率で歓声、それ以外はペンライトの色の変更
                AudienceEvent e = UnityEngine.Random.value >= cheerRatio
                    ? new AudienceEvent(AudienceEventType.PenlightColor, id,
                                        UnityEngine.Random.Range(0, colorCount))
                    : new AudienceEvent(AudienceEventType.Cheer, id, 0);

                OnEventReceived?.Invoke(e);
            }
        }
    }
}
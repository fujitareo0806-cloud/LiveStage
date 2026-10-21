using System;
using UnityEngine;

namespace LiveStage.Audience
{
    /// 擬似観客。通信なしで観客の入力を自動生成する。
    /// ★重要: IAudienceInputSource を実装しているので、
    ///   後でWebSocket版に差し替えても演出側は変更不要。
    public sealed class MockAudienceInputSource : MonoBehaviour, IAudienceInputSource
    {
        // [SerializeField] を付けると、private変数でもInspectorで値を変えられる
        [Header("観客数と入力頻度")]
        [SerializeField, Min(1)] private int audienceCount = 500;         // 擬似観客の人数
        [SerializeField, Min(0.1f)] private float eventsPerSecond = 50f;  // 1秒あたりの入力数
        [SerializeField, Min(1)] private int colorCount = 6;              // ペンライトの色数

        public event Action<AudienceEvent> OnEventReceived;

        private bool _connected;
        private float _accumulator; // 端数を次フレームに持ち越すための積算値

        public void Connect() => _connected = true;
        public void Disconnect() => _connected = false;

        // OnEnable/OnDisable: このコンポーネントが有効/無効になるたびにUnityが呼ぶ
        private void OnEnable() => Connect();
        private void OnDisable() => Disconnect();

        // Update: 毎フレーム呼ばれる
        private void Update()
        {
            if (!_connected) return;

            // ★重要: 「1フレームにつき1件」にすると、FPSによって入力量が変わってしまう。
            //   deltaTime（前フレームからの経過秒）を積算して件数を決めることで、
            //   フレームレートに依存しない入力頻度にしている。
            _accumulator += eventsPerSecond * Time.deltaTime;
            int count = (int)_accumulator;
            _accumulator -= count;

            for (int i = 0; i < count; i++)
            {
                // System.Random と区別するため、UnityEngine.Random と明記している
                int id = UnityEngine.Random.Range(0, audienceCount);

                // 入力の8割はペンライトの色変更、2割は歓声にする
                AudienceEvent e = UnityEngine.Random.value < 0.8f
                    ? new AudienceEvent(AudienceEventType.PenlightColor, id,
                                        UnityEngine.Random.Range(0, colorCount))
                    : new AudienceEvent(AudienceEventType.Cheer, id, 0);

                // structを渡しているので、GC Allocは発生しない
                OnEventReceived?.Invoke(e);
            }
        }
    }
}
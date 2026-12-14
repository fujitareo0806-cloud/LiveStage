using UnityEngine;

namespace LiveStage.Audience
{
    /// 受信数を1秒ごとにConsoleへ表示する確認用スクリプト。
    public sealed class AudienceEventCounter : MonoBehaviour
    {
        // ★Unityのインスペクターはインターフェース型を表示できない。
        //   そのためMonoBehaviour型で受け取り、実行時にキャストしている。
        [SerializeField] private MonoBehaviour sourceBehaviour;

        private IAudienceInputSource _source;
        private int _count;
        private float _timer;

        // Awake: 最初に1回だけ呼ばれる（OnEnableより前）
        private void Awake()
        {
            _source = sourceBehaviour as IAudienceInputSource;
            if (_source == null)
                Debug.LogWarning("Source Behaviour に IAudienceInputSource を実装したコンポーネントを設定してください");
        }

        // イベントの購読（+=）と解除（-=）は必ずセットで書く
        private void OnEnable() { if (_source != null) _source.OnEventReceived += OnReceived; }
        private void OnDisable() { if (_source != null) _source.OnEventReceived -= OnReceived; }

        private void OnReceived(AudienceEvent e) => _count++;

        private void Update()
        {
            _timer += Time.deltaTime;
            if (_timer < 1f) return;

            // 1秒に1回だけなので、文字列生成のAllocは許容している
            Debug.Log($"受信: {_count} 件/秒");
            _count = 0;
            _timer = 0f;
        }
    }
}
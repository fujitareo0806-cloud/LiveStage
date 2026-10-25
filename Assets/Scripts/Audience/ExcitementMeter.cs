using UnityEngine;

namespace LiveStage.Audience
{
    /// 観客の歓声を集めて、「盛り上がり度」（0〜1）に変える。
    /// 歓声が届くたびに上がり、何もなければ少しずつ下がる。
    public sealed class ExcitementMeter : MonoBehaviour, IExcitementSource
    {
        [SerializeField] private MonoBehaviour sourceBehaviour; // 観客の入力元（AudienceInput）

        [Header("盛り上がり方")]
        // 歓声1件ごとに上がる量
        [SerializeField, Min(0f)] private float gainPerCheer = 0.0175f;
        // 1秒あたりの減衰の強さ。大きいほど、すぐに落ち着く。
        [SerializeField, Min(0f)] private float decayRate = 0.5f;

        [Header("デバッグ表示（画面の左上に棒グラフを出す）")]
        [SerializeField] private bool showDebugBar = true;

        public float Excitement { get; private set; }

        private IAudienceInputSource _source;

        private void Awake()
        {
            _source = sourceBehaviour as IAudienceInputSource;
            if (_source == null)
            {
                Debug.LogError("ExcitementMeter: Source Behaviour に AudienceInput を設定してください", this);
                enabled = false;
            }
        }

        private void OnEnable() { if (_source != null) _source.OnEventReceived += HandleAudienceEvent; }
        private void OnDisable() { if (_source != null) _source.OnEventReceived -= HandleAudienceEvent; }

        private void HandleAudienceEvent(AudienceEvent e)
        {
            // 歓声のときだけ、盛り上がり度を上げる。上限は1。
            if (e.Type == AudienceEventType.Cheer)
                Excitement = Mathf.Min(1f, Excitement + gainPerCheer);
        }

        private void Update()
        {
            // ★重要: 「今の値に比例して」下げる（指数的な減衰）。
            //   一定の量ずつ下げる方式だと、「ずっと0」か「ずっと1」のどちらかに偏りやすい。
            //   この方式なら、歓声の量に応じて、ちょうどよい高さで落ち着く。
            //   目安: 落ち着く値 ≒ (1秒あたりの歓声数 × gainPerCheer) ÷ decayRate
            Excitement *= Mathf.Exp(-decayRate * Time.deltaTime);
        }

        // OnGUI: 画面に簡易な表示を出すUnityの機能。確認用なので、あとで本物のUIに置き換える。
        private void OnGUI()
        {
            if (!showDebugBar) return;

            const float width = 220f;
            const float height = 18f;
            Rect back = new Rect(20f, 20f, width, height);

            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(back, Texture2D.whiteTexture);

            GUI.color = Color.Lerp(Color.cyan, Color.magenta, Excitement);
            GUI.DrawTexture(new Rect(back.x, back.y, width * Excitement, height), Texture2D.whiteTexture);

            GUI.color = Color.white;
            GUI.Label(new Rect(back.x, back.y + height + 2f, width, 20f),
                      $"Excitement {Excitement * 100f:0}%");
        }
    }
}
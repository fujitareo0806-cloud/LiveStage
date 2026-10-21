using UnityEngine;
using LiveStage.Audience; // 観客入力の型（AudienceEventなど）を使うために必要

namespace LiveStage.Stage
{
    /// 客席に並べたペンライトを管理し、観客の入力に応じて色を変える。
    public sealed class PenlightField : MonoBehaviour
    {
        [Header("入力元")]
        // Inspectorにはインターフェース型を出せないので、MonoBehaviour型で受け取る
        [SerializeField] private MonoBehaviour sourceBehaviour;

        [Header("ペンライトの配置")]
        [SerializeField] private GameObject penlightPrefab;      // 量産する型（プレハブ）
        [SerializeField, Min(1)] private int columns = 25;       // 横の本数
        [SerializeField, Min(1)] private int rows = 20;          // 奥行きの本数
        [SerializeField, Min(0.1f)] private float spacing = 0.6f; // 間隔（メートル）
        [SerializeField] private float heightOffset = 0.25f;     // 床から浮かせる高さ

        [Header("色")]
        // 入力が来る前の、消灯に近い色
        [SerializeField] private Color idleColor = new Color(0.15f, 0.15f, 0.15f, 1f);
        // 色番号（0,1,2...）に対応する色の一覧。MockのColor Count（6）と数を合わせている
        [SerializeField]
        private Color[] palette =
        {
            Color.red, Color.green, Color.blue, Color.yellow, Color.cyan, Color.magenta
        };

        // ★重要: シェーダーのプロパティ名は、文字列のまま毎回探すと遅い。
        //   最初に1回だけ数値IDに変換して、使い回している。
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private IAudienceInputSource _source;
        private Renderer[] _renderers;        // 全ペンライトの描画コンポーネント
        private MaterialPropertyBlock _block; // 色の上書きデータ（使い回す）

        private void Awake()
        {
            _source = sourceBehaviour as IAudienceInputSource;

            // 設定ミスがあれば、原因が分かるメッセージを出して止める
            if (_source == null || penlightPrefab == null || palette.Length == 0)
            {
                Debug.LogError("PenlightField: Source Behaviour / Penlight Prefab / Palette を設定してください", this);
                enabled = false;
                return;
            }

            _block = new MaterialPropertyBlock();
            BuildGrid();
        }

        private void OnEnable() { if (_source != null) _source.OnEventReceived += HandleAudienceEvent; }
        private void OnDisable() { if (_source != null) _source.OnEventReceived -= HandleAudienceEvent; }

        /// ペンライトを格子状に並べる。最初に1回だけ実行する。
        private void BuildGrid()
        {
            _renderers = new Renderer[columns * rows];

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < columns; c++)
                {
                    int index = r * columns + c;

                    // 中心が x=0 になるよう、左右に振り分けて配置する
                    float x = (c - (columns - 1) * 0.5f) * spacing;
                    float z = r * spacing;

                    // 第2引数に transform を渡すと、このオブジェクトの子として生成される
                    GameObject go = Instantiate(penlightPrefab, transform);
                    go.transform.localPosition = new Vector3(x, heightOffset, z);
                    go.name = $"Penlight_{index}"; // Hierarchyで見分けやすくする（起動時の1回だけ）

                    _renderers[index] = go.GetComponent<Renderer>();
                    SetColor(index, idleColor);
                }
            }
        }

        /// 観客の入力を受け取って、演出に反映する。
        private void HandleAudienceEvent(AudienceEvent e)
        {
            switch (e.Type)
            {
                case AudienceEventType.PenlightColor:
                    {
                        // 観客ID → ペンライト番号。余りを使うので、人数とペンライト数がずれても安全
                        int index = e.AudienceId % _renderers.Length;
                        SetColor(index, palette[e.Value % palette.Length]);
                        break;
                    }
                    // Cheer（歓声）、Clap（拍手）は、後のステップで実装する
            }
        }

        /// 指定したペンライトの色を変える。
        private void SetColor(int index, Color color)
        {
            // ★重要: renderer.material.color は使わない。
            //   使うと、ペンライト1本ごとにマテリアルのコピーが作られ、
            //   500本ならマテリアルが500個に増えて、メモリも描画も重くなる。
            //   MaterialPropertyBlock なら、元のマテリアルを共有したまま色だけ上書きできる。
            _block.SetColor(BaseColorId, color);
            _renderers[index].SetPropertyBlock(_block);
        }
    }
}
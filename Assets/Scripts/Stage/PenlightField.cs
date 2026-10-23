using UnityEngine;
using LiveStage.Audience;

namespace LiveStage.Stage
{
    /// 色の変え方。計測のため、Inspectorで切り替えられるようにしている。
    public enum PenlightColorMode
    {
        PropertyBlock,    // 方法1: MaterialPropertyBlockで色だけ上書きする（これまでの方法）
        MaterialInstance  // 方法2: 1本ごとにマテリアルのコピーを持つ（SRP Batcherが働く）
    }

    /// 客席に並べたペンライトを管理し、観客の入力に応じて色を変える。
    public sealed class PenlightField : MonoBehaviour
    {
        [Header("入力元")]
        [SerializeField] private MonoBehaviour sourceBehaviour;

        [Header("ペンライトの配置")]
        [SerializeField] private GameObject penlightPrefab;
        [SerializeField, Min(1)] private int columns = 25;
        [SerializeField, Min(1)] private int rows = 20;
        [SerializeField, Min(0.1f)] private float spacing = 0.6f;
        [SerializeField] private float heightOffset = 0.25f;

        [Header("色の変え方（計測用）")]
        [SerializeField] private PenlightColorMode colorMode = PenlightColorMode.PropertyBlock;

        [Header("色")]
        [SerializeField] private Color idleColor = new Color(0.15f, 0.15f, 0.15f, 1f);
        [SerializeField]
        private Color[] palette =
        {
            Color.red, Color.green, Color.blue, Color.yellow, Color.cyan, Color.magenta
        };

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private IAudienceInputSource _source;
        private Renderer[] _renderers;
        private Material[] _materials;        // MaterialInstance モードのときだけ使う
        private MaterialPropertyBlock _block; // PropertyBlock モードのときだけ使う

        private void Awake()
        {
            _source = sourceBehaviour as IAudienceInputSource;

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

        private void OnDestroy()
        {
            // ★重要: renderer.material で作ったコピーは、自動では消えない。
            //   自分で Destroy しないと、メモリに残り続ける（メモリリーク）。
            if (_materials == null) return;
            foreach (Material m in _materials)
            {
                if (m != null) Destroy(m);
            }
        }

        private void BuildGrid()
        {
            int total = columns * rows;
            _renderers = new Renderer[total];
            if (colorMode == PenlightColorMode.MaterialInstance)
                _materials = new Material[total];

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < columns; c++)
                {
                    int index = r * columns + c;

                    float x = (c - (columns - 1) * 0.5f) * spacing;
                    float z = r * spacing;

                    GameObject go = Instantiate(penlightPrefab, transform);
                    go.transform.localPosition = new Vector3(x, heightOffset, z);
                    go.name = $"Penlight_{index}";

                    Renderer rend = go.GetComponent<Renderer>();
                    _renderers[index] = rend;

                    if (colorMode == PenlightColorMode.MaterialInstance)
                    {
                        // ★重要: .material を読むと、この1本専用のマテリアルのコピーが作られる。
                        //   URPのSRP Batcherは、同じシェーダーのマテリアルをまとめて描ける。
                        _materials[index] = rend.material;
                    }

                    SetColor(index, idleColor);
                }
            }
        }

        private void HandleAudienceEvent(AudienceEvent e)
        {
            switch (e.Type)
            {
                case AudienceEventType.PenlightColor:
                    {
                        int index = e.AudienceId % _renderers.Length;
                        SetColor(index, palette[e.Value % palette.Length]);
                        break;
                    }
                    // Cheer（歓声）、Clap（拍手）は、後のステップで実装する
            }
        }

        private void SetColor(int index, Color color)
        {
            if (colorMode == PenlightColorMode.MaterialInstance)
            {
                // 方法2: この1本専用のマテリアルの色を直接変える
                _materials[index].SetColor(BaseColorId, color);
            }
            else
            {
                // 方法1: 共有マテリアルのまま、描画ごとに色を上書きする。
                //   ただしSRP Batcherの対象から外れる。
                _block.SetColor(BaseColorId, color);
                _renderers[index].SetPropertyBlock(_block);
            }
        }
    }
}
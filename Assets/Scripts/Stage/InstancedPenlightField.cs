using UnityEngine;
using UnityEngine.Rendering;
using LiveStage.Audience;

namespace LiveStage.Stage
{
    /// GPU Instancingで、ペンライトをまとめて描くバージョン。
    /// GameObjectを1本も作らず、「位置」と「色」の配列だけを持つ。
    public sealed class InstancedPenlightField : MonoBehaviour
    {
        [Header("入力元")]
        [SerializeField] private MonoBehaviour sourceBehaviour;

        [Header("描画に使うもの")]
        [SerializeField] private GameObject penlightPrefab; // 形（メッシュ）と大きさを借りる
        [SerializeField] private Shader instancedShader;    // PenlightInstanced.shader

        [Header("ペンライトの配置")]
        [SerializeField, Min(1)] private int columns = 25;
        [SerializeField, Min(1)] private int rows = 20;
        [SerializeField, Min(0.1f)] private float spacing = 0.6f;
        [SerializeField] private float heightOffset = 0.25f;

        [Header("色")]
        [SerializeField] private Color idleColor = new Color(0.15f, 0.15f, 0.15f, 1f);
        [SerializeField]
        private Color[] palette =
        {
            Color.red, Color.green, Color.blue, Color.yellow, Color.cyan, Color.magenta
        };

        // 1回の描画命令でまとめて描ける数の上限
        private const int MaxInstancesPerCall = 1023;
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private IAudienceInputSource _source;
        private Mesh _mesh;
        private Material _material;
        private int _total;

        private Matrix4x4[] _matrices;                 // 全ペンライトの位置・向き・大きさ。最初に1回だけ作る
        private Vector4[][] _chunkColors;              // 1,023個ずつに分けた、色の配列
        private MaterialPropertyBlock[] _chunkBlocks;  // 色の配列をシェーダーへ渡すための入れ物
        private bool[] _chunkDirty;                    // 色が変わった塊だけ、シェーダーへ送り直す
        private Vector4[] _paletteLinear;
        private Vector4 _idleLinear;
        private Bounds _bounds;                        // 全体が収まる範囲（描画の判定に必要）

        private void Awake()
        {
            _source = sourceBehaviour as IAudienceInputSource;
            MeshFilter meshFilter = penlightPrefab != null ? penlightPrefab.GetComponent<MeshFilter>() : null;

            if (_source == null || meshFilter == null || instancedShader == null || palette.Length == 0)
            {
                Debug.LogError("InstancedPenlightField: Source Behaviour / Penlight Prefab / Instanced Shader / Palette を設定してください", this);
                enabled = false;
                return;
            }

            _mesh = meshFilter.sharedMesh;

            // ★重要: インスタンシングを使うには、マテリアル側でも有効にする必要がある。
            //   コードで作ってオンにするので、Inspectorで設定し忘れることがない。
            _material = new Material(instancedShader) { enableInstancing = true };

            // ★重要: 色空間の変換。
            //   このプロジェクトはリニア色空間なので、Colorをそのまま配列で渡すと見た目がずれる。
            //   .linear で変換してから渡す。計算は最初に1回だけ行う。
            _idleLinear = (Vector4)idleColor.linear;
            _paletteLinear = new Vector4[palette.Length];
            for (int i = 0; i < palette.Length; i++)
                _paletteLinear[i] = (Vector4)palette[i].linear;

            BuildInstances();
        }

        private void OnEnable() { if (_source != null) _source.OnEventReceived += HandleAudienceEvent; }
        private void OnDisable() { if (_source != null) _source.OnEventReceived -= HandleAudienceEvent; }

        private void OnDestroy()
        {
            // new Material() で作ったものは自動では消えないので、自分で破棄する
            if (_material != null) Destroy(_material);
        }

        /// 位置と色の配列を作る。最初に1回だけ実行する。
        /// ※配置はこの時点の位置で固定される。再生中にこのオブジェクトを動かしても追従しない。
        private void BuildInstances()
        {
            _total = columns * rows;
            _matrices = new Matrix4x4[_total];
            Vector3 scale = penlightPrefab.transform.localScale; // プレハブと同じ大きさ

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < columns; c++)
                {
                    int index = r * columns + c;
                    float x = (c - (columns - 1) * 0.5f) * spacing;
                    float z = r * spacing;

                    Vector3 pos = transform.TransformPoint(new Vector3(x, heightOffset, z));

                    // TRS = Translation（位置）, Rotation（向き）, Scale（大きさ）を1つの行列にまとめる
                    _matrices[index] = Matrix4x4.TRS(pos, transform.rotation, scale);

                    // 全体の範囲を、1本ずつ広げながら求める
                    if (index == 0) _bounds = new Bounds(pos, Vector3.zero);
                    else _bounds.Encapsulate(pos);
                }
            }
            _bounds.Expand(2f); // 少し余裕を持たせる

            // 1,023個ずつの「塊」に分ける
            int chunkCount = (_total + MaxInstancesPerCall - 1) / MaxInstancesPerCall;
            _chunkColors = new Vector4[chunkCount][];
            _chunkBlocks = new MaterialPropertyBlock[chunkCount];
            _chunkDirty = new bool[chunkCount];

            for (int i = 0; i < chunkCount; i++)
            {
                int count = Mathf.Min(MaxInstancesPerCall, _total - i * MaxInstancesPerCall);
                _chunkColors[i] = new Vector4[count];
                for (int j = 0; j < count; j++) _chunkColors[i][j] = _idleLinear;

                _chunkBlocks[i] = new MaterialPropertyBlock();
                _chunkDirty[i] = true; // 最初は全部送る
            }
        }

        private void HandleAudienceEvent(AudienceEvent e)
        {
            switch (e.Type)
            {
                case AudienceEventType.PenlightColor:
                    {
                        int index = e.AudienceId % _total;
                        SetColor(index, _paletteLinear[e.Value % _paletteLinear.Length]);
                        break;
                    }
                    // Cheer（歓声）、Clap（拍手）は、後のステップで実装する
            }
        }

        /// 色を配列に書き込むだけ。実際にGPUへ送るのは、Updateでまとめて行う。
        private void SetColor(int index, Vector4 linearColor)
        {
            int chunk = index / MaxInstancesPerCall;
            _chunkColors[chunk][index % MaxInstancesPerCall] = linearColor;
            _chunkDirty[chunk] = true;
        }

        private void Update()
        {
            // 描画の設定。structなので、毎フレーム作ってもGC Allocは起きない
            RenderParams rp = new RenderParams(_material)
            {
                worldBounds = _bounds,                      // これを指定しないと、描画されないことがある
                shadowCastingMode = ShadowCastingMode.Off,  // 影は使わない
                receiveShadows = false
            };

            for (int i = 0; i < _chunkColors.Length; i++)
            {
                // ★重要: 色が変わった塊だけ、GPUへ送り直す
                if (_chunkDirty[i])
                {
                    _chunkBlocks[i].SetVectorArray(ColorId, _chunkColors[i]);
                    _chunkDirty[i] = false;
                }

                rp.matProps = _chunkBlocks[i];

                // ★ここが本題: 1回の命令で、最大1,023個のペンライトをまとめて描く
                Graphics.RenderMeshInstanced(rp, _mesh, 0, _matrices,
                                             _chunkColors[i].Length, i * MaxInstancesPerCall);
            }
        }
    }
}
using UnityEngine;
using UnityEngine.Rendering;

namespace LiveStage.Stage
{
    /// スポットライトに、光の筋（ビーム）を足す。
    /// 拍で明るくなったときだけ見え、普段は消えている。
    [RequireComponent(typeof(Light))]
    public sealed class SpotLightBeam : MonoBehaviour
    {
        [SerializeField] private Shader beamShader; // LightBeam.shader

        [Header("見た目")]
        // 拍で光ったときの、ビームの明るさ
        [SerializeField, Min(0f)] private float brightness = 1.5f;
        // 普段（光っていないとき）の明るさ。0なら完全に見えない。
        // 少しだけ残したいときは、0.1 などにする。
        [SerializeField, Range(0f, 1f)] private float restBrightness = 0f;
        [SerializeField, Min(0.1f)] private float edgePower = 2f;
        [SerializeField, Min(0.1f)] private float lengthPower = 1.5f;
        [SerializeField, Min(0.1f)] private float nearFadeDistance = 3f;
        [SerializeField, Range(8, 64)] private int segments = 32;

        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int IntensityId = Shader.PropertyToID("_Intensity");
        private static readonly int EdgeId = Shader.PropertyToID("_EdgeFade");
        private static readonly int LengthId = Shader.PropertyToID("_LengthFade");
        private static readonly int NearId = Shader.PropertyToID("_NearFade");

        private Light _light;
        private Material _material;
        private Mesh _mesh;
        private MeshRenderer _beamRenderer;
        private float _referenceIntensity; // 最初のライトの明るさ（これを基準にする）

        private void Awake()
        {
            _light = GetComponent<Light>();

            if (beamShader == null)
            {
                Debug.LogError("SpotLightBeam: Beam Shader に LightBeam を設定してください", this);
                enabled = false;
                return;
            }

            _referenceIntensity = Mathf.Max(_light.intensity, 0.0001f);
            _material = new Material(beamShader);
            _mesh = BuildCone(_light.range, _light.spotAngle, segments);

            GameObject beam = new GameObject("Beam");
            beam.transform.SetParent(transform, false);
            beam.AddComponent<MeshFilter>().sharedMesh = _mesh;

            _beamRenderer = beam.AddComponent<MeshRenderer>();
            _beamRenderer.sharedMaterial = _material;
            _beamRenderer.shadowCastingMode = ShadowCastingMode.Off;
            _beamRenderer.receiveShadows = false;
        }

        // LateUpdate: すべてのUpdateが終わったあとに呼ばれる。
        // BeatLightPulse が Update でライトの明るさを変えたあとの値を、読むために使う。
        private void LateUpdate()
        {
            // 基準の明るさに対する倍率。普段は1で、拍で光ると1より大きくなる。
            float ratio = _light.intensity / _referenceIntensity;

            // ★ここが今回の変更の中心: 倍率から1を引いて、「拍で上乗せされた分」だけを取り出す。
            //   普段は 1 - 1 = 0 なので、ビームは見えない。
            //   Max(0, ...) は、倍率が1より小さくなったときに、マイナスにならないようにする。
            float pulse = Mathf.Max(0f, ratio - 1f);

            float strength = brightness * (restBrightness + pulse);

            // 見えないときは、ビームの描画自体を止める（透明な物を描く無駄を省く）
            _beamRenderer.enabled = strength > 0.001f;
            if (!_beamRenderer.enabled) return;

            _material.SetColor(ColorId, _light.color);
            _material.SetFloat(IntensityId, strength);
            _material.SetFloat(EdgeId, edgePower);
            _material.SetFloat(LengthId, lengthPower);
            _material.SetFloat(NearId, nearFadeDistance);
        }

        private void OnDestroy()
        {
            if (_material != null) Destroy(_material);
            if (_mesh != null) Destroy(_mesh);
        }

        /// 光源を頂点にした円すいを作る。Z軸の方向（ライトの向き）に伸びる。
        private static Mesh BuildCone(float length, float outerAngleDeg, int segments)
        {
            float halfAngle = outerAngleDeg * 0.5f * Mathf.Deg2Rad;
            float radius = length * Mathf.Tan(halfAngle);

            Vector3[] vertices = new Vector3[(segments + 1) * 2];
            Vector3[] normals = new Vector3[vertices.Length];
            Vector2[] uvs = new Vector2[vertices.Length];
            int[] triangles = new int[segments * 3];

            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                float angle = t * Mathf.PI * 2f;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);

                Vector3 normal = new Vector3(
                    Mathf.Cos(halfAngle) * cos,
                    Mathf.Cos(halfAngle) * sin,
                    -Mathf.Sin(halfAngle));

                int apex = i * 2;
                int rim = i * 2 + 1;

                vertices[apex] = Vector3.zero;
                vertices[rim] = new Vector3(radius * cos, radius * sin, length);
                normals[apex] = normal;
                normals[rim] = normal;
                uvs[apex] = new Vector2(t, 0f);
                uvs[rim] = new Vector2(t, 1f);
            }

            for (int i = 0; i < segments; i++)
            {
                triangles[i * 3 + 0] = i * 2;
                triangles[i * 3 + 1] = i * 2 + 1;
                triangles[i * 3 + 2] = (i + 1) * 2 + 1;
            }

            Mesh mesh = new Mesh { name = "BeamCone" };
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
using UnityEngine;
using LiveStage.Audience;
using LiveStage.Beat;

namespace LiveStage.Stage
{
    /// どの拍で光るか。
    public enum BeatPattern
    {
        EveryBeat, // 毎拍
        EvenBeats, // 偶数拍だけ（0, 2, 4...）
        OddBeats   // 奇数拍だけ（1, 3, 5...）
    }

    /// ライトを、拍に合わせて明滅させる。盛り上がり度が高いほど、強く光る。
    [RequireComponent(typeof(Light))]
    public sealed class BeatLightPulse : MonoBehaviour
    {
        [SerializeField] private MonoBehaviour beatSourceBehaviour;
        [SerializeField] private BeatPattern pattern = BeatPattern.EveryBeat;

        [SerializeField, Min(0f)] private float pulseStrength = 1.5f;
        [SerializeField, Min(0.5f)] private float sharpness = 3f;

        [Header("盛り上がりとの連動（空欄なら連動しない）")]
        [SerializeField] private MonoBehaviour excitementSourceBehaviour;
        // 静かなときと最高潮のときの、光る強さの倍率
        [SerializeField, Min(0f)] private float strengthAtRest = 0.4f;
        [SerializeField, Min(0f)] private float strengthAtPeak = 2f;

        private IBeatSource _beat;
        private IExcitementSource _excitement; // 空欄のときは null のまま
        private Light _light;
        private float _baseIntensity;

        private void Awake()
        {
            _beat = beatSourceBehaviour as IBeatSource;
            _excitement = excitementSourceBehaviour as IExcitementSource;
            _light = GetComponent<Light>();

            if (_beat == null)
            {
                Debug.LogError("BeatLightPulse: Beat Source Behaviour に BeatClock を設定してください", this);
                enabled = false;
                return;
            }

            _baseIntensity = _light.intensity;
        }

        private void Update()
        {
            bool active = pattern switch
            {
                BeatPattern.EvenBeats => (_beat.BeatIndex & 1) == 0,
                BeatPattern.OddBeats => (_beat.BeatIndex & 1) == 1,
                _ => true
            };

            float pulse = active ? Mathf.Pow(1f - _beat.BeatPhase, sharpness) : 0f;

            // ★今回の変更: 盛り上がり度に応じて、光る強さを変える。
            //   Lerp(a, b, t) は、tが0のときa、1のときb、その間は滑らかにつなぐ。
            //   盛り上がり度の指定がなければ、倍率は1のまま（これまでと同じ）。
            float multiplier = _excitement != null
                ? Mathf.Lerp(strengthAtRest, strengthAtPeak, _excitement.Excitement)
                : 1f;

            _light.intensity = _baseIntensity * (1f + pulseStrength * multiplier * pulse);
        }
    }
}
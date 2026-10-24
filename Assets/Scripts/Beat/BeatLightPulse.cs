using UnityEngine;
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

    /// ライトを、拍に合わせて明滅させる。
    [RequireComponent(typeof(Light))] // このスクリプトを付けると、Lightも必須になる
    public sealed class BeatLightPulse : MonoBehaviour
    {
        [SerializeField] private MonoBehaviour beatSourceBehaviour;
        [SerializeField] private BeatPattern pattern = BeatPattern.EveryBeat;

        // 拍の頭で、元の明るさの何倍ぶん明るくなるか
        [SerializeField, Min(0f)] private float pulseStrength = 1.5f;
        // 大きいほど、すばやく暗くなる（キレのある点滅になる）
        [SerializeField, Min(0.5f)] private float sharpness = 3f;

        private IBeatSource _beat;
        private Light _light;
        private float _baseIntensity;

        private void Awake()
        {
            _beat = beatSourceBehaviour as IBeatSource;
            _light = GetComponent<Light>();

            if (_beat == null)
            {
                Debug.LogError("BeatLightPulse: Beat Source Behaviour に BeatClock を設定してください", this);
                enabled = false;
                return;
            }

            // Inspectorで決めた明るさを「基準」として覚えておく
            _baseIntensity = _light.intensity;
        }

        private void Update()
        {
            // 今の拍が、このライトの光る番かどうか
            bool active = pattern switch
            {
                BeatPattern.EvenBeats => (_beat.BeatIndex & 1) == 0,
                BeatPattern.OddBeats => (_beat.BeatIndex & 1) == 1,
                _ => true
            };

            // ★ここが演出の中心: 拍の頭(phase=0)で最大、次の拍に向かって暗くなる
            //   (1 - phase) を累乗すると、最初に急に暗くなり、あとはゆるやかになる
            float pulse = active ? Mathf.Pow(1f - _beat.BeatPhase, sharpness) : 0f;

            _light.intensity = _baseIntensity * (1f + pulseStrength * pulse);
        }
    }
}
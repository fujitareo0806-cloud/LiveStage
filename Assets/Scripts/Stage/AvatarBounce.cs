using UnityEngine;
using LiveStage.Audience;
using LiveStage.Beat;

namespace LiveStage.Stage
{
    /// アバターを、拍に合わせて跳ねさせる。盛り上がり度が高いほど、高く跳ねる。
    public sealed class AvatarBounce : MonoBehaviour
    {
        [SerializeField] private MonoBehaviour beatSourceBehaviour;
        [SerializeField] private MonoBehaviour excitementSourceBehaviour;

        [Header("跳ねる高さ（メートル）")]
        [SerializeField, Min(0f)] private float heightAtRest = 0.08f; // 静かなとき
        [SerializeField, Min(0f)] private float heightAtPeak = 0.5f;  // 最高潮のとき

        private IBeatSource _beat;
        private IExcitementSource _excitement;
        private Vector3 _basePosition;

        private void Awake()
        {
            _beat = beatSourceBehaviour as IBeatSource;
            _excitement = excitementSourceBehaviour as IExcitementSource;

            if (_beat == null || _excitement == null)
            {
                Debug.LogError("AvatarBounce: Beat Source Behaviour と Excitement Source Behaviour を設定してください", this);
                enabled = false;
                return;
            }

            _basePosition = transform.localPosition;
        }

        private void Update()
        {
            // 盛り上がり度から、今の跳ねる高さを決める
            float height = Mathf.Lerp(heightAtRest, heightAtPeak, _excitement.Excitement);

            float hop = Mathf.Sin(_beat.BeatPhase * Mathf.PI);
            transform.localPosition = _basePosition + Vector3.up * (hop * height);
        }
    }
}
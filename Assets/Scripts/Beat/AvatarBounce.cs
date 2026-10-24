using UnityEngine;
using LiveStage.Beat;

namespace LiveStage.Stage
{
    /// アバターを、拍に合わせて跳ねさせる。
    /// 仮のカプセルでも、あとで差し替える本物のアバターでも、同じように使える。
    public sealed class AvatarBounce : MonoBehaviour
    {
        [SerializeField] private MonoBehaviour beatSourceBehaviour;
        [SerializeField, Min(0f)] private float bounceHeight = 0.25f; // 跳ねる高さ（メートル）

        private IBeatSource _beat;
        private Vector3 _basePosition; // 元の位置

        private void Awake()
        {
            _beat = beatSourceBehaviour as IBeatSource;
            if (_beat == null)
            {
                Debug.LogError("AvatarBounce: Beat Source Behaviour に BeatClock を設定してください", this);
                enabled = false;
                return;
            }

            _basePosition = transform.localPosition;
        }

        private void Update()
        {
            // ★重要: sin を使うと、拍の頭で床 → 真ん中で最高点 → 次の拍の頭で床、
            //   という山なりの動きになる。ボールが弾むような自然な動き。
            //   phase が 0→1 の間に、sin は 0→1→0 と動く。
            float hop = Mathf.Sin(_beat.BeatPhase * Mathf.PI);

            transform.localPosition = _basePosition + Vector3.up * (hop * bounceHeight);
        }
    }
}
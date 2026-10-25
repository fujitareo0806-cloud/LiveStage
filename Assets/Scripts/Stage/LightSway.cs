using UnityEngine;
using LiveStage.Audience;
using LiveStage.Beat;

namespace LiveStage.Stage
{
    /// ライトの向きを、拍に合わせてゆっくり揺らす。
    /// 揺れの大きさは、盛り上がり度に比例する。ビームはライトの子なので、一緒に動く。
    public sealed class LightSway : MonoBehaviour
    {
        [SerializeField] private MonoBehaviour beatSourceBehaviour;
        [SerializeField] private MonoBehaviour excitementSourceBehaviour;

        [SerializeField, Min(0f)] private float maxAngle = 25f;      // 最高潮のときの振れ幅（度）
        [SerializeField, Min(1f)] private float beatsPerCycle = 4f;  // 何拍で1往復するか
        // ライトごとにずらすと、3つがバラバラに動いて、にぎやかに見える
        [SerializeField] private float phaseOffsetDegrees = 0f;

        private IBeatSource _beat;
        private IExcitementSource _excitement;
        private Quaternion _baseRotation; // 元の向き

        private void Awake()
        {
            _beat = beatSourceBehaviour as IBeatSource;
            _excitement = excitementSourceBehaviour as IExcitementSource;

            if (_beat == null || _excitement == null)
            {
                Debug.LogError("LightSway: Beat Source Behaviour と Excitement Source Behaviour を設定してください", this);
                enabled = false;
                return;
            }

            _baseRotation = transform.localRotation;
        }

        private void Update()
        {
            float excitement = _excitement.Excitement;

            // 拍の位置（例: 3.25拍目）から、一定の速さで進む角度を作る。
            // 4拍で、角度が0〜360度を1周する。
            float beatTime = _beat.BeatIndex + _beat.BeatPhase;
            float theta = beatTime / beatsPerCycle * Mathf.PI * 2f
                          + phaseOffsetDegrees * Mathf.Deg2Rad;

            // 左右には大きく、前後には半分だけ振る。sinとcosを使うと、円を描くような動きになる。
            float side = Mathf.Sin(theta) * maxAngle * excitement;
            float forward = Mathf.Cos(theta) * maxAngle * 0.5f * excitement;

            // 元の向きに、揺れの分だけ回転を足す
            transform.localRotation = _baseRotation * Quaternion.Euler(forward, side, 0f);
        }
    }
}
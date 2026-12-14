using UnityEngine;

namespace LiveStage.Beat
{
    /// BPM（1分あたりの拍数）から、拍の位置を計算する時計。
    /// 曲がなくても動くので、演出を先に作れる。
    // ★重要: 数字が小さいほど先に実行される。
    //   この時計を先に更新しておけば、ライトなどが「前のフレームの古い拍」を
    //   読んでしまうことがない。
    [DefaultExecutionOrder(-100)]
    public sealed class BpmBeatClock : MonoBehaviour, IBeatSource
    {
        [SerializeField, Min(1f)] private float bpm = 120f; // 120なら、1秒に2回の拍

        public int BeatIndex { get; private set; }
        public float BeatPhase { get; private set; }

        private double _startTime;

        private void OnEnable()
        {
            // 有効になった瞬間を「0拍目の頭」にする
            _startTime = Time.timeAsDouble;
        }

        private void Update()
        {
            // ★重要: 経過時間から、拍の位置を直接計算する。
            //   「毎フレーム少しずつ足していく」方式だと、誤差が積み重なって
            //   だんだんずれていく。この方式なら、いつまでたってもずれない。
            double elapsed = Time.timeAsDouble - _startTime;
            double beats = elapsed * bpm / 60.0; // 経過した拍の数（小数）

            BeatIndex = (int)beats;                  // 整数部分 = 何拍目か
            BeatPhase = (float)(beats - BeatIndex);  // 小数部分 = 拍の中の進み具合
        }
    }
}
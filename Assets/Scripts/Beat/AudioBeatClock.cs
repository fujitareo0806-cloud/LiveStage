using System;
using UnityEngine;

namespace LiveStage.Beat
{
    /// 曲の再生位置から、拍の位置を計算する時計。
    /// ★重要: IBeatSource を実装しているので、BpmBeatClock と差し替えるだけで、
    ///   ライト・ビーム・アバターが、曲に合わせて動くようになる。演出側のコードは変えない。
    [DefaultExecutionOrder(-100)]          // ライトなどより先に、拍を更新する
    [RequireComponent(typeof(AudioSource))]
    public sealed class AudioBeatClock : MonoBehaviour, IBeatSource
    {
        [Header("曲の情報")]
        // 再生する曲。Unityのバージョンによって AudioSource の欄の名前が変わるため、
        // 曲はここで設定し、スクリプトから AudioSource に渡す
        [SerializeField] private AudioClip music;
        [SerializeField, Min(1f)] private float bpm = 120f;
        // 曲の頭から、最初の拍までの秒数（イントロの無音などがある曲で使う）
        [SerializeField, Min(0f)] private float firstBeatTime = 0f;

        [Header("再生")]
        // 再生を始めるまでの待ち時間。0に近いと、鳴り始めが欠けることがある
        [SerializeField, Min(0.05f)] private float startDelay = 0.2f;
        // 光が音より早く見えるときはプラス、遅く見えるときはマイナスにする（秒）
        [SerializeField, Range(-0.3f, 0.3f)] private float latencyCompensation = 0f;

        public int BeatIndex { get; private set; }
        public float BeatPhase { get; private set; } = QuietPhase;

        /// 曲の再生位置（秒）。確認用。
        public double SongTime => _songTime;

        // 再生前・再生後に使う値。1に近いほど、ライトは光らず、アバターも跳ねない
        private const float QuietPhase = 0.9999f;
        // これ以上ずれたら、少しずつではなく、すぐに合わせる（秒）
        private const double SnapThreshold = 0.1;

        private AudioSource _audio;
        private double _dspStartTime;  // 曲が鳴り始める、オーディオの時計での時刻
        private double _lastDspTime;   // 前のフレームで読んだ、オーディオの時計
        private double _songTime;      // なめらかにした、曲の再生位置（秒）
        private bool _scheduled;

        private void Awake()
        {
            _audio = GetComponent<AudioSource>();
            _audio.playOnAwake = false; // 鳴らす時刻は、このスクリプトが決める
        }

        private void OnEnable()
        {
            if (music == null)
            {
                Debug.LogError("AudioBeatClock: Music に曲を設定してください", this);
                enabled = false;
                return;
            }

            // 自動で鳴り始めていた場合に備えて、いったん止めてから曲を渡す
            _audio.Stop();
            _audio.clip = music;

            // ★重要: Play() ではなく PlayScheduled() を使う。
            //   「オーディオの時計で、何秒に鳴らすか」を指定できるので、
            //   鳴り始めの正確な時刻が分かり、拍の計算の基準にできる。
            _dspStartTime = AudioSettings.dspTime + startDelay;
            _audio.PlayScheduled(_dspStartTime);

            _lastDspTime = AudioSettings.dspTime;
            _songTime = -startDelay;
            _scheduled = true;
        }

        private void OnDisable()
        {
            if (_audio != null) _audio.Stop();
            _scheduled = false;
            BeatPhase = QuietPhase;
        }

        private void Update()
        {
            if (!_scheduled) return;

            UpdateSongTime();

            // 曲の頭からの時間を、拍の数に直す
            double beatTime = _songTime - firstBeatTime - latencyCompensation;
            bool finished = !_audio.loop && _songTime >= music.length;

            if (beatTime < 0.0 || finished)
            {
                // 再生前と再生後は、光らせない
                BeatPhase = QuietPhase;
                return;
            }

            double beats = beatTime * bpm / 60.0;
            BeatIndex = (int)beats;                  // 整数部分 = 何拍目か
            BeatPhase = (float)(beats - BeatIndex);  // 小数部分 = 拍の中の進み具合
        }

        /// 曲の再生位置を、なめらかに進める。
        private void UpdateSongTime()
        {
            double previous = _songTime;

            // まず、前のフレームからの経過時間だけ進める
            _songTime += Time.unscaledDeltaTime;

            // ★重要: AudioSettings.dspTime は、音の処理のまとまり（数十ミリ秒）ごとにしか進まない。
            //   そのまま使うと、ライトの動きがカクつく。
            //   そこで、dspTime が進んだフレームでだけ、ずれを直す。
            double dsp = AudioSettings.dspTime;
            if (dsp == _lastDspTime) return;
            _lastDspTime = dsp;

            double target = dsp - _dspStartTime; // オーディオの時計で見た、本当の再生位置
            double error = target - _songTime;

            if (Math.Abs(error) > SnapThreshold)
            {
                // 大きくずれた（一時停止など）ときは、すぐに合わせる
                _songTime = target;
            }
            else
            {
                // 小さなずれは、半分ずつ直す。
                // ただし、前のフレームより戻さない（拍の境目で、光が二重に見えるのを防ぐ）
                _songTime = Math.Max(previous, _songTime + error * 0.5);
            }
        }
    }
}

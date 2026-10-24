namespace LiveStage.Beat
{
    /// ★重要: 「拍の位置」を教えてくれるものを抽象化したインターフェース。
    ///   今はBPMから計算する実装だが、将来は曲の再生位置から計算する実装に
    ///   差し替えられる。演出する側は、これだけを知っていればよい。
    public interface IBeatSource
    {
        /// 今が何拍目か。0, 1, 2, ... と増えていく。
        int BeatIndex { get; }

        /// 拍の中の進み具合。0 = 拍の頭、1に近づくほど次の拍が近い。
        float BeatPhase { get; }
    }
}
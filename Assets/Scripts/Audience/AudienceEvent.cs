namespace LiveStage.Audience
{
    /// 観客1人分の入力データ。
    /// ★重要: classではなくreadonly structにしている。
    ///   大量の入力が来てもメモリ確保（GC Alloc）が起きず、
    ///   フレーム落ちを防げる。パフォーマンス面のアピールポイント。
    public readonly struct AudienceEvent
    {
        public readonly AudienceEventType Type; // 入力の種類
        public readonly int AudienceId;         // 誰の入力か（匿名ID）
        public readonly int Value;              // 色番号など、種類ごとの値

        public AudienceEvent(AudienceEventType type, int audienceId, int value)
        {
            Type = type;
            AudienceId = audienceId;
            Value = value;
        }
    }
}
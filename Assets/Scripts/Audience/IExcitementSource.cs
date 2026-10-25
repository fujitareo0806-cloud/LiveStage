namespace LiveStage.Audience
{
    /// 観客の「盛り上がり度」を教えてくれるものを抽象化したインターフェース。
    /// 演出する側は、これだけを知っていればよい。
    public interface IExcitementSource
    {
        /// 盛り上がり度。0（静か）〜 1（最高潮）。
        float Excitement { get; }
    }
}
using System;

namespace LiveStage.Audience
{
    /// ★重要: 観客の入力元を抽象化するインターフェース。
    ///   演出する側は「これを実装した何か」だけを知っていればよい。
    ///   擬似観客でも、WebSocketでも、差し替えるだけで動く。
    public interface IAudienceInputSource
    {
        /// 入力が届いたときに発火するイベント。
        event Action<AudienceEvent> OnEventReceived;

        void Connect();
        void Disconnect();
    }
}
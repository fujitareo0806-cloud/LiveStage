namespace LiveStage.Audience
{
    /// 観客の入力の種類。
    /// enum = 「決まった選択肢の一覧」を表す型。
    /// 数字ではなく名前で扱えるので、コードが読みやすくなる。
    public enum AudienceEventType : byte
    {
        PenlightColor, // ペンライトの色変更
        Cheer,         // 歓声・リアクション
        Clap           // 拍手
    }
}
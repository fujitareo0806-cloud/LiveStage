using System;
using System.Collections.Generic;
using UnityEngine;

namespace LiveStage.Audience
{
    /// 複数の入力元（擬似観客、WebSocketなど）を束ねて、1つの入力元として見せる。
    /// ★重要: IAudienceInputSource を実装しているので、演出する側は、
    ///   中身が1つなのか複数なのかを知らなくてよい。
    public sealed class CompositeAudienceInput : MonoBehaviour, IAudienceInputSource
    {
        [SerializeField] private MonoBehaviour[] sourceBehaviours; // 束ねたい入力元の一覧

        public event Action<AudienceEvent> OnEventReceived;

        private IAudienceInputSource[] _sources;

        private void Awake()
        {
            // 未設定のときは、空の配列として扱う
            MonoBehaviour[] behaviours = sourceBehaviours ?? Array.Empty<MonoBehaviour>();
            List<IAudienceInputSource> list = new List<IAudienceInputSource>();

            foreach (MonoBehaviour behaviour in behaviours)
            {
                // 自分自身を束ねると、イベントが無限に回り続けるので、除く
                if (behaviour == null || ReferenceEquals(behaviour, this)) continue;

                if (behaviour is IAudienceInputSource source)
                {
                    list.Add(source);
                }
                else
                {
                    Debug.LogWarning($"CompositeAudienceInput: {behaviour.name} は IAudienceInputSource ではありません", this);
                }
            }

            _sources = list.ToArray();
        }

        // それぞれの入力元のイベントを、自分のイベントとして、そのまま転送する
        private void OnEnable()
        {
            foreach (IAudienceInputSource source in _sources) source.OnEventReceived += Forward;
        }

        private void OnDisable()
        {
            foreach (IAudienceInputSource source in _sources) source.OnEventReceived -= Forward;
        }

        private void Forward(AudienceEvent e) => OnEventReceived?.Invoke(e);

        public void Connect()
        {
            foreach (IAudienceInputSource source in _sources) source.Connect();
        }

        public void Disconnect()
        {
            foreach (IAudienceInputSource source in _sources) source.Disconnect();
        }
    }
}
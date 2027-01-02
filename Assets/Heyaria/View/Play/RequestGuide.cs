using System;
using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Heyaria.View
{
    /// <summary>飾っている間の、希望の一覧と床の目印。配置が変わるたびに確かめ、引き渡せるようになったら知らせる。</summary>
    internal sealed class RequestGuide : IDisposable
    {
        private readonly WishCard card;
        private readonly HintFloor floor;
        private ResidentRequest request;
        private RoomLayout shownLayout;
        private Wish shownWish;
        private IReadOnlyList<Wish> granted = Array.Empty<Wish>();
        private IReadOnlyList<Wish> knownGranted = Array.Empty<Wish>();
        private bool wasReady;
        private bool isInvited;

        /// <param name="wishArea">希望の一覧を入れる所。</param>
        /// <param name="cube">1 辺が 1 の立方体。</param>
        /// <param name="material">床の目印に使う材質。</param>
        /// <param name="parent">床の目印を置く所。</param>
        public RequestGuide(VisualElement wishArea, Mesh cube, Material material, Transform parent)
        {
            card = new WishCard(wishArea);
            floor = new HintFloor(cube, material, parent);
        }

        /// <summary>飾っているうちに、引き渡せるようになった。</summary>
        public event Action BecameReady;

        /// <summary>飾っているうちに、希望が新しくかなった。いくつか同時にかなっても 1 回だけ知らせる。</summary>
        public event Action WishGranted;

        public bool IsReady { get; private set; }

        /// <param name="newRequest">依頼。自由に飾るなら null。</param>
        /// <param name="layout">今の配置。</param>
        public void Show(ResidentRequest newRequest, RoomLayout layout)
        {
            request = newRequest;
            isInvited = false;
            card.Show(request);
            Check(layout);
            wasReady = IsReady;
            knownGranted = granted;
        }

        /// <summary>毎フレーム呼んでよい。</summary>
        /// <param name="layout">今の配置。</param>
        /// <param name="isDragging">家具を動かしている途中か。通り過ぎただけの場所では知らせない。</param>
        /// <param name="hasProblems">赤い所があるか。重ねて置いても希望の条件は満たせるので、直すまで祝わない。</param>
        public void Follow(RoomLayout layout, bool isDragging, bool hasProblems)
        {
            if (request == null) return;

            if (!ReferenceEquals(layout, shownLayout) || card.OpenWish != shownWish) Check(layout);
            if (isDragging) return;

            if (!hasProblems) CelebrateNewlyGranted();
            if (wasReady == IsReady) return;

            wasReady = IsReady;
            if (IsReady) BecameReady?.Invoke();
        }

        /// <summary>まだ引き渡せない理由。重なりは見てすぐ分かるので先に、通り道は、必ずの希望がそろってから伝える。</summary>
        /// <param name="trouble">先に直すとよい所。無ければ null。</param>
        public string WhatIsLeft(RoomTrouble trouble)
        {
            var left = request.Wishes.FirstOrDefault(wish => wish.IsRequired && !granted.Contains(wish));
            return left == null || (trouble != null && trouble.IsOverlap) ? trouble?.Text : $"「{request.TextOf(left)}」がかなうと、引き渡せます";
        }

        /// <summary>もう少し飾るかを誘う言葉を取り出す。しつこくならないように、部屋を開くたびに 1 回だけ。誘わないときは null。</summary>
        public string TakeInvitation()
        {
            if (isInvited || request?.Mood == null || granted.Contains(request.Mood)) return null;

            isInvited = true;
            return request.Mood.Mood.Invite;
        }

        /// <summary>床の目印を隠すか出す。</summary>
        public void SetFloorShown(bool isShown) => floor.SetShown(isShown);

        public void Dispose() => floor.Dispose();

        private void CelebrateNewlyGranted()
        {
            if (ReferenceEquals(knownGranted, granted)) return;

            var fresh = granted.Except(knownGranted).ToList();
            knownGranted = granted;
            if (fresh.Count == 0) return;

            card.Celebrate(fresh);
            WishGranted?.Invoke();
        }

        private void Check(RoomLayout layout)
        {
            shownLayout = layout;
            shownWish = card.OpenWish;
            IsReady = request != null && request.HandOverStateOf(layout) == HandOverState.Ready;
            granted = request == null ? Array.Empty<Wish>() : request.GrantedIn(layout);
            card.Follow(granted);
            floor.Show(shownWish?.MarksIn(layout));
        }
    }
}

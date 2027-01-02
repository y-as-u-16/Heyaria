using System;
using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Heyaria.View
{
    /// <summary>依頼を選ぶ・読む・引き渡す・見返すページと、その行き来。</summary>
    internal sealed class PlayPages
    {
        private const int PhotoWidth = 1080;
        private const int ThumbnailWidth = 240;

        private readonly PlaySession session;
        private readonly HomePage home;
        private readonly LetterPage letter;
        private readonly AlbumPage album;
        private readonly StoryPage story;

        public PlayPages(VisualElement parent, PlaySession session)
        {
            this.session = session;
            home = new HomePage(parent);
            letter = new LetterPage(parent);
            album = new AlbumPage(parent, entry => session.LoadPhoto(entry, ThumbnailWidth));
            story = new StoryPage(parent);
            home.RequestPicked += request => letter.Show(request, session.PreviousOf(request), session.Peek(request) != null, session.StartStyleOf(request));
            home.FreePicked += room => Open(() => FreeRoomPicked?.Invoke(room));
            home.AlbumPicked += ShowAlbum;
            letter.Started += request => Open(() => RequestPicked?.Invoke(request));
            album.EntryPicked += entry => ShowStory(entry, false, "", GiftArrival.None);
            story.RequestsRequested += () => ShowHome(true);
        }

        /// <summary>依頼の部屋を飾り始める。</summary>
        public event Action<ResidentRequest> RequestPicked;

        /// <summary>自由に飾り始める。引数は間取り。</summary>
        public event Action<Room> FreeRoomPicked;

        /// <param name="canClose">選ばずに閉じられるか。</param>
        /// <param name="notice">先に知らせる困りごと。無ければ空。</param>
        /// <param name="arrival">届いたお礼と、開いた依頼。無ければ null。</param>
        public void ShowHome(bool canClose, string notice = "", GiftArrival arrival = null)
        {
            home.Show(ListedRequests().Select(StatusOf), session.Album.Count, session.Rooms.Select(room => (room, session.HasFreeRoom(room))), canClose, notice, arrival ?? GiftArrival.None);
        }

        public void ShowAlbum() => album.Show(session.Album);

        /// <summary>引き渡した直後のセリフと、届いたお礼を見せる。</summary>
        public void ShowHandedOver(AlbumEntry entry, bool isKept, GiftArrival arrival)
        {
            ShowStory(entry, true, isKept ? "" : "写真か記録を、端末に残せませんでした。空き容量を確かめて、もう一度引き渡してみてください。", arrival);
        }

        /// <param name="insets">切り欠きやホームバーを避ける余白。x は左、y は下、z は右、w は上。</param>
        /// <param name="isLandscape">横向きか。</param>
        public void Arrange(Vector4 insets, bool isLandscape)
        {
            home.Arrange(insets, isLandscape);
            letter.Arrange(insets, isLandscape);
            album.Arrange(insets, isLandscape);
            story.Arrange(insets, isLandscape);
        }

        private void ShowStory(AlbumEntry entry, bool isJustNow, string notice, GiftArrival arrival)
        {
            var earlier = session.EarlierOf(entry);
            story.Show(entry, session.LoadPhoto(entry, PhotoWidth), earlier == null ? null : session.LoadPhoto(earlier, PhotoWidth), isJustNow, notice, arrival);
        }

        /// <summary>届いたつづきの手紙を先に並べる。まだ届いていない手紙があることは、知らせない。</summary>
        private IEnumerable<ResidentRequest> ListedRequests()
        {
            return session.Requests.Where(request => request.Continues == null || session.WaitingFor(request).Count == 0)
                .OrderByDescending(request => request.Continues != null && !session.HasHandedOver(request));
        }

        private RequestStatus StatusOf(ResidentRequest request)
        {
            var layout = session.Peek(request);
            return new RequestStatus(request, layout == null ? (int?)null : request.GrantedIn(layout).Count, session.HasHandedOver(request),
                session.WaitingFor(request), request.Gift != null && session.LimitOf(request.Gift.Furniture) > 0);
        }

        private void Open(Action start)
        {
            letter.Hide();
            home.Hide();
            start();
        }
    }
}

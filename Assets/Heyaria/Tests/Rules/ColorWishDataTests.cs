using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static Heyaria.Rules.Tests.RequestSamples;

namespace Heyaria.Rules.Tests
{
    /// <summary>アプリに入っている色の希望が、どの雰囲気でもほかの希望と一緒にかない、色だけで変わることを確かめる。</summary>
    public class ColorWishDataTests
    {
        private static readonly Dictionary<string, string> ColorWishes = new Dictionary<string, string> { ["haru"] = "blue", ["mio"] = "pair-color", ["aoi"] = "one-cloth", ["gen"] = "shop-color" };

        private static IEnumerable<object[]> RequestsInStyles() => ColorWishes.Keys.SelectMany(id => Styles.Select(style => new object[] { id, style.Id }));

        [TestCaseSource(nameof(RequestsInStyles))]
        public void どの雰囲気でもすべての希望を同時にかなえられる(string id, string styleId)
        {
            var request = Load(id);
            var style = Styles.Single(candidate => candidate.Id == styleId);

            var found = Painted(request, Unpainted(FindGrantingAll(request)).WithStyle(style));

            Assert.That(request.GrantedIn(found), Is.EqualTo(request.Wishes));
            Assert.That(request.HandOverStateOf(found), Is.EqualTo(HandOverState.Ready));
        }

        [TestCaseSource(nameof(ColorWishes))]
        public void 色の希望は色だけでかなったり外れたりし必ずにはしない(KeyValuePair<string, string> wished)
        {
            var request = Load(wished.Key);
            var wish = request.Wishes.Single(candidate => candidate.Id == wished.Value);
            var unpainted = Unpainted(FindGrantingAll(request));

            Assert.That(wish.IsRequired, Is.False);
            Assert.That(request.GrantedIn(unpainted), Is.EqualTo(request.Wishes.Except(new[] { wish })), "最初の色のままなら、ほかの希望だけがかなう");
            Assert.That(request.HandOverStateOf(unpainted), Is.EqualTo(HandOverState.Ready), "色をそろえなくても引き渡せる");
            Assert.That(request.SpeechFor(unpainted), Is.Not.EqualTo(request.SpeechFor(Painted(request, unpainted))));
        }

        [TestCaseSource(nameof(RequestsInStyles))]
        public void どの雰囲気でも色を選ぶまで色の希望はかなわない(string id, string styleId)
        {
            // クラシックはソファもクッションもマスタードなので、クッションを足した人の色選びとして認める
            if (id == "mio" && styleId == "classic") Assert.Ignore();
            var request = Load(id);
            var style = Styles.Single(candidate => candidate.Id == styleId);
            var wish = request.Wishes.Single(candidate => candidate.Id == ColorWishes[id]);

            Assert.That(request.GrantedIn(Initial.WithStyle(style)), Has.No.Member(wish), "始めたとき");
            Assert.That(request.GrantedIn(Unpainted(FindGrantingAll(request)).WithStyle(style)), Has.No.Member(wish), "置き方をそろえたとき");
        }

        [TestCaseSource(nameof(ColorWishes))]
        public void 色を替えられるものすべてに目印が付く(KeyValuePair<string, string> wished)
        {
            var request = Load(wished.Key);
            var unpainted = Unpainted(FindGrantingAll(request));
            var painted = Painted(request, unpainted);
            var wish = request.Wishes.Single(candidate => candidate.Id == wished.Value);
            // 1 つだけ塗り残して希望が外れるものが、替えなければならないもの
            var left = unpainted.Placements.Where(item => item.Color != null && !wish.IsGranted(painted.Paint(item.Id, item.Color.Id))).ToList();

            Assert.That(wish.MarksIn(unpainted).Cells, Is.SupersetOf(left.SelectMany(item => item.Footprint.Cells()).Distinct()));
            if (wished.Key == "aoi") Assert.That(left.Select(item => item.Furniture.Id), Is.SupersetOf(new[] { "bed", "sofa", "rug" }));
        }

        [Test]
        public void アオイさんの色の希望はラグを敷くまでかなわない()
        {
            var request = Load("aoi");
            var all = Painted(request, FindGrantingAll(request));
            var withoutRug = new RoomLayout(all.Room, all.Placements.Where(item => item.Furniture.Id != "rug"));

            Assert.That(request.GrantedIn(withoutRug).Select(wish => wish.Id), Has.No.Member("one-cloth"));
        }

        [TestCase("haru", "mustard")]
        [TestCase("sota", "charcoal")]
        [TestCase("mio", "sage")]
        [TestCase("aoi", "white")]
        [TestCase("gen", "walnut")]
        [TestCase("kaho-riku", "blue")]
        [TestCase("tome-mao", "sage")]
        public void 希望に無い色の選び方にも気づいて話す(string id, string colorId)
        {
            var request = Load(id);
            var layout = WithAccessories(WithAccessoriesFor(request), NearCenter, "cushion", "lamp");
            var color = Catalog.Furniture.SelectMany(furniture => furniture.Colors).First(candidate => candidate.Id == colorId);
            if (id == "gen") layout = WithAccessories(layout, NearCenter, "desk");

            var painted = layout.Placements.Where(item => item.Furniture.Colors.Contains(color)).Aggregate(layout, (current, item) => current.Paint(item.Id, colorId));

            Assert.That(request.SpeechFor(painted).Any(line => line.Contains(color.Name)), Is.True, color.Name);
            Assert.That(request.SpeechFor(layout).Any(line => line.Contains(color.Name)), Is.False, "塗る前から言っている");
        }

        private static RoomLayout Unpainted(RoomLayout layout)
        {
            return new RoomLayout(layout.Room, layout.Placements.Select(item => new PlacedFurniture(item.Id, item.Furniture, item.Position, item.Rotation)));
        }
    }
}

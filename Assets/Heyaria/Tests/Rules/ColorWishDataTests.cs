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

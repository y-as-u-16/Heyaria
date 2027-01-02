using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static Heyaria.Rules.Tests.RequestSamples;

namespace Heyaria.Rules.Tests
{
    /// <summary>アプリに入っている依頼が、考えれば必ず解けることと、お礼をもらいながら最後まで進めることを確かめる。</summary>
    public class RequestDataTests
    {
        [TestCaseSource(typeof(RequestSamples), nameof(All))]
        public void 依頼は必須が2つか3つで希望はおまかせを除いて3つから5つ(string id)
        {
            var request = Load(id);

            Assert.That(request.Id, Is.EqualTo(id), "ファイル名と id をそろえる");
            Assert.That(request.Wishes.Count(wish => wish.IsRequired), Is.InRange(2, 3));
            Assert.That(request.Wishes.Count(wish => wish.Mood == null), Is.InRange(3, 5));
        }

        [TestCaseSource(typeof(RequestSamples), nameof(FirstLetters))]
        public void 最初の配置では必須がどれもかなっていない(string id)
        {
            var request = Load(id);

            Assert.That(request.GrantedIn(Initial).Where(wish => wish.IsRequired), Is.Empty);
            Assert.That(request.HandOverStateOf(Initial), Is.EqualTo(HandOverState.WishesLeft));
        }

        [TestCaseSource(typeof(RequestSamples), nameof(Pairs))]
        public void ふたりの依頼は最初の配置でも家具を足しただけでも必須がまずそろわない(string id)
        {
            var request = Load(id);
            var start = InitialOf(request);

            Assert.That(request.HandOverStateOf(start), Is.EqualTo(HandOverState.WishesLeft));

            var added = Cells(start).Select(near => WithAccessories(start, near, NeededFor(request))).ToList();
            var ready = added.Count(layout => request.HandOverStateOf(layout) == HandOverState.Ready);
            Assert.That((double)ready / added.Count, Is.LessThan(0.05), "見ている場所によっては、考えずに引き渡せてしまう");
        }

        [TestCaseSource(typeof(RequestSamples), nameof(Pairs))]
        public void ふたりの依頼ではどちらか片方だけがうれしい引き渡し方がある(string id)
        {
            var request = Load(id);
            var ready = ReadyLayouts(request).ToList();

            foreach (var resident in request.Residents)
            {
                var other = request.Residents.Single(candidate => candidate != resident);
                var wanted = request.Wishes.Where(wish => wish.IsRequired || wish.From == resident.Name).ToList();
                int CountLeft(RoomLayout layout) => wanted.Count(wish => !wish.IsGranted(layout)) + (request.IsHappy(other, request.Wishes.Where(wish => wish.IsGranted(layout)).ToList()) ? 1 : 0);

                // 組によって見つけやすい探し方が違うので、両方で探す
                var found = ready.FirstOrDefault(layout => CountLeft(layout) == 0) ?? LayoutSearch.Find(WithAccessoriesFor(request), CountLeft, 30);

                Assert.That(found, Is.Not.Null, resident.Name);
                Assert.That(request.HandOverStateOf(found), Is.EqualTo(HandOverState.Ready));
                Assert.That(request.SpeechFor(found).First(), Does.StartWith($"{resident.Name}「"));
            }
        }

        [TestCase("aoi", "desk", "chair")]
        [TestCase("gen", "shelf", "chair")]
        public void もらった家具を足しただけでは必須がまずそろわない(string id, string first, string second)
        {
            var request = Load(id);

            var added = Cells(Initial).SelectMany(near => new[] { WithAccessories(Initial, near, first, second), WithAccessories(Initial, near, second, first) }).ToList();
            var ready = added.Count(layout => request.HandOverStateOf(layout) == HandOverState.Ready);

            Assert.That((double)ready / added.Count, Is.LessThan(0.05), "見ている場所によっては、考えずに引き渡せてしまう");
        }

        [TestCaseSource(typeof(RequestSamples), nameof(Openings))]
        public void 家具を1つ動かすだけでは必須がそろわない(string id)
        {
            var request = Load(id);

            Assert.That(OneMoveFrom(WithAccessoriesFor(request)).Count(layout => request.HandOverStateOf(layout) == HandOverState.Ready), Is.Zero);
        }

        [TestCaseSource(typeof(RequestSamples), nameof(All))]
        public void すべての希望を同時にかなえる置き方がある(string id)
        {
            var request = Load(id);

            var found = FindGrantingAll(request);

            Assert.That(found, Is.Not.Null, "見つからなければ、希望どうしがぶつかりすぎている");
            Assert.That(PlacementRules.InspectAll(found).Overlaps, Is.Empty);
            Assert.That(PlacementRules.InspectAll(found).BlockedGoals, Is.Empty);
            Assert.That(request.GrantedIn(found).Count, Is.EqualTo(request.Wishes.Count));
            Assert.That(request.HandOverStateOf(found), Is.EqualTo(HandOverState.Ready));
        }

        [TestCaseSource(typeof(RequestSamples), nameof(Openings))]
        public void 置き方が違えば引き渡しのセリフも違う(string id)
        {
            var request = Load(id);

            var speeches = SolutionsOf(request).Select(layout => string.Join("\n", request.SpeechFor(layout))).Distinct().ToList();

            Assert.That(speeches.Count, Is.GreaterThanOrEqualTo(4));
        }

        [TestCase("haru", "大きな窓のそばに、描く机", "table-1", true)]
        [TestCase("haru", "ドアの向こうの寝室", "sofa-1", false)]
        [TestCase("sota", "リビングの奥", "bed-1", false)]
        [TestCase("sota", "部屋のすみの", "bed-1", false)]
        [TestCase("mio", "奥の部屋にお茶のテーブル", "table-1", true)]
        [TestCase("kaho-riku", "寝室の窓の光で", "bed-1", true)]
        [TestCase("kaho-riku", "寝室のベッドが、玄関からは見えない", "bed-1", true)]
        [TestCase("tome-mao", "ドアのむこうの、寝室の窓", "sofa-1", false)]
        public void セリフに出る場所と家具のある部屋が合っている(string id, string phrase, string furniture, bool isInBedroom)
        {
            var request = Load(id);
            var bedroom = request.Room.Id == "1ldk-b" ? new CellRect(new GridPoint(9, 1), 6, 6) : new CellRect(new GridPoint(1, 1), 7, 6);

            var said = ReadyLayouts(request).Where(layout => request.SpeechFor(layout).Any(line => line.Contains(phrase))).ToList();

            Assert.That(said, Is.Not.Empty, "このセリフを言う置き方が無い");
            Assert.That(said.Where(layout => layout.Get(furniture).Footprint.Cells().Any(bedroom.Contains) != isInBedroom)
                .Select(layout => $"{layout.Get(furniture).Footprint}"), Is.Empty);
        }

        [Test]
        public void 机を足していないうちはリクの希望に印が付かない()
        {
            var request = Load("kaho-riku");

            Assert.That(request.GrantedIn(InitialOf(request)).Where(wish => wish.Id.StartsWith("night")), Is.Empty);
        }

        [Test]
        public void つづきの依頼は前の依頼と同じ間取りで飾る()
        {
            foreach (var request in All.Select(Load).Where(request => request.Continues != null))
            {
                Assert.That(request.Room.Id, Is.EqualTo(Load(request.Continues.RequestId).Room.Id), request.Id);
            }
        }

        [Test]
        public void もらった本棚でベッドをかくしてもセリフの部屋が合っている()
        {
            var request = Load("sota");
            var hidden = request.Wishes.Single(wish => wish.Id == "hidden-bed");
            var bedroom = new CellRect(new GridPoint(1, 1), 7, 6);

            var layouts = OneMoveFrom(WithAccessories(Initial, new GridPoint(8, 9), "shelf")).Where(layout => hidden.IsGranted(layout) && PlacementRules.InspectAll(layout).Overlaps.Count == 0).ToList();
            var inBedroom = layouts.Where(layout => layout.Get("bed-1").Footprint.Cells().All(bedroom.Contains)).ToList();

            Assert.That(inBedroom, Is.Not.Empty, "本棚が寝室のベッドをかくす置き方が無い");
            Assert.That(inBedroom.Where(layout => !request.SpeechFor(layout).Any(line => line.Contains("寝室のまま"))).Select(layout => layout.Get("bed-1").Footprint.ToString()).Distinct(), Is.Empty);
            Assert.That(layouts.Except(inBedroom).Where(layout => request.SpeechFor(layout).Any(line => line.Contains("寝室のまま"))).Select(layout => layout.Get("bed-1").Footprint.ToString()).Distinct(), Is.Empty);
        }

        [Test]
        public void お茶の希望の色が付いた床にテーブルをかけるとかなう()
        {
            var tea = Load("mio").Wishes.Single(wish => wish.Id == "tea");
            var sofaInTheMiddle = LayoutSearch.Replace(Initial, new PlacedFurniture("sofa-1", Initial.Get("sofa-1").Furniture, new GridPoint(6, 9), Rotation.Deg180));

            var marks = tea.MarksIn(sofaInTheMiddle).Cells;
            var touching = OneMoveFrom(sofaInTheMiddle).Where(layout => layout.Get("table-1") != sofaInTheMiddle.Get("table-1"))
                .Where(layout => layout.Get("table-1").Footprint.Cells().Any(marks.Contains)).ToList();

            Assert.That(touching, Is.Not.Empty);
            Assert.That(touching.Where(layout => !tea.IsGranted(layout)), Is.Empty);
        }

        [Test]
        public void はじめの三人は最初から選べて順番を決めない()
        {
            var progress = new Progress(All.Select(Load).ToList(), new string[0]);

            Assert.That(All.Select(Load).Where(request => progress.WaitingFor(request).Count == 0).Select(request => request.Id), Is.EqualTo(new[] { "haru", "sota", "mio" }));
        }

        [TestCaseSource(typeof(RequestSamples), nameof(All))]
        public void 依頼が開いたときには希望に出てくる家具をもう持っている(string id)
        {
            var request = Load(id);
            var progress = new Progress(All.Select(Load).ToList(), request.OpensAfter);

            Assert.That(request.OpensAfter, Is.SubsetOf(All), "無い ID を書くと、条件が抜け落ちる");
            var words = string.Join("\n", request.Wishes.Select(wish => wish.Text));
            var needed = Catalog.Furniture.Where(item => item.IsAccessory && words.Contains(item.Name)).ToList();
            Assert.That(needed.Where(item => progress.LimitOf(item) == 0).Select(item => item.Name), Is.Empty);
        }

        [Test]
        public void 全員に引き渡すとお礼の家具が上限までそろう()
        {
            var requests = FirstLetters.Select(Load).ToList();
            var progress = new Progress(requests, FirstLetters);

            Assert.That(requests.Select(request => request.Gift.Furniture.Name), Is.EqualTo(new[] { "机", "本棚", "いす", "本棚", "いす" }));
            Assert.That(requests.Select(request => progress.LimitOf(request.Gift.Furniture)), Is.EqualTo(requests.Select(request => request.Gift.Furniture.Limit)));
        }

        [Test]
        public void はじめの三人の必須をひとつの置き方でまとめてかなえてはいない()
        {
            var firstSolutions = FirstLetters.Take(3).Select(Load).ToDictionary(request => request, request => SolutionsOf(request)[0]);

            foreach (var solution in firstSolutions.Values)
            {
                Assert.That(firstSolutions.Keys.Count(request => request.HandOverStateOf(solution) == HandOverState.Ready), Is.LessThan(3));
            }
        }
    }
}

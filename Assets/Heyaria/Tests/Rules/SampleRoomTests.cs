using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using NUnit.Framework;

namespace Heyaria.Rules.Tests
{
    public class SampleRoomTests
    {
        // Unity と dotnet test で作業フォルダが違うため、このファイルの場所からたどる
        private static string ReadData(string name, [CallerFilePath] string thisFile = "")
        {
            return File.ReadAllText(Path.Combine(Path.GetDirectoryName(thisFile), "..", "..", "Data", name));
        }

        private static RoomLayout Load(string room)
        {
            return RoomDataLoader.LoadRoom(ReadData(Path.Combine("Rooms", room)), RoomDataLoader.LoadCatalog(ReadData("furniture.json")));
        }

        [TestCase("1ldk-a.json", 4)]
        [TestCase("1ldk-b.json", 5)]
        public void サンプルの部屋は重なりが無く全部の窓へ歩ける(string room, int furnitureCount)
        {
            var layout = Load(room);

            var report = PlacementRules.InspectAll(layout);

            Assert.That(layout.Placements.Count, Is.EqualTo(furnitureCount));
            Assert.That(report.Overlaps, Is.Empty);
            Assert.That(report.BlockedGoals, Is.Empty);
        }

        [Test]
        public void サンプルの部屋でベッドをドアの前へ動かすと寝室の窓へ行けない()
        {
            var layout = Load("1ldk-a.json").Move("bed-1", new GridPoint(3, 2));

            var report = PlacementRules.Inspect(layout, "bed-1");

            Assert.That(report.CanPlace, Is.True);
            Assert.That(report.BlockedGoals.Select(g => g.Name), Is.EqualTo(new[] { "寝室の窓" }));
        }

        [Test]
        public void 小物は4種類あり3個までで家具も小物も5色から選べる()
        {
            var catalog = RoomDataLoader.LoadCatalog(ReadData("furniture.json"));
            var accessories = catalog.Furniture.Where(item => item.IsAccessory).ToList();

            Assert.That(accessories.Select(item => item.Name), Is.EqualTo(new[] { "ラグ", "植物", "ランプ", "クッション" }));
            Assert.That(accessories.Select(item => item.Limit), Is.All.EqualTo(3));
            Assert.That(catalog.Furniture.Where(item => item.Id != "washer").Select(item => item.Colors.Count), Is.All.EqualTo(5));
        }

        [TestCase("nordic.json", "北欧風", "北欧風のくつろげる部屋")]
        [TestCase("hotel.json", "ホテル風", "ホテルのような落ち着く部屋")]
        [TestCase("classic.json", "クラシック", "古い洋館のような優雅な部屋")]
        public void アプリに入っている雰囲気を読める(string file, string name, string theme)
        {
            var style = RoomDataLoader.LoadStyle(ReadData(Path.Combine("Styles", file)), RoomDataLoader.LoadCatalog(ReadData("furniture.json")));

            Assert.That(style.Name, Is.EqualTo(name));
            Assert.That(style.Theme.Name, Is.EqualTo(theme));
            Assert.That(style.Id + ".json", Is.EqualTo(file), "id が重なると、選んだ雰囲気を見分けられない");
        }

        [TestCase("1ldk-a.json")]
        [TestCase("1ldk-b.json")]
        public void サンプルの部屋には小物を上限まで足せて赤くならない(string room)
        {
            var layout = Load(room);
            foreach (var accessory in RoomDataLoader.LoadCatalog(ReadData("furniture.json")).Furniture.Where(item => item.IsAccessory && !item.IsFlat))
            {
                while (!AccessoryRules.IsFull(layout, accessory))
                {
                    var result = AccessoryRules.Add(layout, accessory, new GridPoint(7, 8));
                    Assert.That(result.Outcome, Is.EqualTo(AddOutcome.Added), accessory.Name);
                    layout = result.Layout;
                }
            }

            var report = PlacementRules.InspectAll(layout);
            Assert.That(report.CanPlace && report.IsPassable, Is.True);
        }
    }
}

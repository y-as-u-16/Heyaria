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
    }
}

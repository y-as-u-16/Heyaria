using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Heyaria.Editor;
using Heyaria.Rules;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Heyaria.View.Tests
{
    /// <summary>家具の形を作る部品。</summary>
    public class LookShapeTests
    {
        private const float Tolerance = 0.001f;

        // 葉の根元と先は三角形がつぶれていて、計算の誤差で裏返る
        private const float DegenerateArea = 0.000001f;
        private readonly List<Object> created = new List<Object>();

        private static IEnumerable<string> StyleIds => LookStyle.All().Select(style => style.Id);

        [TearDown]
        public void TearDown()
        {
            foreach (var item in created) Object.DestroyImmediate(item);
            created.Clear();
        }

        [Test]
        public void 既製の形は決めた大きさになり床に立って正面が手前を向く()
        {
            // 低い側（z が大きい側）を正面とみなす
            var made = Shrink(Slope(), new Vector3(4f, 1f, 2f));

            Assert.That(Vector3.Distance(made.bounds.size, new Vector3(4f, 1f, 2f)), Is.LessThan(Tolerance));
            Assert.That(Vector3.Distance(made.bounds.center, new Vector3(0f, 0.5f, 0f)), Is.LessThan(Tolerance));
            Assert.That(made.vertices.Where(p => p.y < Tolerance).Select(p => p.z), Is.All.EqualTo(-1f).Within(Tolerance));
        }

        [Test]
        public void 既製の形は縦横の縮め方が違っても面の向きと模様が合う()
        {
            var original = Slope();
            var made = Shrink(original, new Vector3(4f, 1f, 2f));

            var (points, corners) = (made.vertices, made.triangles);
            var face = Vector3.Cross(points[corners[1]] - points[corners[0]], points[corners[2]] - points[corners[0]]).normalized;
            Assert.That(made.normals.Select(normal => Vector3.Distance(normal, face)), Is.All.LessThan(Tolerance));
            Assert.That(made.uv, Is.EqualTo(original.uv));
        }

        [Test]
        public void 既製の形に無い部分の名前はエラーになる()
        {
            Assert.That(() => LookAssets.LoadModel("sofa_03", "piano"), Throws.TypeOf<FileNotFoundException>().With.Message.Contains("piano"));
        }

        [Test]
        public void 環境光の画像が無いとエラーになる() => Assert.That(() => LookAssets.LoadSky("nowhere"), Throws.TypeOf<FileNotFoundException>());

        [Test]
        public void 回した形は決めた足元に立つ()
        {
            var draft = new MeshDraft();
            LatheShape.AddTo(draft, 0, 1f, new Vector3(2f, 0f, 3f), new[] { new Vector2(0.5f, 0f), new Vector2(0.5f, 1f) });

            Assert.That(Vector3.Distance(Keep(draft.ToMesh("Post")).bounds.center, new Vector3(2f, 0.5f, 3f)), Is.LessThan(Tolerance));
        }

        [Test]
        public void なめらかに回した形は同じ点の法線がそろう()
        {
            var profile = new[] { (0.5f, 0f), (0.3f, 0.5f), (0.4f, 1f) };

            Assert.That(SplitNormalsOf(profile, (recipe, points) => recipe.Lathe(0, Vector3.zero, points)), Is.GreaterThan(0));
            Assert.That(SplitNormalsOf(profile, (recipe, points) => recipe.SmoothLathe(0, Vector3.zero, points)), Is.Zero);
        }

        [Test]
        public void 大きな丸みは面を増やしても穴が無く決めた大きさになる()
        {
            var size = new Vector3(2f, 0.6f, 1.4f);
            var made = Keep(BoxOf(size, 0.25f));

            Assert.That(OpenEdgesOf(made), Is.Zero);
            Assert.That(Vector3.Distance(made.bounds.size, size), Is.LessThan(Tolerance));
            Assert.That(made.triangles.Length, Is.GreaterThan(Keep(BoxOf(size, 0.15f)).triangles.Length));
        }

        [Test]
        public void しわを付けても面がつながり決めた高さより大きくずれない()
        {
            const float wrinkle = 0.05f;
            var size = new Vector3(2f, 0.6f, 1.4f);
            var draft = new MeshDraft();
            new RoundedBox(Vector3.up, size, 0.1f, wrinkle: wrinkle).AddTo(draft, 0, 1f);
            var made = Keep(draft.ToMesh("Cloth"));

            Assert.That(OpenEdgesOf(made), Is.Zero);
            for (var axis = 0; axis < 3; axis++) Assert.That(made.bounds.size[axis], Is.EqualTo(size[axis]).Within(wrinkle * 2f));
            Assert.That(made.normals.Select(normal => normal.magnitude), Is.All.EqualTo(1f).Within(Tolerance));
            var top = made.vertices.Where(p => p.y > 1.2f && Mathf.Abs(p.x) < 0.8f && Mathf.Abs(p.z) < 0.5f).Select(p => p.y).ToList();
            Assert.That(top.Max() - top.Min(), Is.GreaterThan(wrinkle / 5f));
        }

        [Test]
        public void しわの面を減らしても穴が無く大きさはほぼ変わらない()
        {
            Mesh ClothOf(int leastSteps)
            {
                var draft = new MeshDraft();
                new RoundedBox(Vector3.up, new Vector3(0.8f, 0.26f, 1.2f), 0.1f, 0.05f, wrinkle: 0.03f, leastSteps: leastSteps).AddTo(draft, 0, 1f);
                return Keep(draft.ToMesh("Cloth"));
            }

            var (fine, coarse) = (ClothOf(RoundedBox.DefaultLeastSteps), ClothOf(1));
            Assert.That(coarse.triangles.Length, Is.LessThan(fine.triangles.Length * 0.7f));
            Assert.That(OpenEdgesOf(coarse), Is.Zero);
            Assert.That(Vector3.Distance(coarse.bounds.size, fine.bounds.size), Is.LessThan(0.03f));
        }

        [TestCase(0f)]
        [TestCase(-78f)]
        public void クッションの縫い目は角の丸みに沿って一周する(float tilt)
        {
            var center = new Vector3(1f, 2f, 3f);
            var size = new Vector3(2f, 0.4f, 1.2f);
            var draft = new MeshDraft();
            new CushionPiping(center, size, 0.1f, tilt).AddTo(draft, 0, 1f);
            var made = Keep(draft.ToMesh("Piping"));

            var back = Quaternion.Inverse(Quaternion.Euler(tilt, 0f, 0f));
            var flat = made.vertices.Select(point => back * (point - center)).ToList();
            Assert.That(flat.Select(p => Mathf.Abs(p.x)), Is.All.LessThan(size.x / 2f));
            Assert.That(flat.Select(p => Mathf.Abs(p.y)), Is.All.LessThan(size.y / 2f).And.All.GreaterThan(0.1f));
            Assert.That(flat.Select(p => Mathf.Abs(p.z)), Is.All.LessThan(size.z / 2f));
            Assert.That(flat.Max(p => p.x), Is.GreaterThan(size.x / 2f - 0.1f));
            Assert.That(flat.Max(p => p.z), Is.GreaterThan(size.z / 2f - 0.1f));
            Assert.That(flat.Count(p => p.y > 0f), Is.EqualTo(flat.Count / 2), "表と裏の両方に要る");
            Assert.That(OpenEdgesOf(made), Is.Zero);
            Assert.That(FacesAgainstNormals(made), Is.Zero);
        }

        [Test]
        public void クッションのひもだけ別の材質にできる()
        {
            Mesh CushionOf(int? pipingSlot)
            {
                var recipe = new FurnitureRecipe("cushion", 0f, Plain("Cloth"), Plain("Piping"));
                recipe.PipedCushion(0, Vector3.up, new Vector3(1f, 0.2f, 1f), 0.09f, 0.05f, pipingSlot: pipingSlot);
                return Keep(recipe.ToMesh());
            }

            var (same, separate) = (CushionOf(null), CushionOf(1));
            Assert.That(same.subMeshCount, Is.EqualTo(1));
            Assert.That(separate.subMeshCount, Is.EqualTo(2));
            Assert.That(separate.triangles, Has.Length.EqualTo(same.triangles.Length));
        }

        [Test]
        public void 天井の照明は天井に付いた丸い形で真下から縁へ模様が進む()
        {
            foreach (var lamp in Lamps())
            {
                var draft = new MeshDraft();
                lamp.AddTo(draft);
                var made = Keep(draft.ToMesh("Lamp"));
                var (points, patterns) = (made.vertices, made.uv);

                Assert.That(made.bounds.max.y, Is.EqualTo(lamp.Center.y).Within(Tolerance));
                Assert.That(made.bounds.min.y, Is.EqualTo(lamp.Center.y - lamp.Thickness).Within(Tolerance));
                Assert.That(made.bounds.size.x, Is.EqualTo(lamp.Radius * 2f).Within(Tolerance));
                Assert.That(FacesAgainstNormals(made), Is.Zero);
                Assert.That(points.Where((_, i) => patterns[i].y < Tolerance).Select(p => Vector3.Distance(p, lamp.Center + Vector3.down * lamp.Thickness)), Is.All.LessThan(Tolerance));
                Assert.That(points.Where((_, i) => patterns[i].y > 1f - Tolerance).Select(p => p.y), Is.All.EqualTo(lamp.Center.y).Within(Tolerance));

                float ReachOf(Vector3 point) => new Vector2(point.x - lamp.Center.x, point.z - lamp.Center.z).magnitude;
                Assert.That(points.Where(p => ReachOf(p) > lamp.Radius - Tolerance).Select(p => p.y), Is.All.EqualTo(lamp.Center.y).Within(Tolerance), "側面が垂直だと角ばって見える");
                Assert.That(points.Where(p => p.y < made.bounds.min.y + Tolerance).Select(ReachOf), Is.All.LessThan(lamp.Radius / 2f), "底が平らだと角ばって見える");
            }
        }

        [Test]
        public void 天井の照明は部屋より十分に小さく大きさが違っても光の量は変わらない()
        {
            foreach (var lamp in Lamps())
            {
                Assert.That(lamp.Radius * 2f, Is.LessThan(EyeLevelMeshes.CeilingHeight / 4f), "大きすぎると部屋が小さく見える");
                Assert.That(lamp.Boost * lamp.Radius * lamp.Radius, Is.EqualTo(lamp.Radius > 0.3f ? 0.56f : 0.32f).Within(Tolerance));
            }

            foreach (var layout in new[] { SampleRoom.Layout, SampleRoom.LayoutB })
            {
                var lamps = EyeLevelLamp.For(layout.Room.Id);
                Assert.That(lamps.Count(lamp => lamp.Radius > 0.3f), Is.EqualTo(3), "寝室・リビング・ダイニング");
                Assert.That(lamps.Select(lamp => new GridPoint(Mathf.FloorToInt(lamp.Center.x), Mathf.FloorToInt(-lamp.Center.z))).Where(cell => !layout.Room.Map.IsFloorAt(cell)), Is.Empty, "部屋の外や壁の上の照明");
            }
        }

        private static IEnumerable<EyeLevelLamp> Lamps() => EyeLevelLamp.For("1ldk-a").Concat(EyeLevelLamp.For("1ldk-b"));

        [TestCaseSource(nameof(StyleIds))]
        public void 保存した照明の絵は中心から縁へ暗くなる(string styleId)
        {
            var style = StyleOf(styleId);
            var path = LookAssets.PathOf(style, "Eye Level Lamp");
            var picture = (Texture2D)AssetDatabase.LoadAssetAtPath<Material>(path).mainTexture;

            var shades = Enumerable.Range(0, picture.height).Select(y => picture.GetPixel(0, y)).ToList();
            Assert.That(HexOf(shades.First()), Is.EqualTo(HexOf(style.EyeLevel.Lamp)));
            Assert.That(HexOf(shades.Last()), Is.EqualTo(HexOf(style.EyeLevel.LampEdge)));
            Assert.That(shades.Select(shade => shade.grayscale), Is.Ordered.Descending);
            Assert.That(picture.wrapMode, Is.EqualTo(TextureWrapMode.Clamp), "端の色が反対の端に混ざる");
        }

        [Test]
        public void テーブルの木目は弱く平均の色は決めた色と合う()
        {
            var pattern = LookPattern.TablePlanks;
            var picture = new Texture2D(1, 1);
            created.Add(picture);
            picture.LoadImage(File.ReadAllBytes($"{LookAssets.Root}/Textures/{pattern.Texture}_diff.jpg"));
            var pixels = picture.GetPixels();
            var average = pixels.Aggregate(Color.clear, (sum, pixel) => sum + pixel) / pixels.Length;
            var spread = Mathf.Sqrt(pixels.Average(pixel => Mathf.Pow(pixel.grayscale - average.grayscale, 2f))) / average.grayscale;

            for (var channel = 0; channel < 3; channel++) Assert.That(average[channel], Is.EqualTo(pattern.Average[channel]).Within(0.015f));
            Assert.That(spread, Is.InRange(0.02f, 0.06f), "強いと白いテーブルが古い木に見え、弱いと木に見えない");
        }

        [Test]
        public void 幅の広い葉は表と裏があり模様が1枚に1つ収まる()
        {
            var draft = new MeshDraft();
            new BroadLeafShape(Vector3.up, 90f, 0.5f, 0.2f, 0.3f).AddTo(draft, 0);
            var made = Keep(draft.ToMesh("Leaf"));

            Assert.That(made.bounds.max.x, Is.EqualTo(0.5f).Within(Tolerance));
            Assert.That(made.bounds.size.z, Is.InRange(0.27f, 0.3f + Tolerance));
            Assert.That(made.uv.SelectMany(uv => new[] { uv.x, uv.y }), Is.All.InRange(0f, 1f));
            Assert.That(made.normals.Count(normal => normal.y > 0f), Is.EqualTo(made.vertexCount / 2));
            Assert.That(FacesAgainstNormals(made), Is.Zero);
        }

        [TestCaseSource(nameof(StyleIds))]
        public void カーテンは保存しても布を通る光が残る(string styleId)
        {
            var style = StyleOf(styleId);

            Assert.That(LookAssets.Load(style, style.EyeLevel.Curtain).IsKeywordEnabled("_EMISSION"), Is.True);
        }

        [TestCaseSource(nameof(StyleIds))]
        public void 窓の外には決めた絵が見える(string styleId)
        {
            var style = StyleOf(styleId);
            var picture = AssetDatabase.LoadAssetAtPath<Material>(LookAssets.PathOf(style, "Eye Level Outside")).mainTexture;

            Assert.That(picture.name, Is.EqualTo(style.EyeLevel.OutsidePicture));
        }

        [Test]
        public void 窓の外の絵が無いとエラーになる()
        {
            Assert.That(() => LookAssets.SavePicture(LookStyle.All()[0], "Nowhere", "nowhere", Color.white), Throws.TypeOf<FileNotFoundException>());
        }

        private static LookStyle StyleOf(string styleId) => LookStyle.All().Single(style => style.Id == styleId);

        /// <summary>z が増えるほど低くなる坂。</summary>
        private Mesh Slope()
        {
            var mesh = new Mesh
            {
                vertices = new[] { new Vector3(0f, 3f, 0f), new Vector3(0f, 1f, 5f), new Vector3(1f, 1f, 5f), new Vector3(1f, 3f, 0f) },
                uv = new[] { new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 1f) },
                triangles = new[] { 0, 1, 2, 0, 2, 3 },
            };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return Keep(mesh);
        }

        /// <summary>面の表が、法線と逆を向いている三角形の数。逆だと、その側から見えない。</summary>
        private static int FacesAgainstNormals(Mesh mesh)
        {
            var (points, normals, corners) = (mesh.vertices, mesh.normals, mesh.triangles);
            return Enumerable.Range(0, corners.Length / 3).Count(i =>
            {
                var (a, b, c) = (corners[i * 3], corners[i * 3 + 1], corners[i * 3 + 2]);
                return Vector3.Dot(Vector3.Cross(points[b] - points[a], points[c] - points[a]), normals[a] + normals[b] + normals[c]) < -DegenerateArea;
            });
        }

        /// <summary>片側にしか面が無い辺の数。0 なら穴が無い。</summary>
        private static int OpenEdgesOf(Mesh mesh)
        {
            var points = mesh.vertices.Select(point => Vector3Int.RoundToInt(point * 10000f)).ToArray();
            var corners = mesh.triangles;
            var edges = new HashSet<(Vector3Int, Vector3Int)>();
            for (var i = 0; i < corners.Length; i++)
            {
                var next = i % 3 == 2 ? i - 2 : i + 1;
                edges.Add((points[corners[i]], points[corners[next]]));
            }

            return edges.Count(edge => !edges.Contains((edge.Item2, edge.Item1)));
        }

        /// <summary>同じ点なのに面の向きが食い違い、段に見える所の数。</summary>
        private int SplitNormalsOf((float, float)[] profile, Action<FurnitureRecipe, (float, float)[]> turn)
        {
            var recipe = new FurnitureRecipe("post", 0f, Plain("Post"));
            turn(recipe, profile);
            var mesh = Keep(recipe.ToMesh());
            var normals = mesh.normals;
            return mesh.vertices.Select((point, i) => (Key: Vector3Int.RoundToInt(point * 10000f), Normal: normals[i]))
                .GroupBy(corner => corner.Key).Count(same => same.Any(corner => Vector3.Distance(corner.Normal, same.First().Normal) > Tolerance));
        }

        private static LookMaterial Plain(string name) => new LookMaterial(name, LookPattern.Plain, 0xFFFFFF, 0f);

        private static Mesh BoxOf(Vector3 size, float radius)
        {
            var draft = new MeshDraft();
            new RoundedBox(Vector3.zero, size, radius).AddTo(draft, 0, 1f);
            return draft.ToMesh("Box");
        }

        private static string HexOf(Color color) => ColorUtility.ToHtmlStringRGB(color);

        private Mesh Shrink(Mesh original, Vector3 size)
        {
            var draft = new MeshDraft();
            new ReadyMadeShape(new[] { original }, size).AddTo(draft);
            return Keep(draft.ToMesh("Made"));
        }

        private Mesh Keep(Mesh mesh)
        {
            created.Add(mesh);
            return mesh;
        }
    }
}

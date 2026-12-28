using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Heyaria.Editor
{
    /// <summary>床・壁・窓まわりの仕上げ。</summary>
    internal sealed class RoomFinish
    {
        public LookMaterial Floor { get; set; }

        public LookMaterial Wall { get; set; }

        public LookMaterial WindowFrame { get; set; }

        public LookMaterial Doormat { get; set; }

        /// <summary>低くした壁の切り口。</summary>
        public Color WallCap { get; set; }

        public Color Baseboard { get; set; }

        public Color Glass { get; set; }

        /// <summary>部屋の外側。文字を重ねるので、明るい色にする。</summary>
        public Color Background { get; set; }

        public IEnumerable<LookMaterial> Materials => new[] { Floor, Wall, WindowFrame, Doormat };
    }

    /// <summary>窓から入る日差しと、部屋全体の明るさ。</summary>
    internal sealed class RoomLight
    {
        /// <summary>環境光の画像の名前。</summary>
        public string Sky { get; set; } = "unfinished_office";

        public Quaternion SunRotation { get; set; }

        public Color SunColor { get; set; }

        public float SunIntensity { get; set; }

        /// <summary>環境光の画像に掛ける色。灰色（0.5）で元のまま。</summary>
        public Color SkyTint { get; set; } = Color.gray;

        public float SkyIntensity { get; set; }

        /// <summary>動かす家具だけを照らす光の色。日差しより白くすると、選んだ色が分かりやすい。</summary>
        public Color FurnitureColor { get; set; }

        /// <summary>動かす家具だけを照らす光の強さ。</summary>
        public float FurnitureIntensity { get; set; }
    }

    /// <summary>
    /// 雰囲気 1 組分の仕上げ・光・家具。足すときは、ここの一覧と Data/Styles の JSON の両方に書く。
    /// </summary>
    internal sealed class LookStyle
    {
        public LookStyle(string id, string name, RoomFinish finish, RoomLight light, IReadOnlyList<FurnitureRecipe> furniture)
        {
            Id = id;
            Name = name;
            Finish = finish;
            Light = light;
            Furniture = furniture;
        }

        /// <summary>先頭が、初めて遊ぶときの雰囲気。</summary>
        public static IReadOnlyList<LookStyle> All() => new[] { NordicStyle.Create(), HotelStyle.Create(), ClassicStyle.Create() };

        public string Id { get; }

        /// <summary>アセットのフォルダの名前。</summary>
        public string Name { get; }

        /// <summary>材質と家具の置き場所。</summary>
        public string Folder => $"{LookAssets.Root}/{Name}";

        /// <summary>名前・お題・家具の最初の色の JSON。</summary>
        public string DataPath => $"Assets/Heyaria/Data/Styles/{Id}.json";

        public RoomFinish Finish { get; }

        public RoomLight Light { get; }

        public IReadOnlyList<FurnitureRecipe> Furniture { get; }

        /// <summary>人の目線で見るときの仕上げ。まだ用意していなければ null で、上からだけ見られる。</summary>
        public EyeLevelFinish EyeLevel { get; set; }

        public IEnumerable<LookMaterial> Materials => Finish.Materials.Concat(Furniture.SelectMany(recipe => recipe.Materials)).Distinct();
    }
}

using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>部屋の画面。データを読み、指の動きを <see cref="RoomController"/> に渡して、結果を部屋に映す。</summary>
    public sealed class RoomScreen : MonoBehaviour
    {
        // iOS は指定しないと 30 フレームになり、指への追従がかくつく
        private const int FramesPerSecond = 60;
        private const float TapSlopInches = 0.065f;
        private const float FallbackDpi = 160f;

        [SerializeField] private TextAsset furnitureData;
        [SerializeField] private TextAsset roomData;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private Mesh cube;
        [SerializeField] private Material blockMaterial;
        [SerializeField] private Material shadowMaterial;
        [SerializeField] private FurnitureModelCatalog furnitureModels;
        [SerializeField] private BakedRoom bakedRoom;

        private readonly List<Finger> fingers = new List<Finger>();
        private RoomController controller;
        private GestureReader gestures;
        private BlockFactory blocks;
        private FurnitureBuilder builder;
        private IRoomShell shell;
        private Dictionary<string, FurnitureView> furniture;
        private RoomProblems shownProblems;
        private Vector2 screenSize;

        private static Vector2 CurrentScreenSize => new Vector2(Screen.width, Screen.height);

        private void Awake()
        {
            Application.targetFrameRate = FramesPerSecond;
            if (!RoomLoading.TryLoad(TextOf(furnitureData), TextOf(roomData), out var layout, out var error))
            {
                Debug.LogError($"部屋を読み込めませんでした: {error}", this);
                if (bakedRoom != null) bakedRoom.gameObject.SetActive(false);
                LoadErrorMessage.Show(error);
                enabled = false;
                return;
            }

            Build(layout);
        }

        private void OnEnable() => TouchInput.Enable();

        private void OnDisable() => TouchInput.Disable();

        private void Update()
        {
            if (screenSize != CurrentScreenSize)
            {
                screenSize = CurrentScreenSize;
                controller.Resize(screenSize);
            }

            TouchInput.ReadInto(fingers);
            gestures.Read(fingers);
            Draw();
        }

        private void OnDestroy()
        {
            builder?.Dispose();
            blocks?.Dispose();
        }

        private static string TextOf(TextAsset asset) => asset == null ? null : asset.text;

        private void Build(RoomLayout layout)
        {
            screenSize = CurrentScreenSize;
            controller = new RoomController(layout, screenSize);
            gestures = new GestureReader(controller, (Screen.dpi > 0f ? Screen.dpi : FallbackDpi) * TapSlopInches);
            blocks = new BlockFactory(cube, blockMaterial);
            builder = new FurnitureBuilder(furnitureModels, blocks, cube, shadowMaterial);
            shell = CreateShell(layout.Room);
            // 起動した瞬間に、手前の壁が沈む動きを見せない
            shell.Follow(controller.Camera.Rotation, float.PositiveInfinity);
            furniture = layout.Placements
                .Select((item, index) => (item.Id, View: new FurnitureView(item, BlockColors.OfFurniture(index), builder, transform)))
                .ToDictionary(pair => pair.Id, pair => pair.View);
            controller.TurnRefused += id => furniture[id].Shake();
            viewCamera.fieldOfView = OrbitCamera.FieldOfView;
        }

        /// <summary>焼き込んだ部屋が今の間取りと違えば使わない。窓や壁が、ルールとずれて見えるのを防ぐ。</summary>
        private IRoomShell CreateShell(Room room)
        {
            if (bakedRoom != null && bakedRoom.TryUse(room)) return bakedRoom;

            Debug.LogWarning($"部屋 {room.Id} は光を焼き込んでいないため、単色の床と壁で表示します", this);
            return new RoomShell(room, blocks, transform);
        }

        private void Draw()
        {
            viewCamera.transform.SetPositionAndRotation(controller.Camera.Position, controller.Camera.Rotation);
            shell.Follow(controller.Camera.Rotation, Time.deltaTime);
            foreach (var item in controller.Layout.Placements)
            {
                furniture[item.Id].Follow(item, item.Id == controller.DraggedId, Time.deltaTime);
            }

            if (ReferenceEquals(shownProblems, controller.Problems)) return;

            shownProblems = controller.Problems;
            shell.Show(shownProblems);
            foreach (var pair in furniture) pair.Value.ShowProblem(shownProblems.HasFurniture(pair.Key));
        }
    }
}

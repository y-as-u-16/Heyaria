using System.Collections.Generic;
using System.IO;
using System.Linq;
using Heyaria.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Heyaria.View
{
    /// <summary>部屋の画面。データを読み、指の動きとボタンを <see cref="RoomController"/> に渡して、結果を部屋に映す。</summary>
    public sealed class RoomScreen : MonoBehaviour
    {
        // iOS は指定しないと 30 フレームになり、指への追従がかくつく
        private const int FramesPerSecond = 60;
        private const float TapSlopInches = 0.065f;
        private const float FallbackDpi = 160f;
        private const string SaveFileName = "room.json";

        [SerializeField] private TextAsset furnitureData;
        [SerializeField] private TextAsset roomData;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private Mesh cube;
        [SerializeField] private Material blockMaterial;
        [SerializeField] private Material shadowMaterial;
        [SerializeField] private FurnitureModelCatalog furnitureModels;
        [SerializeField] private BakedRoom bakedRoom;
        [SerializeField] private UIDocument document;

        private readonly List<Finger> fingers = new List<Finger>();
        private RoomController controller;
        private RoomKeeper keeper;
        private RoomLayout initialLayout;
        private bool isSaveUnreadable;
        private GestureReader gestures;
        private UiTouchFilter uiTouches;
        private BlockFactory blocks;
        private FurnitureBuilder builder;
        private IRoomShell shell;
        private FurnitureViews furniture;
        private FurnitureCatalog catalog;
        private DecorPanel panel;
        private RoomLayout shownLayout;
        private string shownSelection;
        private RoomProblems shownProblems;
        private Vector2 screenSize;
        private Rect safeArea;

        private static Vector2 CurrentScreenSize => new Vector2(Screen.width, Screen.height);

        private void Awake()
        {
            Application.targetFrameRate = FramesPerSecond;
            if (!RoomLoading.TryLoad(TextOf(furnitureData), TextOf(roomData), out catalog, out initialLayout, out var error))
            {
                Debug.LogError($"部屋を読み込めませんでした: {error}", this);
                if (bakedRoom != null) bakedRoom.gameObject.SetActive(false);
                LoadErrorMessage.Show(error);
                enabled = false;
                return;
            }

            keeper = new RoomKeeper(Path.Combine(Application.persistentDataPath, SaveFileName));
            Build(keeper.Load(initialLayout, catalog, out isSaveUnreadable));
        }

        // UIDocument の中身は、Awake の時点ではまだ無いことがある
        private void Start() => BuildPanel();

        private void OnEnable() => TouchInput.Enable();

        private void OnDisable() => TouchInput.Disable();

        private void Update()
        {
            if (screenSize != CurrentScreenSize || safeArea != Screen.safeArea) TryResize();

            TouchInput.ReadInto(fingers);
            uiTouches.RemoveUiTouches(fingers);
            gestures.Read(fingers);
            // 動かしている間は、指を離すまで決まっていない
            if (controller.DraggedId == null) keeper.Keep(controller.Layout);
            Draw();
        }

        private void OnDestroy()
        {
            furniture?.Dispose();
            builder?.Dispose();
            blocks?.Dispose();
        }

        private static string TextOf(TextAsset asset) => asset == null ? null : asset.text;

        private void Build(RoomLayout layout)
        {
            controller = new RoomController(layout, CurrentScreenSize);
            gestures = new GestureReader(controller, (Screen.dpi > 0f ? Screen.dpi : FallbackDpi) * TapSlopInches);
            uiTouches = new UiTouchFilter(IsOverPanel);
            blocks = new BlockFactory(cube, blockMaterial);
            builder = new FurnitureBuilder(furnitureModels, blocks, cube, shadowMaterial);
            shell = CreateShell(layout.Room);
            // 起動した瞬間に、手前の壁が沈む動きを見せない
            shell.Follow(controller.Camera.Rotation, float.PositiveInfinity);
            furniture = new FurnitureViews(layout, builder, transform);
            controller.TurnRefused += furniture.Shake;
            viewCamera.fieldOfView = OrbitCamera.FieldOfView;
        }

        private void BuildPanel()
        {
            panel = new DecorPanel(document.rootVisualElement, catalog.Furniture.Where(item => item.IsAccessory));
            panel.AddRequested += Add;
            panel.PaintRequested += controller.PaintSelected;
            panel.TurnRequested += controller.TurnSelected;
            panel.PutAwayRequested += controller.PutAwaySelected;
            panel.CloseRequested += controller.Deselect;
            keeper.Failed += () => panel.ShowMessage("部屋を保存できませんでした。このまま遊べますが、アプリを閉じると変更が消えることがあります");
            if (isSaveUnreadable) panel.ShowMessage("保存した部屋を読み込めなかったので、最初の状態から始めます");
        }

        private void Add(Furniture accessory)
        {
            switch (controller.AddAccessory(accessory))
            {
                case AddOutcome.LimitReached:
                    panel.ShowMessage($"{accessory.Name}は {accessory.Limit} 個までです");
                    break;
                case AddOutcome.NoSpace:
                    panel.ShowMessage($"{accessory.Name}を置ける場所がありません");
                    break;
            }
        }

        /// <summary>焼き込んだ部屋が今の間取りと違えば使わない。窓や壁が、ルールとずれて見えるのを防ぐ。</summary>
        private IRoomShell CreateShell(Room room)
        {
            if (bakedRoom != null && bakedRoom.TryUse(room)) return bakedRoom;

            Debug.LogWarning($"部屋 {room.Id} は光を焼き込んでいないため、単色の床と壁で表示します", this);
            return new RoomShell(room, blocks, transform);
        }

        /// <summary>UI Toolkit の準備ができるまでは何もせず、次のフレームでやり直す。</summary>
        private void TryResize()
        {
            var uiPanel = document.rootVisualElement.panel;
            if (uiPanel == null) return;

            screenSize = CurrentScreenSize;
            safeArea = Screen.safeArea;
            controller.Resize(screenSize);
            var lower = RuntimePanelUtils.ScreenToPanel(uiPanel, safeArea.min);
            var upper = RuntimePanelUtils.ScreenToPanel(uiPanel, screenSize - safeArea.max);
            panel.Arrange(new Vector4(lower.x, lower.y, upper.x, upper.y), screenSize.x > screenSize.y);
        }

        private bool IsOverPanel(Vector2 position)
        {
            var uiPanel = document.rootVisualElement.panel;
            if (uiPanel == null) return false;

            // UI Toolkit の画面の座標は、左上が (0, 0)
            return uiPanel.Pick(RuntimePanelUtils.ScreenToPanel(uiPanel, new Vector2(position.x, Screen.height - position.y))) != null;
        }

        private void Draw()
        {
            viewCamera.transform.SetPositionAndRotation(controller.Camera.Position, controller.Camera.Rotation);
            shell.Follow(controller.Camera.Rotation, Time.deltaTime);
            furniture.Follow(controller, Time.deltaTime);
            if (!ReferenceEquals(shownLayout, controller.Layout) || shownSelection != controller.SelectedId)
            {
                shownLayout = controller.Layout;
                shownSelection = controller.SelectedId;
                panel.Show(shownLayout, shownSelection);
            }

            if (ReferenceEquals(shownProblems, controller.Problems)) return;

            shownProblems = controller.Problems;
            shell.Show(shownProblems);
        }
    }
}

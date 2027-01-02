using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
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
        private const float MinAreaRatio = 0.25f;
        private const string PhotoFileName = "Heyaria.png";
        private const string DateFormat = "yyyy/MM/dd";
        private const string SaveUnreadableNotice = "保存した部屋を読み込めなかったので、最初の状態から始めます";

        // 縦向きの依頼では、上の希望の一覧と下のパネルの間に部屋を収める
        private const float PortraitTopHeight = 210f;
        private const int WishesInTopHeight = 4;
        private const float WishHeight = 40f;
        private const float PortraitBottomHeight = 190f;

        [SerializeField] private TextAsset furnitureData;
        [SerializeField] private TextAsset roomData;
        [SerializeField] private TextAsset[] otherRoomData = Array.Empty<TextAsset>();
        [SerializeField] private TextAsset[] styleData = Array.Empty<TextAsset>();
        [SerializeField] private RoomLook[] looks = Array.Empty<RoomLook>();
        [SerializeField] private TextAsset licenseData;
        [SerializeField] private TextAsset[] requestData = Array.Empty<TextAsset>();
        [SerializeField] private Camera viewCamera;
        [SerializeField] private Mesh cube;
        [SerializeField] private Material blockMaterial;
        [SerializeField] private Material shadowMaterial;
        [SerializeField] private Light furnitureLight;
        [SerializeField] private BakedRoom bakedRoom;
        [SerializeField] private BakedRoom eyeLevelRoom;
        [SerializeField] private UIDocument document;
        [SerializeField] private SoundSet sounds;

        private readonly List<Finger> fingers = new List<Finger>();
        private readonly FeelSettings feelSettings = new FeelSettings();
        private RoomFeel feel;
        private RoomController controller;
        private PlaySession session;
        private bool isSaveUnreadable;
        private GestureReader gestures;
        private RoomScenery scenery;
        private EyeLevelMode eyeLevel;
        private UiTouchFilter uiTouches;
        private BlockFactory blocks;
        private FurnitureBuilder builder;
        private IRoomShell shell;
        private GameObject plainShell;
        private FurnitureViews furniture;
        private FurnitureCatalog catalog;
        private IReadOnlyList<RoomStyle> styles;
        private DecorPanel panel;
        private StylePicker picker;
        private RoomBar bar;
        private RoomMenu menu;
        private PlayPages pages;
        private SceneCover cover;
        private ResidentScene residents;
        private RequestGuide guide;
        private HintFloor cutOffFloor;
        private ConfirmDialog invitation;
        private bool isHandingOver;
        private LicensePage licenses;
        private PhotoSharing sharing;
        private RoomStyle shownStyle;
        private RoomLayout shownLayout;
        private string shownSelection;
        private RoomProblems shownProblems;
        private Vector2 screenSize;
        private Rect safeArea;

        private static Vector2 CurrentScreenSize => new Vector2(Screen.width, Screen.height);

        private void Awake()
        {
            Application.targetFrameRate = FramesPerSecond;
            if (!RoomLoading.TryLoad(TextOf(furnitureData), TextOf(roomData), out catalog, out var firstRoom, out var error)
                || !TryLoadStyles(out error))
            {
                Debug.LogError($"部屋を読み込めませんでした: {error}", this);
                if (bakedRoom != null) bakedRoom.gameObject.SetActive(false);
                LoadErrorMessage.Show(error);
                enabled = false;
                return;
            }

            var initials = LoadOtherRooms().Prepend(firstRoom).Select(layout => layout.WithStyle(styles[0])).ToList();
            session = new PlaySession(Application.persistentDataPath, initials, catalog, styles, LoadRequests(initials.Select(layout => layout.Room).ToList()));
            Build(session.OpenCurrent(out isSaveUnreadable));
        }

        // UIDocument の中身は、Awake の時点ではまだ無いことがある
        private void Start() => BuildPanel();

        private void OnEnable() => TouchInput.Enable();

        private void OnDisable() => TouchInput.Disable();

        private void Update()
        {
            if (screenSize != CurrentScreenSize || safeArea != Screen.safeArea) TryResize();
            // 住む人の場面は WatchResidents が動かす
            if (residents != null) return;

            TouchInput.ReadInto(fingers);
            uiTouches.RemoveUiTouches(fingers);
            if (eyeLevel.IsOn) eyeLevel.Read(fingers);
            else gestures.Read(fingers);
            // 動かしている間は、指を離すまで決まっていない
            if (controller.DraggedId == null) session.Keep(controller.Layout);
            Draw();
        }

        private void OnDestroy()
        {
            residents?.Dispose();
            guide?.Dispose();
            cutOffFloor?.Dispose();
            furniture?.Dispose();
            builder?.Dispose();
            scenery?.Dispose();
            blocks?.Dispose();
        }

        private static string TextOf(TextAsset asset) => asset == null ? null : asset.text;

        /// <summary>使えない雰囲気は、選べないようにして残りで始める。</summary>
        private bool TryLoadStyles(out string error)
        {
            if (!RoomLoading.TryLoadStyles(styleData.Select(TextOf), looks, catalog, out styles, out error)) return false;

            if (error.Length > 0) Debug.LogError($"使えない雰囲気があります: {error}", this);
            return true;
        }

        private IReadOnlyList<RoomLayout> LoadOtherRooms()
        {
            var layouts = RoomLoading.LoadRooms(otherRoomData.Select(TextOf), catalog, out var error);
            if (error.Length > 0) Debug.LogError($"使えない間取りがあります: {error}", this);
            return layouts;
        }

        private IReadOnlyList<ResidentRequest> LoadRequests(IReadOnlyList<Room> rooms)
        {
            var requests = RoomLoading.LoadRequests(requestData.Select(TextOf), rooms, catalog, out var error);
            if (error.Length > 0) Debug.LogError($"使えない依頼があります: {error}", this);
            return requests;
        }

        private RoomLook LookOf(RoomStyle style) => scenery.LookOf(style);

        private static float TapSlop => (Screen.dpi > 0f ? Screen.dpi : FallbackDpi) * TapSlopInches;

        private void Build(RoomLayout layout)
        {
            controller = new RoomController(layout, CurrentScreenSize);
            gestures = new GestureReader(controller, TapSlop);
            uiTouches = new UiTouchFilter(IsOverPanel);
            blocks = new BlockFactory(cube, blockMaterial);
            scenery = new RoomScenery(bakedRoom, eyeLevelRoom, looks, transform);
            cutOffFloor = new HintFloor(cube, shadowMaterial, transform);
            SetUpRoom(layout);
            controller.TurnRefused += RefuseTurn;
            feel = new RoomFeel(SoundPlayer.Create(gameObject, sounds, feelSettings), new DeviceHaptics(), feelSettings);
            viewCamera.fieldOfView = OrbitCamera.FieldOfView;
        }

        private void SetUpRoom(RoomLayout layout)
        {
            shell = CreateShell(layout.Room);
            eyeLevel = new EyeLevelMode(viewCamera, furnitureLight, scenery.Above, scenery.EyeLevel, TapSlop);
            Dress(layout.Style);
            // 出した瞬間に、手前の壁が沈む動きを見せない
            shell.Follow(controller.Camera.Rotation, float.PositiveInfinity);
            furniture = new FurnitureViews(layout, builder, transform);
            shownProblems = null;
        }

        /// <summary>別の間取りに入れ替える。同じ ID の家具が前の間取りから滑ってこないように、家具も作り直す。</summary>
        private void ChangeRoom(RoomLayout layout)
        {
            var oldBuilder = builder;
            furniture.Dispose();
            SetUpRoom(layout);
            oldBuilder.Dispose();
            OfferStyles();
            ShowStyle();
        }

        private void OfferStyles() => picker.Offer(styles.Select(style => (style, LookOf(style).Thumbnail)));

        /// <summary>床と壁と光を雰囲気に合わせ、これから作る家具の見た目を決める。</summary>
        private void Dress(RoomStyle style)
        {
            var look = LookOf(style);
            if (scenery.Above != null) scenery.Above.Wear(look);
            look.LightUp(furnitureLight, viewCamera);
            builder = new FurnitureBuilder(look.Furniture, blocks, cube, shadowMaterial);
            controller.Solids = builder.Solids;
            shownStyle = style;
        }

        private void ChangeLook(RoomStyle style)
        {
            var oldBuilder = builder;
            Dress(style);
            furniture.Rebuild(builder);
            oldBuilder.Dispose();
            ShowStyle();
        }

        private void ShowStyle()
        {
            bar.Show(shownStyle.Theme);
            picker.Mark(shownStyle);
            bar.AllowEntering(eyeLevel.IsReadyFor(controller.Layout.Room, LookOf(shownStyle)));
        }

        private void BuildPanel()
        {
            SystemFont.Apply(document.panelSettings);
            panel = new DecorPanel(document.rootVisualElement, catalog.Furniture.Where(item => item.IsAccessory), session.LimitOf);
            panel.AddRequested += Add;
            panel.PaintRequested += controller.PaintSelected;
            panel.TurnRequested += controller.TurnSelected;
            panel.PutAwayRequested += controller.PutAwaySelected;
            panel.CloseRequested += controller.Deselect;
            panel.UndoRequested += controller.Undo;
            panel.RedoRequested += controller.Redo;
            panel.TroublePressed += PointAtTrouble;
            picker = new StylePicker(document.rootVisualElement);
            OfferStyles();
            picker.Picked += controller.ChangeStyle;
            bar = new RoomBar(document.rootVisualElement);
            bar.StylePressed += ChooseStyle;
            bar.ShareRequested += () => StartCoroutine(Share());
            bar.HandOverRequested += TryHandOver;
            bar.MenuRequested += OpenMenu;
            bar.EnterRequested += EnterRoom;
            bar.LeaveRequested += LeaveRoom;
            sharing = new PhotoSharing(new DeviceShareSheet(), Path.Combine(Application.temporaryCachePath, PhotoFileName));
            sharing.Noticed += Tell;
            session.SaveFailed += () => Tell("部屋を保存できませんでした。このまま遊べますが、アプリを閉じると変更が消えることがあります");
            ShowStyle();
            guide = new RequestGuide(bar.WishArea, cube, shadowMaterial, transform);
            guide.BecameReady += () => Tell("必ずの希望がそろいました。「引き渡す」を押せます");
            BuildMenu();
            invitation = new ConfirmDialog(document.rootVisualElement, "もう少し飾る", "引き渡す", "confirm-go");
            invitation.Accepted += () => StartCoroutine(HandOver());
            feel.Listen(controller, guide, menu);
            pages = new PlayPages(document.rootVisualElement, session);
            pages.RequestPicked += request => OpenRoom(request, session.FreeRoom);
            pages.FreeRoomPicked += room => OpenRoom(null, room);
            cover = new SceneCover(document.rootVisualElement);
            cover.Skipped += () => residents?.Skip();
            BuildLicenses();
            ShowRequest();
            Welcome();
        }

        private void BuildMenu()
        {
            menu = new RoomMenu(document.rootVisualElement, feelSettings);
            menu.RequestsRequested += () => pages.ShowHome(true);
            menu.AlbumRequested += () => pages.ShowAlbum();
            menu.StylesRequested += ChooseStyle;
            menu.ShareRequested += () => StartCoroutine(Share());
            menu.ResetRequested += () => controller.Reset(session.StartOfCurrent);
        }

        /// <summary>初めてなら、だれの部屋を飾るかを選んでもらう。2 回目からは続きの部屋で始める。まだ知らせていないお礼があれば、先に知らせる。</summary>
        private void Welcome()
        {
            var arrival = session.ReceiveGifts();
            feel.ReceiveGifts(arrival);
            if (session.IsRecordUnreadable)
            {
                pages.ShowHome(true, "アルバムと、どの依頼の途中かの記録を読み込めませんでした。飾った部屋は残っているので、つづきから選んでください。お礼の家具は、もう一度引き渡すともらえます。");
            }
            else if (session.IsFirstTime)
            {
                pages.ShowHome(false, isSaveUnreadable ? SaveUnreadableNotice : "");
            }
            else if (!arrival.IsEmpty)
            {
                pages.ShowHome(true, isSaveUnreadable ? SaveUnreadableNotice : "", arrival);
                shownLayout = null;
            }
            else if (isSaveUnreadable)
            {
                Tell(SaveUnreadableNotice);
            }
        }

        private void OpenMenu()
        {
            controller.Deselect();
            picker.Hide();
            menu.Show();
        }

        /// <param name="request">飾る依頼。自由に飾るなら null。</param>
        /// <param name="freeRoom">自由に飾るときの間取り。</param>
        private void OpenRoom(ResidentRequest request, Room freeRoom)
        {
            controller.Rest();
            var isSamePlace = session.IsAt(request, freeRoom);
            var before = controller.Layout.Room;
            var layout = session.SwitchTo(request, freeRoom, controller.Layout, out var isUnreadable);
            // 同じ部屋に戻っただけなら、それまでの操作を続けて戻せるようにする
            if (!isSamePlace) controller.Open(layout);
            if (layout.Room != before) ChangeRoom(layout);
            ShowRequest();
            if (isUnreadable) Tell(SaveUnreadableNotice);
        }

        private void ShowRequest()
        {
            bar.ShowRequest(session.Current != null);
            guide.Show(session.Current, controller.Layout);
            bar.ShowReady(guide.IsReady);
            // 上と左の部品の大きさが変わるので、部屋を見せる範囲を次のフレームで決め直す
            screenSize = Vector2.zero;
        }

        private void TryHandOver()
        {
            if (!guide.IsReady)
            {
                Tell(guide.WhatIsLeft(controller.Problems.Trouble));
                return;
            }

            var words = guide.TakeInvitation();
            if (words == null)
            {
                StartCoroutine(HandOver());
                return;
            }

            controller.Rest();
            invitation.Show($"{session.Current.Name}から、ひとこと", UiParts.Prose(words));
        }

        private IEnumerator HandOver()
        {
            if (isHandingOver || sharing.IsBusy) yield break;

            isHandingOver = true;
            picker.Hide();
            menu.Hide();
            controller.Rest();
            var layout = controller.Layout;
            var request = session.Current;
            byte[] jpg = null;
            try
            {
                using var card = new PhotoCard($"{request.Name}の部屋", request.Title, Application.productName, document.panelSettings, Photograph);
                yield return WaitForPhotoTexts();
                jpg = card.ToJpg();
            }
            finally
            {
                // 記録に失敗しても、もう一度引き渡せるように、いったん戻す
                isHandingOver = false;
                // 場面の途中でアプリを閉じても残るように、先に記録する
                var entry = session.HandOver(layout, DateTime.Now.ToString(DateFormat, CultureInfo.InvariantCulture), jpg, out var isKept);
                isHandingOver = true;
                StartCoroutine(WatchResidents(request, layout, () => ShowHandedOver(entry, isKept)));
            }
        }

        private void ShowHandedOver(AlbumEntry entry, bool isKept)
        {
            isHandingOver = false;
            var arrival = session.ReceiveGifts();
            pages.ShowHandedOver(entry, isKept, arrival);
            feel.HandOver(arrival);
            // お礼をもらうと、部屋が同じでも小物の一覧が変わる
            shownLayout = null;
        }

        /// <summary>住む人が入ってきて過ごす所を見せる。途中で失敗しても、感想の画面には必ず進む。</summary>
        private IEnumerator WatchResidents(ResidentRequest request, RoomLayout layout, Action showResult)
        {
            try
            {
                residents = new ResidentScene(request, layout, look => new ResidentBody(look, blockMaterial, cube, shadowMaterial, transform));
                cover.SetShown(!residents.IsOver);
                ShowFloorMarks(false);
                shell.Show(RoomProblems.None);
                shownProblems = null;
                furniture.Pose(layout);
                var sceneCamera = new SceneCamera(controller.Camera, layout.Room.Map.Width);
                while (!residents.IsOver)
                {
                    residents.Follow(Time.deltaTime);
                    cover.Say(residents.Saying);
                    sceneCamera.Follow(residents.Middles, controller.WholeRoom(CurrentScreenSize), residents.Face, Time.deltaTime);
                    viewCamera.transform.SetPositionAndRotation(sceneCamera.Position, sceneCamera.Rotation);
                    shell.Follow(sceneCamera.Rotation, Time.deltaTime);
                    yield return null;
                }
            }
            finally
            {
                residents?.Dispose();
                residents = null;
                cover.Say(null);
                cover.SetShown(false);
                ShowFloorMarks(true);
                gestures.WaitForRelease();
                showResult();
            }
        }

        private void ShowFloorMarks(bool isShown)
        {
            guide.SetFloorShown(isShown);
            cutOffFloor.SetShown(isShown);
        }

        private void RefuseTurn(string placementId)
        {
            furniture.Shake(placementId);
            Tell("ここでは回せません。まわりを少し空けると回せます");
        }

        /// <summary>動かすとよい家具を選んで、どれのことかを示す。</summary>
        private void PointAtTrouble()
        {
            var suspect = controller.Problems.Trouble?.PlacementIds.FirstOrDefault();
            if (suspect != null) controller.Select(suspect);
        }

        private void ChooseStyle()
        {
            controller.Deselect();
            menu.Hide();
            picker.Show();
        }

        private void EnterRoom()
        {
            // 共有の画像は、上から見た部屋を写し終えるまで待つ
            if (sharing.IsBusy || isHandingOver) return;

            controller.Rest();
            if (!eyeLevel.TryEnter(controller.Layout, LookOf(shownStyle), CurrentScreenSize))
            {
                Tell("立てる場所がありません。家具を動かして、床を空けてください");
                return;
            }

            ShowInside(true);
            Tell("なぞると見回し、床をタップすると歩きます");
        }

        private void LeaveRoom()
        {
            eyeLevel.Leave(LookOf(shownStyle));
            gestures.WaitForRelease();
            ShowInside(false);
        }

        private void ShowInside(bool isInside)
        {
            bar.ShowInside(isInside);
            panel.SetShown(!isInside);
            ShowFloorMarks(!isInside);
        }

        // 選ぶシートは下のパネルを覆うので、開いたままだと知らせが隠れる
        private void Tell(string message)
        {
            picker.Hide();
            menu.Hide();
            panel.ShowMessage(message);
        }

        private void BuildLicenses()
        {
            var notices = LicenseNotice.ReadAll(TextOf(licenseData), DateTime.Now.Year);
            if (notices.Count == 0) Debug.LogError("ライセンスの文を読み込めませんでした", this);
            licenses = new LicensePage(document.rootVisualElement, notices);
            menu.LicensesRequested += licenses.Show;
        }

        private void Add(Furniture accessory)
        {
            var limit = session.LimitOf(accessory);
            switch (controller.AddAccessory(accessory, limit))
            {
                case AddOutcome.LimitReached:
                    panel.ShowMessage(limit < accessory.Limit ? $"持っている{accessory.Name}は、ぜんぶ置いてあります" : $"{accessory.Name}は {limit} 個までです");
                    break;
                case AddOutcome.NoSpace:
                    panel.ShowMessage($"{accessory.Name}を置ける場所がありません");
                    break;
            }
        }

        private IEnumerator Share()
        {
            if (isHandingOver || !sharing.TryBegin()) yield break;

            byte[] png = null;
            try
            {
                using var card = new PhotoCard("お題", shownStyle.Theme.Name, Application.productName, document.panelSettings, Photograph);
                yield return WaitForPhotoTexts();
                png = card.ToPng();
            }
            finally
            {
                sharing.Send(png);
            }
        }

        // 作ったばかりのパネルは、次のフレームで描かれる
        private static IEnumerator WaitForPhotoTexts()
        {
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();
        }

        /// <summary>いま見ている向きから、部屋全体を写す。印は写さず、写したらすぐに画面を元に戻す。</summary>
        private void Photograph(RenderTexture target)
        {
            var rotation = controller.Camera.Rotation;
            furniture.Pose(controller.Layout);
            shell.Follow(rotation, float.PositiveInfinity);
            shell.Show(RoomProblems.None);
            ShowFloorMarks(false);
            shownProblems = null;
            var area = PhotoFraming.SlopesOf(PhotoCard.RoomArea, PhotoCard.Size, OrbitCamera.FieldOfView);
            viewCamera.transform.SetPositionAndRotation(PhotoFraming.PositionFor(shell.VisibleParts(), rotation, area), rotation);
            viewCamera.targetTexture = target;
            try
            {
                viewCamera.Render();
            }
            finally
            {
                viewCamera.targetTexture = null;
                ShowFloorMarks(true);
                Draw();
            }
        }

        /// <summary>焼き込んだ部屋が今の間取りと違えば使わない。窓や壁が、ルールとずれて見えるのを防ぐ。</summary>
        private IRoomShell CreateShell(Room room)
        {
            if (plainShell != null) Destroy(plainShell);
            if (scenery.TryUse(room)) return scenery.Above;

            Debug.LogWarning($"部屋 {room.Id} は光を焼き込んでいないため、単色の床と壁で表示します", this);
            plainShell = new GameObject("Plain Room");
            plainShell.transform.SetParent(transform, false);
            return new RoomShell(room, blocks, plainShell.transform);
        }

        /// <summary>UI Toolkit の準備ができるまでは何もせず、次のフレームでやり直す。</summary>
        private void TryResize()
        {
            var uiPanel = document.rootVisualElement.panel;
            if (uiPanel == null) return;

            screenSize = CurrentScreenSize;
            safeArea = Screen.safeArea;
            var lower = RuntimePanelUtils.ScreenToPanel(uiPanel, safeArea.min);
            var upper = RuntimePanelUtils.ScreenToPanel(uiPanel, screenSize - safeArea.max);
            var insets = new Vector4(lower.x, lower.y, upper.x, upper.y);
            var isLandscape = screenSize.x > screenSize.y;
            controller.Resize(screenSize, RoomAreaOf(isLandscape, RuntimePanelUtils.ScreenToPanel(uiPanel, Vector2.one).x));
            if (eyeLevel.IsOn) eyeLevel.Walk.Resize(screenSize);
            panel.Arrange(insets, isLandscape);
            picker.Arrange(insets, isLandscape);
            bar.Arrange(insets, isLandscape);
            menu.Arrange(insets, isLandscape);
            pages.Arrange(insets, isLandscape);
            cover.Arrange(insets, isLandscape);
            licenses.Arrange(insets, isLandscape);
        }

        private Rect RoomAreaOf(bool isLandscape, float unitsPerPixel)
        {
            if (isLandscape) return AreaBetweenPanels(unitsPerPixel);
            if (session.Current == null) return new Rect(Vector2.zero, screenSize);

            var bottom = safeArea.yMin + PortraitBottomHeight / unitsPerPixel;
            var wishes = PortraitTopHeight + Mathf.Max(0, session.Current.Wishes.Count - WishesInTopHeight) * WishHeight;
            var top = safeArea.yMax - wishes / unitsPerPixel;
            return top - bottom < screenSize.y * MinAreaRatio ? new Rect(Vector2.zero, screenSize) : Rect.MinMaxRect(0f, bottom, screenSize.x, top);
        }

        /// <summary>横向きで、左のお題とボタン、右のパネルに隠れない範囲。</summary>
        private Rect AreaBetweenPanels(float unitsPerPixel)
        {
            var left = safeArea.xMin + bar.LandscapeWidth / unitsPerPixel;
            var right = safeArea.xMax - DecorPanel.LandscapeWidth / unitsPerPixel;
            // エディタの小さな画面では、パネルだけで埋まることがある
            return right - left < screenSize.x * MinAreaRatio ? new Rect(Vector2.zero, screenSize) : Rect.MinMaxRect(left, 0f, right, screenSize.y);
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
            if (!ReferenceEquals(shownStyle, controller.Layout.Style)) ChangeLook(controller.Layout.Style);
            if (eyeLevel.IsOn)
            {
                eyeLevel.Follow(Time.deltaTime);
                furniture.Pose(controller.Layout);
            }
            else
            {
                viewCamera.transform.SetPositionAndRotation(controller.Camera.Position, controller.Camera.Rotation);
                shell.Follow(controller.Camera.Rotation, Time.deltaTime);
                furniture.Follow(controller, Time.deltaTime);
            }

            if (!ReferenceEquals(shownLayout, controller.Layout) || shownSelection != controller.SelectedId)
            {
                shownLayout = controller.Layout;
                shownSelection = controller.SelectedId;
                panel.Show(shownLayout, shownSelection);
                if (shownSelection != null)
                {
                    picker.Hide();
                    menu.Hide();
                }
            }

            panel.AllowSteps(controller.CanUndo, controller.CanRedo);
            // 動かしている間は、通り過ぎるだけの場所の理由で、ちらつかせない
            panel.ShowTrouble(controller.DraggedId == null ? controller.Problems.Trouble : null);
            panel.SetCovered(picker.IsShown || menu.IsShown);
            guide.Follow(controller.Layout, controller.DraggedId != null, !controller.Problems.IsEmpty);
            bar.ShowReady(guide.IsReady);

            if (ReferenceEquals(shownProblems, controller.Problems)) return;

            shownProblems = controller.Problems;
            shell.Show(shownProblems);
            cutOffFloor.ShowCutOff(shownProblems.CutOffFloor);
        }
    }
}

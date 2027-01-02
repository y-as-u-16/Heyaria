using System;
using System.Linq;
using Heyaria.Rules;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>
    /// 操作に合わせて、部屋の配置と視点を変える。
    /// 重なる場所で指を離しても、家具は赤いままそこに残す。勝手に戻さず、好きなときに置き直してもらう。
    /// </summary>
    public sealed class RoomController : IGestureTarget
    {
        /// <summary>足した小物が見えるかを、どの高さで確かめるか。</summary>
        private const float SightHeightRatio = 0.6f;

        // 触れている家具が無いか、触れている間に別の指でボタンを押されたら null
        private FurnitureDrag drag;
        private RoomLayout layoutAtPress;
        private RoomProblems problemsAtPress;
        private LayoutHistory history;

        public RoomController(RoomLayout layout, Vector2 screen)
        {
            StartFrom(layout);
            Camera = new OrbitCamera(BoundsOf(layout.Room), screen);
        }

        /// <summary>回せる場所が近くに無く、家具を回さなかった。引数は配置 ID。</summary>
        public event Action<string> TurnRefused;

        /// <summary>家具を動かし始めた。</summary>
        public event Action<PlacedFurniture> Lifted;

        /// <summary>動かした家具から指を離したか、小物を足した。赤いまま残ったときも知らせる。</summary>
        public event Action<PlacedFurniture> PutDown;

        public event Action<PlacedFurniture> Turned;

        /// <summary>上限か、場所が無くて、小物を足せなかった。</summary>
        public event Action AddRefused;

        /// <summary>ひとつ戻したか、やり直した。</summary>
        public event Action Restored;

        public RoomLayout Layout { get; private set; }

        public RoomProblems Problems { get; private set; }

        public OrbitCamera Camera { get; private set; }

        /// <summary>ひとつ戻せるか。動かしている途中なら、いつでも動かす前に戻せる。</summary>
        public bool CanUndo => history.CanUndo || DraggedId != null;

        /// <summary>戻した操作をやり直せるか。動かしている途中は、やり直すと動かした分が消えるのでできない。</summary>
        public bool CanRedo => history.CanRedo && DraggedId == null;

        /// <summary>画面に出している家具の形。見えている家具をつかむために使う。</summary>
        public FurnitureSolids Solids { get; set; } = FurnitureSolids.Boxes;

        /// <summary>動かしている家具の配置 ID。動かしていなければ null。</summary>
        public string DraggedId { get; private set; }

        /// <summary>選んでいる家具の配置 ID。選んでいなければ null。</summary>
        public string SelectedId { get; private set; }

        /// <summary>部屋全体が画面いっぱいに収まる、始めの向きのカメラ。</summary>
        public OrbitCamera WholeRoom(Vector2 screen) => new OrbitCamera(BoundsOf(Layout.Room), screen);

        /// <param name="screen">画面の大きさ。</param>
        /// <param name="area">画面のうち、部屋を見せる範囲。左下が (0, 0)。</param>
        public void Resize(Vector2 screen, Rect area) => Camera = Camera.Resized(screen, area);

        public bool Press(Vector2 position)
        {
            var item = new FurnitureStack(Layout, Solids).FindHit(Camera.RayAt(position), out var point);
            layoutAtPress = Layout;
            problemsAtPress = Problems;
            drag = item == null ? null : new FurnitureDrag(item, point, Layout.Room.Map);
            return item != null;
        }

        /// <summary>1 回目で選び、選んでいるものをもう一度タップすると回す。</summary>
        public void Tap()
        {
            if (drag == null) return;

            if (drag.Id == SelectedId) Turn(SelectedId);
            else Select(drag.Id);
        }

        public void TapEmpty() => Deselect();

        public void DragTo(Vector2 position)
        {
            if (drag == null) return;

            if (DraggedId == null) Lifted?.Invoke(Layout.Get(drag.Id));
            DraggedId = drag.Id;
            if (!Camera.TryHitFloor(position, drag.GrabbedHeight, out var point)) return;

            var before = drag.Position;
            drag.MoveTo(point);
            if (!drag.Position.Equals(before)) Show(Layout.Move(drag.Id, drag.Position), drag.Id);
        }

        public void Drop()
        {
            var dropped = DraggedId;
            FinishDrag();
            if (dropped != null) PutDown?.Invoke(Layout.Get(dropped));
        }

        public void CancelDrag()
        {
            if (drag == null) return;

            DraggedId = null;
            Layout = layoutAtPress;
            Problems = problemsAtPress;
        }

        public void Orbit(Vector2 movement) => Camera = Camera.Orbited(movement);

        public void Pinch(FingerPair before, FingerPair after) => Camera = Camera.Pinched(before, after);

        public void Select(string placementId) => SelectedId = Layout.Get(placementId).Id;

        public void Deselect() => SelectedId = null;

        public void TurnSelected()
        {
            if (SelectedId == null) return;

            LetGo();
            Turn(SelectedId);
        }

        public void PaintSelected(string colorId)
        {
            if (SelectedId == null) return;

            LetGo();
            Recolor(Layout.Paint(SelectedId, colorId));
        }

        /// <summary>雰囲気を変える。家具の配置も、選んでいる家具も、視点も変えない。</summary>
        public void ChangeStyle(RoomStyle style)
        {
            if (Layout.Style == style) return;

            LetGo();
            Recolor(Layout.WithStyle(style));
        }

        /// <summary>選んでいる小物をしまう。</summary>
        public void PutAwaySelected()
        {
            if (SelectedId == null) return;

            LetGo();
            Apply(AccessoryRules.PutAway(Layout, SelectedId), null);
            Deselect();
        }

        /// <summary>見ている場所の近くの、ほかの家具に隠れない所に小物を足す。</summary>
        /// <param name="accessory">足す小物。</param>
        /// <param name="limit">部屋に置ける数。</param>
        public AddOutcome AddAccessory(Furniture accessory, int limit)
        {
            LetGo();
            var result = AccessoryRules.Add(Layout, accessory, BoardSpace.ToCell(Camera.Pivot), limit, IsInSight);
            if (result.Outcome != AddOutcome.Added)
            {
                AddRefused?.Invoke();
                return result.Outcome;
            }

            Apply(result.Layout, result.PlacementId);
            PutDown?.Invoke(Layout.Get(result.PlacementId));
            return result.Outcome;
        }

        /// <summary>家具から手を放し、選ぶのもやめる。家具は今の場所に残る。</summary>
        public void Rest()
        {
            LetGo();
            Deselect();
        }

        /// <summary>最初の配置に戻す。雰囲気と視点は変えない。</summary>
        public void Reset(RoomLayout initial)
        {
            Rest();
            Apply(initial.WithStyle(Layout.Style), null);
        }

        /// <summary>別の部屋の配置に入れ替える。間取りが同じなら、視点は変えない。前の部屋でした操作は、もう戻せない。</summary>
        public void Open(RoomLayout layout)
        {
            Rest();
            if (layout.Room != Layout.Room) Camera = Camera.Facing(BoundsOf(layout.Room));
            StartFrom(layout);
        }

        /// <summary>ひとつ戻す。動かしている途中なら、動かす前に戻す。</summary>
        public void Undo()
        {
            if (DraggedId != null)
            {
                CancelDrag();
                drag = null;
                Restored?.Invoke();
                return;
            }

            LetGo();
            if (history.CanUndo) Restore(history.Undone());
        }

        /// <summary>戻した操作を、ひとつやり直す。</summary>
        public void Redo()
        {
            if (!CanRedo) return;

            LetGo();
            Restore(history.Redone());
        }

        private bool IsInSight(RoomLayout layout, string placementId)
        {
            var item = layout.Get(placementId);
            var height = Solids.HeightOf(item.Furniture);
            var middle = BoardSpace.CenterOf(item.Footprint) + Vector3.up * (height * SightHeightRatio);
            if (!Camera.Shows(middle)) return false;

            // ランプの柱のように細い物は、線が真ん中を外れて後ろの家具に当たっても、隠れてはいない
            var hit = new FurnitureStack(layout, Solids).FindHit(new Ray(Camera.Position, middle - Camera.Position), out var point);
            return hit == null || hit.Id == placementId || Vector3.Distance(Camera.Position, point) > Vector3.Distance(Camera.Position, middle);
        }

        private static Bounds BoundsOf(Room room) => BoardSpace.BoundsOf(new CellRect(new GridPoint(0, 0), room.Map.Width, room.Map.Depth), 0f);

        private void Turn(string placementId)
        {
            if (PlacementRules.TryTurnNearby(Layout, placementId, TurnDirection.Clockwise, out var turned))
            {
                Apply(turned, placementId);
                Turned?.Invoke(Layout.Get(placementId));
            }
            else
            {
                TurnRefused?.Invoke(placementId);
            }
        }

        /// <summary>触れている家具を、その場で放す。続けると、しまった家具を動かしたり、変えた色を取り消したりしてしまう。</summary>
        private void LetGo()
        {
            drag = null;
            FinishDrag();
        }

        /// <summary>動かし始めてから放すまでを、1 つの操作として残す。</summary>
        private void FinishDrag()
        {
            // 1 マスも動かなければ赤い表示も変わらないので、最後に動かした家具も変えない
            if (DraggedId != null && !ReferenceEquals(Layout, history.Current.Layout)) history = history.Changed(Layout, DraggedId);
            DraggedId = null;
        }

        private void StartFrom(RoomLayout layout)
        {
            history = new LayoutHistory(layout);
            Show(layout, null);
        }

        private void Restore(LayoutHistory restored)
        {
            history = restored;
            Show(history.Current.Layout, history.Current.MovedId);
            if (Layout.Placements.All(item => item.Id != SelectedId)) Deselect();
            Restored?.Invoke();
        }

        private void Apply(RoomLayout layout, string movedId)
        {
            history = history.Changed(layout, movedId);
            Show(layout, movedId);
        }

        /// <summary>色だけを変える。置き方は同じなので、赤い表示は変わらない。</summary>
        private void Recolor(RoomLayout layout)
        {
            history = history.Changed(layout, history.Current.MovedId);
            Layout = layout;
        }

        private void Show(RoomLayout layout, string movedId)
        {
            Layout = layout;
            Problems = new RoomProblems(layout, movedId);
        }
    }
}

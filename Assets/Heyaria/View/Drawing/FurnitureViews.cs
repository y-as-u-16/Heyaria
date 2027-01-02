using System;
using System.Collections.Generic;
using System.Linq;
using Heyaria.Rules;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>部屋に出ている家具すべて。配置に合わせて、増えた小物を出し、しまった小物を消す。</summary>
    internal sealed class FurnitureViews : IDisposable
    {
        private readonly Dictionary<string, FurnitureView> views = new Dictionary<string, FurnitureView>();
        private FurnitureBuilder builder;
        private readonly Transform parent;
        private RoomLayout shownLayout;
        private FurnitureStack stack;
        private RoomProblems shownProblems;
        private string selectedId;

        public FurnitureViews(RoomLayout layout, FurnitureBuilder builder, Transform parent)
        {
            this.builder = builder;
            this.parent = parent;
            shownLayout = layout;
            stack = new FurnitureStack(layout, builder.Solids);
            foreach (var item in layout.Placements) Create(item);
        }

        public void Shake(string placementId) => views[placementId].Shake();

        public void Follow(RoomController controller, float deltaTime)
        {
            Show(controller.Layout, controller.DraggedId, controller.SelectedId, controller.Problems, true, deltaTime);
        }

        /// <summary>家具の見た目を作り直す。位置と向き、選択の印、赤い表示は、次の <see cref="Follow"/> で同じに戻る。</summary>
        public void Rebuild(FurnitureBuilder newBuilder)
        {
            Dispose();
            builder = newBuilder;
            stack = new FurnitureStack(shownLayout, builder.Solids);
            selectedId = null;
            shownProblems = null;
            foreach (var item in shownLayout.Placements) Create(item);
        }

        /// <summary>画像に写すために、動きの途中を飛ばし、選択の印と赤い表示を消す。つかむために浮かせた家具も、床に置く。次の <see cref="Follow"/> で元に戻る。</summary>
        public void Pose(RoomLayout layout) => Show(layout, null, null, RoomProblems.None, false, float.PositiveInfinity);

        public void Dispose()
        {
            foreach (var view in views.Values) view.Dispose();
            views.Clear();
        }

        private void Show(RoomLayout layout, string draggedId, string selected, RoomProblems problems, bool isStacked, float deltaTime)
        {
            Synchronize(layout);
            foreach (var item in layout.Placements) views[item.Id].Follow(item, isStacked ? stack.BaseOf(item.Id) : 0f, item.Id == draggedId, deltaTime);
            ShowSelected(selected);
            ShowProblems(problems);
        }

        private void Synchronize(RoomLayout layout)
        {
            if (ReferenceEquals(shownLayout, layout)) return;

            shownLayout = layout;
            stack = new FurnitureStack(layout, builder.Solids);
            var placed = new HashSet<string>(layout.Placements.Select(item => item.Id));
            foreach (var id in views.Keys.Where(id => !placed.Contains(id)).ToList())
            {
                views[id].Dispose();
                views.Remove(id);
            }

            foreach (var item in layout.Placements.Where(item => !views.ContainsKey(item.Id))) Create(item).DropIn();
        }

        private FurnitureView Create(PlacedFurniture item)
        {
            var view = new FurnitureView(item, BlockColors.OfFurniture(views.Count), stack.BaseOf(item.Id), builder, parent);
            views.Add(item.Id, view);
            return view;
        }

        private void ShowSelected(string placementId)
        {
            if (selectedId == placementId) return;

            if (selectedId != null && views.TryGetValue(selectedId, out var before)) before.ShowSelected(false);
            if (placementId != null) views[placementId].ShowSelected(true);
            selectedId = placementId;
        }

        private void ShowProblems(RoomProblems problems)
        {
            if (ReferenceEquals(shownProblems, problems)) return;

            shownProblems = problems;
            foreach (var pair in views) pair.Value.ShowProblem(problems.HasFurniture(pair.Key));
        }
    }
}

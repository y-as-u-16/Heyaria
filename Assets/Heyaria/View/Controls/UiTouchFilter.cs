using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Heyaria.View
{
    /// <summary>ボタンなどの上で触れ始めた指を、離れるまで部屋の操作から除く。</summary>
    public sealed class UiTouchFilter
    {
        private readonly Func<Vector2, bool> isOverUi;
        private readonly HashSet<int> roomTouches = new HashSet<int>();
        private readonly HashSet<int> uiTouches = new HashSet<int>();

        /// <param name="isOverUi">画面のその場所に、ボタンなどがあるか。</param>
        public UiTouchFilter(Func<Vector2, bool> isOverUi) => this.isOverUi = isOverUi;

        /// <summary>毎フレーム、すべての指を渡す。</summary>
        public void RemoveUiTouches(List<Finger> fingers)
        {
            var ids = new HashSet<int>(fingers.Select(finger => finger.Id));
            roomTouches.IntersectWith(ids);
            uiTouches.IntersectWith(ids);
            foreach (var finger in fingers.Where(finger => !roomTouches.Contains(finger.Id) && !uiTouches.Contains(finger.Id)))
            {
                (isOverUi(finger.Position) ? uiTouches : roomTouches).Add(finger.Id);
            }

            fingers.RemoveAll(finger => uiTouches.Contains(finger.Id));
        }
    }
}

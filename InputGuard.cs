using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace FTKCoopTempo
{
    // IMGUI 消耗鼠标事件后，原版地图和按钮仍可能从 EventSystem 收到同一次点击。
    // 窗口打开时在最上层铺透明接收层，保留游戏本身的暂停、焦点和回合状态。
    internal sealed class InputGuard
    {
        private GameObject blocker;
        private bool holding, previousSkip;
        private static readonly PropertyInfo Skip = typeof(FTKInput).GetProperty(
            "m_PreventClickSkip", BindingFlags.Static | BindingFlags.NonPublic);

        private void Create()
        {
            blocker = new GameObject("FTKCoopTempo.PointerShield", typeof(RectTransform),
                typeof(Canvas), typeof(GraphicRaycaster));
            UnityEngine.Object.DontDestroyOnLoad(blocker);
            Canvas canvas = blocker.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32767;
            GameObject shade = new GameObject("Shade", typeof(RectTransform), typeof(Image));
            RectTransform rect = shade.GetComponent<RectTransform>();
            rect.SetParent(blocker.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            Image image = shade.GetComponent<Image>();
            image.raycastTarget = true;
            image.color = new Color(0.01f, 0.025f, 0.04f, 0.28f);
        }

        internal void Tick(bool open)
        {
            if (open && !holding)
            {
                if (blocker == null) Create();
                blocker.SetActive(true);
                previousSkip = Skip != null && (bool)Skip.GetValue(null, null);
                holding = true;
            }
            if (!holding) return;

            // 原版把点击缓存为“跳过动画”，拖动滑块期间清掉这项缓存。
            if (FTKInput.Instance != null) FTKInput.Instance.ResetLeftClick();
            if (open || Input.GetMouseButton(0) || Input.GetMouseButton(1) || Input.GetMouseButton(2))
                FTKInput.SetPreventClickSkip(true);
            else Release();
        }

        internal void Release()
        {
            if (holding) FTKInput.SetPreventClickSkip(previousSkip);
            holding = false;
            if (blocker != null && blocker.activeSelf) blocker.SetActive(false);
        }

        internal void Dispose()
        {
            Release();
            if (blocker != null) UnityEngine.Object.Destroy(blocker);
            blocker = null;
        }
    }
}

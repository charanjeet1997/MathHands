using UnityEngine;
using UnityEngine.UIElements;

namespace MathHands
{
    /// <summary>
    /// Base for every screen. Screens are cloned from a VisualTreeAsset into the single
    /// UIDocument owned by <see cref="UIManager"/> and stacked absolutely, so draw order
    /// is the order they are added rather than a per-document sortingOrder.
    ///
    /// Plain C#, not a MonoBehaviour: nothing here needs a GameObject.
    /// </summary>
    public abstract class UIScreen
    {
        protected VisualElement Root { get; private set; }

        public bool IsVisible { get; private set; }

        public void Initialize(VisualTreeAsset asset, VisualElement parent)
        {
            Root = asset.Instantiate();

            // A TemplateContainer has no layout of its own; make it fill the document
            // so screens stack rather than flow one after another.
            Root.style.position = Position.Absolute;
            Root.style.left = 0;
            Root.style.top = 0;
            Root.style.right = 0;
            Root.style.bottom = 0;

            ApplySafeArea(Root);
            parent.Add(Root);

            Bind(Root);
            SetVisible(false);
        }

        /// <summary>Cache element references here; called once, after the tree is cloned.</summary>
        protected abstract void Bind(VisualElement root);

        /// <summary>Called every time the screen becomes visible, to refresh its contents.</summary>
        protected virtual void OnShown() { }

        public void SetVisible(bool visible)
        {
            IsVisible = visible;
            Root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

            if (visible)
            {
                OnShown();
            }
        }

        /// <summary>
        /// UI Toolkit does not inset for notches or cutouts, so each root is padded by hand.
        /// </summary>
        private static void ApplySafeArea(VisualElement root)
        {
            Rect safe = Screen.safeArea;
            root.style.paddingTop = safe.yMin;
            root.style.paddingBottom = Screen.height - safe.yMax;
            root.style.paddingLeft = safe.xMin;
            root.style.paddingRight = Screen.width - safe.xMax;
        }
    }
}

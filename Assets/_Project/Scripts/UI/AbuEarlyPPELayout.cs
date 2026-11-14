using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Kelompok7.AbuVulkanik
{
    /// <summary>Styles the existing PPE HUD only; restores its outdoor layout on leaving PPE.</summary>
    [DisallowMultipleComponent]
    public sealed class AbuEarlyPPELayout : MonoBehaviour
    {
        public AbuSession session;
        private readonly List<System.Action> restore = new List<System.Action>();
        private bool applied;

        private void LateUpdate()
        {
            if (session == null || session.hud == null) return;
            if (session.Phase == GamePhase.PPE)
            {
                if (!applied) Apply();
            }
            else if (applied)
            {
                Restore();
                session.hud.Refresh();
            }
        }

        private void Remember(Transform target)
        {
            var position = target.localPosition;
            var rotation = target.localRotation;
            var scale = target.localScale;
            var rect = target as RectTransform;
            var size = rect != null ? rect.sizeDelta : Vector2.zero;
            var min = rect != null ? rect.anchorMin : Vector2.zero;
            var max = rect != null ? rect.anchorMax : Vector2.zero;
            var pivot = rect != null ? rect.pivot : Vector2.zero;
            restore.Add(() =>
            {
                if (target == null) return;
                if (rect != null)
                {
                    rect.anchorMin = min; rect.anchorMax = max; rect.pivot = pivot; rect.sizeDelta = size;
                }
                target.localPosition = position; target.localRotation = rotation; target.localScale = scale;
            });
        }

        private void TextLayout(Text text, Vector2 position, Vector2 size, int fontSize)
        {
            if (text == null) return;
            var rect = text.rectTransform;
            Remember(rect);
            int oldSize = text.fontSize;
            var alignment = text.alignment;
            var horizontal = text.horizontalOverflow;
            var vertical = text.verticalOverflow;
            bool raycast = text.raycastTarget, bestFit = text.resizeTextForBestFit;
            var color = text.color;
            restore.Add(() =>
            {
                if (text == null) return;
                text.fontSize = oldSize; text.alignment = alignment;
                text.horizontalOverflow = horizontal; text.verticalOverflow = vertical;
                text.raycastTarget = raycast; text.resizeTextForBestFit = bestFit; text.color = color;
            });
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = size; rect.localPosition = new Vector3(position.x, position.y, -1);
            text.fontSize = fontSize; text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = false; text.raycastTarget = false; text.color = new Color(.94f, .97f, 1f);
        }

        private void Apply()
        {
            var hud = session.hud;
            if (hud.roomObjectiveHUD == null || hud.validatePPE == null) return;
            applied = true;
            var root = hud.roomObjectiveHUD.GetComponent<RectTransform>();
            Remember(root);
            root.localPosition = new Vector3(.34f, .19f, 1.15f);
            root.localRotation = Quaternion.identity;
            root.localScale = Vector3.one * .001f;
            root.sizeDelta = new Vector2(640, 420);
            var background = root.GetComponent<Image>();
            if (background != null)
            {
                var color = background.color;
                restore.Add(() => { if (background != null) background.color = color; });
                background.color = new Color(.035f, .075f, .105f, .92f);
            }
            TextLayout(hud.roomObjectiveText, new Vector2(0, 139), new Vector2(592, 88), 28);
            TextLayout(hud.roomChecklistText, new Vector2(0, 45), new Vector2(592, 72), 27);
            TextLayout(hud.roomFeedbackText, new Vector2(0, -55), new Vector2(592, 112), 24);
            Remember(hud.validatePPE.transform);
            hud.validatePPE.transform.localPosition = new Vector3(0, -159, -2);
            hud.validatePPE.transform.localRotation = Quaternion.identity;
            hud.validatePPE.transform.localScale = Vector3.one;
            var button = hud.validatePPE.GetComponentInChildren<Button>(true);
            if (button != null)
            {
                var canvas = button.GetComponentInParent<Canvas>().GetComponent<RectTransform>();
                Remember(canvas);
                canvas.localPosition = Vector3.zero; canvas.localRotation = Quaternion.identity;
                canvas.localScale = Vector3.one; canvas.sizeDelta = new Vector2(560, 72);
                var label = button.GetComponentInChildren<Text>(true);
                if (label != null)
                {
                    int old = label.fontSize;
                    restore.Add(() => { if (label != null) label.fontSize = old; });
                    label.fontSize = 32;
                }
            }
        }

        private void Restore()
        {
            // Reverse order also handles a label nested under the transformed button canvas.
            for (int i = restore.Count - 1; i >= 0; i--) restore[i]();
            restore.Clear(); applied = false;
        }

        private void OnDisable() { if (applied) Restore(); }
    }
}

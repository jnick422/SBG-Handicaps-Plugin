using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using HarmonyLib;
using Mirror;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Handicaps.UI
{
    /// <summary>One slider, shown for every player. Values are whole steps.</summary>
    internal sealed class PlayerSlider
    {
        public string Label;
        public int Min;
        public int Max;
        public Func<ulong, int> Read;           // player id -> step
        public Func<int, string> Format;        // step -> text beside the slider
        public Action<ulong, int> Write;        // player id, new step
    }

    /// <summary>
    /// A section at the bottom of the Rules tab with one slider per player. Everything visible is a
    /// clone of a native object (the "Cheats" header, its rule container and the Swing Power row), so
    /// fonts, colors, sizes and centering come from the game. Only the host sees it.
    /// </summary>
    internal sealed class HandicapSection
    {
        private const float DefaultRowHeight = 55f;
        private const float PlayerNameScale = 0.8f;

        private static readonly FieldInfo SliderLookupField =
            AccessTools.Field(typeof(MatchSetupRules), "sliderLookup");
        private static readonly FieldInfo OnOffDropdownLookupField =
            AccessTools.Field(typeof(MatchSetupRules), "onOffDropdownLookup");
        private static readonly FieldInfo SliderNameLabelField =
            AccessTools.Field(typeof(SliderOption), "nameLabel");

        private readonly string _title;
        private readonly PlayerSlider _slider;

        private MatchSetupMenu _builtIn;
        private GameObject _header;
        private GameObject _body;
        private string _builtFor;

        public HandicapSection(string title, PlayerSlider slider)
        {
            _title = title;
            _slider = slider;
        }

        // Like the game's own rules: changeable in the driving range, read-only during a match.
        private static bool CanEdit => SingletonBehaviour<DrivingRangeManager>.HasInstance;

        /// <summary>Builds the section, or rebuilds it if the player list changed since last time.</summary>
        public void Refresh(MatchSetupMenu menu)
        {
            if (menu == null || menu.rules == null)
                return;

            if (!NetworkServer.active)
            {
                Remove();
                return;
            }

            var states = new List<CourseManager.PlayerState>();
            CourseManager.GetConnectedPlayerStates(states);
            states.RemoveAll(s => s.playerGuid == 0UL || string.IsNullOrEmpty(s.RawName));

            // The game refreshes players often. Leaving an up-to-date section alone means a slider
            // is never destroyed while the host is dragging it.
            string wanted = $"{CanEdit}\n{Describe(states)}";
            if (_header != null && _body != null && _builtIn == menu && _builtFor == wanted)
                return;

            Remove();
            if (states.Count == 0)
                return;

            try
            {
                Build(menu.rules, states);
                _builtIn = menu;
                _builtFor = wanted;
            }
            catch
            {
                Remove();
                throw;
            }
        }

        private void Remove()
        {
            Discard(ref _header);
            Discard(ref _body);
            _builtIn = null;
            _builtFor = null;
        }

        private static void Discard(ref GameObject go)
        {
            if (go != null)
            {
                go.SetActive(false);    // Destroy is deferred; drop out of the layout right away
                Object.Destroy(go);
            }

            go = null;
        }

        private static string Describe(List<CourseManager.PlayerState> states)
        {
            var sb = new StringBuilder();
            foreach (CourseManager.PlayerState state in states)
                sb.Append(state.playerGuid).Append(':').Append(state.RawName).Append('\n');
            return sb.ToString();
        }

        private void Build(MatchSetupRules rules, List<CourseManager.PlayerState> states)
        {
            var sliders = (Dictionary<MatchSetupRules.Rule, SliderOption>)SliderLookupField.GetValue(rules);
            var dropdowns = (Dictionary<MatchSetupRules.Rule, DropdownOption>)OnOffDropdownLookupField.GetValue(rules);

            if (!sliders.TryGetValue(MatchSetupRules.Rule.SwingPower, out SliderOption sliderTemplate) ||
                !dropdowns.TryGetValue(MatchSetupRules.Rule.ConsoleCommands, out DropdownOption cheatsRow))
            {
                throw new InvalidOperationException("The Swing Power or Console Commands row was not found.");
            }

            Transform rulesList = FindCommonAncestor(cheatsRow.transform, sliderTemplate.transform);
            if (!TryFindSection(cheatsRow.transform, rulesList, out Transform cheatsHeader, out Transform cheatsBody))
            {
                throw new InvalidOperationException(
                    $"No header was found above the Cheats rules (row at '{PathOf(cheatsRow.transform)}').");
            }

            Transform list = cheatsBody.parent;

            _header = CloneHeader(cheatsHeader, list, _title, 1f);
            _header.name = _title;
            _header.transform.SetSiblingIndex(cheatsBody.GetSiblingIndex() + 1);

            _body = CloneBody(cheatsBody, list);
            _body.name = $"{_title} Rules";
            _body.transform.SetSiblingIndex(_header.transform.GetSiblingIndex() + 1);

            foreach (CourseManager.PlayerState state in states)
            {
                ulong guid = state.playerGuid;
                CloneHeader(cheatsHeader, _body.transform, state.RawName, PlayerNameScale).name = $"{_title} Name {guid}";
                AddSlider(sliderTemplate, CreateSlot(cheatsBody, cheatsRow.transform), cheatsRow.transform, _slider.Label,
                    _slider.Min, _slider.Max, _slider.Read(guid), _slider.Format, step => _slider.Write(guid, step));
            }

            LayoutRebuilder.MarkLayoutForRebuild((RectTransform)list);
        }

        /// <summary>Returns the parent for a new row, copying the wrapper native rows sit in, if any.</summary>
        private Transform CreateSlot(Transform cheatsBody, Transform cheatsRow)
        {
            if (cheatsRow.parent == cheatsBody)
                return _body.transform;

            GameObject wrapper = CloneWithoutChildren(cheatsRow.parent, _body.transform);
            wrapper.name = "Handicap Row";
            wrapper.SetActive(true);
            return wrapper.transform;
        }

        private static void AddSlider(
            SliderOption template, Transform parent, Transform nativeRow, string label,
            int min, int max, int value,
            Func<int, string> format, Action<int> commit)
        {
            GameObject row = CloneInactive(template.gameObject, parent);
            row.name = $"Handicap {label}";

            var option = row.GetComponent<SliderOption>();
            ((TMP_Text)SliderNameLabelField.GetValue(option)).text = label;
            option.Slider.wholeNumbers = true;
            option.Slider.interactable = CanEdit;
            option.SetIsGreyedOut(!CanEdit);
            option.navigation = new Navigation { mode = Navigation.Mode.Automatic };
            option.SetLimits(min, max);

            CopyPlacement((RectTransform)nativeRow, (RectTransform)row.transform);
            row.SetActive(true);

            // Initialize invokes the callback itself. Only later changes come from the host.
            bool ready = false;
            option.Initialize(() =>
            {
                int step = Mathf.RoundToInt(option.value);
                option.SetValueText(format(step));
                if (ready)
                    commit(step);
            }, value);
            ready = true;
        }

        private static GameObject CloneHeader(Transform template, Transform parent, string text, float scale)
        {
            GameObject header = CloneInactive(template.gameObject, parent);

            var label = header.GetComponentInChildren<TMP_Text>(true);
            label.richText = false;
            label.text = text;
            label.fontSize *= scale;
            label.fontSizeMax *= scale;

            if (scale != 1f)
                EnsureRowSize(header, template, scale);

            header.SetActive(true);
            return header;
        }

        private static GameObject CloneBody(Transform template, Transform parent)
        {
            GameObject body = CloneWithoutChildren(template, parent);

            // Cheats holds a single row, so a height fixed for it would be too small here.
            var element = body.GetComponent<LayoutElement>();
            if (element != null)
            {
                element.minHeight = -1f;
                element.preferredHeight = -1f;
            }

            var parentLayout = parent.GetComponent<HorizontalOrVerticalLayoutGroup>();
            if (parentLayout == null || !parentLayout.childControlHeight)
            {
                var fitter = body.GetComponent<ContentSizeFitter>();
                if (fitter == null)
                    fitter = body.AddComponent<ContentSizeFitter>();
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }

            body.SetActive(true);
            return body;
        }

        private static GameObject CloneWithoutChildren(Transform template, Transform parent)
        {
            GameObject clone = CloneInactive(template.gameObject, parent);
            for (int i = clone.transform.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(clone.transform.GetChild(i).gameObject);
            return clone;
        }

        /// <summary>
        /// Clones under an inactive holder so nothing on the clone runs before its localization
        /// components are gone; otherwise they would put the original text back.
        /// </summary>
        private static GameObject CloneInactive(GameObject template, Transform parent)
        {
            var holder = new GameObject("Handicaps clone holder");
            holder.SetActive(false);

            GameObject clone = Object.Instantiate(template, holder.transform, false);
            foreach (LocalizeStringEvent localize in clone.GetComponentsInChildren<LocalizeStringEvent>(true))
                Object.DestroyImmediate(localize);

            clone.SetActive(false);
            clone.transform.SetParent(parent, false);
            Object.Destroy(holder);
            return clone;
        }

        /// <summary>Makes a row take the same space in its parent as a native row does.</summary>
        private static void CopyPlacement(RectTransform from, RectTransform to)
        {
            to.anchorMin = from.anchorMin;
            to.anchorMax = from.anchorMax;
            to.pivot = from.pivot;
            to.sizeDelta = from.sizeDelta;

            var source = from.GetComponent<LayoutElement>();
            if (source == null)
            {
                EnsureRowSize(to.gameObject, from, 1f);
                return;
            }

            var target = to.GetComponent<LayoutElement>();
            if (target == null)
                target = to.gameObject.AddComponent<LayoutElement>();
            target.ignoreLayout = source.ignoreLayout;
            target.minWidth = source.minWidth;
            target.minHeight = source.minHeight;
            target.preferredWidth = source.preferredWidth;
            target.preferredHeight = source.preferredHeight;
            target.flexibleWidth = source.flexibleWidth;
            target.flexibleHeight = source.flexibleHeight;
        }

        /// <summary>Sets a height for a row that has no layout settings of its own.</summary>
        private static void EnsureRowSize(GameObject row, Transform template, float scale)
        {
            if (row.GetComponent<LayoutElement>() != null)
                return;

            float height = ((RectTransform)template).rect.height;
            var element = row.AddComponent<LayoutElement>();
            element.minHeight = element.preferredHeight = (height > 1f ? height : DefaultRowHeight) * scale;
            element.flexibleWidth = 1f;
        }

        private static Transform FindCommonAncestor(Transform a, Transform b)
        {
            for (Transform t = a.parent; t != null; t = t.parent)
            {
                if (b.IsChildOf(t))
                    return t;
            }

            throw new InvalidOperationException("The rules list was not found.");
        }

        /// <summary>
        /// Walks up from a row to the container that has a category header right above it. At most
        /// up to the rules list, whose other children belong to other categories.
        /// </summary>
        private static bool TryFindSection(Transform row, Transform rulesList, out Transform header, out Transform body)
        {
            header = null;
            for (body = row.parent; body != null && body != rulesList; body = body.parent)
            {
                header = FindHeaderAbove(body.parent, body);
                if (header != null)
                    return true;
            }

            return false;
        }

        private static Transform FindHeaderAbove(Transform list, Transform body)
        {
            for (int i = body.GetSiblingIndex() - 1; i >= 0; i--)
            {
                Transform candidate = list.GetChild(i);
                if (candidate.GetComponentInChildren<Selectable>(true) != null)
                    return null;    // reached the previous category's rows
                if (candidate.GetComponentInChildren<TMP_Text>(true) != null)
                    return candidate;
            }

            return null;
        }

        private static string PathOf(Transform t)
            => t.parent == null ? t.name : PathOf(t.parent) + "/" + t.name;
    }
}

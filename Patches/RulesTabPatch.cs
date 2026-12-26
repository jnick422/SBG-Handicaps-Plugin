using System.Collections.Generic;
using HarmonyLib;
using Mirror;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Handicaps.Network;
using Handicaps.Data;

namespace Handicaps
{
    [HarmonyPatch(typeof(MatchSetupMenu))]
    internal static class RulesTabPatch
    {
        private const string SectionName = "Handicaps_PerPlayerSection";

        [HarmonyPatch(nameof(MatchSetupMenu.SetEnabled))]
        [HarmonyPostfix]
        private static void SetEnabledPostfix(MatchSetupMenu __instance, bool enabled)
        {
            if (enabled)
                Rebuild(__instance);
        }

        [HarmonyPatch("OnPlayersUpdated")]
        [HarmonyPostfix]
        private static void OnPlayersUpdatedPostfix(MatchSetupMenu __instance)
        {
            if (MatchSetupMenu.IsActive)
                Rebuild(__instance);
        }

        [HarmonyPatch(nameof(MatchSetupMenu.StartOrCancelMatch))]
        [HarmonyPrefix]
        private static void StartOrCancelMatchPrefix()
        {
            if (NetworkServer.active && SingletonBehaviour<DrivingRangeManager>.HasInstance)
                HandicapNetwork.HostBroadcastAll();
        }

        private static void Rebuild(MatchSetupMenu menu)
        {
            if (menu == null || menu.rulesTab == null)
                return;

            ScrollRect scroll = menu.rulesTab.GetComponentInChildren<ScrollRect>(true);
            Transform container = (scroll != null && scroll.content != null)
                ? scroll.content
                : menu.rulesTab.transform;

            Transform existing = container.Find(SectionName);
            if (existing != null)
                Object.Destroy(existing.gameObject);

            if (!NetworkServer.active || !SingletonBehaviour<DrivingRangeManager>.HasInstance)
                return;

            var states = new List<CourseManager.PlayerState>();
            CourseManager.GetConnectedPlayerStates(states);

            var section = new GameObject(SectionName, typeof(RectTransform), typeof(VerticalLayoutGroup));
            section.transform.SetParent(container, false);

            var layout = section.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 6f;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;

            TMP_Text templateText = menu.rulesTab.GetComponentInChildren<TMP_Text>(true);
            TMP_FontAsset font = templateText != null ? templateText.font : TMP_Settings.defaultFontAsset;
            SliderOption powerTemplate = GetSwingPowerSliderTemplate(menu.rules);

            foreach (CourseManager.PlayerState state in states)
            {
                if (state.playerGuid == 0UL || string.IsNullOrEmpty(state.RawName))
                    continue;

                BuildPlayerRow(section.transform, state.playerGuid, state.RawName, font, powerTemplate);
            }
        }

        private static SliderOption GetSwingPowerSliderTemplate(MatchSetupRules rulesComponent)
        {
            if (rulesComponent == null)
                return null;

            var lookup = Traverse.Create(rulesComponent)
                .Field("sliderLookup")
                .GetValue<Dictionary<MatchSetupRules.Rule, SliderOption>>();

            if (lookup != null && lookup.TryGetValue(MatchSetupRules.Rule.SwingPower, out SliderOption slider))
                return slider;

            return null;
        }

        private static void BuildPlayerRow(
            Transform parent,
            ulong guid,
            string playerName,
            TMP_FontAsset font,
            SliderOption powerTemplate)
        {
            PlayerHandicap current = HandicapState.Get(guid);

            var row = new GameObject($"HandicapRow_{guid}", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(parent, false);

            var rowLayout = row.GetComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 8f;
            rowLayout.childForceExpandWidth = false;

            CreateLabel(row.transform, playerName, font);

            TMP_Text scoreValue = null;
            CreateStepper(row.transform, "-", font, () =>
            {
                var h = HandicapState.Get(guid);
                HandicapNetwork.HostSetAndBroadcast(guid, h.StartingScore - 1, h.PowerScale);
                scoreValue.text = (h.StartingScore - 1).ToString();
            });

            scoreValue = CreateLabel(row.transform, current.StartingScore.ToString(), font);

            CreateStepper(row.transform, "+", font, () =>
            {
                var h = HandicapState.Get(guid);
                HandicapNetwork.HostSetAndBroadcast(guid, h.StartingScore + 1, h.PowerScale);
                scoreValue.text = (h.StartingScore + 1).ToString();
            });

            if (powerTemplate != null)
            {
                SliderOption clone = Object.Instantiate(powerTemplate, row.transform, false);
                clone.name = $"HandicapPower_{guid}";
                clone.SetLimits(0.1f, 3.0f);
                clone.Slider.wholeNumbers = false;
                clone.Initialize(() =>
                {
                    float rounded = Mathf.Round(clone.value * 20f) / 20f;
                    var h = HandicapState.Get(guid);
                    HandicapNetwork.HostSetAndBroadcast(guid, h.StartingScore, rounded);
                    clone.SetValueText($"{Mathf.RoundToInt(rounded * 100f)}%");
                }, current.PowerScale);
                clone.SetValueText($"{Mathf.RoundToInt(current.PowerScale * 100f)}%");
            }
        }

        private static TMP_Text CreateLabel(Transform parent, string text, TMP_FontAsset font)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var label = go.GetComponent<TextMeshProUGUI>();
            label.font = font;
            label.fontSize = 18f;
            label.text = text;
            label.color = Color.white;
            label.alignment = TextAlignmentOptions.Center;
            return label;
        }

        private static void CreateStepper(
            Transform parent,
            string caption,
            TMP_FontAsset font,
            UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject($"Btn_{caption}", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = new Color(0.18f, 0.18f, 0.22f, 0.95f);

            TMP_Text label = CreateLabel(go.transform, caption, font);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.sizeDelta = Vector2.zero;

            go.GetComponent<Button>().onClick.AddListener(onClick);
        }
    }
}

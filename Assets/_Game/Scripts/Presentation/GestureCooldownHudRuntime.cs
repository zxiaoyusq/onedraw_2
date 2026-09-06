using System;
using System.Collections.Generic;
using System.Globalization;
using OneStrokeDemon.Config;
using OneStrokeDemon.Input;
using OneStrokeDemon.Skills;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OneStrokeDemon.Presentation
{
    /// <summary>CD卡的短反馈状态；冷却剩余值始终来自SkillService快照。</summary>
    public enum GestureCooldownCardStatus
    {
        Ready = 0,
        Cooling = 1,
        Rejected = 2,
        Completed = 3,
    }

    /// <summary>供生产HUD和测试读取的单张形状技能卡不可变投影。</summary>
    public readonly struct GestureCooldownCardSnapshot
    {
        internal GestureCooldownCardSnapshot(
            GestureType gestureType,
            string skillId,
            string displayName,
            string statusText,
            GestureCooldownCardStatus status,
            in SkillCooldownSnapshot cooldown)
        {
            GestureType = gestureType;
            SkillId = skillId;
            DisplayName = displayName;
            StatusText = statusText;
            Status = status;
            Cooldown = cooldown;
            IsValid = true;
        }

        public GestureType GestureType { get; }
        public string SkillId { get; }
        public string DisplayName { get; }
        public string StatusText { get; }
        public GestureCooldownCardStatus Status { get; }
        public SkillCooldownSnapshot Cooldown { get; }
        public bool IsValid { get; }
    }

    /// <summary>单张不可点击CD卡的运行时视图引用。</summary>
    [DisallowMultipleComponent]
    public sealed class GestureCooldownCardView : MonoBehaviour
    {
        private Image background;
        private Image cooldownMask;
        private GestureCooldownShapeGraphic shape;
        private TMP_Text nameText;
        private TMP_Text statusText;

        public RectTransform RectTransform => (RectTransform)transform;
        public Image Background => background;
        public Image CooldownMask => cooldownMask;
        public GestureCooldownShapeGraphic Shape => shape;
        public TMP_Text NameText => nameText;
        public TMP_Text StatusText => statusText;

        internal void Initialize(
            Image configuredBackground,
            Image configuredCooldownMask,
            GestureCooldownShapeGraphic configuredShape,
            TMP_Text configuredName,
            TMP_Text configuredStatus)
        {
            background = configuredBackground;
            cooldownMask = configuredCooldownMask;
            shape = configuredShape;
            nameText = configuredName;
            statusText = configuredStatus;
        }

        internal void Render(in GestureCooldownCardSnapshot snapshot)
        {
            Color color;
            switch (snapshot.Status)
            {
                case GestureCooldownCardStatus.Rejected:
                    color = new Color32(225, 72, 82, 240);
                    break;
                case GestureCooldownCardStatus.Completed:
                    color = new Color32(246, 210, 92, 240);
                    break;
                case GestureCooldownCardStatus.Cooling:
                    color = new Color32(105, 118, 132, 235);
                    break;
                default:
                    color = new Color32(74, 210, 226, 240);
                    break;
            }

            background.color = new Color32(12, 24, 42, 224);
            shape.color = color;
            nameText.text = snapshot.DisplayName;
            nameText.color = color;
            statusText.text = snapshot.StatusText;
            statusText.color = color;
            cooldownMask.color = new Color32(4, 8, 14, 172);
            cooldownMask.rectTransform.anchorMax = new Vector2(
                1f,
                snapshot.Status == GestureCooldownCardStatus.Cooling
                    ? snapshot.Cooldown.NormalizedRemaining
                    : 0f);
            cooldownMask.rectTransform.offsetMin = Vector2.zero;
            cooldownMask.rectTransform.offsetMax = Vector2.zero;
        }
    }

    /// <summary>三形技能只读CD投影；反馈按玩法时间冻结，且全部Graphic关闭射线。</summary>
    public sealed class GestureCooldownHudRuntime : IDisposable
    {
        private const int CardCount = 3;
        private readonly SkillService skills;
        private readonly BattleHudTextCatalog text;
        private readonly CardRuntime[] cards = new CardRuntime[CardCount];
        private readonly GestureCooldownCardSnapshot[] snapshots =
            new GestureCooldownCardSnapshot[CardCount];
        private readonly IReadOnlyList<GestureCooldownCardSnapshot> readOnlySnapshots;
        private readonly GestureCooldownCardView[] views = new GestureCooldownCardView[CardCount];
        private readonly IReadOnlyList<GestureCooldownCardView> readOnlyViews;
        private readonly GameObject root;
        private readonly float rejectFlashSeconds;
        private readonly float readyFlashSeconds;
        private long lastDecisecond = long.MinValue;
        private bool forceRender = true;
        private bool disposed;

        private GestureCooldownHudRuntime(
            IConfigProvider config,
            SkillService skillService,
            BattleHudLanguage language,
            Transform parent)
        {
            skills = skillService ?? throw new ArgumentNullException(nameof(skillService));
            text = new BattleHudTextCatalog(config, language);
            rejectFlashSeconds = ReadPositiveFloat(config, ConfigIds.GlobalKeys.GestureCdRejectFlashSec);
            readyFlashSeconds = ReadPositiveFloat(config, ConfigIds.GlobalKeys.GestureCdReadyFlashSec);
            root = new GameObject("Gesture Cooldown HUD", typeof(RectTransform));
            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.SetParent(parent, false);
            rootRect.anchorMin = new Vector2(0.5f, 0f);
            rootRect.anchorMax = new Vector2(0.5f, 0f);
            rootRect.pivot = new Vector2(0.5f, 0f);
            rootRect.anchoredPosition = new Vector2(0f, 26f);
            rootRect.sizeDelta = new Vector2(820f, 116f);

            ConfigureCard(
                config,
                0,
                GestureType.Triangle,
                ConfigIds.MultiTouchGestures.GestureTwoPinchInSlow);
            ConfigureCard(
                config,
                1,
                GestureType.Square,
                ConfigIds.MultiTouchGestures.GestureTwoDownDefense);
            ConfigureCard(
                config,
                2,
                GestureType.Circle,
                ConfigIds.MultiTouchGestures.GestureTwoUpDamage);
            readOnlySnapshots = Array.AsReadOnly(snapshots);
            readOnlyViews = Array.AsReadOnly(views);
        }

        public IReadOnlyList<GestureCooldownCardSnapshot> Snapshots => readOnlySnapshots;
        public IReadOnlyList<GestureCooldownCardView> Cards => readOnlyViews;
        public RectTransform Root => (RectTransform)root.transform;

        public static GestureCooldownHudRuntime Create(
            IConfigProvider config,
            SkillService skills,
            BattleHudLanguage language,
            Transform parent)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            return new GestureCooldownHudRuntime(config, skills, language, parent);
        }

        /// <summary>记录最近一次技能裁决，只给对应卡设置短反馈，不修改冷却真相。</summary>
        public void NotifyActivation(in SkillActivationResult result, double gameplayTimestamp)
        {
            ThrowIfDisposed();
            for (int index = 0; index < cards.Length; index++)
            {
                if (!string.Equals(cards[index].SkillId, result.SkillId, StringComparison.Ordinal))
                {
                    continue;
                }

                if (!result.Succeeded)
                {
                    cards[index].RejectedUntil = gameplayTimestamp + rejectFlashSeconds;
                }

                forceRender = true;
                break;
            }

            Advance(gameplayTimestamp);
        }

        /// <summary>按玩法时间刷新剩余秒数，并在冷却首次归零时显示完成反馈。</summary>
        public void Advance(double gameplayTimestamp)
        {
            ThrowIfDisposed();
            if (double.IsNaN(gameplayTimestamp) || double.IsInfinity(gameplayTimestamp) ||
                gameplayTimestamp < 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(gameplayTimestamp));
            }

            long decisecond = (long)Math.Floor(gameplayTimestamp * 10d + 0.000001d);
            if (!forceRender && decisecond == lastDecisecond)
            {
                return;
            }

            for (int index = 0; index < cards.Length; index++)
            {
                SkillCooldownSnapshot cooldown = skills.GetCooldownSnapshot(
                    cards[index].SkillId,
                    gameplayTimestamp);
                if (cards[index].Observed && !cards[index].WasReady && cooldown.IsReady)
                {
                    cards[index].CompletedUntil = gameplayTimestamp + readyFlashSeconds;
                }

                cards[index].Observed = true;
                cards[index].WasReady = cooldown.IsReady;
                GestureCooldownCardStatus status = gameplayTimestamp < cards[index].RejectedUntil
                    ? GestureCooldownCardStatus.Rejected
                    : gameplayTimestamp < cards[index].CompletedUntil
                        ? GestureCooldownCardStatus.Completed
                        : cooldown.IsReady
                            ? GestureCooldownCardStatus.Ready
                            : GestureCooldownCardStatus.Cooling;
                string statusText = status == GestureCooldownCardStatus.Cooling
                    ? $"{text.Cooldown} {cooldown.RemainingSeconds.ToString("0.0", CultureInfo.InvariantCulture)}"
                    : text.Ready;
                snapshots[index] = new GestureCooldownCardSnapshot(
                    cards[index].GestureType,
                    cards[index].SkillId,
                    cards[index].DisplayName,
                    statusText,
                    status,
                    cooldown);
            }

            for (int index = 0; index < views.Length; index++)
            {
                views[index].Render(snapshots[index]);
            }

            lastDecisecond = decisecond;
            forceRender = false;
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(root);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private void ConfigureCard(
            IConfigProvider config,
            int index,
            GestureType gestureType,
            string gestureRuleId)
        {
            MultiTouchGestureConfig gesture = config.GetMultiTouchGesture(gestureRuleId);
            SkillConfig skill = config.GetSkill(gesture.SkillId);
            if (!string.Equals(skill.TriggerType, SkillTriggerTypes.Gesture, StringComparison.Ordinal) ||
                !string.Equals(skill.GestureType, gestureType.ToString(), StringComparison.Ordinal) ||
                skill.EnergyCost != 0L || skill.CooldownSec <= 0f)
            {
                throw new InvalidOperationException(
                    $"Gesture cooldown card '{gestureType}' requires a zero-energy mapped skill with positive cooldown.");
            }

            cards[index] = new CardRuntime
            {
                GestureType = gestureType,
                SkillId = skill.SkillId,
                DisplayName = text.Get(skill.DisplayNameKey),
            };
            views[index] = CreateCard(root.transform, index, gesture);
        }

        private static GestureCooldownCardView CreateCard(
            Transform parent,
            int index,
            MultiTouchGestureConfig gesture)
        {
            var cardObject = new GameObject(
                $"{gesture.GestureId} Cooldown Card",
                typeof(RectTransform),
                typeof(Image),
                typeof(GestureCooldownCardView));
            RectTransform rect = cardObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 0f);
            rect.pivot = Vector2.zero;
            rect.anchoredPosition = new Vector2(index * 276f, 0f);
            rect.sizeDelta = new Vector2(268f, 112f);
            Image background = cardObject.GetComponent<Image>();
            background.raycastTarget = false;

            RectTransform maskRect = CreateRect("Cooldown Mask", rect);
            Stretch(maskRect);
            Image mask = maskRect.gameObject.AddComponent<Image>();
            mask.raycastTarget = false;

            RectTransform shapeRect = CreateRect("Shape", rect);
            shapeRect.anchorMin = new Vector2(0f, 0f);
            shapeRect.anchorMax = new Vector2(0f, 1f);
            shapeRect.pivot = new Vector2(0f, 0.5f);
            shapeRect.anchoredPosition = new Vector2(8f, 0f);
            shapeRect.sizeDelta = new Vector2(88f, -16f);
            GestureCooldownShapeGraphic shape =
                shapeRect.gameObject.AddComponent<GestureCooldownShapeGraphic>();
            shape.Configure(gesture.FingerCount, gesture.Direction);

            TMP_Text name = CreateText("Name", rect, 22f, TextAlignmentOptions.MidlineLeft);
            name.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            name.rectTransform.anchorMax = new Vector2(1f, 1f);
            name.rectTransform.offsetMin = new Vector2(100f, 0f);
            name.rectTransform.offsetMax = new Vector2(-8f, -6f);
            TMP_Text status = CreateText("Status", rect, 20f, TextAlignmentOptions.MidlineLeft);
            status.rectTransform.anchorMin = new Vector2(0f, 0f);
            status.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            status.rectTransform.offsetMin = new Vector2(100f, 6f);
            status.rectTransform.offsetMax = new Vector2(-8f, 0f);

            GestureCooldownCardView view = cardObject.GetComponent<GestureCooldownCardView>();
            view.Initialize(background, mask, shape, name, status);
            return view;
        }

        private static TMP_Text CreateText(
            string name,
            Transform parent,
            float fontSize,
            TextAlignmentOptions alignment)
        {
            RectTransform rect = CreateRect(name, parent);
            var value = rect.gameObject.AddComponent<TextMeshProUGUI>();
            value.font = Resources.Load<TMP_FontAsset>(BattleHudViewFactory.HudFontResourcePath) ??
                throw new InvalidOperationException("Configured HUD font is missing.");
            value.fontSize = fontSize;
            value.alignment = alignment;
            value.raycastTarget = false;
            return value;
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            var gameObject = new GameObject(name, typeof(RectTransform));
            RectTransform rect = gameObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.localScale = Vector3.one;
            return rect;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static float ReadPositiveFloat(IConfigProvider config, string key)
        {
            GlobalConfig row = config.GetGlobal(key);
            if (!string.Equals(row.ValueType, "float", StringComparison.Ordinal) ||
                !row.FloatValue.HasValue || row.FloatValue.Value <= 0f)
            {
                throw new InvalidOperationException($"Global '{key}' must define a positive float.");
            }

            return row.FloatValue.Value;
        }

        private void ThrowIfDisposed()
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(GestureCooldownHudRuntime));
            }
        }

        private struct CardRuntime
        {
            public GestureType GestureType;
            public string SkillId;
            public string DisplayName;
            public double RejectedUntil;
            public double CompletedUntil;
            public bool Observed;
            public bool WasReady;
        }
    }
}

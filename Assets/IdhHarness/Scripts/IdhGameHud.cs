using System;
using System.Collections.Generic;
using UnityEngine;

namespace IdhHarness
{
    /// <summary>
    /// AAA-Inspired Chamfered Glass Sci-Fi HUD v4 (Frontier Breach v9).
    /// Replaces flat blockout boxes with:
    /// - Procedural 45-degree chamfered smoked-glass frames with crisp specular edge highlights
    /// - Segmented Halo/Apex-style Shield & Hull cell bars + low-hull crimson pulse
    /// - Circular Glass Medallion Ability Badges ([G], [F], [Q]) with radial fill rings
    /// - Graphical floating Enemy Health Bars + Rising `-Damage` / `CRIT!` popups
    /// - Auto-sized non-truncated World Tags, Decision Tactical Cards, & [I] Pause Inbox Modal
    /// - Full Arcade Run-Summary Screen (Wave Reached vs Best Wave, Kills, Crits, Turrets)
    /// </summary>
    public class IdhGameHud
    {
        public struct CompassBlip
        {
            public string Label;
            public float NormalizedX;
            public Color Color;
            public bool Highlight;
        }

        public struct WorldTag
        {
            public Vector2 ScreenPos;
            public string Title;
            public string Subtitle;
            public Color Accent;
            public bool Focused;
        }

        public struct EnemyHealthBar
        {
            public Vector2 ScreenPos;
            public float Fill01;
            public float Width;
            public bool IsBoss;
            public bool IsFriendly;
        }

        public struct DamageNumber
        {
            public Vector2 ScreenPos;
            public string Text;
            public Color Color;
            public float Alpha;
            public bool IsCrit;
        }

        public struct HudSnapshot
        {
            public bool IsDead;
            public string DeathSummary;
            public float DamageFlashAlpha;
            public float AdsBlend;
            public bool HitmarkerActive;
            public bool AimedOnDecision;
            public bool AimedOnEnemy;

            // Wave, Best Run & Economy
            public int WaveNumber;
            public int BestWave;
            public int EnemiesAlive;
            public int EnemiesPendingSpawn;
            public bool InIntermission;
            public float IntermissionSecondsLeft;
            public int Score;
            public int ComboMultiplier;
            public int CarriedShards;
            public int ScrapParts;
            public int ActiveTurrets;
            public int ActiveDrones;

            // Vitals
            public float ShieldHp;
            public float MaxShieldHp;
            public float HullHp;
            public float MaxHullHp;
            public float JetpackFuel;

            // Weapon & Abilities
            public int AmmoInMag;
            public int MaxMag;
            public int ReserveAmmo;
            public int WeaponMkLevel;
            public bool IsReloading;
            public float ReloadProgress01;
            public bool OverdriveActive;
            public float GrenadeCooldownLeft;
            public float GrenadeCooldownMax;
            public float GrappleCooldownLeft;
            public float GrappleCooldownMax;
            public float DashCooldownLeft;
            public float DashCooldownMax;

            // Owned Perks
            public bool HasRapidPlasma;
            public bool HasShockwave;
            public bool HasTurboJet;
            public bool HasSpeedBoost;
            public bool HasShieldMatrix;
            public bool HasApexRelic;

            // Safe House (ONLY active during live Decision or Wave Intermission!)
            public bool InSafeHouse;
            public string SafeHouseName;
            public float SafeHouseCountdownLeft;

            // Boss Bar
            public bool HasBoss;
            public int ActiveBossCount;
            public string BossTitle;
            public int BossHp;
            public int BossMaxHp;
            public int BossPhase;

            // Nearest Decision Tactical Card
            public bool HasNearestDecision;
            public string DecisionHeader;
            public string DecisionPrinciple;
            public string DecisionBrief;
            public Color DecisionAccent;

            // In-Game Pause & Focus Inbox
            public bool InboxOpen;
            public List<InboxItemParams> InboxItems;
            public int SelectedInboxIndex;

            // Prompts & Feed
            public string CenterPromptTitle;
            public string CenterPromptSub;
            public Color CenterPromptAccent;
            public string FeedMessage;
            public bool FeedVisible;
            public int QueuedRadarCount;

            public List<CompassBlip> CompassBlips;
            public List<WorldTag> WorldTags;
            public List<EnemyHealthBar> EnemyBars;
            public List<DamageNumber> DamageNumbers;
        }

        private readonly Texture2D _white;
        private readonly Texture2D _chamferFrame;
        private readonly Texture2D _circleDisc;
        private readonly Texture2D _circleRing;
        private readonly Texture2D _gradCenterFade;
        private readonly Texture2D _gradBarGloss;

        private readonly Texture2D _icoShield;
        private readonly Texture2D _icoHull;
        private readonly Texture2D _icoJet;
        private readonly Texture2D _icoGrenade;
        private readonly Texture2D _icoGrapple;
        private readonly Texture2D _icoDash;
        private readonly Texture2D _icoShard;
        private readonly Texture2D _icoTurret;
        private readonly Texture2D _icoSkull;

        private GUIStyle _lblLeft;
        private GUIStyle _lblRight;
        private GUIStyle _lblCenter;
        private GUIStyle _lblTiny;
        private GUIStyle _lblSmallWrap;
        private GUIStyle _lblTitleWrap;
        private GUIStyle _lblNumBig;
        private GUIStyle _lblNumMed;
        private GUIStyle _lblDamage;
        private GUIStyle _lblCrit;
        private bool _stylesReady;
        private Vector2 _inboxScroll;

        private static readonly Color Cyan = new Color(0.18f, 0.92f, 1.00f, 1f);
        private static readonly Color DeepCyan = new Color(0.05f, 0.45f, 0.85f, 1f);
        private static readonly Color Emerald = new Color(0.20f, 0.96f, 0.58f, 1f);
        private static readonly Color Gold = new Color(1.00f, 0.80f, 0.24f, 1f);
        private static readonly Color Crimson = new Color(1.00f, 0.24f, 0.34f, 1f);
        private static readonly Color SlateMuted = new Color(0.74f, 0.82f, 0.92f, 0.95f);

        public IdhGameHud(Texture2D solidWhiteTex)
        {
            _white = solidWhiteTex;
            _chamferFrame = BuildChamferedGlassFrame(128, 64, 10);
            _circleDisc = BuildSoftCircleTexture(64, false);
            _circleRing = BuildSoftCircleTexture(64, true);
            _gradCenterFade = BuildCenterFadeGradient(new Color(0.03f, 0.05f, 0.10f, 0.84f));
            _gradBarGloss = BuildVerticalGlossGradient();

            _icoShield = BuildIconShield();
            _icoHull = BuildIconCross();
            _icoJet = BuildIconFlame();
            _icoGrenade = BuildIconGrenade();
            _icoGrapple = BuildIconGrapple();
            _icoDash = BuildIconBolt();
            _icoShard = BuildIconDiamond();
            _icoTurret = BuildIconTurret();
            _icoSkull = BuildIconSkull();
        }

        private void EnsureStyles()
        {
            if (_stylesReady) return;
            _stylesReady = true;

            _lblLeft = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13, richText = true, alignment = TextAnchor.MiddleLeft, wordWrap = true,
                padding = new RectOffset(0, 0, 0, 0), normal = { textColor = Color.white }
            };
            _lblRight = new GUIStyle(_lblLeft) { alignment = TextAnchor.MiddleRight };
            _lblCenter = new GUIStyle(_lblLeft) { alignment = TextAnchor.MiddleCenter };
            _lblTiny = new GUIStyle(_lblLeft) { fontSize = 11, alignment = TextAnchor.MiddleCenter, normal = { textColor = SlateMuted } };
            _lblSmallWrap = new GUIStyle(_lblLeft) { fontSize = 12, alignment = TextAnchor.UpperLeft, wordWrap = true, normal = { textColor = SlateMuted } };
            _lblTitleWrap = new GUIStyle(_lblLeft) { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperLeft, wordWrap = true, normal = { textColor = Color.white } };
            _lblNumBig = new GUIStyle(_lblLeft) { fontSize = 28, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight };
            _lblNumMed = new GUIStyle(_lblLeft) { fontSize = 16, fontStyle = FontStyle.Bold };
            _lblDamage = new GUIStyle(_lblLeft) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _lblCrit = new GUIStyle(_lblLeft) { fontSize = 19, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        }

        public void Draw(
            in HudSnapshot s,
            Action onRestartRunClicked,
            Action<int> onSelectInboxIdx,
            Action<string, string, bool?> onResolveInbox,
            Action onCloseInbox)
        {
            EnsureStyles();
            float w = Screen.width, h = Screen.height;
            float cx = w * 0.5f, cy = h * 0.5f;

            // Low-hull subtle crimson pulse + hit flash
            float lowHullPulse = (s.MaxHullHp > 0f && (s.HullHp / s.MaxHullHp) < 0.30f && !s.IsDead)
                ? (0.06f + 0.06f * Mathf.Sin(Time.unscaledTime * 6.5f)) : 0f;
            float redAlpha = Mathf.Max(s.DamageFlashAlpha, lowHullPulse);
            if (redAlpha > 0.01f)
                DrawSolid(new Rect(0, 0, w, h), new Color(0.85f, 0.06f, 0.14f, redAlpha));

            if (s.IsDead)
            {
                DrawRunOverOverlay(cx, cy, s.DeathSummary, onRestartRunClicked);
                return;
            }

            if (s.InboxOpen)
            {
                DrawPauseInboxModal(w, h, s, onSelectInboxIdx, onResolveInbox, onCloseInbox);
                return;
            }

            if (s.EnemyBars != null)
                for (int i = 0; i < s.EnemyBars.Count; i++) DrawEnemyBar(s.EnemyBars[i]);

            if (s.DamageNumbers != null)
                for (int i = 0; i < s.DamageNumbers.Count; i++) DrawDamageNumber(s.DamageNumbers[i]);

            if (s.WorldTags != null)
                for (int i = 0; i < s.WorldTags.Count; i++) DrawWorldTagAutoSized(s.WorldTags[i]);

            DrawMinimalCompassAndWave(cx, s);

            float topY = 64f;
            if (s.InSafeHouse)
            {
                DrawSafeHouseStrip(cx, topY, s);
                topY += 32f;
            }
            if (s.HasBoss) DrawBossBar(cx, topY, s);

            DrawTopLeftEconomy(s);

            float rightTopY = 14f;
            int inboxCount = s.InboxItems != null ? s.InboxItems.Count : 0;
            if (inboxCount > 0)
            {
                DrawInboxAlertBadge(w, rightTopY, inboxCount);
                rightTopY += 48f;
            }
            if (s.HasNearestDecision) DrawDecisionCardAutoSized(w, rightTopY, s);

            DrawBottomLeftVitals(h, s);
            DrawBottomRightCombat(w, h, s);
            DrawDynamicCrosshair(cx, cy, s);

            if (!string.IsNullOrEmpty(s.CenterPromptTitle))
                DrawCenterPromptAutoSized(cx, cy + 46f, s.CenterPromptTitle, s.CenterPromptSub, s.CenterPromptAccent);

            if (s.FeedVisible && !string.IsNullOrEmpty(s.FeedMessage))
                DrawFeedToast(cx, h - 138f, s.FeedMessage);
        }

        private void DrawTopLeftEconomy(in HudSnapshot s)
        {
            Rect r = new Rect(16f, 14f, 286f, 68f);
            DrawChamferPanel(r, new Color(0.05f, 0.08f, 0.14f, 0.82f), Cyan);

            string combo = s.ComboMultiplier > 1 ? (" <color=#ffd24c>x" + s.ComboMultiplier + "</color>") : "";
            DrawText(new Rect(r.x + 14f, r.y + 8f, 185f, 22f), "<b>" + s.Score.ToString("N0") + "</b>" + combo, _lblNumMed, Color.white);
            DrawText(new Rect(r.x + 200f, r.y + 10f, 72f, 18f), "BEST W" + s.BestWave, _lblRight, SlateMuted);

            DrawIcon(new Rect(r.x + 14f, r.y + 39f, 15f, 15f), _icoShard, Gold);
            DrawText(new Rect(r.x + 32f, r.y + 37f, 68f, 20f), "<b>" + s.CarriedShards.ToString("N0") + "</b>", _lblLeft, Gold);

            DrawText(new Rect(r.x + 106f, r.y + 37f, 78f, 20f), "<b>⚙ " + s.ScrapParts + " PTS</b>", _lblLeft, new Color(1.0f, 0.62f, 0.22f));

            DrawIcon(new Rect(r.x + 192f, r.y + 39f, 15f, 15f), _icoTurret, Cyan);
            DrawText(new Rect(r.x + 210f, r.y + 37f, 68f, 20f), "<b>T" + s.ActiveTurrets + "·D" + s.ActiveDrones + "</b>", _lblLeft, Cyan);
        }

        private void DrawBottomLeftVitals(float screenH, in HudSnapshot s)
        {
            Rect r = new Rect(18f, screenH - 118f, 304f, 100f);
            DrawChamferPanel(r, new Color(0.05f, 0.08f, 0.14f, 0.84f), Cyan);

            // Segmented Tactical Shield Bar
            float shPct = s.MaxShieldHp > 0f ? Mathf.Clamp01(s.ShieldHp / s.MaxShieldHp) : 0f;
            DrawIcon(new Rect(r.x + 14f, r.y + 13f, 18f, 18f), _icoShield, Cyan);
            DrawSegmentedBar(new Rect(r.x + 40f, r.y + 16f, 192f, 12f), shPct, 10, Cyan, DeepCyan);
            DrawText(new Rect(r.x + 236f, r.y + 12f, 54f, 20f), "<b>" + Mathf.RoundToInt(s.ShieldHp) + "</b>", _lblRight, Cyan);

            // Segmented Tactical Hull Bar
            float hullPct = s.MaxHullHp > 0f ? Mathf.Clamp01(s.HullHp / s.MaxHullHp) : 0f;
            Color hullCol = hullPct <= 0.35f ? Crimson : Emerald;
            DrawIcon(new Rect(r.x + 14f, r.y + 42f, 18f, 18f), _icoHull, hullCol);
            DrawSegmentedBar(new Rect(r.x + 40f, r.y + 45f, 192f, 12f), hullPct, 10, hullCol, hullCol * 0.55f);
            DrawText(new Rect(r.x + 236f, r.y + 41f, 54f, 20f), "<b>" + Mathf.RoundToInt(s.HullHp) + "</b>", _lblRight, Color.white);

            // Sleek Jetpack Thruster Gauge
            DrawIcon(new Rect(r.x + 15f, r.y + 71f, 16f, 16f), _icoJet, Gold);
            DrawGlossBar(new Rect(r.x + 40f, r.y + 75f, 192f, 7f), Mathf.Clamp01(s.JetpackFuel / 100f), Gold, new Color(0.95f, 0.45f, 0.10f));
            DrawText(new Rect(r.x + 236f, r.y + 69f, 54f, 18f), Mathf.RoundToInt(s.JetpackFuel) + "%", _lblRight, SlateMuted);
        }

        private void DrawBottomRightCombat(float screenW, float screenH, in HudSnapshot s)
        {
            Rect r = new Rect(screenW - 332f, screenH - 122f, 314f, 104f);
            Color accent = s.OverdriveActive ? Gold : Cyan;
            DrawChamferPanel(r, new Color(0.05f, 0.08f, 0.14f, 0.84f), accent);

            // Circular Glass Medallion Ability Rings ([G] Grenade, [F] Grapple, [Q] Dash)
            DrawCircularAbility(new Vector2(r.x + 36f, r.y + 40f), 22f, _icoGrenade, "G", s.GrenadeCooldownLeft, s.GrenadeCooldownMax, Gold);
            DrawCircularAbility(new Vector2(r.x + 88f, r.y + 40f), 22f, _icoGrapple, "F", s.GrappleCooldownLeft, s.GrappleCooldownMax, Cyan);
            DrawCircularAbility(new Vector2(r.x + 140f, r.y + 40f), 22f, _icoDash, "Q", s.DashCooldownLeft, s.DashCooldownMax, Emerald);

            // Crisp Magazine / Reserve Readout
            string reserveColor = s.ReserveAmmo <= 0 ? "#ff3d57" : (s.ReserveAmmo <= s.MaxMag ? "#ffd24c" : "#8aa0b8");
            string magTxt = s.IsReloading
                ? "<size=16><color=#ffd24c>RELOAD</color></size>"
                : (s.AmmoInMag.ToString("00") + "<size=15><color=" + reserveColor + "> / " + s.ReserveAmmo + "</color></size>");
            Color magCol = (s.AmmoInMag == 0 && s.ReserveAmmo == 0) ? Crimson : (s.AmmoInMag <= 3 ? Gold : Color.white);
            DrawText(new Rect(r.x + 170f, r.y + 12f, 130f, 36f), magTxt, _lblNumBig, magCol);

            float barVal = s.IsReloading ? s.ReloadProgress01 : (s.MaxMag > 0 ? s.AmmoInMag / (float)s.MaxMag : 0f);
            DrawGlossBar(new Rect(r.x + 180f, r.y + 52f, 120f, 5f), barVal, s.IsReloading ? Gold : accent, DeepCyan);

            // Owned Perk Badges
            float px = r.x + r.width - 14f;
            float py = r.y + 72f;
            if (s.WeaponMkLevel > 1) px = DrawPerkPill(px, py, "MK" + s.WeaponMkLevel, Gold);
            if (s.HasApexRelic) px = DrawPerkPill(px, py, "2X", Crimson);
            if (s.HasShieldMatrix) px = DrawPerkPill(px, py, "SH+", Emerald);
            if (s.HasSpeedBoost) px = DrawPerkPill(px, py, "SPD", Gold);
            if (s.HasTurboJet) px = DrawPerkPill(px, py, "JET", Cyan);
            if (s.HasShockwave) px = DrawPerkPill(px, py, "AOE", new Color(0.42f, 0.72f, 1f));
            if (s.HasRapidPlasma) px = DrawPerkPill(px, py, "RPM", new Color(1f, 0.56f, 0.22f));
        }

        private void DrawCircularAbility(Vector2 center, float radius, Texture2D icon, string key, float cdLeft, float cdMax, Color col)
        {
            bool ready = cdLeft <= 0.05f;
            Rect discRect = new Rect(center.x - radius, center.y - radius, radius * 2f, radius * 2f);
            DrawIcon(discRect, _circleDisc, new Color(0.06f, 0.10f, 0.16f, 0.90f));
            DrawIcon(discRect, _circleRing, ready ? col : new Color(col.r, col.g, col.b, 0.25f));
            DrawIcon(new Rect(center.x - 10f, center.y - 10f, 20f, 20f), icon, ready ? col : new Color(0.45f, 0.52f, 0.60f, 0.55f));
            DrawText(new Rect(center.x - 20f, center.y + radius + 1f, 40f, 16f),
                "<b>" + (ready ? key : cdLeft.ToString("0.0")) + "</b>", _lblTiny, ready ? Color.white : Gold);
        }

        private void DrawSegmentedBar(Rect r, float fill01, int segments, Color mainCol, Color darkCol)
        {
            float gap = 3f;
            float segW = (r.width - gap * (segments - 1)) / segments;
            float filledExact = Mathf.Clamp01(fill01) * segments;
            for (int i = 0; i < segments; i++)
            {
                Rect seg = new Rect(r.x + i * (segW + gap), r.y, segW, r.height);
                DrawSolid(seg, new Color(0.09f, 0.13f, 0.19f, 0.85f));
                float segFill = Mathf.Clamp01(filledExact - i);
                if (segFill > 0.02f)
                {
                    Rect fr = new Rect(seg.x, seg.y, seg.width * segFill, seg.height);
                    DrawSolid(fr, mainCol);
                    Color prev = GUI.color;
                    GUI.color = new Color(darkCol.r, darkCol.g, darkCol.b, 0.45f);
                    GUI.DrawTexture(fr, _gradBarGloss);
                    GUI.color = prev;
                }
            }
        }

        private void DrawChamferPanel(Rect r, Color bgTint, Color accent)
        {
            DrawIcon(r, _chamferFrame, bgTint);
            DrawSolid(new Rect(r.x + 12f, r.y, r.width - 24f, 1.5f), new Color(accent.r, accent.g, accent.b, 0.65f));
            DrawSolid(new Rect(r.x + 12f, r.y + r.height - 1.5f, r.width - 24f, 1.5f), new Color(accent.r, accent.g, accent.b, 0.25f));
        }

        private void DrawEnemyBar(in EnemyHealthBar bar)
        {
            float bw = bar.Width;
            float bh = bar.IsBoss ? 7f : 5f;
            Rect r = new Rect(bar.ScreenPos.x - bw * 0.5f, Screen.height - bar.ScreenPos.y - bh * 0.5f, bw, bh);
            DrawSolid(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f), new Color(0.02f, 0.03f, 0.06f, 0.85f));
            Color fillCol = bar.IsFriendly
                ? (bar.Fill01 > 0.35f ? Cyan : Gold)
                : (bar.Fill01 > 0.5f ? new Color(1f, 0.42f, 0.16f) : Crimson);
            DrawSolid(new Rect(r.x, r.y, r.width * Mathf.Clamp01(bar.Fill01), r.height), fillCol);
        }

        private void DrawDamageNumber(in DamageNumber dmg)
        {
            GUIStyle st = dmg.IsCrit ? _lblCrit : _lblDamage;
            Color c = new Color(dmg.Color.r, dmg.Color.g, dmg.Color.b, dmg.Alpha);
            Rect r = new Rect(dmg.ScreenPos.x - 60f, Screen.height - dmg.ScreenPos.y - 14f, 120f, 28f);
            DrawText(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), dmg.Text, st, new Color(0f, 0f, 0f, dmg.Alpha * 0.85f));
            DrawText(r, dmg.Text, st, c);
        }

        private void DrawInboxAlertBadge(float screenW, float y, int count)
        {
            Rect r = new Rect(screenW - 318f, y, 302f, 40f);
            DrawChamferPanel(r, new Color(0.16f, 0.08f, 0.04f, 0.94f), Gold);
            DrawText(new Rect(r.x + 14f, r.y + 3f, r.width - 24f, 18f), "<b>NEW INBOX DECISION (" + count + ")</b>", _lblLeft, Gold);
            DrawText(new Rect(r.x + 14f, r.y + 20f, r.width - 24f, 16f), "<size=11>Press <b>[I]</b> to pause &amp; review</size>", _lblLeft, Color.white);
        }

        private void DrawPauseInboxModal(
            float w, float h, in HudSnapshot s,
            Action<int> onSelectInboxIdx,
            Action<string, string, bool?> onResolveInbox,
            Action onCloseInbox)
        {
            DrawSolid(new Rect(0, 0, w, h), new Color(0.03f, 0.05f, 0.09f, 0.92f));
            float mw = Mathf.Min(920f, w - 60f), mh = Mathf.Min(640f, h - 60f);
            float left = (w - mw) * 0.5f, top = (h - mh) * 0.5f;

            DrawSolid(new Rect(left, top, mw, mh), new Color(0.07f, 0.09f, 0.14f, 0.98f));
            DrawBorder(new Rect(left, top, mw, mh), Cyan, 1.5f);

            DrawSolid(new Rect(left, top, mw, 48f), new Color(0.05f, 0.07f, 0.11f, 1f));
            int count = s.InboxItems != null ? s.InboxItems.Count : 0;
            DrawText(new Rect(left + 18f, top + 10f, mw - 200f, 28f),
                "<size=17><b>DECISION INBOX</b></size>  <color=#8aa0b8>·  Game Paused (" + count + " pending)</color>", _lblLeft, Color.white);

            Rect closeBtn = new Rect(left + mw - 146f, top + 9f, 130f, 30f);
            DrawSolid(closeBtn, new Color(0.14f, 0.24f, 0.34f, 1f));
            DrawBorder(closeBtn, Cyan, 1f);
            if (GUI.Button(closeBtn, "<b>RESUME [I]</b>", _lblCenter)) onCloseInbox?.Invoke();

            if (count == 0)
            {
                DrawText(new Rect(left, top + 120f, mw, 40f), "<size=16><b>Inbox is clear!</b></size>\nPress [I] to return to combat.", _lblCenter, SlateMuted);
                return;
            }

            float listW = 250f, bodyTop = top + 56f, bodyH = mh - 66f;
            DrawSolid(new Rect(left + 10f, bodyTop, listW, bodyH), new Color(0.05f, 0.07f, 0.11f, 0.9f));
            int selIdx = Mathf.Clamp(s.SelectedInboxIndex, 0, count - 1);
            float iy = bodyTop + 8f;
            for (int i = 0; i < count; i++)
            {
                var item = s.InboxItems[i];
                bool selected = (i == selIdx);
                Rect itemRect = new Rect(left + 16f, iy, listW - 12f, 58f);
                DrawSolid(itemRect, selected ? new Color(0.10f, 0.22f, 0.32f, 1f) : new Color(0.08f, 0.10f, 0.15f, 0.9f));
                if (selected) DrawSolid(new Rect(itemRect.x, itemRect.y, 3f, itemRect.height), Cyan);
                string tag = item.kind == "CONFIRMING" ? "<color=#ffd24c>CONFIRM</color>" : "<color=#ff5c72>FOCUS</color>";
                if (GUI.Button(itemRect, "", GUIStyle.none)) onSelectInboxIdx?.Invoke(i);
                DrawText(new Rect(itemRect.x + 10f, itemRect.y + 4f, itemRect.width - 16f, 16f), "<b>" + tag + "</b>", _lblSmallWrap, Color.white);
                DrawText(new Rect(itemRect.x + 10f, itemRect.y + 20f, itemRect.width - 16f, 34f), item.title ?? item.decision_id, _lblSmallWrap, Color.white);
                iy += 64f;
            }

            var current = s.InboxItems[selIdx];
            float detailX = left + listW + 22f, detailW = mw - listW - 34f;
            GUILayout.BeginArea(new Rect(detailX, bodyTop, detailW, bodyH));
            _inboxScroll = GUILayout.BeginScrollView(_inboxScroll);
            GUILayout.Label("<size=18><b>" + (current.title ?? current.decision_id) + "</b></size>", _lblTitleWrap);
            GUILayout.Space(4);
            GUILayout.Label("<color=#8aa0b8>" + current.category + "  ·  Urgency " + Mathf.RoundToInt(current.urgency * 100f) + "%  ·  Risk " + Mathf.RoundToInt(current.risk_score * 100f) + "%  ·  " + current.reversibility + "</color>", _lblSmallWrap);
            if (!string.IsNullOrEmpty(current.raw_context_ref)) GUILayout.Label("<color=#6b8299>" + current.raw_context_ref + "</color>", _lblSmallWrap);
            GUILayout.Space(10);
            GUILayout.Label(current.description ?? "", _lblLeft);
            if (!string.IsNullOrEmpty(current.reason)) { GUILayout.Space(8); GUILayout.Label("<color=#ffd24c><b>Why Inbox:</b> " + current.reason + "</color>", _lblSmallWrap); }
            GUILayout.Space(14);
            if (current.kind == "CONFIRMING")
            {
                GUILayout.Label("<b>Pending Action:</b> " + (current.pending_option_id ?? ""), _lblTitleWrap);
                GUILayout.Space(10);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("APPROVE & EXECUTE", GUILayout.Height(38))) onResolveInbox?.Invoke(current.decision_id, current.pending_option_id, true);
                GUILayout.Space(10);
                if (GUILayout.Button("CANCEL ACTION", GUILayout.Height(38))) onResolveInbox?.Invoke(current.decision_id, null, false);
                GUILayout.EndHorizontal();
            }
            else if (current.options != null)
            {
                foreach (var opt in current.options)
                {
                    GUILayout.BeginVertical("box");
                    GUILayout.Label("<b>" + (opt.label ?? opt.option_id) + "</b>", _lblTitleWrap);
                    GUILayout.Label(opt.description ?? "", _lblSmallWrap);
                    GUILayout.Space(4);
                    if (GUILayout.Button("Select: " + (opt.label ?? opt.option_id), GUILayout.Height(30))) onResolveInbox?.Invoke(current.decision_id, opt.option_id, null);
                    GUILayout.EndVertical();
                    GUILayout.Space(6);
                }
                if (GUILayout.Button("Dismiss / Reject Decision", GUILayout.Height(28))) onResolveInbox?.Invoke(current.decision_id, null, null);
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawWorldTagAutoSized(in WorldTag tag)
        {
            float w = tag.Focused ? 310f : 265f;
            float innerW = w - 22f;
            float titleH = _lblTitleWrap.CalcHeight(new GUIContent(tag.Title ?? ""), innerW);
            float subH = string.IsNullOrEmpty(tag.Subtitle) ? 0f : _lblSmallWrap.CalcHeight(new GUIContent(tag.Subtitle), innerW);
            float h = Mathf.Max(42f, titleH + subH + 18f);
            Rect r = new Rect(tag.ScreenPos.x - w * 0.5f, Screen.height - tag.ScreenPos.y - h * 0.5f, w, h);
            DrawChamferPanel(r, tag.Focused ? new Color(0.05f, 0.14f, 0.21f, 0.94f) : new Color(0.04f, 0.06f, 0.11f, 0.80f), tag.Accent);
            DrawText(new Rect(r.x + 12f, r.y + 7f, innerW, titleH + 2f), tag.Title, _lblTitleWrap, tag.Focused ? tag.Accent : Color.white);
            if (subH > 0f) DrawText(new Rect(r.x + 12f, r.y + 9f + titleH, innerW, subH + 2f), tag.Subtitle, _lblSmallWrap, SlateMuted);
        }

        private void DrawDecisionCardAutoSized(float screenW, float topY, in HudSnapshot s)
        {
            float cw = Mathf.Min(390f, screenW * 0.32f), innerW = cw - 28f;
            float hHeader = _lblTitleWrap.CalcHeight(new GUIContent(s.DecisionHeader ?? ""), innerW);
            float hPrin = string.IsNullOrEmpty(s.DecisionPrinciple) ? 0f : _lblSmallWrap.CalcHeight(new GUIContent("<b>Principle:</b> " + s.DecisionPrinciple), innerW);
            float hBrief = string.IsNullOrEmpty(s.DecisionBrief) ? 0f : _lblSmallWrap.CalcHeight(new GUIContent(s.DecisionBrief), innerW);
            float ch = hHeader + hPrin + hBrief + 28f;
            Rect r = new Rect(screenW - cw - 16f, topY, cw, ch);
            DrawChamferPanel(r, new Color(0.04f, 0.07f, 0.12f, 0.90f), s.DecisionAccent);
            float y = topY + 9f;
            DrawText(new Rect(r.x + 14f, y, innerW, hHeader + 2f), s.DecisionHeader, _lblTitleWrap, s.DecisionAccent);
            y += hHeader + 5f;
            if (hPrin > 0f) { DrawText(new Rect(r.x + 14f, y, innerW, hPrin + 2f), "<b>Principle:</b> " + s.DecisionPrinciple, _lblSmallWrap, Color.white); y += hPrin + 5f; }
            if (hBrief > 0f) DrawText(new Rect(r.x + 14f, y, innerW, hBrief + 2f), s.DecisionBrief, _lblSmallWrap, SlateMuted);
        }

        private void DrawCenterPromptAutoSized(float cx, float y, string title, string sub, Color accent)
        {
            float pw = 420f, innerW = pw - 28f;
            float hT = _lblTitleWrap.CalcHeight(new GUIContent(title ?? ""), innerW);
            float hS = string.IsNullOrEmpty(sub) ? 0f : _lblSmallWrap.CalcHeight(new GUIContent(sub), innerW);
            float ph = hT + hS + 18f;
            Rect r = new Rect(cx - pw * 0.5f, y, pw, ph);
            DrawChamferPanel(r, new Color(0.04f, 0.07f, 0.12f, 0.90f), accent);
            DrawText(new Rect(r.x + 14f, r.y + 7f, innerW, hT + 2f), title, _lblTitleWrap, accent);
            if (hS > 0f) DrawText(new Rect(r.x + 14f, r.y + 9f + hT, innerW, hS + 2f), sub, _lblSmallWrap, Color.white);
        }

        private void DrawMinimalCompassAndWave(float cx, in HudSnapshot s)
        {
            float cw = 420f, left = cx - cw * 0.5f;
            GUI.DrawTexture(new Rect(left, 10f, cw, 46f), _gradCenterFade);
            DrawSolid(new Rect(left + 26f, 33f, cw - 52f, 1f), new Color(1f, 1f, 1f, 0.16f));
            DrawSolid(new Rect(cx - 1f, 14f, 2f, 6f), Cyan);

            if (s.CompassBlips != null)
            {
                for (int i = 0; i < s.CompassBlips.Count; i++)
                {
                    var b = s.CompassBlips[i];
                    float bx = cx + Mathf.Clamp(b.NormalizedX, -1f, 1f) * (cw * 0.40f);
                    if (b.Highlight) DrawSolid(new Rect(bx - 16f, 15f, 32f, 14f), new Color(b.Color.r, b.Color.g, b.Color.b, 0.25f));
                    DrawText(new Rect(bx - 20f, 14f, 40f, 16f), "<b>" + b.Label + "</b>", _lblTiny, b.Color);
                }
            }

            if (s.InIntermission)
            {
                DrawText(new Rect(left, 35f, cw, 18f),
                    "<b>WAVE " + s.WaveNumber + " CLEAR  ·  HUB SHIELD ACTIVE  ·  NEXT IN " + Mathf.CeilToInt(s.IntermissionSecondsLeft) + "s [N]</b>",
                    _lblTiny, Emerald);
            }
            else
            {
                int totalLeft = s.EnemiesAlive + s.EnemiesPendingSpawn;
                Color col = totalLeft <= 2 ? Gold : Color.white;
                DrawIcon(new Rect(cx - 56f, 36f, 14f, 14f), _icoSkull, col);
                string txt = "W" + s.WaveNumber + "   ·   " + totalLeft + (s.QueuedRadarCount > 0 ? ("   ·  +" + s.QueuedRadarCount + " SIG") : "");
                DrawText(new Rect(cx - 38f, 35f, 150f, 18f), "<b>" + txt + "</b>", _lblLeft, col);
            }
        }

        private float DrawPerkPill(float rightX, float y, string code, Color col)
        {
            float w = code.Length > 3 ? 42f : 36f;
            Rect r = new Rect(rightX - w, y, w, 20f);
            DrawSolid(r, new Color(col.r, col.g, col.b, 0.20f));
            DrawBorder(r, col, 1f);
            DrawText(r, "<b>" + code + "</b>", _lblTiny, col);
            return rightX - w - 5f;
        }

        private void DrawSafeHouseStrip(float cx, float y, in HudSnapshot s)
        {
            bool collapsing = s.SafeHouseCountdownLeft > 0.01f;
            Color col = collapsing ? Gold : Cyan;
            float bw = 440f;
            GUI.DrawTexture(new Rect(cx - bw * 0.5f, y, bw, 26f), _gradCenterFade);
            DrawSolid(new Rect(cx - bw * 0.35f, y + 24f, bw * 0.70f, 2f), col);
            string txt = collapsing ? ("SHIELD COLLAPSING IN " + s.SafeHouseCountdownLeft.ToString("0.0") + "s") : (s.SafeHouseName + "  ·  SANCTUARY");
            DrawText(new Rect(cx - bw * 0.5f, y + 2f, bw, 20f), "<b>" + txt + "</b>", _lblCenter, col);
        }

        private void DrawBossBar(float cx, float y, in HudSnapshot s)
        {
            float bw = 460f, left = cx - bw * 0.5f;
            Color col = s.BossPhase == 3 ? Crimson : (s.BossPhase == 2 ? Gold : new Color(1f, 0.34f, 0.22f));
            GUI.DrawTexture(new Rect(left, y, bw, 34f), _gradCenterFade);
            string bossLabel = s.ActiveBossCount > 1 ? (s.BossTitle + "  [x" + s.ActiveBossCount + "]") : s.BossTitle;
            DrawText(new Rect(left + 12f, y + 2f, bw - 24f, 16f), "<b>" + bossLabel + "</b>", _lblCenter, col);
            float pct = s.BossMaxHp > 0 ? Mathf.Clamp01(s.BossHp / (float)s.BossMaxHp) : 0f;
            DrawSegmentedBar(new Rect(left + 12f, y + 20f, bw - 24f, 8f), pct, 16, col, col * 0.5f);
        }

        private void DrawDynamicCrosshair(float cx, float cy, in HudSnapshot s)
        {
            Color col = s.AimedOnDecision ? Emerald : (s.AimedOnEnemy ? Crimson : new Color(0.95f, 0.98f, 1f, 0.90f));
            float hipAlpha = 1f - s.AdsBlend * 0.92f;
            if (hipAlpha > 0.05f)
            {
                Color c = new Color(col.r, col.g, col.b, col.a * hipAlpha);
                float gap = Mathf.Lerp(7f, 2f, s.AdsBlend), len = Mathf.Lerp(9f, 4f, s.AdsBlend);
                DrawSolid(new Rect(cx - gap - len, cy - 1f, len, 2f), c);
                DrawSolid(new Rect(cx + gap, cy - 1f, len, 2f), c);
                DrawSolid(new Rect(cx - 1f, cy - gap - len, 2f, len), c);
                DrawSolid(new Rect(cx - 1f, cy + gap, 2f, len), c);
            }
            if (s.AdsBlend < 0.45f) DrawSolid(new Rect(cx - 1.5f, cy - 1.5f, 3f, 3f), col);
            if (s.HitmarkerActive)
            {
                DrawSolid(new Rect(cx - 10f, cy - 10f, 5f, 2f), Gold);
                DrawSolid(new Rect(cx + 5f, cy - 10f, 5f, 2f), Gold);
                DrawSolid(new Rect(cx - 10f, cy + 8f, 5f, 2f), Gold);
                DrawSolid(new Rect(cx + 5f, cy + 8f, 5f, 2f), Gold);
            }
        }

        private void DrawFeedToast(float cx, float y, string msg)
        {
            Rect r = new Rect(cx - 270f, y, 540f, 26f);
            GUI.DrawTexture(r, _gradCenterFade);
            DrawText(r, msg, _lblCenter, new Color(0.92f, 0.97f, 1f));
        }

        private void DrawRunOverOverlay(float cx, float cy, string summary, Action onRestartRunClicked)
        {
            DrawSolid(new Rect(0, 0, Screen.width, Screen.height), new Color(0.05f, 0.01f, 0.03f, 0.88f));
            Rect r = new Rect(cx - 270f, cy - 150f, 540f, 300f);
            DrawChamferPanel(r, new Color(0.06f, 0.05f, 0.09f, 0.97f), Crimson);

            DrawText(new Rect(r.x + 24f, r.y + 18f, r.width - 48f, 34f), "<size=24><b>RUN ENDED — OPERATOR DOWNED</b></size>", _lblLeft, Crimson);
            DrawText(new Rect(r.x + 24f, r.y + 60f, r.width - 48f, 162f), summary, _lblLeft, Color.white);

            Rect btnRect = new Rect(r.x + 95f, r.y + r.height - 56f, r.width - 190f, 38f);
            DrawChamferPanel(btnRect, new Color(0.10f, 0.30f, 0.42f, 0.96f), Cyan);
            if (GUI.Button(btnRect, "<b>START NEW RUN · WAVE 1 [R]</b>", _lblCenter))
                onRestartRunClicked?.Invoke();
        }

        private void DrawGlossBar(Rect r, float fill01, Color mainCol, Color darkCol)
        {
            DrawSolid(r, new Color(0.08f, 0.11f, 0.16f, 0.85f));
            float w = Mathf.Clamp01(fill01) * r.width;
            if (w > 0.5f)
            {
                Rect fr = new Rect(r.x, r.y, w, r.height);
                DrawSolid(fr, mainCol);
                Color p = GUI.color; GUI.color = new Color(darkCol.r, darkCol.g, darkCol.b, 0.55f);
                GUI.DrawTexture(fr, _gradBarGloss); GUI.color = p;
            }
        }

        private void DrawIcon(Rect r, Texture2D tex, Color tint) { Color p = GUI.color; GUI.color = tint; GUI.DrawTexture(r, tex); GUI.color = p; }
        private void DrawSolid(Rect r, Color c) { Color p = GUI.color; GUI.color = c; GUI.DrawTexture(r, _white); GUI.color = p; }
        private void DrawBorder(Rect r, Color c, float t)
        {
            DrawSolid(new Rect(r.x, r.y, r.width, t), c); DrawSolid(new Rect(r.x, r.y + r.height - t, r.width, t), c);
            DrawSolid(new Rect(r.x, r.y, t, r.height), c); DrawSolid(new Rect(r.x + r.width - t, r.y, t, r.height), c);
        }
        private void DrawText(Rect r, string text, GUIStyle style, Color c) { Color p = GUI.color; GUI.color = c; GUI.Label(r, text, style); GUI.color = p; }

        // ==================== PROCEDURAL CHAMFERED GLASS & CIRCLE TEXTURES ====================

        private static Texture2D BuildChamferedGlassFrame(int w, int h, int cut)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    // 45-degree chamfer cut on top-left and bottom-right corners!
                    bool cutTL = (x + (h - 1 - y)) < cut;
                    bool cutBR = ((w - 1 - x) + y) < cut;
                    if (cutTL || cutBR) { tex.SetPixel(x, y, Color.clear); continue; }
                    float vGrad = Mathf.Lerp(0.88f, 1.0f, y / (float)(h - 1));
                    bool edge = x == 0 || y == 0 || x == w - 1 || y == h - 1 || (x + (h - 1 - y)) == cut || ((w - 1 - x) + y) == cut;
                    tex.SetPixel(x, y, edge ? new Color(1f, 1f, 1f, 0.92f) : new Color(vGrad, vGrad, vGrad, 0.88f));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildSoftCircleTexture(int sz, bool ringOnly)
        {
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            float half = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
                for (int x = 0; x < sz; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half)) / half;
                    float a = ringOnly
                        ? (Mathf.Clamp01(1f - Mathf.Abs(d - 0.90f) / 0.11f))
                        : Mathf.Clamp01((0.96f - d) * 14f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildCenterFadeGradient(Color center)
        {
            var tex = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            Color clear = new Color(center.r, center.g, center.b, 0f);
            for (int x = 0; x < 64; x++)
            {
                float d = Mathf.Abs((x / 63f) * 2f - 1f);
                tex.SetPixel(x, 0, Color.Lerp(clear, center, Mathf.Clamp01(1f - d * d)));
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildVerticalGlossGradient()
        {
            var tex = new Texture2D(1, 16, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 16; y++) tex.SetPixel(0, y, new Color(0f, 0f, 0f, 1f - y / 15f));
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeIcon(Func<float, float, bool> inside)
        {
            const int s = 24;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            for (int y = 0; y < s; y++)
            {
                float ny = (y / (float)(s - 1)) * 2f - 1f;
                for (int x = 0; x < s; x++)
                {
                    float nx = (x / (float)(s - 1)) * 2f - 1f;
                    tex.SetPixel(x, y, inside(nx, ny) ? Color.white : Color.clear);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildIconShield() => MakeIcon((x, y) => y > -0.78f && y < 0.80f && Mathf.Abs(x) < (y > 0f ? 0.72f : Mathf.Lerp(0.05f, 0.72f, (y + 0.78f) / 0.78f)));
        private static Texture2D BuildIconCross() => MakeIcon((x, y) => (Mathf.Abs(x) < 0.26f && Mathf.Abs(y) < 0.76f) || (Mathf.Abs(y) < 0.26f && Mathf.Abs(x) < 0.76f));
        private static Texture2D BuildIconFlame() => MakeIcon((x, y) => y > -0.78f && y < 0.82f && Mathf.Abs(x) < (1f - (y + 0.78f) / 1.6f) * 0.72f + 0.14f * Mathf.Sin((y + 0.5f) * 3f));
        private static Texture2D BuildIconGrenade() => MakeIcon((x, y) => (x * x + (y + 0.12f) * (y + 0.12f) < 0.42f) || (Mathf.Abs(x) < 0.24f && y > 0.45f && y < 0.78f) || (x > 0.18f && x < 0.56f && y > 0.54f && y < 0.74f));
        private static Texture2D BuildIconGrapple() => MakeIcon((x, y) => (Mathf.Abs(x - y) < 0.16f && x > -0.72f && x < 0.65f) || (x > 0.15f && y > 0.15f && (Mathf.Abs(y - 0.62f) < 0.14f || Mathf.Abs(x - 0.62f) < 0.14f)));
        private static Texture2D BuildIconBolt() => MakeIcon((x, y) => (y >= 0f && Mathf.Abs(x - (0.35f - y * 0.55f)) < 0.24f) || (y < 0f && Mathf.Abs(x - (-0.35f - y * 0.55f)) < 0.24f));
        private static Texture2D BuildIconDiamond() => MakeIcon((x, y) => Mathf.Abs(x) + Mathf.Abs(y) < 0.78f);
        private static Texture2D BuildIconTurret() => MakeIcon((x, y) => (Mathf.Abs(x) < 0.62f && y > -0.78f && y < -0.25f) || (Mathf.Abs(x) < 0.36f && y >= -0.25f && y < 0.38f) || (Mathf.Abs(y - 0.28f) < 0.14f && x > 0f && x < 0.82f));
        private static Texture2D BuildIconSkull() => MakeIcon((x, y) => (x * x + (y - 0.15f) * (y - 0.15f) < 0.44f && !(Mathf.Abs(Mathf.Abs(x) - 0.24f) < 0.14f && Mathf.Abs(y - 0.16f) < 0.14f)) || (Mathf.Abs(x) < 0.36f && y > -0.68f && y < -0.22f));
    }
}

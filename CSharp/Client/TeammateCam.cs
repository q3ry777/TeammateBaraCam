using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using Barotrauma;
using Barotrauma.Lights;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

// v0.3: настройки в config.xml + панель настроек в игре (кнопка «Наст.» у окна камеры).
// Места, зависящие от версии игры, помечены // VERIFY (сверять по декомпилу Barotrauma.dll).
namespace TeammateCam
{
    internal class ModConfig
    {
        public int WidthPercent = 16;
        public bool Left = false;
        public int VerticalPercent = 50;
        public int OpacityPercent = 100;
        public int RenderEveryNFrames = 4;
        public float Zoom = 1.5f;
        public int CropPercent = 45;
        public bool ShowNameAndHp = true;
        public string ToggleKey = "F9";
        public bool RememberLastTeammate = true;

        private string path;

        public static ModConfig Load(string path)
        {
            var c = new ModConfig { path = path };
            try
            {
                if (File.Exists(path))
                {
                    XElement x = XDocument.Load(path).Root;
                    c.WidthPercent = GetInt(x, "WidthPercent", c.WidthPercent);
                    c.Left = string.Equals((string)x.Element("Side"), "Left", StringComparison.OrdinalIgnoreCase);
                    c.VerticalPercent = GetInt(x, "VerticalPercent", c.VerticalPercent);
                    c.OpacityPercent = GetInt(x, "OpacityPercent", c.OpacityPercent);
                    c.RenderEveryNFrames = GetInt(x, "RenderEveryNFrames", c.RenderEveryNFrames);
                    c.Zoom = GetFloat(x, "Zoom", c.Zoom);
                    c.CropPercent = GetInt(x, "CropPercent", c.CropPercent);
                    c.ShowNameAndHp = GetBool(x, "ShowNameAndHp", c.ShowNameAndHp);
                    c.ToggleKey = (string)x.Element("ToggleKey") ?? c.ToggleKey;
                    c.RememberLastTeammate = GetBool(x, "RememberLastTeammate", c.RememberLastTeammate);
                }
            }
            catch (Exception e)
            {
                DebugConsole.ThrowError("TeammateCam: не удалось прочитать config.xml, беру значения по умолчанию. " + e.Message);
            }
            c.Clamp();
            c.Save();
            return c;
        }

        public void ResetToDefaults()
        {
            var d = new ModConfig();
            WidthPercent = d.WidthPercent; Left = d.Left; VerticalPercent = d.VerticalPercent;
            OpacityPercent = d.OpacityPercent; RenderEveryNFrames = d.RenderEveryNFrames; Zoom = d.Zoom;
            CropPercent = d.CropPercent; ShowNameAndHp = d.ShowNameAndHp; ToggleKey = d.ToggleKey;
            RememberLastTeammate = d.RememberLastTeammate;
        }

        public void Clamp()
        {
            WidthPercent = Math.Max(10, Math.Min(30, WidthPercent));
            VerticalPercent = Math.Max(0, Math.Min(100, VerticalPercent));
            OpacityPercent = Math.Max(20, Math.Min(100, OpacityPercent));
            RenderEveryNFrames = Math.Max(1, Math.Min(10, RenderEveryNFrames));
            Zoom = MathHelper.Clamp(Zoom, 0.5f, 2.0f);
            CropPercent = Math.Max(25, Math.Min(100, CropPercent));
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                new XDocument(new XElement("TeammateCam",
                    new XComment(" Диапазоны: WidthPercent 10-30, VerticalPercent 0-100, OpacityPercent 20-100, RenderEveryNFrames 1-10, Zoom 0.5-2.0, CropPercent 25-100. Side: Right/Left. ToggleKey: имя из Microsoft.Xna.Framework.Input.Keys. "),
                    new XElement("WidthPercent", WidthPercent),
                    new XElement("Side", Left ? "Left" : "Right"),
                    new XElement("VerticalPercent", VerticalPercent),
                    new XElement("OpacityPercent", OpacityPercent),
                    new XElement("RenderEveryNFrames", RenderEveryNFrames),
                    new XElement("Zoom", Zoom.ToString("0.##", CultureInfo.InvariantCulture)),
                    new XElement("CropPercent", CropPercent),
                    new XElement("ShowNameAndHp", ShowNameAndHp),
                    new XElement("ToggleKey", ToggleKey),
                    new XElement("RememberLastTeammate", RememberLastTeammate))).Save(path);
            }
            catch (Exception e)
            {
                DebugConsole.ThrowError("TeammateCam: не удалось сохранить config.xml. " + e.Message);
            }
        }

        private static int GetInt(XElement x, string name, int def) =>
            int.TryParse((string)x.Element(name), NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) ? v : def;

        private static float GetFloat(XElement x, string name, float def) =>
            float.TryParse((string)x.Element(name), NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : def;

        private static bool GetBool(XElement x, string name, bool def) =>
            bool.TryParse((string)x.Element(name), out bool v) ? v : def;
    }

    public class TeammateCamMod : ACsMod // VERIFY: в новых LuaCs вместо ACsMod/Stop() может быть IAssemblyPlugin/Dispose()
    {
        private static TeammateCamMod instance;
        private static readonly MethodInfo drawMapMethod = AccessTools.Method(typeof(GameScreen), "DrawMap");
        private static readonly FieldInfo camField = AccessTools.Field(typeof(GameScreen), "cam"); // VERIFY: имя приватного поля камеры
        private Camera teammateCam;
        private readonly Harmony harmony = new Harmony("teammatecam.client");

        private ModConfig cfg;
        private Keys toggleKey = Keys.F9;

        private RenderTarget2D rt;
        private bool capturing;
        private bool hasFrame;
        private GUIFrame frame;
        private GUIDropDown dropdown;
        private GUIFrame settingsFrame;
        private bool settingsOpen;
        private bool uiDirty;
        private Character target;
        private string lastTargetName;
        private bool visible = true;
        private bool rebuildingList;
        private int renderTick, uiTick, lastScreenW, lastScreenH;
        private List<Character> lastCrew = new List<Character>();

        public TeammateCamMod()
        {
            instance = this;
            DebugConsole.NewMessage("TeammateCam: мод загружен", Color.Lime);
            cfg = ModConfig.Load(FindConfigPath());
            ApplyConfig();

            harmony.Patch(
                drawMapMethod,
                prefix: new HarmonyMethod(AccessTools.Method(typeof(TeammateCamMod), nameof(DrawMapPrefix))));

            harmony.Patch(
                AccessTools.Method(typeof(GraphicsDevice), "SetRenderTarget", new[] { typeof(RenderTarget2D) }),
                prefix: new HarmonyMethod(AccessTools.Method(typeof(TeammateCamMod), nameof(SetRenderTargetPrefix))));

            harmony.Patch(
                AccessTools.Method(typeof(GameScreen), "AddToGUIUpdateList"),
                postfix: new HarmonyMethod(AccessTools.Method(typeof(TeammateCamMod), nameof(AddToGuiPostfix))));
        }

        public override void Stop()
        {
            cfg?.Save();
            harmony.UnpatchSelf();
            if (frame != null) frame.RectTransform.Parent = null;               // VERIFY
            if (settingsFrame != null) settingsFrame.RectTransform.Parent = null; // VERIFY
            rt?.Dispose();
            instance = null;
        }

        private static string FindConfigPath()
        {
            string dir = null;
            try { dir = ContentPackageManager.AllPackages.FirstOrDefault(p => p.Name == "TeammateCam")?.Dir; } // VERIFY
            catch { }
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine("LocalMods", "TeammateCam");
            return Path.Combine(dir, "config.xml");
        }

        private void ApplyConfig()
        {
            cfg.Clamp();
            toggleKey = Enum.TryParse(cfg.ToggleKey, true, out Keys k) ? k : Keys.F9;
            uiDirty = true;
        }

        // ---------------- рендер ----------------

        private static void SetRenderTargetPrefix(ref RenderTarget2D __0)
        {
            var i = instance;
            if (i != null && i.capturing && __0 == null && i.rt != null) __0 = i.rt;
        }

        private static void DrawMapPrefix(GameScreen __instance, object[] __args)
        {
            instance?.TryRenderTeammate(__instance, __args);
        }

        private void EnsureRenderTarget(GraphicsDevice graphics)
        {
            var pp = graphics.PresentationParameters;
            int w = pp.BackBufferWidth, h = pp.BackBufferHeight;
            if (rt != null && rt.Width == w && rt.Height == h) return;
            rt?.Dispose();
            teammateCam = null;
            rt = new RenderTarget2D(graphics, w, h, false, SurfaceFormat.Color,
                DepthFormat.Depth24Stencil8, 0, RenderTargetUsage.PreserveContents);
            hasFrame = false;
        }

        private void TryRenderTeammate(GameScreen screen, object[] args)
        {
            if (capturing) return;
            if (!visible || frame == null || target == null || target.Removed || !IsRoundActive()) return;
            if (++renderTick % cfg.RenderEveryNFrames != 0) return;

            var graphics = args.OfType<GraphicsDevice>().FirstOrDefault();
            if (graphics == null) return;
            EnsureRenderTarget(graphics);

            // Второй проход идёт со СВОЕЙ камерой: основную камеру игрока (и её интерполяцию) не трогаем.
            object originalCam = camField?.GetValue(screen);
            bool ownCam = camField != null && originalCam != null;
            if (ownCam && teammateCam == null) teammateCam = new Camera();
            Camera cam = ownCam ? teammateCam : screen.Cam; // запасной вариант без подмены (будет дёргать основной вид)

            Vector2 savedPos = cam.Position;               // VERIFY: Position get/set
            float savedZoom = cam.Zoom;
            Entity savedViewTarget = LightManager.ViewTarget;

            capturing = true;
            try
            {
                if (ownCam) camField.SetValue(screen, cam);
                cam.Position = target.DrawPosition;
                cam.Zoom = cfg.Zoom;
                cam.UpdateTransform(false, false);         // VERIFY: (interpolate, updateListener)
                LightManager.ViewTarget = target;

                drawMapMethod.Invoke(screen, args);
                hasFrame = true;
            }
            catch (Exception e)
            {
                DebugConsole.ThrowError("TeammateCam: " + (e.InnerException ?? e));
                visible = false; // F9 включит снова
            }
            finally
            {
                capturing = false;
                LightManager.ViewTarget = savedViewTarget;
                if (ownCam)
                {
                    camField.SetValue(screen, originalCam);
                }
                else
                {
                    cam.Position = savedPos;
                    cam.Zoom = savedZoom;
                    cam.UpdateTransform(true, false);
                }
                graphics.SetRenderTarget(null);
            }
        }

        // ---------------- главное окно ----------------

        private void BuildUi()
        {
            if (frame != null) frame.RectTransform.Parent = null; // VERIFY

            uiDirty = false;
            lastScreenW = GameMain.GraphicsWidth;
            lastScreenH = GameMain.GraphicsHeight;

            int w = (int)(lastScreenW * cfg.WidthPercent / 100f);
            int viewH = w * 9 / 16;
            int dropH = Math.Max(28, (int)(32 * GUI.Scale));
            int gearW = Math.Max(48, (int)(56 * GUI.Scale));
            int pad = 6;
            int frameW = w + pad * 2;
            int frameH = viewH + dropH + pad * 3;
            int y = (int)((lastScreenH - frameH) * cfg.VerticalPercent / 100f);

            frame = new GUIFrame(new RectTransform(
                new Point(frameW, frameH), GUI.Canvas, cfg.Left ? Anchor.TopLeft : Anchor.TopRight)
            { AbsoluteOffset = new Point(cfg.Left ? 8 : -8, y) });

            new GUICustomComponent(
                new RectTransform(new Point(w, viewH), frame.RectTransform, Anchor.TopCenter)
                { AbsoluteOffset = new Point(0, pad) },
                onDraw: DrawView);

            // Селектор тиммейта под окном камеры.
            dropdown = new GUIDropDown(
                new RectTransform(new Point(w - gearW - 4, dropH), frame.RectTransform, Anchor.BottomLeft)
                { AbsoluteOffset = new Point(pad, -pad) },
                text: "Камера тиммейта", elementCount: 8);

            dropdown.OnSelected = (comp, userData) =>
            {
                if (rebuildingList) return true;
                target = userData as Character; // "off" -> null
                lastTargetName = target?.DisplayName;
                hasFrame = false;
                return true;
            };

            // Кнопка настроек.
            new GUIButton(
                new RectTransform(new Point(gearW, dropH), frame.RectTransform, Anchor.BottomRight)
                { AbsoluteOffset = new Point(-pad, -pad) },
                "Наст.")
            {
                OnClicked = (b, o) => { settingsOpen = !settingsOpen; return true; }
            };

            lastCrew = new List<Character>();
            RefreshCrewList(force: true);
        }

        private List<Character> GetTeammates()
        {
            var me = Character.Controlled;
            if (me == null) return new List<Character>();
            return Character.CharacterList
                .Where(c => c != me && !c.IsDead && !c.Removed && c.IsHuman && c.TeamID == me.TeamID)
                .OrderBy(c => c.DisplayName)
                .ToList();
        }

        private void RefreshCrewList(bool force)
        {
            var crew = GetTeammates();
            if (!force && crew.SequenceEqual(lastCrew)) return;
            lastCrew = crew;

            rebuildingList = true;
            dropdown.ListBox.Content.ClearChildren(); // VERIFY
            dropdown.AddItem("— выкл —", "off");
            foreach (var c in crew) dropdown.AddItem(c.DisplayName, c);

            if (target != null && !crew.Contains(target)) { target = null; hasFrame = false; }

            // Вернуть последнего выбранного тиммейта (например, после нового раунда).
            if (target == null && cfg.RememberLastTeammate && lastTargetName != null)
            {
                target = crew.FirstOrDefault(c => c.DisplayName == lastTargetName);
                if (target != null) hasFrame = false;
            }

            dropdown.SelectItem(target != null ? (object)target : "off");
            rebuildingList = false;
        }

        private static bool IsRoundActive() =>
            Screen.Selected == GameMain.GameScreen && Character.Controlled != null;

        private static void AddToGuiPostfix() => instance?.AddToGuiUpdateList();

        private void AddToGuiUpdateList()
        {
            if (!IsRoundActive()) return;

            if (GUI.KeyboardDispatcher.Subscriber == null && PlayerInput.KeyHit(toggleKey))
                visible = !visible;
            if (!visible) return;

            if (frame == null || uiDirty || lastScreenW != GameMain.GraphicsWidth || lastScreenH != GameMain.GraphicsHeight)
                BuildUi();

            if (++uiTick % 60 == 0) RefreshCrewList(force: false);

            frame.AddToGUIUpdateList();

            if (settingsOpen)
            {
                if (settingsFrame == null) BuildSettings();
                settingsFrame.AddToGUIUpdateList();
            }
        }

        private void DrawView(SpriteBatch sb, GUICustomComponent comp)
        {
            Rectangle r = comp.Rect;
            float alpha = cfg.OpacityPercent / 100f;
            GUI.DrawRectangle(sb, r, Color.Black * (0.85f * alpha), isFilled: true);

            if (target != null && !target.Removed && hasFrame && rt != null)
            {
                int cw = (int)(rt.Width * cfg.CropPercent / 100f);
                int ch = cw * 9 / 16;
                var src = new Rectangle((rt.Width - cw) / 2, (rt.Height - ch) / 2, cw, ch);
                sb.Draw(rt, r, src, Color.White * alpha);

                if (cfg.ShowNameAndHp)
                {
                    GUI.DrawString(sb, new Vector2(r.X + 6, r.Y + 4), target.DisplayName,
                        Color.White, Color.Black * 0.6f, 2, GUIStyle.SmallFont); // VERIFY: в старых версиях GUI.SmallFont

                    float hp = MathHelper.Clamp(target.HealthPercentage / 100f, 0f, 1f); // VERIFY
                    var bar = new Rectangle(r.X + 4, r.Bottom - 8, (int)((r.Width - 8) * hp), 4);
                    GUI.DrawRectangle(sb, bar, Color.Lerp(Color.Red, Color.LimeGreen, hp), isFilled: true);
                }
            }
            else
            {
                string msg = target == null ? "камера выключена" : "загрузка…";
                GUI.DrawString(sb, new Vector2(r.X + 8, r.Center.Y - 8), msg,
                    Color.Gray, null, 0, GUIStyle.SmallFont); // VERIFY
            }

            GUI.DrawRectangle(sb, r, Color.White * 0.5f, isFilled: false);
        }

        // ---------------- панель настроек ----------------

        private void BuildSettings()
        {
            if (settingsFrame != null) settingsFrame.RectTransform.Parent = null; // VERIFY

            settingsFrame = new GUIFrame(new RectTransform(new Vector2(0.26f, 0.64f), GUI.Canvas, Anchor.Center));
            var list = new GUILayoutGroup(
                new RectTransform(new Vector2(0.92f, 0.94f), settingsFrame.RectTransform, Anchor.Center),
                isHorizontal: false)
            { RelativeSpacing = 0.012f, Stretch = true };

            new GUITextBlock(new RectTransform(new Vector2(1f, 0.07f), list.RectTransform),
                "Камера тиммейта: настройки", textAlignment: Alignment.Center);

            AddSlider(list, "Ширина окна, %", 10, 30, 1, "0",
                () => cfg.WidthPercent, v => { cfg.WidthPercent = (int)Math.Round(v); uiDirty = true; });
            AddSlider(list, "Положение по вертикали, %", 0, 100, 1, "0",
                () => cfg.VerticalPercent, v => { cfg.VerticalPercent = (int)Math.Round(v); uiDirty = true; });
            AddSlider(list, "Непрозрачность, %", 20, 100, 5, "0",
                () => cfg.OpacityPercent, v => cfg.OpacityPercent = (int)Math.Round(v));
            AddSlider(list, "Обновление: раз в N кадров", 1, 10, 1, "0",
                () => cfg.RenderEveryNFrames, v => cfg.RenderEveryNFrames = (int)Math.Round(v));
            AddSlider(list, "Зум", 0.5f, 2.0f, 0.1f, "0.0",
                () => cfg.Zoom, v => cfg.Zoom = (float)Math.Round(v, 1));
            AddSlider(list, "Видимая часть экрана, %", 25, 100, 5, "0",
                () => cfg.CropPercent, v => cfg.CropPercent = (int)Math.Round(v));

            AddTick(list, "Окно слева (иначе справа)", () => cfg.Left, v => { cfg.Left = v; uiDirty = true; });
            AddTick(list, "Показывать имя и HP", () => cfg.ShowNameAndHp, v => cfg.ShowNameAndHp = v);
            AddTick(list, "Помнить тиммейта между раундами", () => cfg.RememberLastTeammate, v => cfg.RememberLastTeammate = v);

            var buttons = new GUILayoutGroup(new RectTransform(new Vector2(1f, 0.09f), list.RectTransform), isHorizontal: true)
            { RelativeSpacing = 0.04f, Stretch = true };

            new GUIButton(new RectTransform(new Vector2(0.5f, 1f), buttons.RectTransform), "Сбросить")
            {
                OnClicked = (b, o) =>
                {
                    cfg.ResetToDefaults();
                    ApplyConfig();
                    cfg.Save();
                    BuildSettings(); // пересоздать ползунки с новыми значениями
                    return true;
                }
            };
            new GUIButton(new RectTransform(new Vector2(0.5f, 1f), buttons.RectTransform), "Закрыть")
            {
                OnClicked = (b, o) =>
                {
                    cfg.Clamp();
                    cfg.Save();
                    settingsOpen = false;
                    return true;
                }
            };
        }

        private static void AddSlider(GUILayoutGroup parent, string label, float min, float max, float step,
            string fmt, Func<float> get, Action<float> set)
        {
            var row = new GUILayoutGroup(new RectTransform(new Vector2(1f, 0.075f), parent.RectTransform), isHorizontal: true)
            { Stretch = true };

            new GUITextBlock(new RectTransform(new Vector2(0.46f, 1f), row.RectTransform), label);

            var bar = new GUIScrollBar(new RectTransform(new Vector2(0.38f, 1f), row.RectTransform),
                barSize: 0.15f, style: "GUISlider")      // VERIFY: стиль ползунка
            {
                Range = new Vector2(min, max),
                Step = step / (max - min)                 // VERIFY: Step задаётся долей диапазона
            };
            bar.BarScrollValue = get();

            var value = new GUITextBlock(new RectTransform(new Vector2(0.16f, 1f), row.RectTransform),
                get().ToString(fmt, CultureInfo.InvariantCulture), textAlignment: Alignment.Right);

            bar.OnMoved = (sb, scroll) =>
            {
                float v = sb.BarScrollValue;
                set(v);
                value.Text = get().ToString(fmt, CultureInfo.InvariantCulture);
                return true;
            };
        }

        private static void AddTick(GUILayoutGroup parent, string label, Func<bool> get, Action<bool> set)
        {
            new GUITickBox(new RectTransform(new Vector2(1f, 0.075f), parent.RectTransform), label)
            {
                Selected = get(),
                OnSelected = tb => { set(tb.Selected); return true; }
            };
        }
    }
}

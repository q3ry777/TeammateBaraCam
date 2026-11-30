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
        public bool ViewAsTeammate = true;
        public bool RecheckVisibility = true;
        public bool ForceTargetVisible = true;
        public bool LightWarmup = false;
        public bool DebugTarget = true;
        public bool SnapLimbs = false;
        public bool SimulateNearby = true;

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
                    c.ViewAsTeammate = GetBool(x, "ViewAsTeammate", c.ViewAsTeammate);
                    c.RecheckVisibility = GetBool(x, "RecheckVisibility", c.RecheckVisibility);
                    c.ForceTargetVisible = GetBool(x, "ForceTargetVisible", c.ForceTargetVisible);
                    c.LightWarmup = GetBool(x, "LightWarmup", c.LightWarmup);
                    c.DebugTarget = GetBool(x, "DebugTarget", c.DebugTarget);
                    c.SnapLimbs = GetBool(x, "SnapLimbs", c.SnapLimbs);
                    c.SimulateNearby = GetBool(x, "SimulateNearby", c.SimulateNearby);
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
            RememberLastTeammate = d.RememberLastTeammate; ViewAsTeammate = d.ViewAsTeammate;
            RecheckVisibility = d.RecheckVisibility; ForceTargetVisible = d.ForceTargetVisible;
            LightWarmup = d.LightWarmup; DebugTarget = d.DebugTarget; SnapLimbs = d.SnapLimbs; SimulateNearby = d.SimulateNearby;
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
                    new XElement("RememberLastTeammate", RememberLastTeammate),
                    new XElement("ViewAsTeammate", ViewAsTeammate),
                    new XElement("RecheckVisibility", RecheckVisibility),
                    new XElement("ForceTargetVisible", ForceTargetVisible),
                    new XElement("LightWarmup", LightWarmup),
                    new XElement("DebugTarget", DebugTarget),
                    new XElement("SnapLimbs", SnapLimbs),
                    new XElement("SimulateNearby", SimulateNearby))).Save(path);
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
        private static readonly FieldInfo controlledField = AccessTools.Field(typeof(Character), "controlled"); // VERIFY: приватное статическое поле
        private static readonly PropertyInfo isVisibleProp = AccessTools.Property(typeof(Character), "IsVisible");             // VERIFY
        private static readonly PropertyInfo invisibleTimerProp = AccessTools.Property(typeof(Character), "InvisibleTimer");   // VERIFY
        private static readonly FieldInfo enabledField = AccessTools.Field(typeof(Character), "enabled"); // VERIFY: приватное поле Enabled
        private int lastDebugTick;
        private static readonly MemberInfo limbCharMember =
            (MemberInfo)AccessTools.Field(typeof(Limb), "character") ?? AccessTools.Property(typeof(Limb), "character") ?? AccessTools.Property(typeof(Limb), "Character");   // VERIFY
        private static readonly MemberInfo limbTypeMember =
            (MemberInfo)AccessTools.Field(typeof(Limb), "type") ?? AccessTools.Property(typeof(Limb), "type") ?? AccessTools.Property(typeof(Limb), "Type");   // VERIFY
        private readonly HashSet<string> drawnLimbs = new HashSet<string>();
        private int lastLimbLog;
        private const float NearbyRadius = 3000f; // радиус вокруг тиммейта (пиксели мира), где персонажи полностью симулируются
        private static readonly MemberInfo ragdollCharMember =
            (MemberInfo)AccessTools.Field(typeof(Ragdoll), "character") ?? AccessTools.Property(typeof(Ragdoll), "character") ?? AccessTools.Property(typeof(Ragdoll), "Character");   // VERIFY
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
            InitVisibilityHooks();

            harmony.Patch(
                drawMapMethod,
                prefix: new HarmonyMethod(AccessTools.Method(typeof(TeammateCamMod), nameof(DrawMapPrefix))));

            harmony.Patch(
                AccessTools.Method(typeof(GraphicsDevice), "SetRenderTarget", new[] { typeof(RenderTarget2D) }),
                prefix: new HarmonyMethod(AccessTools.Method(typeof(TeammateCamMod), nameof(SetRenderTargetPrefix))));

            TryPatch("Character.IsVisible (get)", () =>
            {
                var getter = AccessTools.PropertyGetter(typeof(Character), "IsVisible");
                if (getter == null) throw new Exception("не найден");
                harmony.Patch(getter, postfix: new HarmonyMethod(AccessTools.Method(typeof(TeammateCamMod), nameof(IsVisiblePostfix))));
            });
            TryPatch("Character.DoVisibilityCheck", () =>
            {
                var m = AccessTools.Method(typeof(Character), "DoVisibilityCheck");
                if (m == null) throw new Exception("не найден");
                harmony.Patch(m, postfix: new HarmonyMethod(AccessTools.Method(typeof(TeammateCamMod), nameof(DoVisibilityCheckPostfix))));
            });

            TryPatch("Limb.Draw (диагностика)", () =>
            {
                var ms = typeof(Limb).GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                    .Where(m => m.Name == "Draw").ToList();
                if (ms.Count == 0) throw new Exception("не найден");
                foreach (var m in ms)
                    harmony.Patch(m, prefix: new HarmonyMethod(AccessTools.Method(typeof(TeammateCamMod), nameof(LimbDrawPrefix))));
            });

            TryPatch("Ragdoll.SimplePhysicsEnabled (set)", () =>
            {
                var setter = AccessTools.PropertySetter(typeof(Ragdoll), "SimplePhysicsEnabled");
                if (setter == null) throw new Exception("не найден");
                harmony.Patch(setter, prefix: new HarmonyMethod(AccessTools.Method(typeof(TeammateCamMod), nameof(SimplePhysicsSetterPrefix))));
            });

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

        // Игра вдали от твоей камеры переводит персонажей на «упрощённую физику»: только тело, конечности не анимируются
        // (в окне это броня «кучей» и пустые капсулы). Не даём включать её для выбранного тиммейта и тех, кто рядом с ним.
        private static void SimplePhysicsSetterPrefix(Ragdoll __instance, ref bool value)
        {
            var i = instance;
            if (!value || i == null || !i.visible || !i.cfg.ForceTargetVisible) return;
            var t = i.target;
            if (t == null || t.Removed) return;

            if (ReferenceEquals(__instance, t.AnimController)) { value = false; return; }
            if (!i.cfg.SimulateNearby) return;

            var ch = ReadMember(ragdollCharMember, __instance) as Character;
            if (ch != null && !ch.Removed && Vector2.Distance(ch.WorldPosition, t.WorldPosition) < NearbyRadius)
                value = false;
        }

        // Пока идёт наш проход, тиммейт всегда «видим», кто бы ни пересчитывал видимость внутри DrawMap.
        private static void IsVisiblePostfix(Character __instance, ref bool __result)
        {
            var i = instance;
            if (i != null && i.capturing && i.cfg.ForceTargetVisible && __instance == i.target) __result = true;
        }

        private static void DoVisibilityCheckPostfix()
        {
            var i = instance;
            if (i == null || !i.capturing || !i.cfg.ForceTargetVisible || i.target == null) return;
            SetTargetVisibility(i.target, true, null);
        }

        private void TryPatch(string label, Action patch)
        {
            try
            {
                patch();
                DebugConsole.NewMessage("TeammateCam: патч " + label + " установлен", Color.Lime);
            }
            catch (Exception e)
            {
                DebugConsole.NewMessage("TeammateCam: патч " + label + " не установлен: " + (e.InnerException ?? e).Message, Color.Orange);
            }
        }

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
            Character savedControlled = Character.Controlled;
            bool swapControlled = cfg.ViewAsTeammate && controlledField != null;
            bool forceVis = cfg.ForceTargetVisible && (isVisibleProp != null || invisibleTimerProp != null);
            object savedVisible = forceVis ? isVisibleProp?.GetValue(target) : null;
            object savedTimer = forceVis ? invisibleTimerProp?.GetValue(target) : null;
            object savedEnabled = (forceVis && enabledField != null) ? enabledField.GetValue(target) : null;
            object anim = target.AnimController;
            PropertyInfo simpleProp = (forceVis && anim != null) ? AccessTools.Property(anim.GetType(), "SimplePhysicsEnabled") : null; // VERIFY
            object savedSimple = simpleProp?.GetValue(anim);
            LogTargetState(ownCam ? (Camera)originalCam : screen.Cam);

            drawnLimbs.Clear();
            capturing = true;
            try
            {
                if (ownCam) camField.SetValue(screen, cam);
                cam.Position = target.DrawPosition;
                cam.Zoom = cfg.Zoom;
                cam.UpdateTransform(false, false);         // VERIFY: (interpolate, updateListener)
                LightManager.ViewTarget = target;
                // Движок на время прохода считает управляемым персонажем тиммейта: видимость, свет, отсечение — как у него.
                if (swapControlled) controlledField.SetValue(null, target);
                if (cfg.RecheckVisibility) RunVisibilityChecks(cam); // пересчитать видимость под камеру тиммейта
                if (forceVis) SetTargetVisibility(target, true, ZeroTimer()); // тиммейт не должен быть скрыт игрой
                // Вне твоего экрана игра может «выключать» персонажа (Enabled=false) и не рисовать его.
                // Пишем в приватное поле напрямую, без побочных эффектов сеттера.
                if (forceVis && enabledField != null) enabledField.SetValue(target, true);
                // Вдали от твоей камеры игра переводит персонажа на «упрощённую физику» и не рисует его конечности.
                // Через сеттер: он заодно возвращает конечности на позицию тела.
                if (simpleProp != null) simpleProp.SetValue(anim, false);
                // Вдали от тебя конечности могут оставаться на старом месте, пока тело (коллайдер) уже в другом.
                if (forceVis && cfg.SnapLimbs && anim != null) SnapLimbsToCollider(anim);

                drawMapMethod.Invoke(screen, args);
                hasFrame = true;

                // Свет и тени считаются только для источников в зоне основной камеры. Первый проход пометил
                // источники в зоне камеры тиммейта активными: пересчитываем их и рисуем кадр ещё раз.
                if (cfg.LightWarmup && !lightWarmFailed && lightUpdateMethod != null)
                {
                    RunLightUpdate();
                    drawMapMethod.Invoke(screen, args);
                }
            }
            catch (Exception e)
            {
                DebugConsole.ThrowError("TeammateCam: " + (e.InnerException ?? e));
                visible = false; // F9 включит снова
            }
            finally
            {
                capturing = false;
                LogLimbReport();
                if (swapControlled) controlledField.SetValue(null, savedControlled);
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
                if (forceVis) SetTargetVisibility(target, savedVisible, savedTimer);
                if (savedEnabled != null) { try { enabledField.SetValue(target, savedEnabled); } catch { } }
                if (simpleProp != null && savedSimple != null) { try { simpleProp.SetValue(anim, savedSimple); } catch { } }
                if (cfg.RecheckVisibility) RunVisibilityChecks(ownCam ? (Camera)originalCam : cam); // вернуть видимость для основной камеры
                graphics.SetRenderTarget(null);
            }
        }


        // ---------------- пересчёт видимости ----------------
        // Игра заранее отбирает видимые объекты под основную камеру. Пробуем вызвать известные методы пересчёта
        // через рефлексию: если метода нет в этой версии игры, он просто пропускается (без ошибок компиляции).

        private sealed class VisibilityHook
        {
            public Type Owner;
            public MethodInfo Method;
            public bool TakesCamera;
            public bool Failed;
        }

        private List<VisibilityHook> visHooks = new List<VisibilityHook>();

        private void InitVisibilityHooks()
        {
            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
            var wanted = new[]
            {
                new KeyValuePair<Type, string>(typeof(Submarine), "ForceVisibilityRecheck"),
                new KeyValuePair<Type, string>(typeof(Submarine), "CullEntities"),
                new KeyValuePair<Type, string>(typeof(Character), "DoVisibilityCheck"),
            };

            foreach (var w in wanted)
            {
                MethodInfo found = null;
                bool takesCam = false;
                foreach (var m in w.Key.GetMethods(flags))
                {
                    if (m.Name != w.Value) continue;
                    var ps = m.GetParameters();
                    if (ps.Length == 0) { found = m; takesCam = false; break; }
                    if (ps.Length == 1 && ps[0].ParameterType == typeof(Camera)) { found = m; takesCam = true; break; }
                }
                DebugConsole.NewMessage("TeammateCam: " + w.Key.Name + "." + w.Value + (found != null ? " найден" : " не найден"),
                    found != null ? Color.Lime : Color.Orange);
                if (found != null)
                    visHooks.Add(new VisibilityHook { Owner = w.Key, Method = found, TakesCamera = takesCam });
            }

            LogLightDiagnostics(flags);
            InitLightHooks(flags);

            // Диагностика: какие методы про видимость/отсечение вообще есть в этой версии игры.
            foreach (var t in new[] { typeof(Submarine), typeof(Character), typeof(MapEntity), typeof(Hull), typeof(GameScreen) })
            {
                var names = t.GetMethods(flags).Select(m => m.Name)
                    .Where(n => n.IndexOf("Cull", StringComparison.OrdinalIgnoreCase) >= 0
                             || n.IndexOf("Visib", StringComparison.OrdinalIgnoreCase) >= 0)
                    .Distinct().ToList();
                if (names.Count > 0)
                    DebugConsole.NewMessage("TeammateCam: " + t.Name + ": " + string.Join(", ", names), Color.Cyan);
            }
        }



        // ---------------- прогрев света ----------------

        private static MethodInfo lightUpdateMethod;
        private static MethodInfo lightRayCastsMethod;
        private static FieldInfo maxRecalcField;
        private static bool lightWarmFailed;

        private static void InitLightHooks(BindingFlags flags)
        {
            lightUpdateMethod = typeof(LightManager).GetMethod("Update", flags, null, new[] { typeof(float) }, null);
            lightRayCastsMethod = typeof(LightManager).GetMethod("UpdateRayCasts", flags, null, Type.EmptyTypes, null);
            var f = typeof(LightManager).GetField("MaxLightVolumeRecalculationsPerFrame", flags);
            maxRecalcField = (f != null && !f.IsLiteral && !f.IsInitOnly) ? f : null;

            DebugConsole.NewMessage("TeammateCam: LightManager.Update(float) " + (lightUpdateMethod != null ? "найден" : "не найден"),
                lightUpdateMethod != null ? Color.Lime : Color.Orange);
            DebugConsole.NewMessage("TeammateCam: LightManager.UpdateRayCasts() " + (lightRayCastsMethod != null ? "найден" : "не найден"),
                lightRayCastsMethod != null ? Color.Lime : Color.Orange);
            DebugConsole.NewMessage("TeammateCam: MaxLightVolumeRecalculationsPerFrame " + (maxRecalcField != null ? "можно менять" : "нельзя менять (константа)"),
                maxRecalcField != null ? Color.Lime : Color.Orange);
        }

        private static void RunLightUpdate()
        {
            var lm = GameMain.LightManager;
            if (lm == null) return;
            object savedMax = null;
            object owner = (maxRecalcField != null && !maxRecalcField.IsStatic) ? lm : null;
            try
            {
                if (maxRecalcField != null)
                {
                    savedMax = maxRecalcField.GetValue(owner);
                    maxRecalcField.SetValue(owner, Convert.ChangeType(100000, maxRecalcField.FieldType, CultureInfo.InvariantCulture));
                }
                lightUpdateMethod.Invoke(lm, new object[] { 1f / 60f });
                // UpdateRayCasts() намеренно не вызываем: подозрение на зависание (поток расчёта лучей).
            }
            catch (Exception e)
            {
                lightWarmFailed = true;
                DebugConsole.ThrowError("TeammateCam: прогрев света выдал ошибку, отключён: " + (e.InnerException ?? e).Message);
            }
            finally
            {
                if (maxRecalcField != null && savedMax != null)
                {
                    try { maxRecalcField.SetValue(owner, savedMax); } catch { }
                }
            }
        }


        // Раз в 2 секунды пишет в консоль состояние тиммейта (до принудительных правок) и расстояние до твоей камеры.
        private void LogTargetState(Camera mainCam)
        {
            if (!cfg.DebugTarget || target == null) return;
            int now = Environment.TickCount;
            if (now - lastDebugTick < 2000) return;
            lastDebugTick = now;
            try
            {
                string P(object o, string name)
                {
                    if (o == null) return "?";
                    var t = o.GetType();
                    var pi = AccessTools.Property(t, name);
                    if (pi != null) return Convert.ToString(pi.GetValue(o), CultureInfo.InvariantCulture);
                    var fi = AccessTools.Field(t, name);
                    return fi != null ? Convert.ToString(fi.GetValue(o), CultureInfo.InvariantCulture) : "?";
                }
                float dist = mainCam != null ? Vector2.Distance(mainCam.Position, target.WorldPosition) : -1f;
                DebugConsole.NewMessage(
                    "TeammateCam: " + target.DisplayName +
                    " Enabled=" + P(target, "Enabled") +
                    " IsVisible=" + P(target, "IsVisible") +
                    " Visibility=" + P(target, "Visibility") +
                    " InvisibleTimer=" + P(target, "InvisibleTimer") +
                    " Frozen=" + P(target.AnimController, "Frozen") +
                    " SimplePhysics=" + P(target.AnimController, "SimplePhysicsEnabled") +
                    " разрыв конечности-тело=" + (int)LimbColliderGapPx(target.AnimController) + "px" +
                    " расстояние до твоей камеры=" + (int)dist, Color.Yellow);
            }
            catch { }
        }


        private static object GetMember(object o, string name)
        {
            if (o == null) return null;
            var t = o.GetType();
            var pi = AccessTools.Property(t, name);
            if (pi != null) return pi.GetValue(o);
            var fi = AccessTools.Field(t, name);
            return fi?.GetValue(o);
        }

        // Расстояние между телом (Collider) и главной конечностью в пикселях (sim-единицы * 100).
        private static float LimbColliderGapPx(object anim)
        {
            try
            {
                var colSim = GetMember(GetMember(anim, "Collider"), "SimPosition");
                var limbSim = GetMember(GetMember(anim, "MainLimb"), "SimPosition");
                if (colSim is Vector2 a && limbSim is Vector2 b) return Vector2.Distance(a, b) * 100f;
            }
            catch { }
            return -1f;
        }

        private static void SnapLimbsToCollider(object anim)
        {
            try
            {
                float gap = LimbColliderGapPx(anim);
                if (gap >= 0f && gap < 40f) return; // и так рядом

                var colSim = GetMember(GetMember(anim, "Collider"), "SimPosition");
                if (!(colSim is Vector2 pos)) return;

                MethodInfo m = anim.GetType()
                    .GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                    .Where(x => x.Name == "SetPosition" && x.GetParameters().Length > 0 && x.GetParameters()[0].ParameterType == typeof(Vector2))
                    .OrderByDescending(x => x.GetParameters().Length)
                    .FirstOrDefault(); // VERIFY: Ragdoll.SetPosition(Vector2, ...)
                if (m == null) return;

                var ps = m.GetParameters();
                if (ps.Skip(1).Any(p => !p.IsOptional)) return; // не знаем, что подставить
                var args = new object[ps.Length];
                args[0] = pos;
                for (int i = 1; i < args.Length; i++) args[i] = Type.Missing;
                m.Invoke(anim, BindingFlags.OptionalParamBinding, null, args, CultureInfo.InvariantCulture);
            }
            catch { }
        }


        // ---------- диагностика отрисовки конечностей ----------

        private static object ReadMember(MemberInfo mi, object o)
        {
            if (mi == null || o == null) return null;
            if (mi is FieldInfo fi) return fi.GetValue(o);
            if (mi is PropertyInfo pi) return pi.GetValue(o);
            return null;
        }

        private static void LimbDrawPrefix(Limb __instance)
        {
            var i = instance;
            if (i == null || !i.capturing || !i.cfg.DebugTarget || i.target == null) return;
            try
            {
                if (!ReferenceEquals(ReadMember(limbCharMember, __instance), i.target)) return;
                i.drawnLimbs.Add(Convert.ToString(ReadMember(limbTypeMember, __instance), CultureInfo.InvariantCulture));
            }
            catch { }
        }

        private static bool NameMatches(string name)
        {
            if (name.StartsWith("<")) return false;
            string[] keys = { "hid", "alpha", "visib", "color", "opacity", "deform", "disable", "enable", "sever" };
            return keys.Any(k => name.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static string FormatValue(object v)
        {
            string x = v == null ? "null" : Convert.ToString(v, CultureInfo.InvariantCulture);
            return x.Length > 28 ? x.Substring(0, 28) : x;
        }

        private static string DumpLimb(object limb)
        {
            const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            var t = limb.GetType();
            var parts = new List<string>();
            foreach (var f in t.GetFields(all))
                if (NameMatches(f.Name)) { try { parts.Add(f.Name + "=" + FormatValue(f.GetValue(limb))); } catch { } }
            foreach (var p in t.GetProperties(all))
                if (p.CanRead && p.GetIndexParameters().Length == 0 && NameMatches(p.Name)) { try { parts.Add(p.Name + "=" + FormatValue(p.GetValue(limb))); } catch { } }
            return string.Join(" ", parts.Take(30));
        }

        private void LogLimbReport()
        {
            if (!cfg.DebugTarget || target == null) { drawnLimbs.Clear(); return; }
            int now = Environment.TickCount;
            if (now - lastLimbLog < 2000) { drawnLimbs.Clear(); return; }
            lastLimbLog = now;
            try
            {
                var all = new List<string>();
                object head = null;
                if (GetMember(target.AnimController, "Limbs") is System.Collections.IEnumerable limbs)
                {
                    foreach (var l in limbs)
                    {
                        string t = Convert.ToString(ReadMember(limbTypeMember, l), CultureInfo.InvariantCulture);
                        all.Add(t);
                        if (t == "Head") head = l;
                    }
                }
                var missing = all.Where(x => !drawnLimbs.Contains(x)).ToList();
                DebugConsole.NewMessage("TeammateCam: Limb.Draw вызван для: " + string.Join(",", drawnLimbs) +
                    " | НЕ вызван для: " + string.Join(",", missing), Color.Orange);
                if (head != null)
                    DebugConsole.NewMessage("TeammateCam: Head: " + DumpLimb(head), Color.Orange);
            }
            catch { }
            drawnLimbs.Clear();
        }

        private object ZeroTimer() =>
            invisibleTimerProp == null ? null : Convert.ChangeType(0, invisibleTimerProp.PropertyType, CultureInfo.InvariantCulture);

        private static void SetTargetVisibility(Character c, object visible, object timer)
        {
            try
            {
                if (visible != null) isVisibleProp?.SetValue(c, visible);
                if (timer != null) invisibleTimerProp?.SetValue(c, timer);
            }
            catch { }
        }

        // Диагностика света: выводим в консоль члены LightManager и LightSource про отсечение, видимость, обновление.
        private static void LogLightDiagnostics(BindingFlags flags)
        {
            string[] keys = { "Cull", "Visib", "Recalc", "Range", "Dirty", "Los", "Update", "Hull", "Render", "Enabled", "Active", "Draw" };
            var types = new List<Type> { typeof(LightManager) };
            Type lightSource = typeof(LightManager).Assembly.GetType("Barotrauma.Lights.LightSource");
            if (lightSource != null) types.Add(lightSource);

            foreach (var t in types)
            {
                var names = t.GetMembers(flags | BindingFlags.DeclaredOnly)
                    .Where(m => m.MemberType == MemberTypes.Method || m.MemberType == MemberTypes.Field || m.MemberType == MemberTypes.Property)
                    .Select(m => m.Name)
                    .Where(n => !n.StartsWith("get_") && !n.StartsWith("set_") && !n.Contains("<"))
                    .Where(n => keys.Any(k => n.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0))
                    .Distinct().Take(48).ToList();

                for (int i = 0; i < names.Count; i += 8)
                    DebugConsole.NewMessage("TeammateCam: " + t.Name + " [" + (i / 8 + 1) + "]: " + string.Join(", ", names.Skip(i).Take(8)), Color.Cyan);
            }
        }

        private void RunVisibilityChecks(Camera forCam)
        {
            foreach (var h in visHooks)
            {
                if (h.Failed) continue;
                try
                {
                    object[] a = h.TakesCamera ? new object[] { forCam } : new object[0];
                    if (h.Method.IsStatic) h.Method.Invoke(null, a);
                    else if (h.Owner == typeof(Submarine)) { foreach (var sub in Submarine.Loaded.ToList()) h.Method.Invoke(sub, a); }
                    else if (h.Owner == typeof(Character)) { foreach (var ch in Character.CharacterList.ToList()) h.Method.Invoke(ch, a); }
                }
                catch (Exception e)
                {
                    h.Failed = true; // отключаем сломавшийся хук, чтобы не спамить
                    DebugConsole.ThrowError("TeammateCam: " + h.Owner.Name + "." + h.Method.Name + " выдал ошибку, отключён: " + (e.InnerException ?? e).Message);
                }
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

            settingsFrame = new GUIFrame(new RectTransform(new Vector2(0.26f, 0.80f), GUI.Canvas, Anchor.Center));
            var list = new GUILayoutGroup(
                new RectTransform(new Vector2(0.92f, 0.94f), settingsFrame.RectTransform, Anchor.Center),
                isHorizontal: false)
            { RelativeSpacing = 0.01f, Stretch = true };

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
            AddTick(list, "Вид глазами тиммейта (экспериментально)", () => cfg.ViewAsTeammate, v => cfg.ViewAsTeammate = v);
            AddTick(list, "Пересчитывать видимость (экспериментально)", () => cfg.RecheckVisibility, v => cfg.RecheckVisibility = v);
            AddTick(list, "Не скрывать тиммейта (экспериментально)", () => cfg.ForceTargetVisible, v => cfg.ForceTargetVisible = v);
            AddTick(list, "Прогрев света (ОПАСНО: может зависнуть)", () => cfg.LightWarmup, v => cfg.LightWarmup = v);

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
            var row = new GUILayoutGroup(new RectTransform(new Vector2(1f, 0.047f), parent.RectTransform), isHorizontal: true)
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
            new GUITickBox(new RectTransform(new Vector2(1f, 0.047f), parent.RectTransform), label)
            {
                Selected = get(),
                OnSelected = tb => { set(tb.Selected); return true; }
            };
        }
    }
}

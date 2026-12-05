using System;
using System.Collections.Generic;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Draws the visible territories on the in-game radar and on the front-end map.
    ///
    /// <para>
    /// This is the rendering half that the old <c>VCTerritory</c> example had: a translucent
    /// area with an optional border, clipped to the radar circle and projected onto the pause
    /// map. The logic stays in <see cref="Territory"/>; this class only subscribes to
    /// <see cref="GameEvents.DrawHud"/> / <see cref="GameEvents.DrawMenuMap"/> when the first
    /// overlay is shown and reads the rectangles every frame.
    /// </para>
    ///
    /// <para>
    /// No render hook, no <c>DrawYouAreHereSprite</c> anchor and no D3D8 fallback: the
    /// transforms use the same values the game uses (<see cref="CRadar"/> and the radar layout
    /// constants), so the overlay follows the radar rotation and the map zoom. If a future
    /// calibration needs the game's exact player marker, add the anchor as an opt-in, not as a
    /// requirement of the logic class.
    /// </para>
    /// </summary>
    internal static class TerritoryVisual
    {
        internal static readonly CRGBA EnemyFill = new CRGBA(150, 30, 200, 120);
        internal static readonly CRGBA EnemyEdge = new CRGBA(210, 120, 255, 235);
        internal static readonly CRGBA PlayerFill = new CRGBA(20, 190, 210, 110);
        internal static readonly CRGBA PlayerEdge = new CRGBA(120, 245, 255, 235);

        private static readonly List<Territory> Visible = new List<Territory>();
        private static readonly float[] K = new float[11];
        private static bool _subscribed;
        private static bool _kReady;

        // CRadar::InitFrontEndMap leaves this radar space for the pause map: origin (0,0),
        // range 1190, sin 0, cos 1 (north-up). Captured again in OnDrawMenuMap.
        private static float _mapRange = 1190f;
        private static CVector2D _mapOrigin;
        private static float _mapSin;
        private static float _mapCos = 1f;

        internal static void Show(Territory territory)
        {
            if (territory == null)
                return;

            if (!Visible.Contains(territory))
                Visible.Add(territory);
            Subscribe();
        }

        internal static void Hide(Territory territory)
        {
            if (territory != null)
                Visible.Remove(territory);
        }

        private static void Subscribe()
        {
            if (_subscribed)
                return;

            _subscribed = true;
            GameEvents.DrawHud += OnDrawHud;
            GameEvents.DrawMenuMap += OnDrawMenuMap;
            GameEvents.RestartGame += OnRestartGame;
            GameEvents.ExitGame += OnExitGame;
        }

        private static void OnRestartGame()
        {
            // The pools and the script state were rebuilt: the old rectangles are gone.
            Visible.Clear();
        }

        private static void OnExitGame()
        {
            Visible.Clear();
        }

        private static void OnDrawHud()
        {
            if (Visible.Count == 0)
                return;

            try
            {
                if (CScreen.Width < 64 || CScreen.Height < 64)
                    return;

                EnsureK();
                for (int i = 0; i < Visible.Count; i++)
                    DrawRadar(Visible[i]);
            }
            catch (Exception ex)
            {
                Diagnostics.Once("TerritoryVisual.Hud", LogLevel.Warn,
                    "Territory overlay (radar): " + ex.Message);
            }
        }

        private static void OnDrawMenuMap()
        {
            if (Visible.Count == 0)
                return;

            try
            {
                if (CScreen.Width < 64 || CScreen.Height < 64)
                    return;

                CaptureMapTransform();
                EnsureK();
                for (int i = 0; i < Visible.Count; i++)
                    DrawMap(Visible[i]);
            }
            catch (Exception ex)
            {
                Diagnostics.Once("TerritoryVisual.Map", LogLevel.Warn,
                    "Territory overlay (map): " + ex.Message);
            }
        }

        private static void DrawRadar(Territory territory)
        {
            float cx, cy, rx, ry;
            RadarCircle(out cx, out cy, out rx, out ry);
            if (rx < 4f || ry < 4f)
                return;

            float[] wx = { territory.MinX, territory.MaxX, territory.MaxX, territory.MinX };
            float[] wy = { territory.MinY, territory.MinY, territory.MaxY, territory.MaxY };

            List<CVector2D> screen = new List<CVector2D>(4);
            for (int i = 0; i < 4; i++)
            {
                float sx, sy;
                WorldToScreen(wx[i], wy[i], out sx, out sy);
                screen.Add(new CVector2D(sx, sy));
            }

            // The radar is a circle: clip the rotated rectangle against a 32-gon.
            float radius = (rx + ry) * 0.5f;
            List<CVector2D> clip = new List<CVector2D>(32);
            for (int i = 0; i < 32; i++)
            {
                double angle = 2.0 * Math.PI * i / 32.0;
                clip.Add(new CVector2D(cx + (float)Math.Cos(angle) * radius,
                    cy + (float)Math.Sin(angle) * radius));
            }

            screen = ClipConvex(screen, clip, new CVector2D(cx, cy));
            if (screen.Count < 3)
                return;

            CRGBA fill = territory.FillColor;
            CRGBA edge = territory.EdgeColor;
            CSprite2d.DrawConvexPolygon(screen.ToArray(), ref fill);

            if (territory.DrawBorder)
                DrawPolyBorder(screen, ref edge, territory.BorderThickness);
        }

        private static void DrawMap(Territory territory)
        {
            float w = CScreen.Width;
            float h = CScreen.Height;

            float rx1, ry1, rx2, ry2;
            MapScreenRect(territory, out rx1, out ry1, out rx2, out ry2);

            if (rx2 < 0f || ry2 < 0f || rx1 > w || ry1 > h)
                return;

            rx1 = Math.Max(rx1, 0f);
            ry1 = Math.Max(ry1, 0f);
            rx2 = Math.Min(rx2, w);
            ry2 = Math.Min(ry2, h);
            if (rx2 - rx1 < 1f || ry2 - ry1 < 1f)
                return;

            CRGBA fill = territory.FillColor;
            CRGBA edge = territory.EdgeColor;
            float thick = territory.DrawBorder ? territory.BorderThickness : 0f;

            if (territory.DrawBorder)
            {
                CRect border = new CRect(rx1, ry1, rx2, ry2);
                CSprite2d.DrawRect(ref border, ref edge);
            }

            CRect inner = new CRect(rx1 + thick, ry1 + thick, rx2 - thick, ry2 - thick);
            if (inner.Right > inner.Left && inner.Bottom > inner.Top)
                CSprite2d.DrawRect(ref inner, ref fill);
        }

        private static void CaptureMapTransform()
        {
            try
            {
                float range = CRadar.RadarRange;
                if (range > 1f)
                {
                    _mapRange = range;
                    _mapOrigin = CRadar.RadarOrigin;
                    _mapSin = CRadar.CachedSin;
                    _mapCos = CRadar.CachedCos;
                }
            }
            catch
            {
                // Keep the InitFrontEndMap defaults.
            }
        }

        /// <summary>World -> screen for the pause map, using the map's own radar space.</summary>
        private static void WorldToScreenMap(float wx, float wy, out float sx, out float sy)
        {
            float x = (wx - _mapOrigin.X) / _mapRange;
            float y = (wy - _mapOrigin.Y) / _mapRange;
            float ix = _mapSin * y + _mapCos * x;
            float iy = _mapCos * y - _mapSin * x;
            RadarToScreenMap(ix, iy, out sx, out sy);
        }

        /// <summary>The "map" branch of <c>CRadar::TransformRadarPointToScreenSpace</c>.</summary>
        private static void RadarToScreenMap(float inX, float inY, out float outX, out float outY)
        {
            CMenuManager menu = CMenuManager.FrontEndMenuManager;
            float scale = CScreen.Height * K[5];
            float zoom = menu.MapZoom;
            outX = (K[0] * zoom * inX + K[1] * zoom + menu.MapBaseX) * scale;
            outY = (menu.MapBaseY - K[4] * zoom - K[3] * zoom * inY) * scale;
        }

        /// <summary>Radar-space point -> screen point (radar or pause map).</summary>
        private static void RadarToScreen(float inX, float inY, out float outX, out float outY)
        {
            float sw = CScreen.Width;
            float sh = CScreen.Height;
            CMenuManager menu = CMenuManager.FrontEndMenuManager;

            if (menu.DrawRadarOrMap)
            {
                float zoom = menu.MapZoom;
                outX = (K[0] * zoom * inX + K[1] * zoom + menu.MapBaseX) * (sw * K[2]);
                outY = (menu.MapBaseY - K[4] * zoom - K[3] * zoom * inY) * (sh * K[5]);
            }
            else
            {
                // The in-game radar disc is a circle: use the vertical radius for both axes.
                float r = K[9] * (sh * K[5]) * K[7];
                outX = inX * r + r + K[8];
                outY = r + sh - K[10] * (sh * K[5]) - inY * r;
            }
        }

        /// <summary>Centre and radius of the in-game radar disc, from the game's transform.</summary>
        private static void RadarCircle(out float cx, out float cy, out float rx, out float ry)
        {
            float x1, y1, x2, y2;
            RadarToScreen(0f, 0f, out cx, out cy);
            RadarToScreen(1f, 0f, out x1, out y1);
            RadarToScreen(0f, 1f, out x2, out y2);
            rx = Math.Abs(x1 - cx);
            ry = Math.Abs(y2 - cy);
        }

        private static void WorldToScreen(float wx, float wy, out float sx, out float sy)
        {
            CVector2D radar;
            CRadar.TransformRealWorldPointToRadarSpace(out radar, new CVector2D(wx, wy));
            RadarToScreen(radar.X, radar.Y, out sx, out sy);
        }

        private static void MapScreenRect(Territory territory, out float rx1, out float ry1,
            out float rx2, out float ry2)
        {
            float[] wx = { territory.MinX, territory.MaxX, territory.MaxX, territory.MinX };
            float[] wy = { territory.MinY, territory.MinY, territory.MaxY, territory.MaxY };

            rx1 = float.MaxValue;
            ry1 = float.MaxValue;
            rx2 = float.MinValue;
            ry2 = float.MinValue;

            for (int i = 0; i < 4; i++)
            {
                float sx, sy;
                WorldToScreenMap(wx[i], wy[i], out sx, out sy);
                rx1 = Math.Min(rx1, sx);
                ry1 = Math.Min(ry1, sy);
                rx2 = Math.Max(rx2, sx);
                ry2 = Math.Max(ry2, sy);
            }
        }

        private static void DrawPolyBorder(List<CVector2D> poly, ref CRGBA color, float thickness)
        {
            float half = thickness * 0.5f;
            int n = poly.Count;
            for (int i = 0; i < n; i++)
            {
                CVector2D a = poly[i];
                CVector2D b = poly[(i + 1) % n];
                float dx = b.X - a.X;
                float dy = b.Y - a.Y;
                float length = (float)Math.Sqrt(dx * dx + dy * dy);
                if (length < 0.5f)
                    continue;

                float nx = -dy / length * half;
                float ny = dx / length * half;
                CSprite2d.DrawQuad(a.X - nx, a.Y - ny, a.X + nx, a.Y + ny,
                    b.X + nx, b.Y + ny, b.X - nx, b.Y - ny, ref color);
            }
        }

        private static void EnsureK()
        {
            if (_kReady)
                return;

            for (int i = 0; i < K.Length; i++)
                K[i] = CRadar.LayoutConstant(i);
            _kReady = true;
        }

        // ---- Sutherland-Hodgman clipping against a convex polygon (the radar circle) ----

        private static List<CVector2D> ClipConvex(List<CVector2D> poly, List<CVector2D> clip,
            CVector2D insideRef)
        {
            List<CVector2D> output = poly;
            int n = clip.Count;
            for (int i = 0; i < n && output.Count > 0; i++)
            {
                CVector2D a = clip[i];
                CVector2D b = clip[(i + 1) % n];
                float refSide = Cross(a, b, insideRef);
                output = ClipHalfPlane(output, a, b, refSide >= 0f);
            }
            return output;
        }

        private static List<CVector2D> ClipHalfPlane(List<CVector2D> poly, CVector2D a,
            CVector2D b, bool keepPositive)
        {
            List<CVector2D> result = new List<CVector2D>();
            int n = poly.Count;
            if (n == 0)
                return result;

            for (int i = 0; i < n; i++)
            {
                CVector2D current = poly[i];
                CVector2D previous = poly[(i + n - 1) % n];
                float currentSide = Cross(a, b, current);
                float previousSide = Cross(a, b, previous);
                bool currentInside = keepPositive ? currentSide >= 0f : currentSide <= 0f;
                bool previousInside = keepPositive ? previousSide >= 0f : previousSide <= 0f;

                if (currentInside)
                {
                    if (!previousInside)
                        result.Add(LineIntersect(previous, current, a, b));
                    result.Add(current);
                }
                else if (previousInside)
                {
                    result.Add(LineIntersect(previous, current, a, b));
                }
            }

            return result;
        }

        private static float Cross(CVector2D a, CVector2D b, CVector2D p)
        {
            return (b.X - a.X) * (p.Y - a.Y) - (b.Y - a.Y) * (p.X - a.X);
        }

        private static CVector2D LineIntersect(CVector2D p1, CVector2D p2, CVector2D a, CVector2D b)
        {
            float d1 = Cross(a, b, p1);
            float d2 = Cross(a, b, p2);
            float denominator = d1 - d2;
            float t = Math.Abs(denominator) < 1e-6f ? 0f : d1 / denominator;
            return new CVector2D(p1.X + (p2.X - p1.X) * t, p1.Y + (p2.Y - p1.Y) * t);
        }
    }
}

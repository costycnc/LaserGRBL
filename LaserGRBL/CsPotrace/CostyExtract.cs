using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace CsPotrace
{
    public partial class Potrace
    {
        // =====================================================================
        // 1. LOGICA DI UNIONE PERCORSI (extract.js)
        // =====================================================================
        static List<List<Curve>> CostyMergeCurves(List<List<Curve>> curvesList)
        {
            if (curvesList == null || curvesList.Count <= 1)
                return curvesList;

            List<List<Curve>> costyx = new List<List<Curve>>();
            for (int i = 0; i < curvesList.Count; i++)
            {
                if (curvesList[i] != null && curvesList[i].Count > 0)
                    costyx.Add(new List<Curve>(curvesList[i]));
            }

            if (costyx.Count <= 1)
                return curvesList;

            // Trova il contorno e il punto piu' vicino a (0,0) per partire
            double minStartDist = double.MaxValue;
            int firstPat = 0, firstPos = 0;

            for (int m = 0; m < costyx.Count; m++)
            {
                for (int n = 0; n < costyx[m].Count; n++)
                {
                    dPoint p = costyx[m][n].A;
                    double d = p.X * p.X + p.Y * p.Y;
                    if (d < minStartDist)
                    {
                        minStartDist = d;
                        firstPat = m;
                        firstPos = n;
                    }
                }
            }

            List<Curve> firstContour = costyx[firstPat];
            costyx.RemoveAt(firstPat);

            List<Curve> pathx = new List<Curve>();
            pathx.AddRange(firstContour.GetRange(firstPos, firstContour.Count - firstPos));
            pathx.AddRange(firstContour.GetRange(0, firstPos));

            // Unisce tutti i contorni rimanenti collegando i punti piu' vicini
            while (costyx.Count > 0)
            {
                double minDiff = double.MaxValue;
                int pos0 = 0, pat1 = 0, pos1 = 0;
                int pstep = Math.Max(1, pathx.Count / 100);

                for (int i = 0; i < pathx.Count; i += pstep)
                {
                    dPoint p0 = pathx[i].A;
                    for (int m = 0; m < costyx.Count; m++)
                    {
                        List<Curve> path = costyx[m];
                        for (int n = 0; n < path.Count; n++)
                        {
                            dPoint p1 = path[n].A;
                            double dx = p0.X - p1.X;
                            double dy = p0.Y - p1.Y;
                            double currDiff = dx * dx + dy * dy;
                            if (currDiff < minDiff)
                            {
                                minDiff = currDiff;
                                pos0 = i;
                                pat1 = m;
                                pos1 = n;
                            }
                        }
                        if (minDiff == 0) break;
                    }
                    if (minDiff == 0) break;
                }

                List<Curve> selected = costyx[pat1];
                costyx.RemoveAt(pat1);

                List<Curve> rotated = new List<Curve>();
                rotated.AddRange(selected.GetRange(pos1, selected.Count - pos1));
                rotated.AddRange(selected.GetRange(0, pos1));

                dPoint joinStart = pathx[pos0].A.copy();
                dPoint joinEnd = rotated[0].A.copy();

                Curve bridgeGo = new Curve(CurveKind.Line, joinStart, joinStart, joinEnd, joinEnd);
                Curve bridgeBack = new Curve(CurveKind.Line, joinEnd.copy(), joinEnd.copy(), joinStart.copy(), joinStart.copy());

                List<Curve> newPathx = new List<Curve>();
                newPathx.AddRange(pathx.GetRange(0, pos0));
                newPathx.Add(bridgeGo);
                newPathx.AddRange(rotated);
                newPathx.Add(bridgeBack);
                newPathx.AddRange(pathx.GetRange(pos0, pathx.Count - pos0));

                pathx = newPathx;
            }

            return new List<List<Curve>> { pathx };
        }

        // =====================================================================
        // 2. FUNZIONI DI DEBUG HTML (Richiamabili ovunque con DebugHTML(...))
        // =====================================================================
        static void DebugHTML(List<Path> paths)
        {
            if (paths == null || paths.Count == 0) return;

            StringBuilder sb = new StringBuilder();
            sb.Append("[");
            foreach (Path p in paths)
            {
                if (p.pt != null && p.pt.Count > 0)
                {
                    sb.Append("[");
                    foreach (Point pt in p.pt)
                        sb.Append($"{{x:{pt.x},y:{pt.y}}},");
                    sb.Append("],");
                }
            }
            sb.Append("]");
            ApriCanvasHTML(sb.ToString(), "Debug Pixel (pathlist)");
        }

        static void DebugHTML(List<List<Curve>> curvesList)
        {
            if (curvesList == null || curvesList.Count == 0) return;

            StringBuilder sb = new StringBuilder();
            sb.Append("[");
            foreach (List<Curve> list in curvesList)
            {
                if (list != null && list.Count > 0)
                {
                    sb.Append("[");
                    foreach (Curve c in list)
                    {
                        string x = c.A.X.ToString(CultureInfo.InvariantCulture);
                        string y = c.A.Y.ToString(CultureInfo.InvariantCulture);
                        sb.Append($"{{x:{x},y:{y}}},");
                    }
                    sb.Append("],");
                }
            }
            sb.Append("]");
            ApriCanvasHTML(sb.ToString(), "Debug Curve Finali (rv)");
        }

        static void ApriCanvasHTML(string contoursJson, string titolo)
        {
            StringBuilder html = new StringBuilder();
            html.AppendLine($"<!DOCTYPE html><html><head><meta charset='UTF-8'><title>{titolo}</title></head>");
            html.AppendLine("<body style='margin:0; background:#111; color:#fff; font-family:sans-serif; overflow:hidden;'>");
            html.AppendLine($"<div style='position:fixed;top:10px;left:10px;background:rgba(0,0,0,0.7);padding:6px 12px;border-radius:4px;'>{titolo}</div>");
            html.AppendLine("<canvas id='c' style='width:100vw; height:100vh; display:block;'></canvas>");
            html.AppendLine($"<script>const originalContours = {contoursJson};");
            html.AppendLine(@"
            const canvas = document.getElementById('c'); const ctx = canvas.getContext('2d');
            canvas.width = window.innerWidth; canvas.height = window.innerHeight;
            let minX = Infinity, maxX = -Infinity, minY = Infinity, maxY = -Infinity;
            originalContours.forEach(c => c.forEach(pt => {
                if(pt.x<minX)minX=pt.x; if(pt.x>maxX)maxX=pt.x;
                if(pt.y<minY)minY=pt.y; if(pt.y>maxY)maxY=pt.y;
            }));
            const gw = maxX - minX, gh = maxY - minY;
            const scale = Math.min((canvas.width - 100) / (gw || 1), (canvas.height - 100) / (gh || 1));
            const ox = (canvas.width / 2) - ((minX + gw / 2) * scale); const oy = (canvas.height / 2) - ((minY + gh / 2) * scale);
            originalContours.forEach((contour, idx) => {
                if(contour.length > 0) {
                    ctx.lineWidth = 2.0; ctx.strokeStyle = '#33ff33'; ctx.beginPath();
                    ctx.moveTo(contour[0].x * scale + ox, contour[0].y * scale + oy);
                    for(let j=1; j<contour.length; j++) ctx.lineTo(contour[j].x * scale + ox, contour[j].y * scale + oy);
                    ctx.stroke();
                    ctx.beginPath(); ctx.arc(contour[0].x * scale + ox, contour[0].y * scale + oy, 5, 0, 2 * Math.PI);
                    ctx.fillStyle = (idx === 0) ? '#00ffff' : '#ff3333';
                    ctx.fill(); ctx.strokeStyle = '#ffffff'; ctx.lineWidth = 1; ctx.stroke();
                }
            });
            </script></body></html>");

            try
            {
                string tempPath = Path.Combine(Path.GetTempPath(), "costycnc_debug.html");
                File.WriteAllText(tempPath, html.ToString());
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = tempPath, UseShellExecute = true });
            }
            catch { }
        }
    }
}

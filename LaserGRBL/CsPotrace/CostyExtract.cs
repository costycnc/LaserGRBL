using System;
using System.Collections.Generic;

namespace CsPotrace
{
    public partial class Potrace
    {
        static void CostyMergePaths()
        {
            // Se c'e' 0 o 1 contorno, non serve unire nulla
            if (pathlist == null || pathlist.Count <= 1)
                return;

            // 1. Copia tutti i contorni grezzi in pixel (pathlist[i].pt) in costyx
            List<List<Point>> costyx = new List<List<Point>>();
            for (int i = 0; i < pathlist.Count; i++)
            {
                if (pathlist[i].pt != null && pathlist[i].pt.Count > 0)
                {
                    costyx.Add(new List<Point>(pathlist[i].pt));
                }
            }

            if (costyx.Count <= 1)
                return;

            // 2. Algoritmo extract.js: parte da (0, 0) e collega tutti i contorni in pathx
            List<Point> pathx = new List<Point> { new Point(0, 0) };

            while (costyx.Count > 0)
            {
                double minDiff = double.MaxValue;
                int pos0 = 0;
                int pat1 = 0;
                int pos1 = 0;

                for (int i = 0; i < pathx.Count; i += 10)
                {
                    int x = pathx[i].x;
                    int y = pathx[i].y;

                    for (int m = 0; m < costyx.Count; m++)
                    {
                        for (int n = 0; n < costyx[m].Count; n++)
                        {
                            int x1 = costyx[m][n].x;
                            int y1 = costyx[m][n].y;

                            double dx = x - x1;
                            double dy = y - y1;
                            double currDiff = dx * dx + dy * dy;

                            if (currDiff < minDiff)
                            {
                                minDiff = currDiff;
                                pos0 = i;
                                pat1 = m;
                                pos1 = n;
                            }
                        }
                    }
                }

                // Estrae il contorno trovato (splice)
                List<Point> p = costyx[pat1];
                costyx.RemoveAt(pat1);

                // Ruota i punti partendo da pos1
                List<Point> rotated = new List<Point>();
                rotated.AddRange(p.GetRange(pos1, p.Count - pos1));
                rotated.AddRange(p.GetRange(0, pos1));

                // Chiude il contorno su se stesso
                if (rotated.Count > 0)
                {
                    rotated.Add(rotated[0]);
                }

                // Inserisce il contorno ruotato dentro pathx nel punto pos0
                List<Point> newPathx = new List<Point>();
                newPathx.AddRange(pathx.GetRange(0, pos0));
                newPathx.AddRange(rotated);

                int tailStart = Math.Max(0, pos0 - 1);
                newPathx.AddRange(pathx.GetRange(tailStart, pathx.Count - tailStart));

                pathx = newPathx;
            }

            // 3. Sostituisce tutti i contorni con UN SOLO Path continuo per Potrace
            Path unico = new Path();
            unico.pt = pathx;
            unico.len = pathx.Count;
            unico.sign = "+";

            pathlist.Clear();
            pathlist.Add(unico);
        }
    }
}


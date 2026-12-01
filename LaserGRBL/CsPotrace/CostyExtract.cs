using System;
using System.Collections.Generic;

namespace CsPotrace
{
    public partial class Potrace
    {
        static void CostyMergePaths()
        {
            if (pathlist == null || pathlist.Count <= 1)
                return;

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

            List<Point> pathx = new List<Point> { new Point(0, 0) };

            while (costyx.Count > 0)
            {
                double minDiff = double.MaxValue;
                int pos0 = 0;
                int pat1 = 0;
                int pos1 = 0;

                // Passo dinamico identico al tuo JS: max(10, pathx.Count / 100)
                int pstep = Math.Max(10, pathx.Count / 100);

                for (int i = 0; i < pathx.Count; i += pstep)
                {
                    int x = pathx[i].x;
                    int y = pathx[i].y;

                    for (int m = 0; m < costyx.Count; m++)
                    {
                        List<Point> path = costyx[m];
                        for (int n = 0; n < path.Count; n++)
                        {
                            int x2 = x - path[n].x;
                            int y2 = y - path[n].y;
                            double currDiff = (double)x2 * x2 + (double)y2 * y2;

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

                List<Point> p = costyx[pat1];
                costyx.RemoveAt(pat1);

                List<Point> rotated = new List<Point>();
                rotated.AddRange(p.GetRange(pos1, p.Count - pos1));
                rotated.AddRange(p.GetRange(0, pos1));

                if (rotated.Count > 0)
                {
                   rotated.Add(rotated[0]);

                }

                List<Point> newPathx = new List<Point>();
                newPathx.AddRange(pathx.GetRange(0, pos0));
                newPathx.AddRange(rotated);

                int tailStart = Math.Max(0, pos0 - 1);
                newPathx.AddRange(pathx.GetRange(tailStart, pathx.Count - tailStart));

                pathx = newPathx;
            }

            Path unico = new Path();
            unico.pt = pathx;
            unico.len = pathx.Count;
            unico.sign = "+";

            pathlist.Clear();
            pathlist.Add(unico);
        }
    }
}

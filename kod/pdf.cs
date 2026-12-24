using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Text;

/* Strony A4 rysowane jako obrazy (150 dpi) i składane w PDF, bez drukarki i bibliotek.
   Linie wejścia: typ (T tytuł, P tekst, H nagłówek tabeli, R wiersz), potem komórki po tabulatorze. */
public static class Pdf {
    const int W = 1240, Hh = 1754, M = 80;

    public static void Write(string path, string report) {
        List<byte[]> pages = Render(report);
        using (FileStream f = File.Create(path)) {
            List<long> off = new List<long>();
            Action<string> t = delegate(string s) { byte[] b = Encoding.ASCII.GetBytes(s); f.Write(b, 0, b.Length); };
            Action<int> obj = delegate(int n) { off.Add(f.Position); t(n + " 0 obj\n"); };
            t("%PDF-1.4\n");
            obj(1); t("<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");
            StringBuilder kids = new StringBuilder();
            for (int i = 0; i < pages.Count; i++) kids.Append((3 + i * 3) + " 0 R ");
            obj(2); t("<< /Type /Pages /Count " + pages.Count + " /Kids [" + kids + "] >>\nendobj\n");
            for (int i = 0; i < pages.Count; i++) {
                int p = 3 + i * 3;
                obj(p); t("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Contents " + (p + 1) +
                    " 0 R /Resources << /XObject << /I " + (p + 2) + " 0 R >> >> >>\nendobj\n");
                string c = "q 595 0 0 842 0 0 cm /I Do Q";
                obj(p + 1); t("<< /Length " + c.Length + " >>\nstream\n" + c + "\nendstream\nendobj\n");
                obj(p + 2); t("<< /Type /XObject /Subtype /Image /Width " + W + " /Height " + Hh +
                    " /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length " + pages[i].Length + " >>\nstream\n");
                f.Write(pages[i], 0, pages[i].Length);
                t("\nendstream\nendobj\n");
            }
            long xref = f.Position;
            t("xref\n0 " + (off.Count + 1) + "\n0000000000 65535 f \n");
            foreach (long o in off) t(o.ToString("D10", CultureInfo.InvariantCulture) + " 00000 n \n");
            t("trailer\n<< /Size " + (off.Count + 1) + " /Root 1 0 R >>\nstartxref\n" + xref + "\n%%EOF\n");
        }
    }

    static readonly Color Navy = Color.FromArgb(14, 44, 86);
    static readonly Color Dark = Color.FromArgb(8, 30, 63);
    static readonly Color Orange = Color.FromArgb(245, 128, 0);
    static readonly Color Red = Color.FromArgb(192, 12, 16);
    static readonly Color Pink = Color.FromArgb(253, 222, 224);
    static readonly Color Light = Color.FromArgb(242, 244, 249);
    static readonly Color HeadBack = Color.FromArgb(207, 216, 230);
    static readonly Color Line = Color.FromArgb(208, 215, 227);
    static readonly Color Ink = Color.FromArgb(10, 20, 40);
    /* rysunek w układzie 1055 x 1492, skalowany na stronę */
    const float PW = 1055, PH = 1492, L = 38, R = 1020, Limit = 1360;

    class Section { public string Name; public string[] Head; public List<string[]> Rows = new List<string[]>(); }

    static SolidBrush B(Color c) { return new SolidBrush(c); }

    static GraphicsPath Round(float x, float y, float w, float h, float top, float bottom) {
        GraphicsPath p = new GraphicsPath();
        float t = Math.Max(0.1f, top * 2), b = Math.Max(0.1f, bottom * 2);
        p.AddArc(x, y, t, t, 180, 90);
        p.AddArc(x + w - t, y, t, t, 270, 90);
        p.AddArc(x + w - b, y + h - b, b, b, 0, 90);
        p.AddArc(x, y + h - b, b, b, 90, 90);
        p.CloseFigure();
        return p;
    }
    static void Poly(Graphics g, Color c, params float[] v) {
        PointF[] p = new PointF[v.Length / 2];
        for (int i = 0; i < p.Length; i++) p[i] = new PointF(v[2 * i], v[2 * i + 1]);
        g.FillPolygon(B(c), p);
    }
    static void Gear(Graphics g, float cx, float cy, float r, Color c, Color hole) {
        List<PointF> p = new List<PointF>();
        for (int i = 0; i < 8; i++) {
            int[] off = { -15, -9, 9, 15 };
            float[] rad = { r * 0.78f, r, r, r * 0.78f };
            for (int k = 0; k < 4; k++) {
                double a = (i * 45 + off[k]) * Math.PI / 180;
                p.Add(new PointF(cx + rad[k] * (float)Math.Cos(a), cy + rad[k] * (float)Math.Sin(a)));
            }
        }
        g.FillPolygon(B(c), p.ToArray());
        g.FillEllipse(B(hole), cx - r * 0.6f, cy - r * 0.6f, r * 1.2f, r * 1.2f);
    }
    static void Text(Graphics g, string s, Font f, Color c, float x, float y) {
        g.DrawString(s, f, B(c), x, y, StringFormat.GenericTypographic);
    }
    static float Width(Graphics g, string s, Font f) {
        return g.MeasureString(s, f, 2000, StringFormat.GenericTypographic).Width;
    }
    static Font F(float size) { return new Font("Tahoma", size, GraphicsUnit.Pixel); }
    static Font Fb(float size) { return new Font("Tahoma", size, FontStyle.Bold, GraphicsUnit.Pixel); }

    static float[] Widths(int n) {
        float[] w = n == 2 ? new float[] { 378, 604 } : n == 3 ? new float[] { 363, 307, 312 } :
            n == 5 ? new float[] { 196, 214, 210, 136, 226 } : null;
        if (w == null) { w = new float[n]; for (int i = 0; i < n; i++) w[i] = (R - L) / n; }
        return w;
    }

    static void Icon(Graphics g, string name, float x, float y) {
        Color c = name == "Zaległe serwisy" ? Color.White : Orange;
        if (name == "Według maszyny") {
            g.FillRectangle(B(c), x, y + 17, 9, 15); g.FillRectangle(B(c), x + 13, y + 9, 9, 23); g.FillRectangle(B(c), x + 26, y, 9, 32);
        } else if (name == "Według rodzaju") {
            Gear(g, x + 18, y + 16, 19, c, Navy);
        } else if (name == "Zaległe serwisy") {
            Poly(g, c, x + 19, y - 2, x + 40, y + 34, x - 2, y + 34);
            g.FillRectangle(B(Red), x + 17, y + 10, 4, 13); g.FillRectangle(B(Red), x + 17, y + 26, 4, 4);
        } else {
            g.FillPath(B(c), Round(x + 2, y, 30, 35, 4, 4));
            g.FillRectangle(B(Navy), x + 7, y + 6, 20, 24);
            for (int i = 0; i < 3; i++) g.FillRectangle(B(c), x + 10, y + 11 + i * 7, 14, 3);
        }
    }

    static List<byte[]> Render(string report) {
        string title = "Raport", total = "0", company = "Serwis CNC";
        List<Section> sections = new List<Section>();
        Section cur = null;
        int machines = 0, late = 0;
        foreach (string line in report.Split(new char[] { '\n' })) {
            if (line.Length == 0) continue;
            string[] part = line.Split(new char[] { '\t' });
            string[] cells = new string[part.Length - 1];
            Array.Copy(part, 1, cells, 0, cells.Length);
            if (part[0] == "T") title = string.Join(" ", cells);
            else if (part[0] == "F") company = cells[0].Length > 40 ? cells[0].Substring(0, 40) : cells[0];
            else if (part[0] == "P") { if (cells[0].StartsWith("Razem serwisów:")) total = cells[0].Substring(16).Trim(); }
            else if (part[0] == "H") {
                cur = new Section();
                cur.Head = cells;
                cur.Name = cells[0] == "Termin" ? "Zaległe serwisy" : cells[0] == "Data" ? "Lista serwisów" :
                    cells[0] == "Maszyna" ? "Według maszyny" : "Według rodzaju";
                sections.Add(cur);
            } else if (cur != null) cur.Rows.Add(cells);
        }
        foreach (Section s in sections) {
            if (s.Name == "Według maszyny") machines = s.Rows.Count;
            if (s.Name == "Zaległe serwisy") late = s.Rows.Count;
        }
        bool isReport = title.StartsWith("Raport");

        List<byte[]> pages = new List<byte[]>();
        Bitmap bmp = null; Graphics g = null; float y = 0;

        Action finish = delegate {
            /* stopka */
            Poly(g, Dark, 0, 1380, PW, 1376, PW, PH, 0, PH);
            Poly(g, Orange, 48, 1380, 92, 1380, 0, 1482, 0, 1434);
            Gear(g, 940, 1482, 82, Color.FromArgb(45, 70, 110), Dark);
            g.FillRectangle(B(Dark), 0, PH, PW, 80);
            g.DrawLine(new Pen(Color.FromArgb(120, 145, 180), 2), 90, 1412, 790, 1412);
            Text(g, company + " • utworzono " + DateTime.Now.ToString("dd.MM.yyyy"), F(22), Color.White, 86, 1430);
            Text(g, "Strona " + (pages.Count + 1), F(18), Color.White, 700, 1433);
            g.Dispose();
            ImageCodecInfo jpeg = null;
            foreach (ImageCodecInfo c in ImageCodecInfo.GetImageEncoders()) if (c.MimeType == "image/jpeg") jpeg = c;
            EncoderParameters q = new EncoderParameters(1);
            q.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 92L);
            using (MemoryStream ms = new MemoryStream()) { bmp.Save(ms, jpeg, q); pages.Add(ms.ToArray()); }
            bmp.Dispose();
        };
        Action start = delegate {
            bmp = new Bitmap(W, Hh, PixelFormat.Format24bppRgb);
            g = Graphics.FromImage(bmp);
            g.Clear(Color.White);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            g.ScaleTransform(W / PW, Hh / PH);
            float h = pages.Count == 0 ? 192 : 70;
            Poly(g, Dark, 0, 0, PW, 0, PW, h, 0, h);
            Poly(g, Orange, 0, h - 6, 885, h - 14, 872, h, 0, h + 4);
            Poly(g, Orange, 1003, 0, PW, 0, PW, h == 70 ? 0 : 35, 925, h, 870, h);
            if (pages.Count == 0) {
                Gear(g, 110, 99, 65, Color.White, Dark);
                /* wrzeciono z frezem */
                g.FillRectangle(B(Color.White), 90, 68, 40, 9);
                Poly(g, Color.White, 96, 81, 124, 81, 116, 96, 104, 96);
                g.FillRectangle(B(Color.White), 105, 98, 10, 22);
                for (int i = 0; i < 3; i++) g.DrawLine(new Pen(Dark, 3), 104, 108 + i * 6, 116, 102 + i * 6);
                g.FillRectangle(B(Color.White), 88, 124, 44, 6);
                g.FillRectangle(B(Orange), 204, 36, 6, 123);
                Text(g, "SERWIS MASZYN ", F(34), Color.White, 244, 38);
                Text(g, "CNC", Fb(40), Orange, 244 + Width(g, "SERWIS MASZYN_", F(34)), 33);
                int cut = title.IndexOf(':');
                string first = cut > 0 ? title.Substring(0, cut + 1) : title;
                string rest = cut > 0 ? title.Substring(cut + 1).Trim() : "";
                float size = 55;
                while (size > 24 && Width(g, first + " " + rest, Fb(size)) > 660) size -= 2;
                Text(g, first, Fb(size), Color.White, 244, 88);
                Text(g, rest, Fb(size), Orange, 244 + Width(g, first, Fb(size)) + 16, 88);
            }
            y = pages.Count == 0 ? 214 : 92;
        };

        start();
        if (isReport) {
            string[] values = { total, machines.ToString(), late.ToString() };
            string[] labels = { "serwisów w miesiącu", "obsłużonych maszyn", "zaległych terminów" };
            for (int i = 0; i < 3; i++) {
                float x = L + i * 337, w = 316;
                Color accent = i < 2 ? Navy : late > 0 ? Red : Color.FromArgb(21, 128, 61);
                g.FillPath(B(accent), Round(x, y, 30, 128, 12, 12));
                g.FillPath(B(Light), Round(x + 9, y, w - 9, 128, 12, 12));
                float cx = x + 66, cy = y + 61;
                g.FillEllipse(B(accent), cx - 40, cy - 40, 80, 80);
                if (i == 0) {
                    g.DrawRectangle(new Pen(Color.White, 4), cx - 20, cy - 17, 40, 37);
                    g.FillRectangle(B(Color.White), cx - 20, cy - 17, 40, 9);
                    for (int a = 0; a < 3; a++) for (int b = 0; b < 2; b++) g.FillRectangle(B(Color.White), cx - 13 + a * 10, cy - 1 + b * 10, 6, 6);
                } else if (i == 1) {
                    g.FillRectangle(B(Color.White), cx - 23, cy + 14, 46, 9);
                    g.FillRectangle(B(Color.White), cx - 17, cy - 20, 9, 34);
                    g.FillRectangle(B(Color.White), cx - 17, cy - 22, 31, 11);
                    g.FillRectangle(B(Color.White), cx + 4, cy - 11, 7, 17);
                } else {
                    g.FillRectangle(B(Color.White), cx - 6, cy - 24, 12, 31);
                    g.FillEllipse(B(Color.White), cx - 7, cy + 12, 14, 14);
                }
                Text(g, values[i], Fb(62), i == 2 ? accent : Navy, x + 130, y + 16);
                Text(g, labels[i], F(19), Ink, x + 118, y + 90);
            }
            y += 157;
        }
        if (sections.Count == 0) Text(g, "Brak serwisów w wybranym okresie.", Fb(26), Navy, L, y + 20);

        foreach (Section s in sections) {
            bool isList = s.Name == "Lista serwisów", isLate = s.Name == "Zaległe serwisy", isCount = s.Head.Length == 2;
            float[] w = Widths(s.Head.Length);
            float max = 1;
            if (isCount) foreach (string[] r in s.Rows) { int n; if (int.TryParse(r[1], out n)) max = Math.Max(max, n); }
            float top = 0;
            Font cell = F(isList ? 19 : 21);
            Func<string[], float> height = delegate(string[] c) {
                float h = 40;
                for (int i = 0; i < c.Length; i++) h = Math.Max(h, g.MeasureString(c[i], cell, (int)w[i] - 34).Height + 16);
                return Math.Min(h, 900);
            };
            Action<string[], Color, Color, Color, Font, float> row = delegate(string[] c, Color back, Color ink, Color sep, Font font, float h) {
                g.FillRectangle(B(back), L, y, R - L, h);
                float x = L;
                for (int i = 0; i < c.Length; i++) {
                    if (i > 0) g.DrawLine(new Pen(sep, 1.5f), x, y, x, y + h);
                    int n;
                    if (isCount && i == 1 && int.TryParse(c[i], out n)) {
                        g.FillRectangle(B(Color.FromArgb(226, 231, 240)), x + 84, y + 9, w[i] - 102, h - 18);
                        g.FillRectangle(B(Orange), x + 84, y + 9, (w[i] - 116) * n / max, h - 18);
                        Text(g, c[i], Fb(22), Ink, x + 16, y + (h - 26) / 2);
                    } else {
                        SizeF size = g.MeasureString(c[i], font, (int)w[i] - 34);
                        g.DrawString(c[i], font, B(ink), new RectangleF(x + 20, y + Math.Max(4, (h - size.Height) / 2), w[i] - 30, h - 4));
                    }
                    x += w[i];
                }
                y += h;
                g.DrawLine(new Pen(Line), L, y, R, y);
            };
            Action open = delegate {
                top = y;
                g.FillPath(B(isLate ? Red : Navy), Round(L, y, R - L, 52, 14, 0));
                Icon(g, s.Name, L + 20, y + 10);
                Text(g, s.Name, Fb(28), Color.White, L + 76, y + 10);
                y += 52;
                if (isLate) g.FillRectangle(B(Color.White), L, y - 2, R - L, 2);
                if (isList) g.FillRectangle(B(HeadBack), L, y - 2, R - L, 2);
                if (isCount) row(s.Head, HeadBack, Ink, HeadBack, Fb(21), 44);
                else row(s.Head, isLate ? Red : Dark, Color.White, HeadBack, Fb(19), 42);
            };
            Action close = delegate {
                y += 5;
                g.DrawPath(new Pen(Line, 2), Round(L, top, R - L, y - top, 14, 14));
                y += 26;
            };

            if (y + 52 + 44 + (s.Rows.Count > 0 ? height(s.Rows[0]) : 0) > Limit) { finish(); start(); }
            open();
            int k = 0;
            foreach (string[] c in s.Rows) {
                float h = height(c);
                if (y + h > Limit) { close(); finish(); start(); open(); }
                row(c, isLate ? Pink : k++ % 2 == 1 ? Light : Color.White, Ink, Line, cell, h);
            }
            close();
        }
        if (isReport) {
            if (y + 30 > Limit) { finish(); start(); }
            float line = Math.Min(Math.Max(y + 30, 1300), 1338);
            g.DrawLine(new Pen(Navy, 2), 686, line, R, line);
            Text(g, "Podpis", F(22), Ink, 822, line + 10);
        }
        finish();
        return pages;
    }
}

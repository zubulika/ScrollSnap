using OpenCvSharp;
namespace ScrollSnap.Core;

public static class Stitch
{
    public static Mat Join(Mat result, Mat a, Mat b)
    {
        int w = a.Width, h = a.Height, margin = Math.Min(24, w / 5);
        bool Fixed(int y)
        {
            using var x = new Mat(a, new Rect(margin, y, w - margin * 2, 1));
            using var z = new Mat(b, new Rect(margin, y, w - margin * 2, 1));
            return Cv2.Norm(x, z) == 0;
        }
        int top = 0, bottom = h;
        while (top < h / 3 && Fixed(top)) top++;
        while (bottom > h * 2 / 3 && Fixed(bottom - 1)) bottom--;
        int n = Math.Min(48, (bottom - top) / 3);
        using var search = new Mat(a, new Rect(margin, top, w - 2 * margin, bottom - top));
        using var template = new Mat(b, new Rect(margin, top, w - 2 * margin, n));
        using var scores = new Mat();
        Cv2.MatchTemplate(search, template, scores, TemplateMatchModes.CCoeffNormed);
        Cv2.MinMaxLoc(scores, out _, out var score, out _, out var loc);
        int dy = loc.Y;
        if (score < 0.95 || dy == 0) dy = Features(a, b);
        if (dy <= 0 || dy >= bottom - top) throw new InvalidOperationException("No reliable overlap. Try a taller region or a slower scroll.");
        // Remove a narrow changing track when the adjacent content aligns.
        int cut = 0;
        using var oldRows = new Mat(a, new Rect(0, top + dy, w, bottom - top - dy));
        using var newRows = new Mat(b, new Rect(0, top, w, bottom - top - dy));
        for (int x = w - 1; x >= w - margin; x--)
        {
            using var left = oldRows.Col(x);
            using var right = newRows.Col(x);
            if (Cv2.Norm(left, right) > 0) cut = w - x;
        }
        if (cut == margin) cut = 0;
        int width = Math.Min(result.Width, w - cut);
        using var head = new Mat(result, new Rect(0, 0, width, result.Height - h + bottom));
        using var tail = new Mat(b, new Rect(0, bottom - dy, width, h - bottom + dy));
        var output = new Mat();
        Cv2.VConcat(head, tail, output);
        return output;
    }
    static int Features(Mat a, Mat b)
    {
        using var orb = ORB.Create();
        using var x = new Mat(); using var y = new Mat();
        orb.DetectAndCompute(a, null, out var ka, x);
        orb.DetectAndCompute(b, null, out var kb, y);
        if (x.Empty() || y.Empty()) return 0;
        using var matcher = new BFMatcher(NormTypes.Hamming, true);
        return matcher.Match(x, y).Where(m => m.Distance < 40)
            .Select(m => ka[m.QueryIdx].Pt - kb[m.TrainIdx].Pt)
            .Where(d => Math.Abs(d.X) < 2 && d.Y > 0)
            .GroupBy(d => (int)Math.Round(d.Y)).Where(g => g.Count() >= 4)
            .OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault();
    }
}

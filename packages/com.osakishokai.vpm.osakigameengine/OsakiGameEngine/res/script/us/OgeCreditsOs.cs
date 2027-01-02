
namespace com.osakishokai.osakigameengine.us
{
    public static class OgeCreditsOs
    {
        public static void _Pack(float[] outRows, int offset, int tickPlusOne, int body, float veil, int[] lines, int lineCount, int[] glyphs) {
            if (tickPlusOne <= 0 || lineCount <= 0) {
                outRows[offset + 113 * 4] = 0.0f;
                outRows[offset + 113 * 4 + 1] = 0.0f;
                outRows[offset + 113 * 4 + 2] = 0.0f;
                outRows[offset + 113 * 4 + 3] = 0.0f;
                outRows[offset + 114 * 4] = 0.0f;
                outRows[offset + 114 * 4 + 1] = 0.0f;
                outRows[offset + 114 * 4 + 2] = 0.0f;
                outRows[offset + 114 * 4 + 3] = 0.0f;
                return;
            }
            float scroll = ((float)(((float)(tickPlusOne - 1)) * 0.75d));
            int active = 0;
            int gOut = 0;
            for (int i = 0; i < lineCount; i++) {
                if (active >= 12) break;
                int k = i * 5;
                int x0 = lines[k];
                int ly = lines[k + 1];
                int sc = lines[k + 2];
                int off0 = lines[k + 3];
                int len = lines[k + 4];
                int sy = ly;
                if (i > 0) {
                    int halfH = sc < 0 ? -sc : sc * 16;
                    float fy = ((float)(540.0d - scroll + ((float)(ly))));
                    if (fy < -64.0d || fy > 604.0d) continue;
                    sy = ((int)(fy + 1000.5d)) - 1000;
                    if (sy + halfH < 0 || sy - halfH > 540) continue;
                }
                if (len > 60) len = 60;
                if (sc > 0 && gOut + len > 404) continue;
                int dIdx = offset + active * 4;
                outRows[dIdx] = ((float)(x0));
                outRows[dIdx + 1] = ((float)(sy));
                outRows[dIdx + 2] = ((float)(sc));
                outRows[dIdx + 3] = sc > 0 ? ((float)(len + gOut * 64)) : 0.0f;
                if (sc > 0) {
                    for (int c = 0; c < len; c++) {
                        outRows[offset + 12 * 4 + gOut] = ((float)(glyphs[off0 + c]));
                        gOut++;
                    }
                }
                active++;
            }
            for (int s = active; s < 12; s++) {
                int dIdx = offset + s * 4;
                outRows[dIdx] = 0.0f;
                outRows[dIdx + 1] = 0.0f;
                outRows[dIdx + 2] = 0.0f;
                outRows[dIdx + 3] = 0.0f;
            }
            outRows[offset + 113 * 4] = ((float)(body));
            outRows[offset + 113 * 4 + 1] = ((float)(lineCount));
            outRows[offset + 113 * 4 + 2] = ((float)(gOut));
            outRows[offset + 113 * 4 + 3] = 0.0f;
            outRows[offset + 114 * 4] = 1.0f;
            outRows[offset + 114 * 4 + 1] = scroll;
            outRows[offset + 114 * 4 + 2] = veil;
            outRows[offset + 114 * 4 + 3] = ((float)(active));
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.10

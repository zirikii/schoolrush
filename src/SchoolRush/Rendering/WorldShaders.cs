using SchoolRush.Core;

namespace SchoolRush;

/// <summary>
/// The shaders of <see cref="WorldPipeline"/>, in GLSL 1.50 for an OpenGL 3.2 core profile. Every one of them can read all of
/// <see cref="Values"/>. X is right, Y is down the screen towards the viewer and Z is up, all in art pixels.
/// </summary>
internal static class WorldShaders
{
    public static readonly string[] Values =
    [
        "uView",      // width, height, 1/width, 1/height
        "uFrame",     // jitter x, jitter y, frame number, time
        "uMap",       // left and top of the shadow map on screen, 1/width, 1/height
        "uSlope",     // shadow slope x, y, indoors, shaft strength
        "uSun",       // colour, lamps
        "uSunDir",    // direction, strength of reflections of the surroundings
        "uAmbient",   // colour, exposure
        "uProbe",     // first probe, second probe, mix, number of probes
        "uHaze",      // colour, density
        "uGrade",     // tint of the shadows, saturation
        "uPost",      // bloom, history blend, house lights down, blur from
        "uZone",      // left and top of the map on screen, width, height
        "uTexel",     // 1/width, 1/height of the source, free, free
        "uSh0", "uSh1", "uSh2", "uSh3", "uSh4", "uSh5", "uSh6", "uSh7", "uSh8"
    ];

    private const string PlaceVertex = """

        uniform vec4 posFixup;
        void place(vec2 screen, vec2 perPixel) {
            gl_Position = vec4(screen.x * perPixel.x * 2.0 - 1.0, 1.0 - screen.y * perPixel.y * 2.0, 0.0, 1.0);
            gl_Position.y *= posFixup.y;
            gl_Position.xy += posFixup.zw;
        }

        """;

    private const string WorldInputs = PlaceVertex + """

        in vec4 aPlace; in vec2 aUv; in vec4 aTint; in vec4 aAxes; in vec4 aMotion; in vec4 aFinish;
        out vec2 vUv; out vec4 vTint; out vec4 vPlace; out float vHeight;
        flat out vec4 vAxes; flat out vec4 vMotion; flat out vec4 vFinish;
        bool isUpright() { return mod(aMotion.z, 2.0) > 0.5; }
        bool isShadowless() { return aMotion.z > 1.5; }
        void pass() {
            vUv = aUv; vTint = aTint; vPlace = aPlace; vAxes = aAxes; vMotion = aMotion; vFinish = aFinish;
            vHeight = isUpright() ? aPlace.z - aPlace.y : aPlace.w;
        }

        """;

    public const string WorldVertex = WorldInputs + "void main() { pass(); place(aPlace.xy, uView.zw); }";

    /// <summary>Lays everything that stands up down on the ground, away from the sun.</summary>
    public const string ShadowVertex = WorldInputs + """
        void main() {
            pass();
            float ground = aPlace.y + vHeight;
            vec2 at = vec2(aPlace.x, ground) + uSlope.xy * vHeight - uMap.xy;
            if (isShadowless() || (!isUpright() && aPlace.w < 1.0)) at = vec2(-9999.0);
            place(at, uMap.zw);
        }
        """;

    /// <summary>Hangs everything upside down from the line it stands on, as a polished floor shows it.</summary>
    public const string MirrorVertex = WorldInputs + """
        void main() {
            pass();
            vec2 at = vec2(aPlace.x, aPlace.y + 2.0 * vHeight);
            if (!isUpright() && aPlace.w < 1.0) at = vec2(-9999.0);
            place(at, uView.zw);
        }
        """;

    public const string ScreenVertex = PlaceVertex + """
        in vec4 aPlace; in vec2 aUv;
        out vec2 vUv;
        void main() { vUv = aUv; gl_Position = vec4(aPlace.xy, 0.0, 1.0); gl_Position.y *= posFixup.y; gl_Position.xy += posFixup.zw; }
        """;

    private const string Common = """

        const float PI = 3.14159265;
        vec3 linear(vec3 c) { return pow(max(c, vec3(0.0)), vec3(2.2)); }
        float luma(vec3 c) { return dot(c, vec3(0.2126, 0.7152, 0.0722)); }
        vec2 octWrap(vec2 v) { return (1.0 - abs(v.yx)) * vec2(v.x >= 0.0 ? 1.0 : -1.0, v.y >= 0.0 ? 1.0 : -1.0); }
        vec2 packNormal(vec3 n) { n /= abs(n.x) + abs(n.y) + abs(n.z); vec2 o = n.z >= 0.0 ? n.xy : octWrap(n.xy); return o * 0.5 + 0.5; }
        vec3 unpackNormal(vec2 e) { vec2 f = e * 2.0 - 1.0; vec3 n = vec3(f, 1.0 - abs(f.x) - abs(f.y)); if (n.z < 0.0) n.xy = octWrap(n.xy); return normalize(n); }
        // Interleaved gradient noise. It moves every frame, and the history averages it away.
        float grain(vec2 p, float shift) { p += 5.588238 * mod(uFrame.z + shift, 64.0); return fract(52.9829189 * fract(dot(p, vec2(0.06711056, 0.00583715)))); }
        float hash(vec2 p) { return fract(sin(dot(p, vec2(12.9898, 78.233))) * 43758.5453); }
        float noise(vec2 p) {
            vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
            return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y);
        }

        """;

    private const string WorldPixel = """

        in vec2 vUv; in vec4 vTint; in vec4 vPlace; in float vHeight;
        flat in vec4 vAxes; flat in vec4 vMotion; flat in vec4 vFinish;

        """ + Common;

    public static readonly string[] SurfaceTextures = ["sArt", "sNormal", "sMaterial"];

    /// <summary>Writes what is at each pixel: colour, slope and roughness, height and motion, and what it is made of.</summary>
    public const string SurfacePixel = WorldPixel + """
        out vec4 mg_FragData[4];
        void main() {
            vec4 texel = texture(sArt, vUv);
            vec4 color = texel * vTint;
            if (color.a < 0.004) discard;
            vec4 made = mix(texture(sMaterial, vUv), vec4(vFinish.rgb, 0.0), vFinish.a);
            made.a = clamp(made.a + vMotion.w, 0.0, 1.0);
            vec3 bump = texture(sNormal, vUv).xyz * 2.0 - 1.0;
            vec2 slope = bump.x * vAxes.xy + bump.y * vAxes.zw;
            bool upright = mod(vMotion.z, 2.0) > 0.5;
            vec3 normal = upright ? normalize(vec3(slope.x, bump.z * 0.82, bump.z * 0.50 - slope.y)) : normalize(vec3(slope, bump.z));
            // A pane is seen by what it reflects, even though the art shows through it.
            float pane = step(0.6, made.g * 2.0) * step(made.g, 0.75) * step(made.r, 0.1) * step(0.95, vTint.a) * step(0.03, texel.a);
            float solid = max(step(0.5, color.a), pane);
            mg_FragData[0] = color;
            mg_FragData[1] = vec4(packNormal(normal), made.r, 1.0) * solid;
            mg_FragData[2] = vec4(vHeight, vMotion.xy, 1.0) * solid;
            mg_FragData[3] = vec4(made.gba, 1.0) * solid;
        }
        """;

    /// <summary>Keeps the height of the tallest thing between each spot on the ground and the sun.</summary>
    public const string ShadowPixel = WorldPixel + """
        out vec4 mg_FragData[1];
        void main() {
            if (texture(sArt, vUv).a < 0.45 || vTint.a < 0.05) discard;
            // Light finds its way between leaves.
            if (texture(sMaterial, vUv).b > 0.6 && hash(floor(vUv * vec2(textureSize(sArt, 0)) / 2.0)) < 0.20) discard;
            mg_FragData[0] = vec4(vHeight, 0.0, 0.0, 1.0);
        }
        """;

    public const string WindowPixel = WorldPixel + """
        out vec4 mg_FragData[1];
        void main() {
            vec2 bar = abs(vUv - 0.5);
            if (bar.x < 0.045 || bar.y < 0.055) discard;
            mg_FragData[0] = vec4(0.0, 0.0, 0.0, 1.0);
        }
        """;

    public const string MirrorPixel = WorldPixel + """
        out vec4 mg_FragData[2];
        void main() {
            vec4 color = texture(sArt, vUv) * vTint;
            if (color.a < 0.3) discard;
            mg_FragData[0] = color;
            mg_FragData[1] = vec4(vHeight / 255.0, clamp(texture(sMaterial, vUv).a * (1.0 - vFinish.a) + vMotion.w, 0.0, 1.0), 0.0, 1.0);
        }
        """;

    public const string ShadePixel = WorldPixel + """
        out vec4 mg_FragData[1];
        void main() { mg_FragData[0] = vec4(0.0, 0.0, 0.0, texture(sArt, vUv).a * vTint.a); }
        """;

    /// <summary>Glows and dust. A glow of 1 or more is for dust that only shows where the sun reaches it.</summary>
    public const string AirPixel = WorldPixel + """
        out vec4 mg_FragData[1];
        void main() {
            vec4 color = texture(sArt, vUv) * vTint;
            vec3 light = linear(color.rgb) * (1.0 + 2.0 * fract(vMotion.w));
            if (vMotion.w >= 1.0) {
                float up = vPlace.w;
                vec2 at = vec2(vPlace.x, vPlace.y + up) + uSlope.xy * up - uMap.xy;
                light *= mix(0.18, 1.0, step(texture(sShadow, at * uMap.zw).r, up + 2.0));
            }
            mg_FragData[0] = vec4(light, color.a);
        }
        """;
    public static readonly string[] AirTextures = ["sArt", "sNormal", "sMaterial", "sShadow"];

    public const string OverlayPixel = WorldPixel + """
        out vec4 mg_FragData[1];
        void main() { mg_FragData[0] = texture(sArt, vUv) * vTint; }
        """;

    private const string Lit = """

        vec3 toViewer(vec2 uv) { return normalize(vec3((0.5 - uv.x) * 0.35, 1.0, 0.42 + 0.50 * uv.y)); }
        vec3 fresnel(vec3 f0, float rough, float facing) { return f0 + (max(vec3(1.0 - rough), f0) - f0) * pow(clamp(1.0 - facing, 0.0, 1.0), 5.0); }
        // How much of everything around it a surface mirrors, after Karis. Hair and hedges are rough, so even at a shallow
        // angle they keep their own colour under a bright sky.
        vec3 mirrorsAround(vec3 f0, float rough, float facing) {
            vec4 r = rough * vec4(-1.0, -0.0275, -0.572, 0.022) + vec4(1.0, 0.0425, 1.04, -0.04);
            float a = min(r.x * r.x, exp2(-9.28 * facing)) * r.x + r.y;
            return max(f0 * (r.z - 1.04 * a) + 1.04 * a + r.w, vec3(0.0));
        }
        vec3 mirrorColor(vec3 art, float shine) { return shine > 0.75 ? art : vec3(mix(0.02, 0.34, shine * 2.0)); }
        // The art of anything rough has its highlights painted in. More light on top may only bring out its own colours, or
        // dark hair turns grey at midday.
        vec3 painted(vec3 art, float rough) { return mix(vec3(1.0), min(art * 3.0, vec3(1.0)), smoothstep(0.35, 0.60, rough)); }
        // GGX with the visibility term folded in, held down so a single pixel never sparkles white.
        float highlight(vec3 n, vec3 v, vec3 l, float rough) {
            vec3 h = normalize(v + l);
            float a = max(rough * rough, 0.012), nh = max(dot(n, h), 0.0), lh = max(dot(l, h), 0.0);
            float d = nh * nh * (a * a - 1.0) + 1.0;
            return min(a * a / (PI * d * d) / (4.0 * max(lh * lh, 0.1) * (rough + 0.5)), 12.0);
        }

        """;

    public static readonly string[] LightTextures = ["sArt", "sSlope", "sShape", "sMade", "sShadow", "sShade", "sMirror", "sMirrorShape", "sProbe"];

    /// <summary>Everything the sun and the surroundings do. Diffuse light and reflections come out apart, without the art's own colour in the first.</summary>
    public const string LightPixel = "in vec2 vUv;\n" + Common + Lit + """
        out vec4 mg_FragData[2];

        vec3 ambient(vec3 n) {
            vec3 e = uSh0.rgb * 0.282095 + (uSh1.rgb * n.y + uSh2.rgb * n.z + uSh3.rgb * n.x) * 0.488603
                + (uSh4.rgb * n.x * n.y + uSh5.rgb * n.y * n.z + uSh7.rgb * n.x * n.z) * 1.092548
                + uSh6.rgb * 0.315392 * (3.0 * n.z * n.z - 1.0) + uSh8.rgb * 0.546274 * (n.x * n.x - n.y * n.y);
            return max(e, vec3(0.0));
        }

        vec3 probe(float which, vec2 at, float step) {
            return texture(sProbe, vec2((which * 66.0 + 1.0 + at.x * 64.0) / (66.0 * uProbe.w), (step * 32.0 + clamp(at.y * 32.0, 0.5, 31.5)) / 160.0)).rgb;
        }
        vec3 surroundings(vec3 d, float rough) {
            vec2 at = vec2(fract(atan(d.y, d.x) / (2.0 * PI)), acos(clamp(d.z, -1.0, 1.0)) / PI);
            float step = rough * 4.0, low = floor(step), high = min(low + 1.0, 4.0);
            vec3 a = mix(probe(uProbe.x, at, low), probe(uProbe.x, at, high), step - low);
            vec3 b = mix(probe(uProbe.y, at, low), probe(uProbe.y, at, high), step - low);
            return mix(a, b, uProbe.z) * uSunDir.w;
        }

        float blocker(vec2 ground) { return texture(sShadow, (ground - uMap.xy) * uMap.zw).r; }

        // How much of the sun gets to a point. The further away what is in its way, the softer the edge.
        float sunlight(vec2 ground, float up, vec2 px) {
            float bias = 2.5, turn = grain(px, 0.0) * 2.0 * PI, near = 0.0, found = 0.0;
            for (int i = 0; i < 4; i++) {
                float a = turn + float(i) * 1.5708;
                float h = blocker(ground + vec2(cos(a), sin(a)) * 3.0);
                if (h > up + bias) { near += min(h, up + 90.0) - up; found += 1.0; }
            }
            float soft = found > 0.0 ? clamp(near / found * 0.045, 0.6, 3.6) : 0.7;
            float open = 0.0;
            for (int i = 0; i < 8; i++) {
                float a = turn + float(i) * 2.39996, r = sqrt((float(i) + 0.5) / 8.0) * soft;
                open += step(blocker(ground + vec2(cos(a), sin(a)) * r + uFrame.xy * 0.6), up + bias);
            }
            return open / 8.0;
        }

        // How much of the surroundings is hidden by what stands close by.
        float openness(vec3 at, vec3 n, vec2 px) {
            float turn = grain(px, 17.0) * 2.0 * PI, hidden = 0.0;
            for (int i = 0; i < 10; i++) {
                float a = turn + float(i) * 2.39996, r = 1.5 + 17.0 * sqrt((float(i) + 0.5) / 10.0);
                vec2 q = px + vec2(cos(a), sin(a)) * r;
                vec4 there = texture(sShape, q * uView.zw);
                if (there.a < 0.5) continue;
                vec3 to = vec3(q.x, q.y + there.x, there.x) - at;
                float far = length(to);
                hidden += max(dot(to, n) - 1.0, 0.0) / (far + 0.5) * clamp(1.0 - far / 30.0, 0.0, 1.0);
            }
            return clamp(1.0 - hidden * 0.36, 0.0, 1.0);
        }

        void main() {
            vec4 art = texture(sArt, vUv), shape = texture(sShape, vUv);
            if (art.a < 0.5) { mg_FragData[0] = vec4(0.0); mg_FragData[1] = vec4(0.0); return; }
            vec2 px = floor(vUv * uView.xy) + 0.5;
            vec4 slope = texture(sSlope, vUv), made = texture(sMade, vUv);
            float up = shape.x, rough = max(slope.z, 0.04), wet = 0.0;
            vec3 at = vec3(px.x, px.y + up, up), n = unpackNormal(slope.xy), v = toViewer(vUv);
            // Still water is never quite still.
            if (rough < 0.08 && made.r > 0.3 && made.r < 0.75 && n.z > 0.6) {
                vec2 w = at.xy - uZone.xy; float t = uFrame.w;
                n = normalize(n + vec3(sin(w.y * 0.55 + t * 1.7) + sin(w.x * 0.31 - t * 1.1), sin(w.x * 0.27 + t * 1.3) + sin(w.y * 0.9 - t * 2.1), 0.0) * 0.045);
                wet = 1.0;
            }

            float contact = mix(1.0, texture(sShade, vUv).r, clamp(1.0 - up / 7.0, 0.0, 1.0));
            float open = openness(at, n, px) * contact;
            float sun = sunlight(at.xy + uSlope.xy * up, up, px) * mix(1.0, contact, 0.55);

            vec3 l = uSunDir.xyz;
            float facing = clamp((dot(n, l) + 0.22) / 1.22, 0.0, 1.0);
            // Leaves glow when the sun is behind them.
            float through = made.b * (0.35 + 0.65 * clamp(-dot(n, l) * 0.5 + 0.5, 0.0, 1.0)) * 0.55;
            vec3 diffuse = ambient(n) * open + uSun.rgb * (facing + through) * sun;
            // Sunlit ground throws some of its light back up at whatever stands on it.
            diffuse += uSun.rgb * vec3(0.17, 0.14, 0.09) * clamp(n.y, 0.0, 1.0) * open * (0.4 + 0.6 * sun) * (1.0 - 0.7 * uSlope.z);
            // And what faces the viewer is what has to be read, so it never sinks into its own shade.
            diffuse += uAmbient.rgb * clamp(n.y, 0.0, 1.0) * mix(0.26, 0.42, uSlope.z) * open;
            diffuse *= 1.0 - 0.62 * uPost.z;

            vec3 f0 = mirrorColor(linear(art.rgb), made.r);
            vec3 mirrored = reflect(-v, n);
            vec3 seen = surroundings(mirrored, rough);
            if (wet > 0.0) {
                // Clouds drift across the water, bright from the horizon over the deeper blue from above.
                vec2 w = at.xy - uZone.xy; float t = uFrame.w;
                float cloud = noise(vec2(w.x * 0.045 + t * 0.10, w.y * 0.14)) * 0.65 + noise(vec2(w.x * 0.13 - t * 0.07, w.y * 0.40)) * 0.35;
                vec3 low = surroundings(normalize(vec3(mirrored.xy, 0.12)), 0.1);
                seen = mix(seen * mix(vec3(0.42, 0.98, 1.22), vec3(0.85, 0.92, 0.82), uSun.w), low * 1.45, 0.85 * smoothstep(0.50, 0.62, cloud));
                float glint = noise(vec2(w.x * 0.21 + t * 0.6, w.y * 0.95 - t * 0.35));
                seen += (low + uSun.rgb) * 2.2 * step(0.90, glint) * step(0.45, cloud);
            }
            if (rough < 0.10 && made.r > 0.3 && made.r < 0.75 && n.y > 0.5) {
                // A pane shows the sky in long slanting bands, with the clear glass between them.
                float slant = (px.x - uZone.x) + (px.y - uZone.y) * 0.62;
                float band = noise(vec2(slant * 0.043, 5.0)) * 0.7 + noise(vec2(slant * 0.15, 2.0)) * 0.3;
                seen *= mix(vec3(0.24, 0.30, 0.38), vec3(1.55, 1.75, 1.95), smoothstep(0.56, 0.62, band));
            }
            if (made.r > 0.16 && n.z > 0.6 && up < 2.0) {
                // A floor shows whatever stands on it upside down, more blurred the rougher it is and the higher the thing.
                vec3 sum = vec3(0.0); float covered = 0.0;
                float turn = grain(px, 31.0) * 2.0 * PI;
                // An even wall in the wax would only grey the floor. What stands on it is what makes it look polished.
                seen *= mix(1.0, 0.62, uSlope.z);
                for (int i = 0; i < 4; i++) {
                    float a = turn + float(i) * 1.5708;
                    float high = texture(sMirrorShape, vUv).r * 255.0;
                    float blur = rough * (2.0 + high * 0.22);
                    vec2 q = (px + n.xy * vec2(9.0, 7.0) + vec2(cos(a), sin(a) * 1.4) * blur) * uView.zw;
                    vec4 art2 = texture(sMirror, q); vec4 shape2 = texture(sMirrorShape, q);
                    float w = art2.a * exp(-shape2.r * 255.0 / 95.0);
                    vec3 lit = ambient(vec3(0.0, 0.85, 0.5)) + uSun.rgb * 0.42 * (1.0 - uSlope.z * 0.6);
                    sum += linear(art2.rgb) * (lit * 1.35 + shape2.g * 7.0) * w;
                    covered += w;
                }
                seen = mix(seen, sum / max(covered, 0.001), covered / 4.0);
            }
            vec3 mirror = seen * mirrorsAround(f0, rough, max(dot(n, v), 0.0)) * mix(1.0, open, 0.7);
            mirror += uSun.rgb * fresnel(f0, rough, max(dot(normalize(v + l), v), 0.0)) * highlight(n, v, l, rough) * sun * max(dot(n, l), 0.0);
            mirror *= painted(linear(art.rgb), rough) * (1.0 - 0.5 * uPost.z);
            mg_FragData[0] = vec4(diffuse, up);
            mg_FragData[1] = vec4(mirror, 0.0);
        }
        """;

    public static readonly string[] LampTextures = ["sArt", "sSlope", "sShape", "sMade", "sShade"];

    /// <summary>One lamp, on the part of the screen it reaches.</summary>
    public const string LampPixel = WorldPixel + Lit + """
        out vec4 mg_FragData[2];
        void main() {
            vec2 uv = gl_FragCoord.xy * uView.zw;
            vec4 shape = texture(sShape, uv), art = texture(sArt, uv);
            if (art.a < 0.5) discard;
            vec2 px = floor(uv * uView.xy) + 0.5;
            vec4 slope = texture(sSlope, uv), made = texture(sMade, uv);
            float up = shape.x, rough = max(slope.z, 0.27);
            vec3 at = vec3(px.x, px.y + up, up), n = unpackNormal(slope.xy), v = toViewer(uv);
            vec3 to = vec3(vPlace.zw, vMotion.x) - at;
            float far = length(to), reach = clamp(1.0 - far * far / (vAxes.w * vAxes.w), 0.0, 1.0);
            if (reach <= 0.0) discard;
            to /= max(far, 1.0);
            float contact = mix(1.0, texture(sShade, uv).r, clamp(1.0 - up / 7.0, 0.0, 1.0));
            vec3 light = vAxes.rgb * reach * reach * contact / (0.55 + 2.2 * far * far / (vAxes.w * vAxes.w));
            float facing = clamp((dot(n, to) + 0.35) / 1.35, 0.0, 1.0) + made.b * 0.25;
            vec3 f = fresnel(mirrorColor(linear(art.rgb), made.r), rough, max(dot(normalize(v + to), v), 0.0));
            mg_FragData[0] = vec4(light * facing, 0.0);
            mg_FragData[1] = vec4(light * f * painted(linear(art.rgb), rough) * highlight(n, v, to, rough) * max(dot(n, to), 0.0), 0.0);
        }
        """;

    public static readonly string[] ShaftTextures = ["sShape", "sShadow"];

    /// <summary>
    /// Follows the line of sight from what is seen up towards the camera, and adds up how much of the air on the way has the
    /// sun in it. What stands in the sun leaves dark gaps, and a window leaves a beam.
    /// </summary>
    public const string ShaftPixel = "in vec2 vUv;\n" + Common + """
        out vec4 mg_FragData[1];
        void main() {
            vec2 px = vUv * uView.xy;
            float from = texture(sShape, vUv).x, top = 120.0, sum = 0.0, total = 0.0;
            float start = grain(floor(px * 0.5), 7.0);
            for (int i = 0; i < 14; i++) {
                float t = mix(from, top, (float(i) + start) / 14.0);
                vec2 ground = vec2(px.x, px.y + t) + uSlope.xy * t;
                float thick = exp(-t / 85.0);
                sum += step(texture(sShadow, (ground - uMap.xy) * uMap.zw).r, t + 2.0) * thick;
                total += thick;
            }
            vec2 world = px - uZone.xy;
            float dust = 0.62 + 0.76 * noise(world * 0.028 + vec2(uFrame.w * 0.10, -uFrame.w * 0.05));
            // Under an open sky the air is lit everywhere, which is only a fog. Gaps in the clouds and leaves are what make beams.
            vec2 along = normalize(vec2(uSlope.x, uSlope.y + 1.0));
            float across = dot(world, vec2(-along.y, along.x));
            float beam = smoothstep(0.42, 0.92, 0.65 * noise(vec2(across * 0.017 + uFrame.w * 0.012, 3.0)) + 0.45 * noise(vec2(across * 0.055 - uFrame.w * 0.02, 9.0)));
            dust *= mix(beam * (1.0 - 0.55 * vUv.y), 1.0, uSlope.z);
            mg_FragData[0] = vec4(sum / total * dust * clamp((top - from) / 60.0, 0.0, 1.0), 0.0, 0.0, 1.0);
        }
        """;

    public static readonly string[] SettleTextures = ["sLight", "sGloss", "sOldLight", "sOldGloss", "sShape", "sShafts"];

    /// <summary>
    /// Averages the light over the last frames. It follows everything as it moves, and drops the old light where something
    /// else is now, or where it no longer fits with its neighbours. Only light is averaged and never the art, so no edge in
    /// the picture can blur or leave a trail.
    /// </summary>
    public const string SettlePixel = "in vec2 vUv;\n" + Common + """
        out vec4 mg_FragData[2];
        void main() {
            vec4 light = texture(sLight, vUv), gloss = texture(sGloss, vUv), shape = texture(sShape, vUv);
            gloss.a = texture(sShafts, vUv).r;
            vec3 m1 = vec3(0.0), m2 = vec3(0.0), g1 = vec3(0.0), g2 = vec3(0.0); float count = 0.0;
            for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) {
                vec2 q = vUv + vec2(x, y) * uView.zw;
                vec4 l = texture(sLight, q);
                if (abs(l.a - light.a) > 4.0) continue;
                vec3 g = texture(sGloss, q).rgb;
                m1 += l.rgb; m2 += l.rgb * l.rgb; g1 += g; g2 += g * g; count += 1.0;
            }
            m1 /= count; g1 /= count;
            vec3 md = sqrt(max(m2 / count - m1 * m1, vec3(0.0))) * 1.6 + 0.025, gd = sqrt(max(g2 / count - g1 * g1, vec3(0.0))) * 1.6 + 0.02;
            vec2 before = vUv - shape.yz * uView.zw;
            vec4 oldLight = texture(sOldLight, before), oldGloss = texture(sOldGloss, before);
            bool gone = before.x < 0.0 || before.y < 0.0 || before.x > 1.0 || before.y > 1.0 || abs(oldLight.a - light.a) > 3.0;
            float share = gone ? 1.0 : uPost.y;
            if (gone) { light.rgb = mix(light.rgb, m1, 0.6); gloss.rgb = mix(gloss.rgb, g1, 0.6); }
            mg_FragData[0] = vec4(mix(clamp(oldLight.rgb, m1 - md, m1 + md), light.rgb, share), light.a);
            mg_FragData[1] = vec4(mix(clamp(oldGloss.rgb, g1 - gd, g1 + gd), gloss.rgb, share), mix(oldGloss.a, gloss.a, gone ? 1.0 : uPost.y * 0.7));
        }
        """;

    public static readonly string[] DevelopTextures = ["sArt", "sShape", "sMade", "sLight", "sGloss"];

    /// <summary>Puts the light on the art, and the air in front of it. Alpha is 0 outside the map.</summary>
    public const string DevelopPixel = "in vec2 vUv;\n" + Common + """
        out vec4 mg_FragData[1];
        void main() {
            vec4 art = texture(sArt, vUv);
            if (art.a < 0.5) { mg_FragData[0] = vec4(0.0); return; }
            vec4 made = texture(sMade, vUv), light = texture(sLight, vUv), gloss = texture(sGloss, vUv);
            vec3 own = linear(art.rgb);
            float metal = step(0.75, made.r);
            // What a surface mirrors it can't scatter as well.
            float kept = mix(1.0 - 0.55 * made.r, 0.15, metal);
            vec3 color = own * mix(light.rgb, vec3(1.0), clamp(made.b * 2.0, 0.0, 1.0)) * kept + gloss.rgb;
            color += own * max(made.b - 0.5, 0.0) * 2.0 * 4.5;
            // Beams over something dark would only look like smoke.
            color += uSun.rgb * gloss.a * uSlope.w * mix(0.22, 1.0, smoothstep(0.01, 0.20, luma(own)));
            float ground = vUv.y + texture(sShape, vUv).x * uView.w;
            float away = clamp(1.0 - ground, 0.0, 1.0);
            color = mix(color, uHaze.rgb * 0.75, uHaze.w * away * away);
            mg_FragData[0] = vec4(color, 1.0);
        }
        """;

    public static readonly string[] BlurTextures = ["sPicture", "sShape"];

    /// <summary>Smears what moves fast along the way it goes. Slow things and still ones are copied exactly.</summary>
    public const string BlurPixel = "in vec2 vUv;\n" + Common + """
        out vec4 mg_FragData[1];
        void main() {
            vec2 v = texture(sShape, vUv).yz;
            for (int i = 0; i < 4; i++) {
                vec2 q = texture(sShape, vUv + vec2(i == 0 ? 3 : i == 1 ? -3 : 0, i == 2 ? 3 : i == 3 ? -3 : 0) * uView.zw).yz;
                if (dot(q, q) > dot(v, v)) v = q;
            }
            float speed = length(v), smear = clamp((speed - uPost.w) * 0.5, 0.0, 5.0);
            vec4 sharp = texture(sPicture, vUv);
            if (smear < 0.5) { mg_FragData[0] = sharp; return; }
            vec2 along = v / speed * smear; vec3 sum = vec3(0.0); float count = 0.0;
            for (int i = 0; i < 7; i++) {
                vec4 c = texture(sPicture, vUv + along * (float(i) / 6.0 - 0.5) * uView.zw);
                sum += c.rgb * c.a; count += c.a;
            }
            mg_FragData[0] = vec4(sum / max(count, 0.001), sharp.a);
        }
        """;

    public static readonly string[] OneTexture = ["sPicture"];

    public const string BrightPixel = "in vec2 vUv;\n" + Common + """
        out vec4 mg_FragData[1];
        void main() {
            vec3 sum = vec3(0.0); float total = 0.0;
            for (int i = 0; i < 4; i++) {
                vec3 c = texture(sPicture, vUv + (vec2(i & 1, i >> 1) - 0.5) * uTexel.xy).rgb;
                float bright = max(c.r, max(c.g, c.b)), soft = clamp(bright - uTexel.z + uTexel.w, 0.0, 2.0 * uTexel.w);
                c *= max(soft * soft / (4.0 * uTexel.w), bright - uTexel.z) / max(bright, 0.0001);
                // One very bright pixel counts for less, so it doesn't flicker as it moves.
                float w = 1.0 / (1.0 + luma(c)); sum += c * w; total += w;
            }
            mg_FragData[0] = vec4(sum / total, 1.0);
        }
        """;

    public const string ShrinkPixel = "in vec2 vUv;\n" + """
        out vec4 mg_FragData[1];
        void main() {
            vec3 c = texture(sPicture, vUv).rgb * 4.0;
            for (int i = 0; i < 4; i++) c += texture(sPicture, vUv + (vec2(i & 1, i >> 1) * 2.0 - 1.0) * uTexel.xy).rgb;
            mg_FragData[0] = vec4(c / 8.0, 1.0);
        }
        """;

    public const string GrowPixel = "in vec2 vUv;\n" + """
        out vec4 mg_FragData[1];
        void main() {
            vec2 t = uTexel.xy; vec3 c = vec3(0.0);
            c += texture(sPicture, vUv + vec2(-t.x, 0)).rgb + texture(sPicture, vUv + vec2(t.x, 0)).rgb + texture(sPicture, vUv + vec2(0, -t.y)).rgb + texture(sPicture, vUv + vec2(0, t.y)).rgb;
            c += 2.0 * (texture(sPicture, vUv + t * 0.5).rgb + texture(sPicture, vUv - t * 0.5).rgb + texture(sPicture, vUv + vec2(t.x, -t.y) * 0.5).rgb + texture(sPicture, vUv + vec2(-t.x, t.y) * 0.5).rgb);
            mg_FragData[0] = vec4(c / 12.0 * uTexel.z, 1.0);
        }
        """;

    public static readonly string[] PrintTextures = ["sPicture", "sBloom"];

    /// <summary>From light to colours a screen can show: bloom, exposure, the filmic curve, the warm grade and a soft edge.</summary>
    public const string PrintPixel = "in vec2 vUv;\n" + Common + """
        out vec4 mg_FragData[1];
        vec3 film(vec3 x) { return clamp(x * (2.51 * x + 0.03) / (x * (2.43 * x + 0.59) + 0.14), 0.0, 1.0); }
        void main() {
            vec4 picture = texture(sPicture, vUv);
            vec3 color = picture.rgb + texture(sBloom, vUv).rgb * uPost.x;
            vec2 edge = (vUv - 0.5) * vec2(1.0, 0.9);
            color *= mix(vec3(1.0), vec3(0.80, 0.74, 0.72), smoothstep(0.30, 0.72, length(edge)));
            // The curve on each channel bleaches strong colours, and on brightness alone it keeps them. This is some of each.
            color *= uAmbient.w * 0.66;
            float before = luma(color);
            color = mix(film(color), min(color * film(vec3(before)).r / max(before, 0.0001), vec3(1.0)), 0.55);
            float bright = luma(color);
            color = max(mix(vec3(bright), color, uGrade.w), vec3(0.0));
            color *= mix(uGrade.rgb, vec3(1.025, 1.0, 0.965), smoothstep(0.0, 0.55, bright));
            color = pow(color, vec3(1.0 / 2.2));
            // Dark parts lift a little, so nothing sinks into black.
            color = color * 0.972 + vec3(0.020, 0.015, 0.016);
            color += (hash(floor(vUv * uView.xy) + mod(uFrame.z, 16.0)) - 0.5) / 255.0;
            mg_FragData[0] = vec4(mix(vec3(44.0, 28.0, 18.0) / 255.0, color, picture.a), 1.0);
        }
        """;
}

shader_type canvas_item;

uniform vec4 top_tint : source_color = vec4(0.035, 0.055, 0.075, 0.08);
uniform vec4 bottom_tint : source_color = vec4(0.015, 0.025, 0.035, 0.58);
uniform vec4 mist_color : source_color = vec4(0.78, 0.84, 0.86, 1.0);
uniform float mist_strength : hint_range(0.0, 0.3) = 0.075;

float hash(vec2 point) {
    return fract(sin(dot(point, vec2(127.1, 311.7))) * 43758.5453);
}

float noise(vec2 point) {
    vec2 cell = floor(point);
    vec2 local = fract(point);
    local = local * local * (3.0 - 2.0 * local);

    float a = hash(cell);
    float b = hash(cell + vec2(1.0, 0.0));
    float c = hash(cell + vec2(0.0, 1.0));
    float d = hash(cell + vec2(1.0, 1.0));
    return mix(mix(a, b, local.x), mix(c, d, local.x), local.y);
}

float layered_mist(vec2 uv) {
    float value = 0.0;
    value += noise(uv * 3.0) * 0.55;
    value += noise(uv * 6.0 + 4.2) * 0.30;
    value += noise(uv * 12.0 + 8.4) * 0.15;
    return value;
}

void fragment() {
    vec4 tint = mix(top_tint, bottom_tint, smoothstep(0.05, 0.98, UV.y));
    float edge = smoothstep(0.78, 0.25, distance(UV, vec2(0.5)));
    float vignette = (1.0 - edge) * 0.19;

    vec2 moving_uv = UV + vec2(TIME * 0.006, sin(TIME * 0.05) * 0.025);
    float mist_band = smoothstep(0.18, 0.72, UV.y) * (1.0 - smoothstep(0.76, 1.0, UV.y));
    float mist = layered_mist(moving_uv) * mist_band * mist_strength;

    vec3 color = tint.rgb + mist_color.rgb * mist;
    float alpha = clamp(tint.a + mist + vignette, 0.0, 0.78);
    COLOR = vec4(color, alpha);
}


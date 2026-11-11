// battle_grade.gdshader — 战场后处理：高光泛光、按地貌的冷暖分离调色、轻微对比度与暗角。
// 使用方式：由 Scripts/Presentation/Rendering/BattleGrade.cs 挂在覆盖战场区域的 ColorRect 上，位于战场绘制之后、界面控件之前；
// 只读取屏幕纹理，不参与模拟、拾取或存档。参数由 BattleGrade.cs 按地图风格与昼夜设置。
shader_type canvas_item;
render_mode unshaded, blend_disabled;

uniform sampler2D screen_tex : hint_screen_texture, repeat_disable, filter_linear_mipmap;
// Multiplied into highlights and shadows separately: a warm sun with cool shade reads as daylight.
uniform vec3 highlight_tint = vec3(1.0);
uniform vec3 shadow_tint = vec3(1.0);
uniform float saturation = 1.0;
uniform float contrast = 1.0;
uniform float bloom = 0.0;
uniform float bloom_threshold = 0.78;
uniform float vignette = 0.0;

vec3 bright(vec2 uv, float lod) {
	vec3 s = textureLod(screen_tex, uv, lod).rgb;
	// Soft knee: only what exceeds the threshold glows, scaled so mid-tones contribute nothing.
	float peak = max(s.r, max(s.g, s.b));
	return s * smoothstep(bloom_threshold, 1.0, peak);
}

void fragment() {
	vec3 c = textureLod(screen_tex, SCREEN_UV, 0.0).rgb;
	if (bloom > 0.0) {
		// The backbuffer's own mip chain is the blur: four octaves, wider ones weaker.
		vec3 glow = bright(SCREEN_UV, 2.0) * 0.40 + bright(SCREEN_UV, 3.0) * 0.30
			+ bright(SCREEN_UV, 4.0) * 0.20 + bright(SCREEN_UV, 5.0) * 0.10;
		c += glow * bloom;
	}
	float luma = dot(c, vec3(0.2126, 0.7152, 0.0722));
	c = mix(vec3(luma), c, saturation);
	c = (c - 0.5) * contrast + 0.5;
	c *= mix(shadow_tint, highlight_tint, smoothstep(0.08, 0.72, luma));
	vec2 d = UV - vec2(0.5);
	c *= 1.0 - vignette * smoothstep(0.42, 0.95, length(d) * 1.35);
	COLOR = vec4(clamp(c, 0.0, 1.0), 1.0);
}

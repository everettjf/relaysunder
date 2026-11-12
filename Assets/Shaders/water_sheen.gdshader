// water_sheen.gdshader — 可平铺的动态水面高光图样：在离屏小视口里生成，作为贴图叠加到水面网格上。
// 使用方式：由 Scripts/Presentation/Battle/World/WaterSheen.cs 挂在 256×256 离屏视口内的 ColorRect 上；输出白色高光，
// 强度写在 alpha 里。所有频率都是整数倍，所以图样在 UV 的 0..1 上首尾相接，可以在世界坐标上重复平铺。
shader_type canvas_item;
render_mode unshaded, blend_disabled;

uniform float time = 0.0;

float wave(vec2 p, float t) {
	float a = sin(p.x * 3.0 + sin(p.y * 2.0 + t * 0.7) * 1.3 + t * 0.5);
	float b = sin(p.y * 4.0 + sin(p.x * 3.0 - t * 0.6) * 1.1 - t * 0.4);
	float c = sin((p.x + p.y) * 2.0 + t * 0.3);
	return (a + b + c) / 3.0;
}

void fragment() {
	vec2 p = UV * TAU;
	// Two octaves: broad swell lines and a finer chop. A ridge where the field crosses zero reads as a glint line.
	float swell = 1.0 - abs(wave(p, time));
	float chop = 1.0 - abs(wave(p * 2.0 + vec2(1.7, 0.6), time * 1.4));
	float glint = pow(swell, 14.0) * 0.6 + pow(chop, 18.0) * 0.4;
	COLOR = vec4(0.80, 0.95, 1.0, clamp(glint, 0.0, 1.0));
}

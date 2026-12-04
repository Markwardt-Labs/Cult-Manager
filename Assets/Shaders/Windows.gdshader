shader_type canvas_item;

// Lights the windows of buildings after dark. Window glass and lamps are drawn by the art scripts
// in two exact colors; everything else is left alone.
uniform float night = 0.0;
uniform vec3 tint = vec3(1.0);

varying vec2 world;

void vertex() {
	world = (MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy;
}

float chance(vec2 cell) {
	return fract(sin(dot(cell, vec2(127.1, 311.7))) * 43758.5453);
}

void fragment() {
	vec4 color = texture(TEXTURE, UV) * COLOR;
	ivec3 exact = ivec3(round(texture(TEXTURE, UV).rgb * 255.0));
	if (night > 0.01) {
		vec3 lit = vec3(0.0);
		bool lamp = exact == ivec3(46, 41, 48);
		if (lamp) {
			lit = vec3(1.0, 0.88, 0.56);
		} else if (exact == ivec3(45, 41, 47) && chance(floor(world / vec2(7.0, 11.0))) < 0.42) {
			lit = vec3(0.95, 0.74, 0.38);
		}
		if (lit.r > 0.0) {
			// The night tint is applied after this shader, so light is divided by it to shine through.
			color.rgb = mix(color.rgb, lit / max(tint, vec3(0.1)), night);
		}
	}
	COLOR = color;
}

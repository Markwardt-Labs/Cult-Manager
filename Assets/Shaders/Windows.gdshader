shader_type canvas_item;

// Lights the windows of buildings after dark. Window glass and lamps are drawn by the art scripts
// in two exact colors; everything else is left alone.
uniform float night = 0.0;
// How far this building has its lights on; the glass of one that is dark stays dark all night.
uniform float lit_share = 1.0;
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
	if (night > 0.01 && lit_share > 0.01) {
		vec3 lit = vec3(0.0);
		float on = night * lit_share;
		if (exact == ivec3(46, 41, 48)) {
			lit = vec3(1.0, 0.88, 0.56);
		} else if (exact == ivec3(45, 41, 47)) {
			float share = chance(floor(world / vec2(7.0, 11.0)));
			if (share < 0.42) {
				vec2 cell = floor(world / vec2(7.0, 11.0));
				lit = mix(vec3(0.95, 0.74, 0.38), vec3(0.74, 0.84, 1.0), step(0.85, chance(cell + vec2(2.1, 9.4)))) * (0.7 + 0.3 * chance(cell + vec2(5.5, 3.3)));
				// Each window has its own moment, so a street lights up window by window as dusk deepens.
				float moment = 0.1 + 0.8 * (share / 0.42);
				on = smoothstep(moment, moment + 0.1, night) * lit_share;
			}
		}
		if (lit.r > 0.0) {
			// The night tint is applied after this shader, so light is divided by it to shine through.
			color.rgb = mix(color.rgb, lit / max(tint, vec3(0.1)), on);
		}
	}
	COLOR = color;
}

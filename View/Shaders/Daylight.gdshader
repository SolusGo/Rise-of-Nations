shader_type spatial;
render_mode unshaded, depth_test_disabled, depth_draw_never, cull_disabled, fog_disabled, shadows_disabled;
uniform sampler2D scene : hint_screen_texture, repeat_disable, filter_nearest;
uniform sampler2D distance_map : hint_depth_texture, repeat_disable, filter_nearest;
uniform sampler2D clouds : repeat_enable, filter_linear_mipmap;
uniform float season_time;
uniform float daylight = 1.;
uniform float twilight = 0.;
uniform bool extra_samples = false;

void vertex() {
    POSITION = vec4(VERTEX.xy, 1., 1.);
}

// The campaign uses an orthographic camera. Depth differences are linear in
// metres, including at the far end of a very large island. At a discontinuity
// use the neighbour on the same surface to avoid halos around silhouettes.
float difference(sampler2D buffer_in, vec2 uv, vec2 offset, float depth, float extent) {
    return (textureLod(buffer_in, uv+offset, 0.).r - depth)*extent;
}
float slope(float positive, float negative) {
    return abs(positive) < abs(negative) ? positive : -negative;
}
float horizon(sampler2D buffer_in, vec2 uv, float depth, float extent, vec2 texel, float unit, vec3 normal) {
    float px = min(34., 1.34 / unit);
    float occ = 0.;
    int count = extra_samples ? 20 : 12;
    // Nested, rotated rings. A fixed screen-space pattern avoids temporal
    // dithering on the narrow edges of roofs, railings and moving legs.
    vec2 ray = vec2(.9434,.33166);
    for (int i=0; i<20; i++) {
        if (i>=count) break;
        float radius = (float(i)+.5) / float(count);
        vec2 at = round(ray * (1.5 + radius*radius*px));
        float delta = difference(buffer_in, uv, at*texel, depth, extent);
        vec3 v = vec3(at * unit, delta);
        float d2 = dot(v,v);
        float angle = (dot(v,normal) - .0058 - .09*unit) * inversesqrt(max(.00001,d2));
        occ += max(0.,angle-.078) * (1.-smoothstep(.035,2.63,d2));
        ray = mat2(vec2(-.737369,.675490),vec2(-.675490,-.737369)) * ray;
    }
    return clamp(occ / float(count), 0., .43);
}

void fragment() {
    vec2 uv = SCREEN_UV;
    vec2 pixel = 1./VIEWPORT_SIZE;
    float depth = textureLod(distance_map, uv, 0.).r;
    float unit = abs(INV_PROJECTION_MATRIX[1][1])*2.*pixel.y;
    float extent = abs(INV_PROJECTION_MATRIX[2][2]) * (CLIP_SPACE_FAR < 0. ? 2. : 1.);
    vec3 color = textureLod(scene, uv, 0.).rgb;
    float strength = 1. - smoothstep(.079,.237,unit);
    float occ = 0.;
    if (strength > .0 && depth>.00001) {
        vec2 x = vec2(pixel.x,0.), y = vec2(0.,pixel.y);
        vec2 grad = vec2(slope(difference(distance_map,uv,x,depth,extent),difference(distance_map,uv,-x,depth,extent)),
                         slope(difference(distance_map,uv,y,depth,extent),difference(distance_map,uv,-y,depth,extent)));
        vec3 n = normalize(vec3(-grad,unit));
        occ = horizon(distance_map, uv, depth, extent, pixel, unit, n) * strength;
    }

    float z = CLIP_SPACE_FAR < 0. ? depth*2.-1. : depth;
    vec4 location = INV_VIEW_MATRIX * (INV_PROJECTION_MATRIX*vec4(uv*2.-1.,z,1.));
    vec2 p = location.xz / location.w;
    // Look up the mirrored shore and boat geometry in the opaque scene.
    // In orthographic projection the view vector is constant. The reflected
    // ray projects straight up, with depth changing linearly along the ray.
    if (strength > .0 && abs(location.y/location.w - .08)<.002) {
        float elevation = clamp(INV_VIEW_MATRIX[2].y,.12,.98);
        float forward = 2.*elevation*elevation-1.;
        float vertical = 2.*elevation*sqrt(1.-elevation*elevation);
        vec2 stream = vec2(.013,-.026)*season_time;
        vec2 warp = textureLod(clouds,p*vec2(.035,.16)+stream,0.).rg-.5;
        int taps = extra_samples ? 16 : 10;
        for(int i=0; i<16; i++) {
            if (i>=taps) break;
            float t = (float(i)+.55)/float(taps);
            float d = .055 + t*t*7.5;
            vec2 step_uv = vec2(0.,vertical*d) + warp*(.038+.126*d);
            vec2 sample_uv = uv + step_uv * pixel / unit;
            if (sample_uv.y >= .999 || sample_uv.x <= .001 || sample_uv.x >= .999) break;
            float dz = difference(distance_map,uv,sample_uv-uv,depth,extent);
            float hit = dz - d*forward;
            float high = dz*elevation + step_uv.y*sqrt(1.-elevation*elevation);
            if (hit>.018 && hit<2.2 && high>.12) {
                vec3 reflection = textureLod(scene,sample_uv,0.).rgb;
                float weight = (.405+.19*warp.g)*(1.-smoothstep(.2,7.5,d))*strength;
                color = mix(color,reflection*vec3(.69,.84,.91)+vec3(.0,.027,.041),weight);
                break;
            }
        }
    }
    vec2 drift = season_time * vec2(.0027,-.0014);
    vec2 cover = texture(clouds,p*.00245 + drift).rg;
    float shade = 1.-smoothstep(.22,.62,cover.r*.81+.19*cover.g);
    float luminance = dot(color,vec3(.22,.69,.09));
    float sun = daylight*smoothstep(.18,.83,luminance);
    color *= mix(vec3(1.),vec3(.86,.89,.947),shade*daylight);
    color *= exp(-occ * vec3(1.36,1.38,1.27));
    // Cool sky fill in shaded areas and warm, gently compressed highlights.
    vec3 tint = mix(vec3(.942,.987,1.063),vec3(1.079,1.027,.977),sun);
    color *= mix(vec3(1.),tint,daylight);
    color += vec3(.075,.024,.006)*twilight*sun;
    color = mix(vec3(dot(color,vec3(.22,.69,.09))),color,.93);
    color = max(vec3(0.),color-.012*daylight)*mix(1.017,1.079,daylight);
    vec3 hot = max(color-.73,vec3(0.));
    color = min(color,vec3(.73)) + hot/(1.+hot*1.13);
    vec3 fill = mix(vec3(.017,.030,.062),vec3(.008,.012,.019),daylight);
    ALBEDO = color + fill*(1.-smoothstep(.06,.44,luminance));
    ALPHA = 1.;
}

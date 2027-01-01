shader_type spatial;
render_mode cull_disabled, specular_schlick_ggx;
uniform float season_time;
uniform sampler2D depth_field : filter_linear, repeat_disable;
uniform sampler2D strokes : filter_linear_mipmap, repeat_enable;
uniform float span;
uniform vec3 sun_dir = vec3(.55,.64,.53);
uniform float daylight = 1.;
uniform float twilight = 0.;
uniform bool fine_water = false;
varying vec2 water_position;
void vertex() {
    water_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz;
}
void fragment() {
    vec2 p = water_position;
    float t = season_time;
    float wave = sin(p.x * .19 + p.y * .30 + t * .68) +
        sin(p.x * .31 - p.y * .20 - t * .41) * .58 +
        sin(p.x * .57 + p.y * .08 - t * .46) * .29;
    float ripple = sin(p.x * 1.8 + p.y * .44 + t * 1.43) *
        sin(p.y * 1.1 - p.x * .71 - t * .88);
    vec4 swell = texture(strokes, p * vec2(.012,.034) + vec2(.0017,-.0042)*t);
    vec4 wind = texture(strokes, p * vec2(.029,.092) + vec2(.0031,.025)*t + .016*swell.g);
    vec4 froth = texture(strokes, p * .10 + vec2(-.011,.017)*t + .018*swell.r);
    float depth = texture(depth_field, p / span + .5).r * 12. - 2.;
    float shallows = 1.0 - smoothstep(.3, 6.6, depth + .17 * wave);
    float bar = 1. - smoothstep(.0,1.75,depth + .43*swell.g);
    // Broken crests follow the seabed. A fine band of receding foam stays near wet sand.
    float surge = depth + .14*wave + .29*(swell.r-.5) + .31*(froth.r-.5);
    float breaker = .5 + .5 * cos(surge * 7.3 + t * 2.18 + .56*ripple);
    float lace = smoothstep(.26,.7,.59*froth.g + .41*wind.g);
    float foam = (1. - smoothstep(.1,1.8,depth)) *
        smoothstep(.65,1.,breaker + .33*(froth.g-.5)) * (.23 + .63*lace);
    foam += (1.-smoothstep(-.14,.33,surge))*(.13 + lace*.54);
    foam *= .44+.57*smoothstep(.24,.75,froth.g*.72+wind.g*.28);
    vec4 chop = texture(strokes,p*vec2(.028,.116)-vec2(.019,.016)*t+.027*wind.rg);
    float sparkle = smoothstep(.73, .90, chop.g*.52 + wind.g*.24 + swell.g*.24 + .082*wave);
    vec3 sea = mix(vec3(.013,.062,.108),vec3(.036,.211,.213),shallows);
    sea = mix(sea,vec3(.235,.39,.313),bar);
    sea *= .68 + .28 * swell.r + .24 * wind.r + .17 * wind.g;
    float lattice = smoothstep(.77,.98,abs(sin(5.1*wind.g + 6.8*froth.r + ripple*.28)));
    sea += vec3(.032,.061,.054)*lattice*shallows;
    vec3 water = sea + vec3(.009,.015,.019)*wave + vec3(.54,.74,.83)*sparkle*.47;
    // Refracted light breaks into crossing filaments on the sand shelf.
    vec2 caustic = p*.78 + vec2(sin(t*.44+p.y*.67),cos(t*.43+p.x*.52))*.51;
    float lace_a=abs(sin(caustic.x+2.83*wind.r)+sin(caustic.y+2.2*froth.g));
    float lace_b=abs(sin(caustic.x*1.66+t*.34)+cos(caustic.y*1.29+3.1*wind.g));
    float filament = 1.-smoothstep(.02,.29,min(lace_a,lace_b));
    float fine = 1.-smoothstep(.09,.43,length(fwidth(p)));
    water += vec3(.054,.142,.116)*filament*shallows*fine*(1.-bar);
    float comb=smoothstep(.56,.82, wind.g*.63+swell.r*.37+.12*ripple);
    water += vec3(.21,.37,.44)*comb*comb*fine;
    vec2 d = vec2(.097*sin(p.x*.62+p.y*.43+t)+.126*(wind.g-.5),
        .077*ripple+.21*(swell.g-.5)) + (chop.gb-.5)*fine*.33;
    NORMAL = normalize(mat3(VIEW_MATRIX)*vec3(d.x,1.,d.y));
    float fresnel = .025+.92*pow(1.-clamp(dot(NORMAL,VIEW),0.,1.),4.);
    vec3 reflection = vec3(.30,.54,.69)*(.77+.45*swell.r);
    water = mix(water,reflection,fresnel);
    water = mix(water,vec3(.22,.251,.179)*(.75+.38*froth.g),
        .68*(1.-smoothstep(-.16,.43,depth)));
    float streak = smoothstep(.67,.91,.53*wind.g+.35*chop.r+.26*froth.g);
    water += vec3(.12,.19,.21)*streak*fine;
    if (fine_water) {
        // Directional swells carry shorter cross-ripples. Suppress the
        // short frequencies as their spacing approaches one pixel.
        float breakers = dot(p,vec2(.96,.29)) + .73*swell.g;
        vec2 ripple_uv = mat2(vec2(.82,.57),vec2(-.57,.82))*p;
        vec4 capillary = texture(strokes,ripple_uv*vec2(.071,.247)+chop.gr*.029+vec2(.012,-.036)*t);
        float crest = cos(breakers*3.9+t*1.93 + 1.25*wind.r);
        vec2 normal_wave = .58*d + vec2(.038*crest,.026*ripple)
            + (capillary.rg-.5)*vec2(.24,.49)*fine;
        vec3 n = normalize(vec3(normal_wave.x,1.,normal_wave.y));
        NORMAL = normalize(mat3(VIEW_MATRIX)*n);

        float h = max(0.,depth+.09*wave+.22*(wind.r-.5));
        vec3 light_path = exp(-vec3(1.08,.64,.57)*h);
        vec3 sand = mix(vec3(.372,.309,.192),vec3(.221,.252,.16),swell.r);
        vec3 lagoon = mix(vec3(.012,.054,.086),vec3(.017,.258,.246),1.-smoothstep(1.,7.9,h));
        lagoon *= .72+.24*swell.g+.19*wind.r;
        water = mix(lagoon,sand,light_path);
        water += vec3(.037,.096,.084)*filament*fine*(1.-smoothstep(.4,3.7,h));
        vec3 reflected = reflect(-normalize(INV_VIEW_MATRIX[2].xyz),n);
        float glimmer = pow(max(0.,dot(reflected,normalize(sun_dir))),72.);
        vec3 highlight = mix(vec3(.95,.97,1.),vec3(1.,.64,.31),twilight);
        float fres = .042+.82*pow(1.-clamp(dot(n,normalize(INV_VIEW_MATRIX[2].xyz)),0.,1.),3.);
        vec3 sky = mix(vec3(.141,.275,.41),vec3(.381,.584,.69),clamp(.5+.5*reflected.y,0.,1.));
        water = mix(water,sky,fres);
        float glint = smoothstep(.706,.866,.51*capillary.g+.23*chop.g+.26*wind.r+.083*crest);
        water += vec3(.009,.028,.032)*(wave*.48+ripple*.27);
        water += highlight*(.85*glimmer + (.077*comb+.38*glint)*fine)*(.2+.8*daylight);
        // A thin advancing edge and an open lattice of foam behind it.
        float retreat = depth+.17*wave+.34*(swell.r-.5)+.29*(chop.g-.5);
        float phase = retreat*5.86 + t*1.82;
        float teeth = .65*froth.g+.35*capillary.g;
        float front = .5+.5*cos(phase+.86*chop.r+.32*ripple);
        float bubbles = 1.-smoothstep(.025,.197,abs((chop.g+froth.g)-1.));
        float ribbon = smoothstep(.73,.995,front+.48*(teeth-.51));
        float wet_edge = (1.-smoothstep(.01,.30,retreat))*(.29+.56*teeth);
        float width = 1.-smoothstep(.32,2.08,depth);
        foam = width*(.14*bubbles+.85*ribbon)*(.21+.83*lace) + wet_edge;
        foam = mix(foam*.37,foam,fine);
    }
    ALBEDO = mix(water,vec3(.62,.796,.768),clamp(foam,0.,.88));
    ROUGHNESS = .19 + .16*swell.r + .28*foam;
    SPECULAR = .58;
}

shader_type spatial;
uniform sampler2D strokes : repeat_enable, filter_linear_mipmap;
uniform sampler2D plots : repeat_disable, filter_linear;
uniform float span;
uniform sampler2D surface_relief : repeat_enable, filter_linear_mipmap;
uniform bool fine_ground = false;
uniform float night = 0.;
uniform float season_time;
varying vec3 ground;
uniform vec3 season_mix;
varying float slope;
void vertex() {
    ground = VERTEX;
    slope = NORMAL.y;
}
void fragment() {
    vec2 p = ground.xz;
    vec4 hill = texture(strokes, p * .0052);
    vec4 patch = texture(strokes, p * .027 + .16);
    vec4 leaf = texture(strokes, p * .079 + .031 * hill.rg);
    vec4 grain = texture(strokes, p * vec2(.183,.161));
    vec2 wear = texture(plots, p/span + .5).rg;
    float straw = smoothstep(.24,.77, hill.r * .53 + patch.r * .30 + leaf.g * .17);
    float blade = leaf.b + grain.b * .54 - .63;
    float dry = patch.g * .57 + leaf.r * .43;
    vec3 grass = COLOR.rgb * mix(vec3(.54,.81,.76), vec3(1.29,1.075,.85), straw);
    grass += vec3(.035,.034,.002) * smoothstep(.52,.81,dry);
    grass *= .845 + .27 * leaf.g + .17 * (patch.g-.5) + blade * .38;
    float gold = smoothstep(.27,.72,patch.g*.46+leaf.g*.54);
    grass = mix(grass,grass*vec3(1.4,1.07,.78),season_mix.x*(.36+.58*gold));
    grass = mix(grass,vec3(.35,.224,.078)*(.54+.79*leaf.g),season_mix.y*(.42+.48*gold));
    float grit = .75 + .30 * grain.g + .14 * leaf.g + .13 * (grain.a-.5);
    vec3 soil = mix(vec3(.235,.144,.072),vec3(.55,.382,.202), dry) * grit;
    vec4 litter = texture(strokes, p*.26 + .051*leaf.rg);
    float fine = 1.-smoothstep(.022,.185,length(fwidth(p)));
    float moss = smoothstep(.34,.74,leaf.r*.52+grain.r*.29+patch.g*.19);
    grass *= mix(vec3(.75,.86,.89),vec3(1.21,1.12,.96),moss);
    float clump = smoothstep(.49,.72,.46*leaf.g+.35*litter.g+.19*grain.b);
    grass += vec3(.072,.066,.023)*clump;
    grass *= .98+fine*(.52*(litter.b-.45)+.32*(litter.g-.5));
    float gravel = smoothstep(.65,.84,litter.g*.42+grain.g*.35+litter.a*.23);
    soil = mix(soil*.82,vec3(.55,.478,.387),gravel*fine);
    soil *= 1.+(grain.g-.5)*.37+fine*(litter.a-.5)*.21;
    float path = smoothstep(.16,.91,wear.r + .52*(leaf.g-.5) + .45*(patch.g-.5) + .27*blade);
    float rock = smoothstep(.72,.9,1.52-slope + (leaf.r-.5)*.23);
    // The lee side of a slope and the edges of the track stay greener.
    float thrift = smoothstep(.24,.63,dry+.27*(hill.r-.5)-.21*wear.r);
    vec3 sward = mix(vec3(.062,.111,.051),vec3(.298,.307,.089),thrift);
    grass = mix(grass, sward * (.60+.64*leaf.g+.32*blade),.25*(1.-season_mix.y));
    vec3 land = mix(grass, soil, path);
    land = mix(land, vec3(.33,.316,.28)*grit, rock * .72);
    float beach = 1.-smoothstep(1.55,3.55,ground.y + .61 * patch.g + leaf.r * .64);
    vec3 sand = mix(vec3(.25,.21,.144),vec3(.76,.567,.34), smoothstep(.02,1.27,ground.y + grain.r*.2));
    float wet = 1.-smoothstep(.09,.62,ground.y + .32*(grain.g-.5));
    float ridge = sin(ground.y*19. + 1.7*patch.r + .75*leaf.g);
    sand *= (1. + .082*ridge*fine + (grain.a-.5)*.21);
    land = mix(land,sand * grit*(1.-wet*.25),beach);
    float snow = smoothstep(.32,.78,season_mix.z+.4*(patch.g-.5)+.33*(hill.g-.5)-.45*path-.62*beach-.26*rock);
    land = mix(land,vec3(.531,.625,.699)*(.81+.24*grain.g),snow);
    float slope_detail = 1. - smoothstep(.045,.28,length(fwidth(p)));
    vec2 bump = (grain.rg-.50)*.23 + (leaf.ga-.5)*.085;
    // The terrain has no UV tangent frame. Add world-space
    // microrelief in view space, fading it beyond pixel scale.
    vec2 detail = (bump*1.53 + (litter.gb-.49)*.178)*slope_detail*(1.-.70*snow);
    if (fine_ground) {
        // Two non-aligned scales keep loose aggregate and undergrowth from
        // repeating on the approaches to a town.
        vec2 warp = .006*(leaf.gr-.5)+.021*patch.rg;
        vec4 close = texture(surface_relief, p*.125 + warp);
        vec4 scatter = texture(surface_relief,mat2(vec2(.8,.6),vec2(-.6,.8))*p*.074 + .23);
        float cover = (1.-snow)*slope_detail;
        float exposed = clamp(.17 + .88*path + .63*rock + .54*beach,0.,1.);
        float stony = (.48 + .55*smoothstep(.28,.67,grain.g))*exposed;
        float stone = max(close.b*.96,scatter.b*.71);
        vec3 grit_color = mix(vec3(.145,.111,.069),vec3(.44,.388,.317),close.b);
        float shell = smoothstep(.31,.96,stone);
        land = mix(land,grit_color,shell*stony*.58*cover);
        land *= 1.+((close.b-.112)*stony*.32+.42*(scatter.a-.06)*path)*cover;
        float stalks = max(close.a,scatter.a*.68)*(1.-beach)*(1.-rock);
        vec3 dry_leaves = mix(vec3(.253,.232,.068),vec3(.53,.226,.041),season_mix.y);
        land = mix(land,dry_leaves,stalks*.55*cover);
        vec2 coarse = mat2(vec2(.8,-.6),vec2(.6,.8))*(scatter.rg-.5);
        detail += ((close.rg-.5)*1.07+coarse*.72)*cover*(.37+.73*stony);
        float drift = smoothstep(.22,.78,patch.g*.68+leaf.g*.32);
        vec3 high_grass = vec3(.038,.033,.005)*(.61+drift);
        land += high_grass*cover*(1.-exposed)*(1.-season_mix.y);
        land *= 1.+cover*.18*(grain.g-.5);
        float strand = 1.-smoothstep(.085,.151,ground.y);
        float lap = smoothstep(.37,.91,leaf.g*.6+grain.r*.4+.17*sin(season_time*1.83+p.x*.72));
        land = mix(land,vec3(.57,.735,.69),strand*lap*beach);
    }
    NORMAL = normalize(NORMAL + mat3(VIEW_MATRIX)*vec3(detail.x,0.,detail.y));
    float light = texture(strokes, p * .0037 + season_time * vec2(.003,.0016)).r;
    ALBEDO = land * mix(.76,1.14,smoothstep(.24,.73,light + .065*hill.g)) * (1. - .70 * wear.g);
    EMISSION = ALBEDO * vec3(.018,.031,.049)*night;
    ROUGHNESS = mix(.94,.38,wet);
    SPECULAR = .16 + wet*.28;
}

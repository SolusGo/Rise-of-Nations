shader_type spatial;
uniform sampler2D strokes : repeat_enable, filter_linear_mipmap;
uniform sampler2D plots : repeat_disable, filter_linear;
uniform float span;
uniform float cliff_up = .789;
uniform sampler2D surface_relief : repeat_enable, filter_linear_mipmap;
uniform sampler2D fractures : repeat_enable, filter_linear_mipmap;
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
    float pixel = length(fwidth(p));
    float fine = 1.-smoothstep(.022,.185,pixel);
    float relief = 1.-smoothstep(.045,.28,pixel);
    vec4 hill = texture(strokes,p*.0052);
    vec4 patch = texture(strokes,p*.024+.16);
    vec4 leaf = texture(strokes,p*.073+.023*hill.rg);
    vec4 grain = texture(strokes,p*vec2(.174,.147));
    vec4 litter = texture(strokes,p*.265+.023*leaf.rg);
    vec2 wear = texture(plots,p/span+.5).rg;

    // Broad areas follow the landform. The finer changes describe tufts
    // within a meadow, so the two scales stay legible as the camera recedes.
    float dry = smoothstep(.25,.77, dot(vec3(hill.r,patch.r,leaf.r),vec3(.51,.32,.17))
                + .33*(1.-slope) + .07*(hill.g-.5));
    float hay = smoothstep(.33,.69,patch.g*.42+leaf.r*.58+.16*(dry-.5));
    vec3 grass = COLOR.rgb * mix(vec3(.46,.77,.88),vec3(1.33,1.07,.79),dry);
    vec3 stubble = mix(vec3(.095,.148,.068),vec3(.378,.326,.122),hay);
    grass = mix(grass,stubble,.16+.19*dry);
    grass = mix(grass,grass*vec3(1.42,1.08,.76),season_mix.x*(.39+.54*hay));
    grass = mix(grass,vec3(.38,.227,.079),season_mix.y*(.43+.44*hay));
    float tufts = leaf.g-.5 + .52*(patch.g-.5);
    float stems = leaf.b-.449 + fine*(.53*(grain.b-.45)+.36*(litter.b-.45));
    grass *= .985 + .47*tufts + .62*stems + .27*(grain.g-.5);
    grass += vec3(.054,.044,.017)*smoothstep(.11,.33,tufts+.32*stems);

    // Dust fades into the turf in broken patches. Cool, sheltered edges
    // and bleached centres keep footpaths distinct from constructed roads.
    float grit = .88+.35*(grain.g-.5)+.27*(leaf.g-.5)+.18*(litter.a-.5);
    float path = smoothstep(.13,.95,wear.r+.54*tufts+.22*stems);
    float sun = .53*patch.g+.26*leaf.r+.21*wear.r;
    vec3 soil = mix(vec3(.128,.080,.046),vec3(.471,.338,.205),sun)*grit;
    vec3 land = mix(grass,soil,path);

    float bare = (1.-slope)*2.08 + smoothstep(19.,37.,ground.y)*.6;
    float rock = smoothstep(.39,.84,bare+.46*(leaf.r-.5)+.31*(patch.g-.5));
    vec3 shale = mix(vec3(.132,.143,.153),vec3(.415,.366,.286),.62*patch.r+.38*leaf.g);
    // Expose rock as the ground approaches the simulation's walking limit.
    rock = max(rock, 1. - smoothstep(cliff_up - .035, cliff_up + .04, slope));
    land = mix(land,shale*grit,rock);

    // Wind ripples run along the actual tideline. Darker, damp sand carries
    // a narrow band of washed gravel above the foam.
    float shore = ground.y+.46*(patch.g-.5)+.27*(leaf.r-.5);
    float beach = 1.-smoothstep(.94,2.91,shore);
    float wet = 1.-smoothstep(.05,.67,shore+.19*(grain.g-.5));
    float shingle = 1.-smoothstep(.015,.39,abs(shore-.74+.14*(leaf.g-.5)));
    float ripple = sin(ground.y*24.+3.1*patch.r+2.7*leaf.r+grain.g);
    vec3 sand = mix(vec3(.179,.148,.105),vec3(.708,.543,.339),smoothstep(.02,1.43,shore));
    sand *= (1.+.067*ripple*fine+.17*(grain.a-.5)-.26*shingle);
    land = mix(land,sand*(.37+.68*grit),beach);

    float snow = smoothstep(.32,.78,season_mix.z+.4*(patch.g-.5)+.33*(hill.g-.5)-.45*path-.62*beach-.26*rock);
    vec2 detail = ((grain.rg-.5)*.274+(leaf.ga-.5)*.15+(litter.gb-.47)*.195)*relief;
    if (fine_ground) {
        vec4 gravel = texture(surface_relief,p*.125+.006*(leaf.gr-.5)+.021*patch.rg);
        // The same cut stone field breaks up both compacted ground and
        // exposed slopes. The projection follows the grade off level ground.
        vec2 bed = p*vec2(.143,.189)+ground.y*vec2(.041,.093);
        vec4 rock_face = texture(fractures,bed+.008*(leaf.rg-.5));
        float clasts = smoothstep(.24,.69,grain.g*.42+patch.g*.38+leaf.r*.2);
        float stone = clamp(.84*path*clasts+.88*rock+.43*shingle,0.,1.)*relief;
        vec3 facet = mix(vec3(.188,.152,.114),vec3(.454,.43,.364),rock_face.a);
        facet *= (1.-.73*rock_face.b)*grit;
        land = mix(land,facet,stone);
        detail += (rock_face.rg-.5)*stone*1.55;
        float exposed = clamp(.16+.85*path+.49*rock+.31*beach+.87*shingle,0.,1.);
        float chips = smoothstep(.18,.77,gravel.b)*exposed*relief;
        land = mix(land,mix(vec3(.147,.107,.061),vec3(.515,.457,.356),gravel.b),chips*.77);
        detail += (gravel.rg-.5)*relief*(.39+exposed);
        vec3 leaf_litter = mix(vec3(.344,.256,.071),vec3(.56,.195,.049),season_mix.y);
        land = mix(land,leaf_litter,gravel.a*.61*(1.-beach)*(1.-rock)*relief);
        float lap = smoothstep(.34,.87,leaf.g*.6+grain.r*.4+.16*sin(season_time*1.83+p.x*.72));
        land = mix(land,vec3(.52,.68,.624),(1.-smoothstep(.08,.168,ground.y))*lap*beach);
    }
    land = mix(land,vec3(.531,.625,.699)*(.81+.24*grain.g),snow);
    NORMAL = normalize(NORMAL+mat3(VIEW_MATRIX)*vec3(detail.x,0.,detail.y)*(1.-.72*snow));
    float cloud = texture(strokes,p*.0037+season_time*vec2(.003,.0016)).r;
    ALBEDO = land*mix(.79,1.13,smoothstep(.24,.73,cloud+.065*hill.g))*(1.-.69*wear.g);
    EMISSION = ALBEDO*vec3(.018,.031,.049)*night;
    ROUGHNESS = mix(.945-.11*rock,.38,wet);
    SPECULAR = .16 + wet*.28;
}

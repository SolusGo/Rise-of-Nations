shader_type spatial;
uniform sampler2D strokes : repeat_enable, filter_linear_mipmap;
uniform float window_night = 0.;
uniform float snowpack = 0.;
varying float slope_up;
varying vec3 local;
varying vec3 side;
void vertex() {
    local = VERTEX;
    side = abs(NORMAL);
    slope_up = NORMAL.y;
}
// Fade seams before individual courses become subpixel.
float seam(vec2 coord, float width, vec2 pixel) {
    vec2 d = abs(fract(coord + .5)-.5);
    vec2 aa = smoothstep(vec2(width), vec2(width)+clamp(pixel,vec2(.0001),vec2(.28)), d);
    return (1.-aa.x*aa.y) * (1.-smoothstep(.22,.72,max(pixel.x,pixel.y)));
}
void fragment() {
    vec2 face = vec2(mix(local.z,local.x,step(side.x,side.z)),local.y);
    vec2 wall = mix(face,local.xz,step(.97,side.y));
    vec2 tile = vec2(face.x*3.56,local.y * 5.7);
    vec2 course = wall * vec2(1.65,3.85);
    vec2 plank = wall * vec2(.52,4.5);
    vec2 tile_px = fwidth(tile), row_px = fwidth(course), board_px = fwidth(plank);
    vec4 wear = texture(strokes, (wall + MODEL_MATRIX[3].xz)*.134);
    vec3 base = COLOR.rgb;
    vec2 patch_uv = wall * vec2(.32,.39) + MODEL_MATRIX[3].xz*.17;
    vec4 grit = texture(strokes,patch_uv);
    float pixels = length(fwidth(wall));
    float close_up = 1.-smoothstep(.028,.178,pixels);
    vec2 bump = vec2(0.);
    vec3 axis = mix(vec3(0.,0.,1.),vec3(1.,0.,0.),step(side.x,side.z));
    vec3 rise = vec3(0.,1.,0.);
    if (side.y > .97) {
        axis = vec3(1.,0.,0.);
        rise = vec3(0.,0.,1.);
    }
    float metal = 0.;
    // Wall-relative height comes from the existing second UV component.
    // Contact shade remains attached to each sill and storey as it rotates.
    float eaves = smoothstep(.71,.995,UV.y)*(1.-side.y);
    float footing = 1.-smoothstep(.03,.76,local.y+.19*(wear.r-.5));
    float shade = (.81+wear.g*.26+wear.a*.105)*(1.-.34*footing-.36*eaves);
    float sheen = 0.;
    vec3 glow = vec3(0.);
    if (UV.x > 7.5) {
        // Foliage grows against the wall and receives a little sky fill.
        shade = .93+.23*wear.g;
        base = mix(base,base*vec3(1.45,.84,.68),snowpack*.53);
        glow = base*.092;
        sheen = .22;
    } else if (UV.x > 6.5) {
        // Awnings have a fine, sun-bleached weave.
        vec4 linen = texture(strokes,local.xz*vec2(.31,.17));
        shade = (.74+.18*linen.g+.09*linen.b)*(.91+.09*wear.r);
        float thread = .5 + .5*cos(local.x*72.)*cos(local.z*81.);
        shade *= 1.+(.07*(thread-.5)+.15*(linen.b-.5))*close_up;
        base = mix(base,vec3(.38,.255,.142),.14);
        sheen = .09;
    } else if (UV.x > 5.5) {
        // Close roofs carry their own curved normals and underlaps. Keep
        // staining in roof space. A joint does not move when the sun moves.
        vec4 clay = texture(strokes,local.xz*.12+local.y*vec2(.124,.021));
        float heat = smoothstep(.22,.77,clay.r*.51+wear.g*.27+grit.r*.22);
        float moss = (1.-smoothstep(.19,.435,heat))*smoothstep(.31,.74,grit.g);
        base *= mix(vec3(.76,.79,.85),vec3(1.22,1.14,1.04),heat);
        base = mix(base,vec3(.092,.114,.048),moss*.61*smoothstep(.17,.68,slope_up));
        shade *= .92+.16*clay.g+(.28*(grit.g-.5)+.16*(grit.b-.45))*close_up;
        if (side.y < .15) {
            vec2 lath = wall*vec2(5.12,.84);
            float gap = seam(lath,.016,fwidth(lath));
            float board = fract(floor(lath.x)*.618);
            shade *= .98-.38*gap+.21*(board-.5);
            base = mix(base,vec3(.209,.113,.052),.38);
            bump.x += sign(fract(lath.x)-.5)*gap*.24;
        }
        bump += (grit.ga-.5)*.21;
        sheen = .27+.21*clay.g-.13*moss;
    } else if (UV.x > 4.5) {
        vec2 panes = wall * vec2(1.44,.91);
        float pane = fract(dot(floor(panes)+MODEL_MATRIX[3].xz,vec2(.731,.413)));
        float mullion = seam(panes,.025,fwidth(panes));
        float sky = smoothstep(.12,.91,abs(dot(NORMAL,VIEW)));
        shade = (.72+.53*pane+.46*sky)*(1.-.83*mullion);
        float glint = pow(1.-clamp(abs(dot(NORMAL,VIEW)),0.,1.),3.);
        base = mix(base,vec3(.28,.445,.535),(.11+.25*glint+.055*pane)*(1.-window_night)*(1.-mullion));
        vec3 reflection = mat3(INV_VIEW_MATRIX)*reflect(-VIEW,NORMAL);
        float horizon = smoothstep(-.38,.43,reflection.y+.18*(wear.r-.5)+.28*(pane-.5)+.41*UV.y);
        float stripes = smoothstep(.34,.74,fract(panes.y)*.69+grit.r*.32);
        vec3 glass = mix(vec3(.033,.059,.074),vec3(.283,.484,.578),horizon);
        glass *= .61+.46*stripes+.24*pane;
        glass += vec3(.137,.17,.19)*smoothstep(.57,.94,UV.y)*(.5+grit.r);
        base = mix(base,glass,(1.-mullion)*(.42+.28*glint)*(1.-window_night));
        sheen = .89;
        metal = .11;
        glow = vec3(1.,.52,.165)*window_night*step(.53,pane)*(1.-mullion)*(.27+.56*pane);
    } else if (UV.x > 3.5) {
        float angle = atan(local.z,local.x);
        // Reed bundles follow the cone and overlap the tier below.
        // Eight full repeats around the eaves keep the seam closed.
        vec4 straw = texture(strokes,vec2(angle*1.27324,local.y*.054));
        float cords = sin(angle*97.+wear.r*.63);
        float lod = 1.-smoothstep(.15,.73,max(tile_px.x,tile_px.y));
        shade = (.63+straw.g*.58+wear.g*.22+cords*.087*lod)*(.89+.19*straw.r);
        shade *= 1.-.38*smoothstep(.54,.95,UV.y);
        base *= mix(vec3(.89,.91,.85),vec3(1.23,1.125,.83),grit.r);
        bump.x += (straw.g-.5)*.34*lod;
    } else if (UV.x > 2.5) {
        // Staggered stone courses. Slightly different lengths, worn
        // edges and mineral inclusions prevent a regular printed grid.
        course += (grit.gr-.5)*vec2(.113,.147)*close_up;
        float row = floor(course.y);
        float offset = fract(row*.38197);
        course.x = course.x*(.84+.29*offset)+.5*mod(row,2.)+.31*offset;
        float brick = fract(47.613*fract(dot(floor(course),vec2(.0671,.0537))));
        float joint = seam(course,.014,row_px);
        vec2 relief = fract(course)-.5;
        float fine = 1.-smoothstep(.17,.56,max(row_px.x,row_px.y));
        vec2 margin = abs(relief);
        vec2 bevel = smoothstep(vec2(.39,.29),vec2(.495,.475),margin);
        float corner = smoothstep(.34,.49,dot(margin,margin));
        float chips = smoothstep(.39,.76,grit.g*.7+wear.r*.3);
        float pit = smoothstep(.56,.93,grit.a+.36*margin.x);
        shade *= .77+.31*brick-.32*joint+relief.y*bevel.y*.42*fine;
        shade *= 1.+close_up*(.28*(chips-.38)-.31*corner-.14*pit+.22*(grit.b-.43));
        base *= mix(vec3(1.06,.965,.881),vec3(.86,.966,1.1),brick);
        base = mix(base,vec3(.28,.245,.192),joint*.39);
        base *= 1.-.21*(1.-smoothstep(.29,1.43,local.y+.43*(wear.r-.54)));
        bump += (sign(relief)*bevel*.46+(grit.gb-.5)*.31)*fine;
        sheen = .07+.15*chips;
    } else if (UV.x > 1.5) {
        // Curved fired tiles, overlapping the row below.
        if (side.y > .18) {
            tile.x += .5 * mod(floor(tile.y),2.);
            float roll = sin(fract(tile.x)*3.14159);
            float tone = fract(35.71 * fract(dot(floor(tile),vec2(.0733,.0613))));
            float relief = 1.-smoothstep(.20,.75,max(tile_px.x,tile_px.y));
            float crown = fract(tile.x)-.5;
            shade *= .94+(.27*roll+.22*tone-.15-.265*fract(tile.y))*relief;
            shade *= 1.-.36*seam(tile,.008,tile_px);
            bump.x += .77*crown*relief;
            base *= mix(vec3(.87,.86,.87),vec3(1.16,1.115,1.06),grit.r);
            sheen = .21;
        } else {
            shade *= .86;
        }
    } else if (UV.x > .5) {
        float grain = texture(strokes, wall*vec2(.033,.54)+.023*wear.r).g;
        float joinery = seam(plank,.021,board_px);
        vec2 knots = vec2(wall.x*1.28,wall.y*4.5);
        knots.x += fract(floor(plank.y)*.367);
        float knot = length((fract(knots)-vec2(.39,.61))*vec2(1.53,.83));
        float curl = .5+.5*sin(150.*wall.y+3.*sin(2.55*wall.x)+grain*8.+4.*exp(-8.*knot));
        shade *= .64+.32*wear.r+.37*grain-.42*joinery+.115*fract(floor(plank.y)*.73);
        shade *= 1.+close_up*(.17*(curl-.5)-.26*(1.-smoothstep(.025,.11,knot)));
        bump.y += .22*sign(fract(plank.y)-.5)*joinery;
        bump += vec2(grit.g-.5,grain-.5)*.24;
        sheen = .12;
    } else {
        // Narrow vertical timbers, door frames, bronze and painted trim.
        float fibre = texture(strokes,face*vec2(.49,.043)+wear.r*.022).g;
        float wash = smoothstep(.31,.72,base.r)*smoothstep(.18,.49,base.b);
        shade *= .935+(.41*(fibre-.43)+.21*(grit.b-.45))*close_up-.13*wash;
        base *= mix(vec3(1.),vec3(1.,.953,.857),wash);
        bump.x += .22*(fibre-.5)*wash;
        if (base.r > base.b*1.58 && base.g > base.b*1.5 && base.r > .41) {
            metal = .28;
            sheen = .64;
        } else if (base.r > base.b*1.32) {
            bump.x += (fibre-.5)*.16;
            sheen = .1;
        }
    }
    // Snow collects on upward-facing surfaces above the foundations.
    float roof = smoothstep(.34,.89,slope_up) * smoothstep(.77,1.65,local.y);
    float cap = roof * smoothstep(.28,.96,snowpack + .51*(wear.r-.48));
    sheen *= 1.-cap;
    ALBEDO = mix(base * shade, vec3(.57,.656,.745)*(.80+.29*wear.g),cap*.92);
    vec3 grain_normal = mat3(VIEW_MATRIX) * mat3(MODEL_MATRIX) * (axis*bump.x+rise*bump.y);
    NORMAL = normalize(NORMAL + grain_normal*close_up*(1.-cap));
    METALLIC = metal*(1.-cap);
    EMISSION = glow;
    ROUGHNESS = mix(.84,.21,sheen);
    SPECULAR = mix(.2,.76,sheen);
}

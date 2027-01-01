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
    vec2 aa = smoothstep(vec2(width), vec2(width)+min(pixel,vec2(.28)), d);
    return (1.-aa.x*aa.y) * (1.-smoothstep(.22,.72,max(pixel.x,pixel.y)));
}
void fragment() {
    vec2 face = vec2(mix(local.z,local.x,step(side.x,side.z)),local.y);
    vec2 wall = mix(face,local.xz,step(.97,side.y));
    vec2 tile = vec2(face.x*3.85,local.y * 5.7);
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
    float shade = (.83 + wear.g*.24 + wear.a*.10) * mix(.64,1.,smoothstep(0.,.68,local.y));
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
        // The high-detail roof already has geometric joints. Temper
        // the clay with fine grit, pale flecks and rain-darkened bands.
        vec4 dust = texture(strokes,local.xz*.087+local.y*vec2(.037,.019));
        float age = smoothstep(.23,.68,dust.r*.59+wear.g*.41);
        base *= mix(vec3(.84,.86,.89),vec3(1.24,1.16,1.09),age);
        shade *= .88+.18*dust.g+.085*(dust.a-.5);
        float fired = smoothstep(.22,.74,wear.g*.30+grit.r*.41+dust.r*.29);
        vec4 fleck = texture(strokes,local.xz*.43+local.y*.027);
        float moss = (1.-smoothstep(.18,.415,fired)) * smoothstep(.35,.72,fleck.r);
        float slip = smoothstep(.19,.62,abs(slope_up));
        base *= mix(vec3(.69,.70,.739),vec3(1.24,1.16,1.06),fired);
        base = mix(base,vec3(.104,.123,.058),.54*moss*slip);
        shade *= .956 + close_up*(.19*(fleck.g-.42)+.127*(fleck.b-.41));
        if (side.y < .15) {
            vec2 lath = wall*vec2(4.85,.94);
            shade *= .93-.34*seam(lath,.015,fwidth(lath));
            base = mix(base,vec3(.137,.072,.041),.41);
        }
        bump += (fleck.gr-.5)*.31;
        sheen = .21+.12*dust.g-.11*moss;
    } else if (UV.x > 4.5) {
        vec2 panes = wall * vec2(1.44,.91);
        float pane = fract(sin(dot(floor(panes)+MODEL_MATRIX[3].xz, vec2(74.51,38.31))) * 2841.);
        float mullion = seam(panes,.025,fwidth(panes));
        float sky = smoothstep(.12,.91,abs(dot(NORMAL,VIEW)));
        shade = (.72+.53*pane+.46*sky)*(1.-.83*mullion);
        float glint = pow(1.-clamp(abs(dot(NORMAL,VIEW)),0.,1.),3.);
        base = mix(base,vec3(.28,.445,.535),(.11+.25*glint+.055*pane)*(1.-window_night)*(1.-mullion));
        vec3 reflection = mat3(INV_VIEW_MATRIX)*reflect(-VIEW,NORMAL);
        float horizon = smoothstep(-.49,.43,reflection.y + .19*(wear.r-.5)+.24*(pane-.5));
        float stripes = smoothstep(.34,.74,fract(panes.y)*.69+grit.r*.32);
        vec3 glass = mix(vec3(.033,.059,.074),vec3(.283,.484,.578),horizon);
        glass *= .61+.46*stripes+.24*pane;
        base = mix(base,glass,(1.-mullion)*(.34+.28*glint)*(1.-window_night));
        sheen = .89;
        metal = .11;
        glow = vec3(1.,.52,.165)*window_night*step(.53,pane)*(1.-mullion)*(.27+.56*pane);
    } else if (UV.x > 3.5) {
        float angle = atan(local.z,local.x);
        float straw = texture(strokes,vec2(angle*1.27324,local.y*.042)).g;
        float cords = sin(angle*97.+wear.r*.63);
        float lod = 1.-smoothstep(.07,.42,max(tile_px.x,tile_px.y));
        shade = (.61+straw*.65+wear.g*.18+cords*.094*lod)*(.88+.17*wear.r);
        base *= vec3(1.18,1.06,.81);
    } else if (UV.x > 2.5) {
        // Lime mortar, in staggered courses on the plinths and walls.
        course += (grit.gr-.5)*.082*close_up;
        course.x += .5 * mod(floor(course.y),2.);
        course.x += .14 * sin(31.*floor(course.y));
        float brick = fract(47.613 * fract(dot(floor(course),vec2(.0671,.0537))));
        float joint = seam(course,.017,row_px);
        float edge = seam(course,.05,row_px)-joint;
        vec2 relief = fract(course);
        float inset = smoothstep(.03,.09,relief.y)*(1.-smoothstep(.90,.98,relief.y));
        float fine = 1.-smoothstep(.17,.56,max(row_px.x,row_px.y));
        vec2 margin = abs(relief-.5);
        vec2 bevel = smoothstep(vec2(.38,.30),vec2(.48,.465),margin);
        float corner = smoothstep(.37,.50,dot(margin,margin));
        float pitting = smoothstep(.25,.76,grit.g*.8+wear.r*.2);
        shade *= .76 + .29*brick - .245*joint + edge*(relief.y-.5)*.44 + fine*.09*inset;
        shade *= 1.+close_up*(.24*(pitting-.48)+.21*(grit.a-.5)-.21*corner);
        base = mix(base,vec3(.23,.194,.148),joint*.35);
        bump += (sign(relief-.5)*bevel*.39 + (grit.gb-.5)*.23)*fine;
        sheen = .06+.16*pitting;
        base *= mix(vec3(1.03,.97,.92),vec3(.90,.978,1.08),brick);
        base *= 1.-.13*(1.-smoothstep(.36,1.37,local.y+.31*wear.r));
    } else if (UV.x > 1.5) {
        // Curved fired tiles, overlapping the row below.
        if (side.y > .18) {
            tile.x += .5 * mod(floor(tile.y),2.);
            float roll = sin(fract(tile.x)*3.14159);
            float tone = fract(35.71 * fract(dot(floor(tile),vec2(.0733,.0613))));
            float relief = 1.-smoothstep(.20,.75,max(tile_px.x,tile_px.y));
            shade *= 1. + (.22 * roll + .24 * tone - .14 - .23*fract(tile.y))*relief;
            shade *= 1. - .39 * seam(tile,.008,tile_px);
        } else {
            shade *= .86;
        }
    } else if (UV.x > .5) {
        float grain = texture(strokes, wall*vec2(.033,.54)+.023*wear.r).g;
        float joinery = seam(plank,.021,board_px);
        vec2 knots = vec2(wall.x*1.28,wall.y*4.5);
        float knot = length((fract(knots)-vec2(.39,.61))*vec2(1.53,.83));
        float curl = .5+.5*sin(150.*wall.y+3.*sin(2.55*wall.x)+grain*8.+4.*exp(-8.*knot));
        shade *= .71+.29*wear.r+.31*grain-.41*joinery;
        shade *= 1.+close_up*(.09*(curl-.5)-.26*(1.-smoothstep(.025,.11,knot)));
        bump.y += .22*sign(fract(plank.y)-.5)*joinery;
        bump += vec2(grit.g-.5,grain-.5)*.24;
        sheen = .12;
    } else {
        // Narrow vertical timbers, door frames, bronze and painted trim.
        float fibre = texture(strokes,face*vec2(.49,.043)+wear.r*.022).g;
        shade *= .96+(.31*(fibre-.43)+.16*(grit.b-.45))*close_up;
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

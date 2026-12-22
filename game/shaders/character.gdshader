// Every character: colour, metal, roughness, glow and cloth sway come from the mesh, painted detail from noise in rest space.
shader_type spatial;
render_mode cull_back, diffuse_burley;
uniform sampler2D noise : repeat_enable, filter_linear_mipmap;
instance uniform float flash = 0.0;
instance uniform float ash = 0.0;       // 1 = dead and grey
instance uniform float wind = 0.3;      // how hard cloth streams behind
instance uniform vec4 aura = vec4(0.0); // rgb tint, a strength
varying vec3 rp; varying vec3 rn;
void vertex(){
  rp = CUSTOM0.xyz; rn = NORMAL;
  float sway = UV2.y;
  float t = TIME*2.6 + rp.x*3.0 + rp.y*4.0;
  VERTEX += vec3(sin(t)*0.05, abs(sin(t*0.7))*0.02, cos(t*1.3)*0.04)*sway*(0.4+wind) + vec3(0.0,0.10,-0.42)*sway*wind*sign(-rp.z+0.02);
}
float tri(vec3 p, vec3 n){ n = pow(abs(n), vec3(4.0)); n /= n.x+n.y+n.z;
  return texture(noise,p.yz).r*n.x + texture(noise,p.xz).r*n.y + texture(noise,p.xy).r*n.z; }
void fragment(){
  vec3 base = COLOR.rgb; float metal = UV.x, glow = max(UV2.x,0.0), hot = max(-UV2.x,0.0);
  float a = tri(rp*0.9, rn), b = tri(rp*3.1+0.4, rn);
  float s = clamp((a*0.6+b*0.4-0.5)*2.4+0.5, 0.0, 1.0); s = mix(s, floor(s*4.0+0.5)/4.0, 0.5);
  vec3 cool = base*vec3(0.55,0.5,0.72), warm = base*vec3(1.22,1.12,0.95);
  vec3 c = mix(cool, warm, s*0.75+0.12);
  // painted light from above, the way hand-painted textures carry it
  vec3 wn = (INV_VIEW_MATRIX*vec4(NORMAL,0.0)).xyz;
  c *= mix(0.66, 1.18, smoothstep(-0.8,0.9,wn.y));
  // painted metal: a sharp streak instead of a real reflection
  float ndv = clamp(dot(NORMAL,VIEW),0.0,1.0);
  float streak = smoothstep(0.55,0.8,sin(wn.y*5.0+wn.x*2.5+b*1.5)*0.5+0.5);
  c = mix(c, c*1.5+0.05, streak*metal*0.6);
  c = mix(c, vec3(dot(c,vec3(0.33)))*0.55, ash*0.8);
  ALBEDO = mix(c, vec3(1.0,0.9,0.85), flash*0.5);
  METALLIC = metal*0.45; ROUGHNESS = mix(UV.y, 0.95, ash); SPECULAR = 0.4;
  float rim = pow(1.0-ndv,3.5);
  float cr = hot>0.0 ? abs(tri(rp*0.16+0.7, rn)-0.5) : 1.0;
  float crack = ((1.0-smoothstep(0.0,0.03,cr))*4.0*(0.75+0.25*sin(TIME*2.0+rp.y)) + (1.0-smoothstep(0.0,0.11,cr))*0.35)*(1.0-ash);
  EMISSION = base*glow*(1.0-ash) + c*rim*0.55 + vec3(1.0,0.35,0.2)*flash*0.35 + vec3(1.0,0.2,0.02)*crack*hot + aura.rgb*aura.a*(rim*1.6+0.08);
}

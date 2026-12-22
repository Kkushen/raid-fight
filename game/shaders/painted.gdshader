// Shared hand-painted look: broad brush variation, darker toward the ground, warm light on top edges.
shader_type spatial;
render_mode cull_back;
uniform vec3 base : source_color = vec3(0.5);
uniform vec3 shade : source_color = vec3(0.15, 0.12, 0.2);
uniform vec3 light_tint : source_color = vec3(1.0, 0.85, 0.65);
uniform float brush_scale = 1.2;
uniform float brush = 0.35;
uniform float ground_fade = 0.0;
uniform float ground_height = 3.0;
uniform float rough = 0.75;
uniform float metal = 0.0;
uniform float rim = 0.25;
uniform vec3 glow : source_color = vec3(0.0);
uniform float glow_power = 0.0;
uniform float crack = 0.0; // 0 none, 1 molten cracks
uniform vec3 crack_color : source_color = vec3(1.0, 0.32, 0.05);
uniform float flash = 0.0;
uniform sampler2D noise : repeat_enable, filter_linear_mipmap;
varying vec3 lp; varying vec3 ln; varying float wy;
void vertex(){ lp = VERTEX; ln = NORMAL; wy = (MODEL_MATRIX * vec4(VERTEX,1.0)).y; }
float tri(vec3 p, vec3 n){ n = pow(abs(n), vec3(4.0)); n /= n.x+n.y+n.z;
  return texture(noise,p.yz).r*n.x + texture(noise,p.xz).r*n.y + texture(noise,p.xy).r*n.z; }
void fragment(){
  float a = tri(lp*brush_scale*0.13, ln), b = tri(lp*brush_scale*0.41+0.3, ln);
  float s = clamp((a*0.65+b*0.35-0.5)*2.2+0.5, 0.0, 1.0);
  s = mix(s, floor(s*4.0+0.5)/4.0, 0.45); // brushy steps
  vec3 c = mix(base, base*shade*2.2, brush*(1.0-s));
  c = mix(c, c*light_tint*1.25, brush*0.7*smoothstep(0.6,1.0,s));
  vec3 wn = (INV_VIEW_MATRIX*vec4(NORMAL,0.0)).xyz;
  c *= mix(0.78, 1.12, smoothstep(-0.6,0.9,wn.y));
  c = mix(c, c*shade, ground_fade*(1.0-smoothstep(0.0,ground_height,wy)));
  float cr = 0.0;
  if(crack>0.0){ float n1=tri(lp*brush_scale*0.09+0.7,ln); cr = (1.0-smoothstep(0.0,0.035,abs(n1-0.5)))*crack;
    float halo=(1.0-smoothstep(0.0,0.12,abs(n1-0.5)))*crack; EMISSION += crack_color*(cr*5.0*(0.75+0.25*sin(TIME*2.0+wy))+halo*0.35); }
  ALBEDO = mix(c, vec3(1.0), flash*0.6); ROUGHNESS = rough; METALLIC = metal;
  float f = pow(1.0-clamp(dot(NORMAL,VIEW),0.0,1.0),3.0);
  EMISSION += c*f*rim*light_tint + glow*glow_power + vec3(flash*0.5);
}

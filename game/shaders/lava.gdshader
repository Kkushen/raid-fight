shader_type spatial;
render_mode unshaded;
uniform sampler2D noise : repeat_enable, filter_linear_mipmap;
varying vec2 w;
void vertex(){ w=VERTEX.xz; }
void fragment(){
  vec2 f=vec2(TIME*0.004,TIME*0.002);
  float a=texture(noise,w*0.012+f).r, b=texture(noise,w*0.03-f*1.7+a*0.15).r;
  float v=abs(a*0.6+b*0.4-0.5)*2.0; float vein=1.0-smoothstep(0.0,0.22,v);
  vec3 c=mix(vec3(0.035,0.012,0.014),vec3(0.9,0.13,0.015),vein); c+=vec3(1.6,0.75,0.12)*pow(vein,5.0);
  ALBEDO=c*1.25*(1.0-smoothstep(60.0,150.0,length(w))*0.7);
}

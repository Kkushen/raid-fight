shader_type spatial;
render_mode unshaded;
uniform sampler2D noise : repeat_enable, filter_linear_mipmap;
uniform vec3 deep=vec3(0.035,0.012,0.014); uniform vec3 vein=vec3(0.45,0.05,0.008); uniform vec3 hot=vec3(1.3,0.42,0.05);
varying vec2 w;
void vertex(){ w=VERTEX.xz; }
void fragment(){
  vec2 f=vec2(TIME*0.004,TIME*0.002);
  float a=texture(noise,w*0.012+f).r, b=texture(noise,w*0.03-f*1.7+a*0.15).r;
  float v=abs(a*0.6+b*0.4-0.5)*2.0; float line=1.0-smoothstep(0.0,0.15,v);
  vec3 c=mix(deep,vein,line); c+=hot*pow(line,4.0);
  ALBEDO=c*0.8*(1.0-smoothstep(60.0,150.0,length(w))*0.7);
}

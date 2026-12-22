shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled;
uniform vec3 color:source_color=vec3(0.5,0.6,1.0); uniform float fade=1.0; uniform float jag=1.0;
uniform sampler2D noise:repeat_enable,filter_linear_mipmap;
void fragment(){
  float seed=floor(TIME*24.0)*0.137;
  float n=texture(noise,vec2(UV.y*0.7+seed,seed*1.7)).r-0.5, n2=texture(noise,vec2(UV.y*2.6-seed,seed)).r-0.5;
  float x=(UV.x-0.5)+ (n*0.9+n2*0.4)*jag*0.7*sin(UV.y*3.14159);
  float core=1.0-smoothstep(0.0,0.045,abs(x)), halo=pow(max(0.0,1.0-abs(x)*2.6),3.0);
  ALBEDO=color*(halo*0.8)+mix(color,vec3(1.0),0.7)*core*2.0; ALPHA=clamp(core+halo*0.6,0.0,1.0)*fade;
}

shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, shadows_disabled;
uniform vec3 color:source_color=vec3(0.4,0.7,1.0);
uniform sampler2D noise:repeat_enable,filter_linear_mipmap;
void fragment(){
  float f=pow(1.0-clamp(dot(NORMAL,VIEW),0.0,1.0),2.2);
  float n=texture(noise,UV*vec2(3.0,1.5)+vec2(TIME*0.05,-TIME*0.12)).r;
  float bands=smoothstep(0.03,0.0,abs(n-0.5));
  ALBEDO=color*(f*1.8+bands*0.7+0.05); ALPHA=clamp(f+bands*0.5+0.05,0.0,1.0);
}

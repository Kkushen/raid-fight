shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled;
uniform vec3 color:source_color=vec3(1.0,0.4,0.1); uniform float t=0.0;
uniform sampler2D noise:repeat_enable,filter_linear_mipmap;
void fragment(){
  vec2 p=UV*2.0-1.0; float r=length(p), front=sqrt(t);
  float n=texture(noise,p*0.8).r;
  float band=smoothstep(front-0.13-n*0.06,front,r)*(1.0-smoothstep(front,front+0.02,r));
  ALBEDO=color*(band*1.1+pow(band,6.0)*1.5); ALPHA=band*(1.0-t)*0.75*step(r,1.0);
}

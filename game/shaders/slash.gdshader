shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled;
uniform vec3 color:source_color=vec3(1.0,0.8,0.6); uniform float t=0.0; uniform float side=1.0;
void fragment(){
  vec2 p=UV*2.0-1.0; p.x*=side; float r=length(p), a=atan(p.x,p.y); // 0 is straight ahead
  float head=mix(-1.9,1.9,t*1.5);
  float tail=smoothstep(head-1.7,head,a)*step(a,head);
  float ring=smoothstep(0.58,0.86,r)*(1.0-smoothstep(0.88,0.95,r));
  float v=tail*ring*(1.0-smoothstep(0.65,1.0,t));
  ALBEDO=mix(color,vec3(1.0),v*0.5)*1.6; ALPHA=clamp(v,0.0,1.0);
}

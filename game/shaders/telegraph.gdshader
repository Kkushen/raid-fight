// Danger area on the ground: a bright rim, a filling core, flowing embers.
shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled;
uniform float fill=0.0; uniform float half_angle=4.0; uniform float burning=0.0; uniform float fade=1.0;
uniform vec3 color:source_color=vec3(1.0,0.25,0.04);
uniform sampler2D noise:repeat_enable,filter_linear_mipmap;
void fragment(){
  vec2 p=UV*2.0-1.0; float r=length(p); float a=abs(atan(p.x,p.y));
  float inside=step(r,1.0)*step(a,half_angle);
  float side=half_angle<3.2? (half_angle-a)*r : 1.0;
  float rim=max(1.0-smoothstep(0.0,0.05,1.0-r),1.0-smoothstep(0.0,0.035,side));
  float n=texture(noise,p*0.6+vec2(0.0,-TIME*0.08)).r, n2=texture(noise,p*1.3+TIME*0.05).r;
  float front=smoothstep(fill,fill-0.04,r);
  float edge=(1.0-smoothstep(0.0,0.06,abs(r-fill)))*step(0.01,fill);
  float tele=0.10+front*(0.16+0.25*n)+edge*0.7+rim*1.1;
  float fire=smoothstep(0.45,0.95,n*0.6+n2*0.55+(1.0-r)*0.18)*(1.0-smoothstep(0.75,1.0,r));
  ALBEDO=mix(color*tele, mix(vec3(0.5,0.05,0.0),vec3(1.0,0.32,0.03),fire*fire)*(fire*0.42+0.08), burning)*1.4;
  ALPHA=inside*fade*mix(clamp(tele,0.0,1.0),clamp(fire+0.15,0.0,1.0),burning);
}

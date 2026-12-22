// Danger area on the ground: a bright rim, a filling core, then fire. Shapes: 0 circle, 1 cone, 2 ring, 3 line.
shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled;
uniform int shape=0; uniform float fill=0.0; uniform float half_angle=4.0; uniform float inner=0.0; uniform float burning=0.0; uniform float fade=1.0; uniform float soak=0.0; uniform int gaps=0; uniform float gap_half=0.0;
uniform float arena=100.0; // nothing is drawn beyond the edge of the arena
uniform vec3 color=vec3(1.0,0.25,0.04);
uniform sampler2D noise:repeat_enable,filter_linear_mipmap;
varying vec2 w;
void vertex(){ w=(MODEL_MATRIX*vec4(VERTEX,1.0)).xz; }
void fragment(){
  vec2 p=UV*2.0-1.0; float r=length(p), a=abs(atan(p.x,p.y)), inside=1.0, rim=0.0, d=r;
  if(shape==3){ d=UV.y; rim=1.0-smoothstep(0.0,0.14,1.0-abs(p.x)); }
  else {
    inside=step(r,1.0); rim=1.0-smoothstep(0.0,0.05,1.0-r);
    if(shape==1){ inside*=step(a,half_angle); rim=max(rim,1.0-smoothstep(0.0,0.035,(half_angle-a)*r)); }
    if(shape==2){ inside*=step(inner,r); rim=max(rim,1.0-smoothstep(0.0,0.05,r-inner)); d=(r-inner)/max(0.01,1.0-inner);
      if(gaps>0){ float s=TAU/float(gaps); float g=abs(mod(atan(p.x,p.y)+s*0.5,s)-s*0.5); inside*=step(gap_half,g); rim=max(rim,1.0-smoothstep(0.0,0.06,(g-gap_half)*r)); } }
  }
  float n=texture(noise,w*0.12+vec2(0.0,-TIME*0.08)).r, n2=texture(noise,w*0.3+TIME*0.05).r;
  float front=smoothstep(fill,fill-0.04,d);
  float line=(1.0-smoothstep(0.0,0.06,abs(d-fill)))*step(0.01,fill)*step(fill,0.99);
  float tele=0.10+front*(0.14+0.22*n)+line*0.7+rim*1.0;
  float arrows=smoothstep(0.75,0.95,fract(-r*3.0-TIME*0.8))*soak*0.35; // soak zones pull you in
  tele+=arrows;
  float fire=smoothstep(0.45,0.95,n*0.6+n2*0.55+(1.0-min(d,1.0))*0.18);
  vec3 burn=mix(color*0.12,color,fire*fire)*(fire*0.5+0.1)+color*rim*0.25;
  ALBEDO=mix(color*tele,burn,burning)*1.3;
  ALPHA=inside*step(length(w),arena)*fade*mix(clamp(tele,0.0,1.0),clamp(fire+0.15,0.0,1.0),burning);
}

shader_type spatial;
uniform sampler2D noise : repeat_enable, filter_linear_mipmap;
uniform vec3 dark=vec3(0.085,0.078,0.1); uniform vec3 pale=vec3(0.155,0.135,0.14); uniform vec3 inlay=vec3(0.3,0.18,0.07); uniform vec3 heat=vec3(1.0,0.28,0.04); uniform float edge=20.4;
varying vec2 w;
void vertex(){ w = VERTEX.xz; }
float h1(vec2 p){ return fract(sin(dot(p,vec2(41.3,289.1)))*45758.5); }
void fragment(){
  float r=length(w), ang=atan(w.y,w.x)/TAU+0.5;
  float wob=(texture(noise,w*0.07).r-0.5)*0.35;
  float ringw=2.35, rr=(r+wob)/ringw, ring=floor(rr), fr=fract(rr);
  float count=max(6.0,floor((ring+0.5)*TAU*ringw/3.0));
  float aa=ang*count+h1(vec2(ring,3.0)), id=floor(aa), fa=fract(aa);
  float arc=(ring+0.5)*ringw*TAU/count;
  float seamd=min(min(fr,1.0-fr)*ringw, min(fa,1.0-fa)*arc);
  float chip=texture(noise,w*0.35).r; 
  float gap=smoothstep(0.015,0.05+chip*0.06,seamd);
  float bev=1.0-smoothstep(0.05,0.2,seamd);
  float t=h1(vec2(id,ring));
  vec3 stone=mix(dark,pale,t);
  float n=texture(noise,w*0.11+t).r, n2=texture(noise,w*0.5).r;
  float s=clamp((n*0.6+n2*0.4-0.5)*2.4+0.5,0.0,1.0); s=mix(s,floor(s*4.0+0.5)/4.0,0.4);
  stone*=mix(0.62,1.25,s);
  stone=mix(stone,stone*1.5+vec3(0.03,0.015,0.0),bev*gap*0.55);
  // carved ring and sigil spokes
  float carve=(1.0-smoothstep(0.05,0.12,abs(r-7.05)))+(1.0-smoothstep(0.05,0.12,abs(r-7.55)));
  float spokes=(1.0-smoothstep(0.04,0.1,abs(fract(ang*12.0)-0.5)*TAU*r/12.0))*step(7.05,r)*step(r,7.55);
  carve=clamp(carve+spokes,0.0,1.0);
  stone=mix(stone,inlay*(0.6+s*0.6),carve*0.8);
  // heat creeping in from the edge
  float cr=texture(noise,w*0.045+0.2).r; float hot=smoothstep(edge*0.55,edge*0.98,r);
  float crk=(1.0-smoothstep(0.0,0.012*hot+0.0001,abs(cr-0.5)))*hot;
  float seam=(1.0-gap)*smoothstep(edge*0.8,edge*0.98,r+chip*3.0);
  ALBEDO=mix(vec3(0.035,0.03,0.045),stone,gap)*mix(1.0,0.55,hot);
  EMISSION=heat*(crk*1.8+seam*0.9)*(0.8+0.2*sin(TIME*1.5+r));
  ROUGHNESS=mix(0.55,0.9,s); METALLIC=carve*0.5; SPECULAR=0.35;
  float e=0.02; vec2 px=vec2(texture(noise,(w+vec2(e,0))*0.5).r-n2, texture(noise,(w+vec2(0,e))*0.5).r-n2);
  NORMAL=normalize(NORMAL+(VIEW_MATRIX*vec4(-px.x*1.6,0.0,-px.y*1.6,0.0)).xyz);
}

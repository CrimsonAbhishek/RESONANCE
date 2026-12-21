// One sample along a clockwise track. The four boundaries meet at the same
// arc coordinate. Dimensions are device-independent, so DPI stays in WPF.
sampler2D ribbon : register(s0);
float2 size : register(c0);
float2 widths : register(c1); // core, bloom
float2 diffusion : register(c2); // spread, intensity
float4 enabled : register(c3);
float4 region : register(c4);
float4 main(float2 uv : TEXCOORD) : COLOR {
    uv=uv*region.xy+region.zw;
    float2 xy=uv*2-1;
    float2 v=abs(xy);
    float2 edge=(1-v)*size*.5;
    float d=min(edge.x,edge.y);
    float2 q=(xy/max(.001,max(v.x,v.y))+1)*.5;
    float halfLength=size.x+size.y;
    float top=q.x*size.x;
    float right=size.x+q.y*size.y;
    float horizontal=xy.y<0?top:halfLength+size.x-top;
    float vertical=xy.x>0?right:2*halfLength-q.y*size.y;
    float t=(v.y>=v.x?horizontal:vertical)/ (2*halfLength);
    float mask=(edge.y<=edge.x?(xy.y<0?enabled.x:enabled.z):(xy.x>0?enabled.y:enabled.w));
    float4 c=tex2D(ribbon,float2((t*511+.5)/512,.5));
    float core=saturate(widths.x+.5-d);
    float z=max(0,d-widths.x);
    float bloom=widths.y/(widths.y+z*2+.001);
    float mist=diffusion.x/(diffusion.x+z*1.6+.001);
    float falloff=saturate(core*.87+.52*bloom*bloom+.145*mist*mist);
    c.rgb=lerp(c.rgb,c.aaa,.32*core);
    return c*(mask*falloff*diffusion.y);
}

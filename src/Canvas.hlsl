// One continuous, time-warped light field. The two rows of the palette
// are authored in perceptual space from the current album; no fixed hue.
sampler2D terrain : register(s0);
sampler2D pigments : register(s1);
float4 wave : register(c0);
float4 flow : register(c1);
float4 light : register(c2);
float4 detail : register(c3);
float4 main(float2 uv:TEXCOORD):COLOR {
    float2 p=(uv-.5)*detail.xy;
    float3 a=tex2D(terrain,.5+p*.52+wave.xy).rgb-.5;
    float2 warp = a.xy * flow.z;
    float3 b=tex2D(terrain,.5+p*.51+warp+wave.zw).rgb-.5;
    float2 q=p+warp*.57+b.yz*flow.w;
    q+=float2(b.x*a.y,-b.z*a.x)*(.50+flow.w);
    float3 fine=tex2D(terrain,.5+p*.53+warp*.49+flow.xy).rgb-.5;
    // Long oblique folds. The haze below and the high, raking light
    // use different advected coordinates for parallax.
    float slope=q.y+.48*q.x+fine.b*.22;
    float f=abs(slope+fine.g*.64+light.w);
    float shoulder=saturate(1-f*detail.z);
    float energy=dot(float3(a.z,b.x,fine.r),float3(.76,.64,.67));
    float veil=saturate(b.y*.72+a.x*.63-q.y*.91+.34);
    float value=.408+energy*.70+shoulder*shoulder*.37;
    float secondary=.35+q.x*.81-q.y*.39+b.b*.76+fine.b*.38+veil*.3;
    float3 ink=tex2D(pigments,float2(saturate(value)*.991+.004,saturate(secondary)*.5+.25)).rgb;
    float vignette=1-.30*dot(p,p);
    float bloom=shoulder*shoulder*light.y;
    float grain=(frac(dot(uv,detail.ww*float2(189.17,473.23)))-.5)*.006;
    return float4(ink*((light.x+bloom)*vignette)+light.z+grain,1);
}

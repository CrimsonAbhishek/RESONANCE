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
#if defined(STYLE_Liquid)
    // Nested tides with a soft meniscus where the pigments meet.
    float tide=q.y+q.x*q.x*.72+a.z*.46+fine.g*.35+light.w;
    float shoulder=saturate(1-abs(tide)*detail.z*1.4);
    float value=.48-tide*.52+b.x*.63+shoulder*shoulder*.28;
    float secondary=.5+q.x+fine.r*.9-b.g*.86;
#elif defined(STYLE_Atmosphere)
    // Light through an oblique bank of mist.
    float sky=q.x*.71+q.y+fine.b*.2;
    float shoulder=saturate(1-abs(sky+.18+light.w)*detail.z*.81);
    float value=.38+.39*shoulder-.38*p.y+.58*a.b+.45*fine.g;
    float secondary=.49+.91*sky+fine.r*.5+b.b;
#elif defined(STYLE_Chromatic)
    // Two crossing silk folds, saturated in the valleys.
    float fold=q.x-q.y*.51+b.r*.76+light.w;
    float shoulder=saturate(1-abs(fold)*detail.z*1.55);
    float value=.32+.41*shoulder+.48*abs(q.y)+fine.g*.82+a.b*.43;
    float secondary=.5-1.84*fold+fine.r*.91+q.y*.76;
#elif defined(STYLE_Nocturne)
    // A low horizon of reflected light and a dark canopy.
    float rim=q.y*.65-.14+fine.g*.19+light.w*.6;
    float shoulder=saturate(1-abs(rim)*detail.z*2);
    float value=.24+a.z*.35+b.x*.41+shoulder*shoulder*.33+fine.r*.25;
    float secondary=.57+q.x*.74+rim*.84;
#else
    // Long oblique folds. The haze below and the high, raking light
    // use different advected coordinates for parallax.
    float slope=q.y+.48*q.x+fine.b*.22;
    float f=abs(slope+fine.g*.64+light.w);
    float shoulder=saturate(1-f*detail.z);
    float energy=dot(float3(a.z,b.x,fine.r),float3(.76,.64,.67));
    float veil=saturate(b.y*.72+a.x*.63-q.y*.91+.34);
    float value=.408+energy*.70+shoulder*shoulder*.37;
    float secondary=.35+q.x*.81-q.y*.39+b.b*.76+fine.b*.38+veil*.3;
#endif
    float3 ink=tex2D(pigments,float2(saturate(value)*.991+.004,saturate(secondary)*.5+.25)).rgb;
    float vignette=1-.30*dot(p,p);
    float bloom=shoulder*shoulder*light.y;
    float grain=(frac(dot(uv,detail.ww*float2(189.17,473.23)))-.5)*.006;
    return float4(ink*((light.x+bloom)*vignette)+light.z+grain,1);
}

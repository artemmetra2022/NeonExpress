#ifndef NX_SOLAR_WATER_CORE
#define NX_SOLAR_WATER_CORE
// Solar Coast Studio: analytic water/sky, physically motivated without extra render targets.
// Coordinates are metres, phase seconds. All waves/noise repeat after the 384m floating-origin cycle.
// Render output follows the project's display-referred (Gamma) custom material pipeline.
// This is an opaque analytic approximation of transmission, not a framebuffer refraction pass.
float3 nxSolarSun(){return normalize(float3(-.64,.52,.56));}
float nxSeaPeriod(){return 384.;}
float nxSeaK(){return .01636246173744684;}// 2*pi / 384
float nxSeaWrap(float x,float period){return x-floor(x/period)*period;}
float nxSeaNoise(float x,float z,float xFrequency,float cycles){
    // Periodic value noise in world z: exact seam at each origin reset (and across adjacent tiles).
    float2 q=float2(x*xFrequency,z*(cycles/nxSeaPeriod()));
    float2 i=floor(q),f=frac(q);f=f*f*(3.-2.*f);
    float y0=nxSeaWrap(i.y,cycles),y1=nxSeaWrap(i.y+1.,cycles);
    return lerp(lerp(nxHash(float2(i.x,y0)),nxHash(float2(i.x+1.,y0)),f.x),
                lerp(nxHash(float2(i.x,y1)),nxHash(float2(i.x+1.,y1)),f.x),f.y);
}
float3 nxSeaNoiseGradient(float x,float z,float xFrequency,float cycles){
    // Analytic derivatives of the same periodic value noise, in world metres.
    // Using gradients rather than independent normal channels gives coherent cat's-paw ripples.
    float frequencyZ=cycles/nxSeaPeriod();float2 q=float2(x*xFrequency,z*frequencyZ);
    float2 i=floor(q),r=frac(q),f=r*r*(3.-2.*r),df=6.*r*(1.-r);
    float y0=nxSeaWrap(i.y,cycles),y1=nxSeaWrap(i.y+1.,cycles);
    float a=nxHash(float2(i.x,y0)),b=nxHash(float2(i.x+1.,y0));
    float c=nxHash(float2(i.x,y1)),d=nxHash(float2(i.x+1.,y1));
    float top=lerp(a,b,f.x),bottom=lerp(c,d,f.x);
    return float3(lerp(top,bottom,f.y),lerp(b-a,d-c,f.y)*df.x*xFrequency,(bottom-top)*df.y*frequencyZ);
}
float nxSeaShoreX(float z){
    // EXACT authored shoreline interpolation, including the outer edge of the sand apron.
    float tile=floor(z/32.),u=frac(z/32.);
    return -15.10+1.10*lerp(sin(tile*.5235987755982988),sin((tile+1.)*.5235987755982988),u);
}
float nxSeaDepth(float shore){return clamp(.055+.145*shore+.0038*shore*shore,.055,32.);}
float nxWaterFresnel(float cosTheta){float om=1.-saturate(cosTheta);float a=om*om;return .02037+.97963*a*a*om;}
float nxSolarIsWater(float alpha,float3 p,float3 n){
    return step(.397,alpha)*(1.-step(.412,alpha))*step(.90,n.y)*(1.-step(-8.8,p.x))*(1.-step(-2.55,p.y));
}
float nxWaveAA(float phase){
    // Smooth suppression once a crest is less than about 2–3 pixels wide. Depth fade is a fallback
    // for derivative discontinuities on material edges. No frame-random noise is used anywhere.
    float footprint=fwidth(phase);
    return 1.-smoothstep(.60,2.4,footprint);
}
float3 nxSolarSkyLite(float3 dir){
    float3 d=normalize(dir);float e=saturate(max(d.y,0.));
    float3 horizon=float3(.665,.790,.847),zenith=float3(.105,.357,.666);
    float3 sky=lerp(horizon,zenith,1.-exp(-3.55*e));
    float warm=exp(-5.3*length(d-nxSolarSun()));
    return saturate(sky+warm*float3(.155,.105,.047));
}
float3 nxSolarHorizon(float3 d,float3 sky){
    // Soft distant headlands at open-water bearings, subdued and interrupted by gaps.
    // Real foreground island/shore geometry occludes this far atmospheric silhouette.
    float2 h=normalize(d.xz+float2(.0001,.00013));
    float d0=nxNoise(h*4.6+float2(8.7,3.8));
    float d1=nxNoise(h*8.6+float2(-2.2,7.3));
    float broad=smoothstep(.40,.66,d0)*smoothstep(-.05,.48,-h.x);
    float peak=.008+.041*(.67*d0+.33*d1);
    float farMask=(1.-smoothstep(peak-.007,peak+.004,d.y))*broad;
    float closerPeak=.003+.019*nxNoise(h*12.1+float2(4.5,-1.2));
    float closerMask=(1.-smoothstep(closerPeak-.005,closerPeak+.004,d.y))*broad*.47;
    sky=lerp(sky,float3(.52,.675,.742),farMask*.43);
    return lerp(sky,float3(.43,.58,.66),closerMask*.44);
}
float nxCloudDensity(float2 p,float ultra){
    // Domain-warped, grouped billows: broad mass, medium lobes, and only Ultra's soft rim detail.
    float group=nxNoise(p*.39+float2(3.1,-7.2));
    if(ultra>.5){
        float2 warp=float2(nxNoise(p*.63+float2(8.7,1.1)),nxNoise(p*.57+float2(-4.3,6.2)))-.5;
        p+=warp*.74;
    }
    float f0=nxNoise(p),f1=nxNoise(p*2.18+float2(-1.3,4.7));
    float density=f0*.69+f1*.31;
    if(ultra>.5)density=density*.83+nxNoise(p*4.85+float2(8.4,-5.7))*.12+nxNoise(p*9.2+float2(-6.3,2.7))*.05;
    return saturate(density+(group-.5)*.22);
}
float3 nxSolarAtmosphere(float3 dd,float ultra){
    float3 d=normalize(dd);float e=max(d.y,0.);float3 sky=nxSolarSkyLite(d);
    float3 sun=nxSolarSun();float dist=length(d-sun);
    float disc=1.-smoothstep(.013,.016,dist);
    sky=lerp(sky,float3(1.,.967,.855),disc*.98);
    // Lower cumulus sheet projected at a common height. Distinct masses, not uniform cotton smears.
    // A displaced density sample approximates sunlight through the cloud optical thickness.
    float2 q=d.xz/max(.065,e+.09);
    float2 low=q*float2(1.36,1.75)+float2(4.2,-2.8);
    float density=ultra>.5?nxCloudDensity(low,ultra):nxNoise(low)*.69+nxNoise(low*2.18+float2(-1.3,4.7))*.31;
    float cloud=smoothstep(.515,.680,density)*smoothstep(.035,.13,e)*(1.-smoothstep(.64,.95,e));
    float shadeNoise=ultra>.5?nxCloudDensity(low+sun.xz*.61,0.):density*.87+.065;
    float core=smoothstep(.59,.79,density);
    float light=saturate(.67+(density-shadeNoise)*1.95-core*.19);
    float3 cloudColor=lerp(float3(.49,.605,.726),float3(.975,.958,.891),light);
    // Aerial perspective warms/fades the most distant billows toward horizon scatter.
    cloudColor=lerp(float3(.74,.808,.845),cloudColor,smoothstep(.04,.31,e));
    sky=lerp(sky,cloudColor,cloud*.94*(1.-disc));
    // Upper, thin cirrus layer follows a separate wind direction and altitude.
    float2 highq=d.xz/max(.12,e+.26);
    float2 cirrus=float2(highq.x*.92+highq.y*.38,highq.y*.92-highq.x*.38)*float2(2.4,11.8)+float2(-8.0,12.5);
    float wisps=ultra>.5?nxNoise(cirrus+float2(nxNoise(cirrus*.31)*1.5,0.)):nxNoise(cirrus);
    if(ultra>.5)wisps=wisps*.70+nxNoise(cirrus*2.3+2.7)*.30;
    float streak=smoothstep(.65,.84,wisps)*smoothstep(.18,.34,e)*(1.-smoothstep(.75,.96,e));
    sky=lerp(sky,float3(.84,.898,.923),streak*(ultra>.5?.25:.17)*(1.-disc));
    if(ultra>.5)return saturate(nxSolarHorizon(d,sky));
    // Balanced retains one broad faded headland profile, dropping two fine noise evaluations.
    float2 heading=normalize(d.xz+float2(.0001,.00013));
    float headland=nxNoise(heading*4.6+float2(8.7,3.8));
    float hmask=(1.-smoothstep(.007+.029*headland,.016+.029*headland,d.y))*smoothstep(.40,.66,headland)*smoothstep(-.05,.48,-heading.x);
    return saturate(lerp(sky,float3(.52,.675,.742),hmask*.40));
}
float nxSeaGGX(float3 n,float3 v,float3 l,float rough){
    float3 h=normalize(v+l);
    float nv=max(.0001,saturate(dot(n,v))),nl=saturate(dot(n,l));
    float nh=saturate(dot(n,h)),vh=saturate(dot(v,h));
    float a=rough*rough,a2=a*a;
    float denom=nh*nh*(a2-1.)+1.;
    float distribution=a2/max(.000001,3.14159265*denom*denom);
    float gv=2.*nv/(nv+sqrt(a2+(1.-a2)*nv*nv));
    float gl=2.*nl/(nl+sqrt(a2+(1.-a2)*nl*nl));
    // BRDF * incident-light cosine; Schlick F0 for water (IOR 1.333).
    return distribution*gv*gl*nxWaterFresnel(vh)/(4.*nv);
}
float3 nxSolarWater(float3 p,float3 cameraPos,float depth,float phase,float ultra){
    float shore=max(0.,nxSeaShoreX(p.z)-p.x);
    float shallow=exp(-shore*.14),meters=nxSeaDepth(shore);
    float nearDetail=1.-smoothstep(19.,82.,depth),midDetail=1.-smoothstep(50.,155.,depth);
    float k=nxSeaK();
    // Large, moving swells. Z frequencies are integer harmonics of the 384m origin cycle.
    // Two independent phase fields bend the swell fronts. Near the beach the shoreward
    // component dominates; in open water three differently directed swells visibly interfere.
    float warpA=p.z*k*11.+p.x*.12-phase*.27;
    float warpB=p.z*k*29.-p.x*.22+phase*.18;
    float warp=.88*sin(warpA)+.56*sin(warpB);
    float w0=p.x*.91+p.z*k*13.-phase*1.28+warp;
    float bend=p.x*.19+p.z*k*8.+phase*.22;
    float w1=p.x*.43-p.z*k*32.-phase*.83+.92*sin(bend);
    float wB=p.x*1.27+p.z*k*64.-phase*1.67+.55*sin(p.z*k*19.+p.x*.13);
    float wind=.69+.62*nxSeaNoise(p.x+.12*phase,p.z-.09*phase,.14,27.);
    float a0=(.053+.114*shallow)*wind,a1=(.089-.037*shallow)*wind,aB=.071*(1.-.44*shallow);
    float f0=nxWaveAA(w0),f1=nxWaveAA(w1),fB=nxWaveAA(wB);
    float dx=a0*(.91+.88*.12*cos(warpA)-.56*.22*cos(warpB))*cos(w0)*f0
             +a1*(.43+.92*.19*cos(bend))*cos(w1)*f1+aB*(1.27+.55*.13*cos(p.z*k*19.+p.x*.13))*cos(wB)*fB;
    float dz=a0*(k*13.+.88*k*11.*cos(warpA)+.56*k*29.*cos(warpB))*cos(w0)*f0
             +a1*(-k*32.+.92*k*8.*cos(bend))*cos(w1)*f1+aB*(k*64.+.55*k*19.*cos(p.z*k*19.+p.x*.13))*cos(wB)*fB;
    float w2=p.x*2.56+p.z*k*75.-phase*2.21+.63*sin(w1);
    float w3=p.x*1.82-p.z*k*168.+phase*1.87+.51*sin(w0);
    float aa2=nxWaveAA(w2)*midDetail,aa3=ultra>.5?nxWaveAA(w3)*nearDetail:0.;
    dx+=.024*2.56*cos(w2)*aa2+.017*1.82*cos(w3)*aa3;
    dz+=.024*k*75.*cos(w2)*aa2-.017*k*168.*cos(w3)*aa3;
    if(ultra>.5){
        float m0=p.x*5.77+p.z*k*211.-phase*3.35;
        float m1=p.x*7.26-p.z*k*309.+phase*2.95;
        float a=nxWaveAA(m0)*nearDetail,b=nxWaveAA(m1)*nearDetail;
        dx+=.007*5.77*cos(m0)*a+.0047*7.26*cos(m1)*b;
        dz+=.007*k*211.*cos(m0)*a-.0047*k*309.*cos(m1)*b;
    }
    // Crossed, stochastic wind ripples modulate the swells instead of repeating straight bands.
    float pixelSpan=fwidth(p.x)+fwidth(p.z);
    if(ultra>.5){
    float3 coarse=nxSeaNoiseGradient(p.x-.18*phase,p.z+.13*phase,.38,153.);
    float coarseAA=(1.-smoothstep(.42,2.2,pixelSpan))*midDetail;
    dx=dx*.83+coarse.y*.32*coarseAA;dz=dz*.83+coarse.z*.32*coarseAA;
        float3 ripple=nxSeaNoiseGradient(p.x-.37*phase,p.z+.23*phase,1.26,397.);
        float3 cap=nxSeaNoiseGradient(p.x+.21*phase,p.z-.41*phase,2.65,739.);
        float rippleAA=(1.-smoothstep(.20,.80,pixelSpan))*nearDetail;
        float capAA=(1.-smoothstep(.075,.35,pixelSpan))*nearDetail;
        dx+=.082*ripple.y*rippleAA+.033*cap.y*capAA;
        dz+=.082*ripple.z*rippleAA+.033*cap.z*capAA;
    }else{dx*=.83;dz*=.83;}
    float3 v=normalize(cameraPos-p),s=nxSolarSun();
    // Unresolved distant and grazing waves average toward the mean horizontal normal;
    // prevents alternating mirror/dark stripes all the way to the horizon.
    float resolved=(.26+.74*(1.-smoothstep(46.,166.,depth)))*(.48+.52*smoothstep(.035,.30,v.y));
    float3 n=normalize(float3(-dx*resolved,1.,-dz*resolved));
    float nv=lerp(saturate(v.y),saturate(dot(n,v)),.20+.80*nearDetail);float fresnel=nxWaterFresnel(nv);
    // Beer-Lambert transmission with Snell's law through the authored shallow sandy bottom.
    // Distinct wavelength attenuation removes the former abrupt three vertex-colour ocean bands.
    float cosT=sqrt(max(.05,1.-(1.-nv*nv)*.5625));
    float optical=meters/max(.45,cosT);
    float3 extinction=float3(.92,.285,.126);
    float3 attenuation=exp(-extinction*optical);
    float sandBars=ultra>.5?nxSeaNoise(p.x,p.z,.47,68.)*.65+nxSeaNoise(p.x,p.z,.18,29.)*.35:nxSeaNoise(p.x,p.z,.30,49.);
    float3 sand=lerp(float3(.40,.37,.23),float3(.67,.58,.40),sandBars);
    float3 deep=float3(.006,.148,.255);
    // Broad animated caustic folds visible only in clear shallow water. Fade when the footprint
    // cannot resolve the pattern; avoids the old screen-sized scribble on every wave.
    if(ultra>.5){
        float c0=p.x*2.8+p.z*k*109.+sin(w1)*1.6-phase*.79;
        float c1=p.x*1.6-p.z*k*143.-sin(w0)*1.2+phase*.91;
        float band=(1.-smoothstep(.045,.24,abs(sin(c0))))*(.37+.63*(1.-smoothstep(.07,.31,abs(sin(c1)))));
        float caustic=band*exp(-meters*.69)*nearDetail*nxWaveAA(c0)*nxWaveAA(c1);
        sand+=caustic*float3(.20,.17,.10);
    }
    float3 transmitted=sand*attenuation+deep*(1.-attenuation);
    float3 refdir=reflect(-v,n);
    float3 sky=nxSolarSkyLite(refdir);
    // Mixture in approximate linear light, with physical Fresnel reflection from the real sky.
    float3 reflected=sky*sky;
    float rough=lerp(.36,.245,nearDetail)*(1.+.08*shallow);
    if(ultra<.5)rough+=.035;
    float highlight=1.-exp(-nxSeaGGX(n,v,s,rough)*.78);
    // A directional, broken sunlight trail: no broad uniform glitter painted on blue.
    float3 lit=lerp(transmitted,reflected,fresnel)+highlight*float3(.79,.72,.56);
    float3 water=sqrt(saturate(lit));
    // Soft turbulent shore breaker and swash, with water-depth falloff and filtered white lace.
    float shoreNoise=nxSeaNoise(p.x+.21*phase,p.z-.12*phase,1.1,157.);
    float swash=.39+.18*sin(p.z*k*17.-phase*.82)+.12*sin(p.z*k*41.+phase*.63);
    float width=.19+.18*shoreNoise;
    float shoreError=abs(shore-swash);
    float edgeFilter=min(.65,fwidth(shoreError));
    float wash=(1.-smoothstep(width*.18,width*1.60+edgeFilter,shoreError));
    wash*=smoothstep(.18,.68,shoreNoise)*.89;
    float crest=smoothstep(.69,.95,sin(w0))*f0;
    float breakers=crest*smoothstep(.35,.73,shoreNoise)*exp(-shore*.14);
    float foam=max(wash,breakers*(ultra>.5?.90:.68));
    // Thin disconnected foam islands at the back of waves; smooth out far away instead of shimmering.
    if(ultra>.5){
        float lace=nxSeaNoise(p.x-.18*phase,p.z+.22*phase,3.8,367.);
        float foamAA=1.-smoothstep(.11,.42,fwidth(p.x)+fwidth(p.z));
        foam*=lerp(.84,.50+.50*smoothstep(.24,.76,lace),nearDetail*foamAA);
    }
    foam=saturate(foam);
    float3 froth=lerp(float3(.65,.82,.815),float3(.925,.958,.929),foam);
    water=lerp(water,froth,foam*.91);
    // Aerial perspective over the sea remains saturated in the foreground, softly meeting the horizon.
    float haze=1.-exp(-max(0.,depth)*.0038);
    return saturate(lerp(water,float3(.585,.730,.815),haze*.82));
}
#endif

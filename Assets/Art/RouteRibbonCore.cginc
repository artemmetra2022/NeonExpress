// Matches the C# track knots in RouteRibbon exactly, including floating-origin wraps.
float _NXTheme;
float nxRibbonKnot(float k){
  if(_NXTheme>1.5){
    if(_NXTheme<2.5){
      if(k<.5)return 0.;if(k<1.5)return 3.8;if(k<2.5)return 9.;if(k<3.5)return 12.4;if(k<4.5)return 11.8;if(k<5.5)return 6.1;
      if(k<6.5)return 0.;if(k<7.5)return -3.6;if(k<8.5)return -4.;if(k<9.5)return .9;if(k<10.5)return 4.2;return 2.1;
    }
    if(k<.5)return 0.;if(k<1.5)return -2.8;if(k<2.5)return -9.6;if(k<3.5)return -15.8;if(k<4.5)return -16.;if(k<5.5)return -10.4;
    if(k<6.5)return -3.1;if(k<7.5)return 3.7;if(k<8.5)return 9.9;if(k<9.5)return 12.8;if(k<10.5)return 10.;return 4.1;
  }
  if(k<.5)return 0.;if(k<1.5)return 1.3;if(k<2.5)return 5.6;if(k<3.5)return 12.6;if(k<4.5)return 16.9;if(k<5.5)return 13.2;
  if(k<6.5)return 5.9;if(k<7.5)return -2.5;if(k<8.5)return -10.6;if(k<9.5)return -14.5;if(k<10.5)return -10.8;if(k<11.5)return -4.4;return 0.;
}
float nxRibbonWrapKnot(float k){return nxRibbonKnot(frac((k+.00001)/12.)*12.);}
float nxRibbonCenter(float z){
 float s=frac(z/384.)*12.,i=floor(s),t=frac(s);
 float p=nxRibbonWrapKnot(i),q=nxRibbonWrapKnot(i+1.),m=(q-nxRibbonWrapKnot(i-1.))*.5,n=(nxRibbonWrapKnot(i+2.)-p)*.5;
 return (((2.*p-2.*q+m+n)*t+(-3.*p+3.*q-2.*m-n))*t+m)*t+p;
}
float3 nxTrackSpace(float3 world){world.x-=nxRibbonCenter(world.z);return world;}

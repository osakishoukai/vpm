#define OGE_BRAND 1
// Vector edges from ozaq.svg in SVG units. The opening of O is 36 units below its centre.
float brandBox(float2 p,float x0,float y0,float x1,float y1){
    return max(max(x0-p.x,p.x-x1),max(y0-p.y,p.y-y1));
}
float brandDistance(float2 uv){
    float2 p=uv*float2(782.,316.)+float2(-1.5,106.);
    float o=max(length(p-float2(136.5,244.))-114.,36.-length(p-float2(136.5,280.)));
    float x=p.x+.74*(p.y-170.);
    float z=min(max(brandBox(p,259.5,170.,423.,226.),(x-423.)*.80384),max(brandBox(p,234.,286.,397.5,342.),(361.28-x)*.80384));
    z=min(z,max(max(170.-p.y,p.y-342.),max(361.28-x,x-423.)*.80384));
    float a=max(length(p-float2(488.5,256.))-86.,30.-length(p-float2(488.5,280.)));
    a=min(a,min(brandBox(p,518.5,256.,574.5,342.),brandBox(p,488.5,310.,574.5,342.)));
    float q=max(length(p-float2(670.5,256.))-86.,30.-length(p-float2(670.5,280.)));
    q=min(q,min(brandBox(p,700.5,170.,756.5,398.),brandBox(p,670.5,170.,756.5,250.)));
    return min(min(o,z),min(a,q));
}
#if defined(OGE_WEB_FRAGMENT) || defined(OGE_U) || defined(OGE_BRAND) // 段: 断片だけで描く(頂点側は fwidth が使えない。出口の違いではない)
float ozaq(float2 uv){
    float d=brandDistance(uv);
    float edge=max(fwidth(d)*.57,.005);
    return 1.-smoothstep(-edge,edge,d);
}
#endif

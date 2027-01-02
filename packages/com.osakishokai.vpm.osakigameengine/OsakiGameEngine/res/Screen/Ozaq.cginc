#define OGE_BRAND 1
float ogeEdge(float x){return clamp(x+.5,0.,1.);}
float ogeEdgeAt(float d,float wide,float soft){
    wide=max(wide,.000001);
    if(soft<=wide)return ogeEdge(-d/wide);
    float t=clamp(.5-d/max(2.*soft,.000001),0.,1.);return t*t*(3.-2.*t);
}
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
// 縁取り(太さ = ロゴの高さの 5% = 316*.05)。色は黒で、ぼかさない(筐体の材質にも同じ色を書く)。中の字は白
#define OZAQ_RIM 15.8
#define OZAQ_RIM_INK 0x000000
// 札に足す余白(原画の単位。縁と、その外の画素の幅)
#define OZAQ_RIM_PAD 12.
// dx・dy = uv が、右隣・下隣の画素までに動く量。画面の外(筐体・タブレットの材質)は、塗りの一番初めで測って渡す
float ozaqInk(float2 uv,float2 dx,float2 dy){
    float d=brandDistance(uv);
    return ogeEdgeAt(d,abs(brandDistance(uv+dx)-d)+abs(brandDistance(uv+dy)-d),0.);
}
// 縁取りまで入れた塗りの広さ(筐体の側面)
float ozaqRim(float2 uv,float2 dx,float2 dy){
    float d=brandDistance(uv);
    return ogeEdgeAt(d-OZAQ_RIM,abs(brandDistance(uv+dx)-d)+abs(brandDistance(uv+dy)-d),0.);
}
// com.osakishokai.vpm.osakigameengine 1.8.15

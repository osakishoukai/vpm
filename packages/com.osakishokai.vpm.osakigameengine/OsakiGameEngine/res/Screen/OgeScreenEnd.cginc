
#ifndef OGE_P_30_32
#define OGE_P_30_32 (piece<=-30&&piece>=-32)
#endif
#ifndef OGE_P_100_108
#define OGE_P_100_108 (piece<=-100&&piece>=-108)
#endif
#ifndef OGE_P_70_79
#define OGE_P_70_79 (piece<=-70&&piece>=-79)
#endif
#ifndef OGE_P_90_92
#define OGE_P_90_92 (piece<=-90&&piece>=-92)
#endif
#ifndef OGE_P_90
#define OGE_P_90 (piece==-90)
#endif
#ifndef OGE_P_92
#define OGE_P_92 (piece==-92)
#endif
#ifndef OGE_P_91
#define OGE_P_91 (piece==-91)
#endif
#ifndef OGE_P_60
#define OGE_P_60 (piece==-60)
#endif
#ifndef OGE_P_13
#define OGE_P_13 (piece==-13)
#endif
#ifndef OGE_P_94
#define OGE_P_94 (piece==-94)
#endif
#ifndef OGE_P_2
#define OGE_P_2 (piece==-2)
#endif
#ifndef OGE_P_110
#define OGE_P_110 (piece==-110)
#endif
#ifndef OGE_P_111
#define OGE_P_111 (piece==-111)
#endif
#ifndef OGE_P_112
#define OGE_P_112 (piece==-112)
#endif
#ifndef OGE_P_145
#define OGE_P_145 (piece==-145)
#endif
#ifndef OGE_P_109
#define OGE_P_109 (piece==-109)
#endif
#ifndef OGE_P_2002
#define OGE_P_2002 (piece==-2002)
#endif
#ifndef OGE_P_2001
#define OGE_P_2001 (piece==-2001)
#endif
#ifndef OGE_P_2007
#define OGE_P_2007 (piece==-2007)
#endif
#ifndef OGE_P_2020
#define OGE_P_2020 (piece==-2020)
#endif
#ifndef OGE_P_2021
#define OGE_P_2021 (piece==-2021)
#endif
#ifndef OGE_P_2022
#define OGE_P_2022 (piece==-2022)
#endif
#ifndef OGE_P_2023
#define OGE_P_2023 (piece==-2023)
#endif
#ifndef OGE_P_2024
#define OGE_P_2024 (piece==-2024)
#endif
#ifndef OGE_P_2036
#define OGE_P_2036 (piece==-2036)
#endif
#ifndef OGE_P_2025
#define OGE_P_2025 (piece==-2025)
#endif
#ifndef OGE_P_2026
#define OGE_P_2026 (piece==-2026)
#endif
#ifndef OGE_P_2004
#define OGE_P_2004 (piece==-2004)
#endif
#ifndef OGE_P_2030
#define OGE_P_2030 (piece==-2030)
#endif
#ifndef OGE_P_2003
#define OGE_P_2003 (piece==-2003)
#endif
#ifndef OGE_P_2031
#define OGE_P_2031 (piece==-2031)
#endif
#ifndef OGE_P_2008
#define OGE_P_2008 (piece==-2008)
#endif
#ifndef OGE_P_2010
#define OGE_P_2010 (piece==-2010)
#endif
#ifndef OGE_P_2034
#define OGE_P_2034 (piece==-2034)
#endif
#ifndef OGE_P_2032
#define OGE_P_2032 (piece==-2032)
#endif
#ifndef OGE_P_2037
#define OGE_P_2037 (piece==-2037)
#endif
#ifndef OGE_P_2009
#define OGE_P_2009 (piece==-2009)
#endif
#ifndef OGE_P_2013
#define OGE_P_2013 (piece==-2013)
#endif
#ifndef OGE_P_2033
#define OGE_P_2033 (piece==-2033)
#endif
#ifndef OGE_P_2006
#define OGE_P_2006 (piece==-2006)
#endif
#ifndef OGE_P_2005
#define OGE_P_2005 (piece==-2005)
#endif
#ifndef OGE_P_2043
#define OGE_P_2043 (piece==-2043)
#endif
#ifndef OGE_P_2044
#define OGE_P_2044 (piece==-2044)
#endif
#ifndef OGE_P_2045
#define OGE_P_2045 (piece==-2045)
#endif
#ifndef OGE_P_16
#define OGE_P_16 (piece==-16)
#endif
#ifdef OGE_K_RESULT
#ifndef ORS_HUDA
#define ORS_HUDA 0
#endif
#if ORS_ART==1||ORS_HUDA==1
Quad ogeResultArt(int j,float4 at,float t);
#endif
#if ORS_LIST==1
Quad ogeResultList(int j,float4 at,float t);
#endif
int ogeResInt(float n_v){
    return int((n_v+0.25));
}
float ogeResLen(float n_lo,float n_hi){
    return (float(ogeRunLen(2,ogeResInt(n_lo),ogeResInt(n_hi)))*1.);
}
float ogeResEase(float n_v){
    float n_k=(1.-sat(n_v));
    return (1.-((n_k*n_k)*n_k));
}
int ogeResValue(){
    return OGE_RESULT_VALUE;
}
Quad ogeResTitle(int n_j){
    Quad r_=off();
    int c_=0;
    float4 c0_=float4(OGE_NIL,OGE_NIL,OGE_NIL,OGE_NIL);
    float f0_=OGE_NIL;
    float f1_=OGE_NIL;
    float f2_=OGE_NIL;
    int i0_=0;
    int i1_=0;
    int i2_=0;
    int i3_=0;
    bool d_=false;
    float4 n_n=state(ORS_ROW);
    if(((n_n.z+n_n.w)<0.5)){
        r_=off();
    }
    else if((n_j<10)){
        i0_=0;i1_=11;i2_=0;i3_=n_j;f0_=16.;f1_=465.;f2_=1.5;c0_=rgba(OGE_C_fff8e1,1.);c_=1;
    }
    else if((n_j<48)){
        i0_=2;i1_=ogeResInt(n_n.z);i2_=ogeResInt(n_n.w);i3_=(n_j-10);f0_=148.;f1_=465.;f2_=1.5;c0_=rgba(OGE_C_ffdc66,1.);c_=1;
    }
    else {
#if (ORS_TITLE_VALUE==1)
        {
            if((n_j>=(48+(2*ORS_UNIT_N)))){
                int n_d=ogeResValue();
                int n_k=((n_j-49)-(2*ORS_UNIT_N));
                float n_w=(orsValueW(n_d)*1.25);
                if((n_k<0)){
                    r_=ogeBand((16.+(n_w*0.5)),432.,(n_w+64.),26.,0.36,0.2,OGE_C_0c0824,0.9);
                    d_=true;
                }
                else {
                    i0_=0;i1_=(98+n_d);i2_=0;i3_=n_k;f0_=16.;f1_=432.;f2_=1.25;c0_=rgba(ogeValueInk(n_d),1.);c_=1;
                    d_=true;
                }
            }
        }
#endif
        if(!d_){
            i0_=0;i1_=91;i2_=0;i3_=(n_j-48);f0_=(154.+(ogeResLen(n_n.z,n_n.w)*12.));f1_=465.;f2_=1.5;c0_=rgba(OGE_C_fff8e1,1.);c_=1;
        }
    }
    if(c_==1)r_=ogeRunPop(i0_,i1_,i2_,i3_,f0_,f1_,f2_,0,c0_);
    return r_;
}
float ogeResNumW(float n_lo,float n_hi,float n_high){
    float r_=OGE_NIL;
#if (ORS_CURVED==1)
    {
        r_=(ctNumWidth(ctDigits(floor((n_hi+0.25)),floor((n_lo+0.25))),true)*(n_high/1024.));
    }
#else
    {
        r_=0.;
    }
#endif
    return r_;
}
Quad ogeResNum(float n_lo,float n_hi,float n_x,float n_y,float n_high,int n_look,float n_alpha){
    Quad r_=off();
#if (ORS_CURVED==1)
    {
        r_=ogeTextQuad(T_DIGITS,floor((n_lo+0.25)),floor((n_hi+0.25)),n_x,(n_y-(n_high*0.01)),n_high,2,n_look,n_alpha);
    }
#else
    {
        r_=off();
    }
#endif
    return r_;
}
float ogeResArc(float n_u){
    return (((n_u<0.)||(n_u>1.))?OGE_NIL:sin((n_u*3.1415927)));
}
float ogeResTurn(float n_s,float n_every){
    return ((n_s/ogeDen(n_every))-floor((n_s/ogeDen(n_every))));
}
Quad ogeResHero(int n_j,int n_rank,float n_x,float n_foot,float n_high,float n_s0){
    Quad r_=off();
#if (ORS_HERO==1)
    {
        float4 n_a=orsActAt(n_rank);
        float4 n_b=orsActTo(n_rank);
        int n_kind=int(floor(n_a.x+.5));
        float n_s=max(n_s0,0.);
        float n_up=OGE_NIL;
        float n_dx=OGE_NIL;
        float n_rot=OGE_NIL;
        float n_lean=OGE_NIL;
        float n_sy=1.;
        float n_air=OGE_NIL;
        bool n_two=false;
        bool n_hands=((n_kind<4)||(n_kind==11));
        if((n_kind==0)){
            float n_u=ogeResTurn(n_s,1.15);
            n_air=(n_u/0.52);
            n_up=(22.*ogeResArc(n_air));
            n_sy=(1.-(0.1*ogeResArc(((n_u-0.52)/0.22))));
        }
        if((n_kind==1)){
            float n_u=ogeResTurn(n_s,2.2);
            n_air=(n_u/0.36);
            n_up=(24.*ogeResArc(n_air));
            n_rot=((n_air<.9995)?(0.16*sin((n_air*6.2831853))):OGE_NIL);
            n_sy=(1.-(0.1*ogeResArc(((n_u-0.36)/0.12))));
        }
        if((n_kind==2)){
            float n_u=ogeResTurn(n_s,2.8);
            n_air=(n_u/0.2);
            n_up=(18.*ogeResArc(n_air));
            n_sy=(1.-(0.08*ogeResArc(((n_u-0.2)/0.1))));
            n_lean=(0.12*sin((sat(((n_u-0.3)/0.7))*6.2831853)));
        }
        if((n_kind==3)){
            float n_u=ogeResTurn(n_s,1.3);
            float n_v=((n_u*2.)-floor((n_u*2.)));
            float n_k=min((n_v*2.),1.);
            float n_side=((n_u<0.5)?(0.-1.):1.);
            n_air=n_k;
            n_up=(15.*ogeResArc(n_k));
            n_dx=(n_side*((32.*n_k)-16.));
            n_lean=(n_side*((0.14*n_k)-0.07));
            n_two=(((n_u<0.5)&&(n_k<0.5))||((n_u>=0.5)&&(n_k>=0.5)));
        }
        if((n_kind==4)){
            float n_u=(ogeResTurn(n_s,1.5)*3.4);
            n_up=(17.*(ogeResArc(n_u)+ogeResArc((n_u-1.))));
        }
        if((n_kind==5)){
            float n_u=ogeResTurn(n_s,1.7);
            n_sy=(1.-(0.07*ogeResArc((n_u/0.42))));
            n_up=(20.*ogeResArc(((n_u-0.42)/0.26)));
        }
        if((n_kind==6)){
            n_lean=((0.13*sin((n_s*2.4)))+(0.04*sin((n_s*1.2))));
        }
        if((n_kind==7)){
            n_lean=(0.-(0.34*ogeResEase((ogeResArc(((ogeResTurn(n_s,2.8)-0.12)/0.46))*1.5))));
        }
        if((n_kind==8)){
            n_lean=(((0.03*sin((n_s*1.1)))-0.1)-(0.26*ogeResEase((n_s/0.9))));
            n_sy=(1.-(0.05*ogeResEase((n_s/0.9))));
        }
        if((n_kind==9)){
            n_lean=(((0.03*sin((n_s*1.3)))-0.05)+((0.08*sin((n_s*12.)))*exp((0.-(n_s*1.4)))));
        }
        if((n_kind==10)){
            n_lean=(0.13*sin((n_s*2.6)));
        }
        if((n_kind==11)){
            n_lean=(0.08*sin((n_s*2.)));
        }
        float n_land=(1.-(n_up/60.));
        if((n_j==0)){
            r_=ogeSoft(ogeShape(SHAPE_DISC,(n_x+n_dx),(n_foot+1.),(80.*n_land),(12.*n_land),0.,0.,1.,328973,(0.6*n_land)),8.);
        }
        else {
            float n_from=(n_two?n_b.x:n_a.y);
            float n_frames=(n_two?n_b.y:n_a.z);
            r_=ogeHeroAct((n_from+(n_hands?floor((n_frames*(((n_air>0.2)&&(n_air<0.7))?0.25:0.5))):OGE_NIL)),(n_x+n_dx),(n_foot-n_up),n_high,n_sy,n_rot,n_lean);
        }
    }
#else
    {
        r_=off();
    }
#endif
    return r_;
}
Quad ogeResVeil(int n_j,float n_a){
    Quad r_=off();
    if((n_j==0)){
        r_=ogeFade(ogePlate(480.,270.,964.,544.,0.,0.,OGE_C_060412,OGE_C_060412,(0.6*n_a)),FADE_SIDE,OGE_C_060412,0.42);
    }
    else if((n_j==1)){
        r_=ogeFade(ogePlate(480.,80.,964.,164.,0.,0.,OGE_C_060412,OGE_C_060412,(0.22*n_a)),FADE_DOWN,OGE_C_060412,0.);
    }
    else {
        r_=ogeFade(ogePlate(480.,480.,964.,124.,0.,0.,OGE_C_060412,OGE_C_060412,(0.02*n_a)),FADE_DOWN,OGE_C_060412,1.);
    }
    return r_;
}
Quad ogeResPanel(int n_j,int n_tier,float n_x,float n_y,float n_w,float n_h,float n_a){
    Quad r_=off();
    if((n_j==0)){
        r_=ogeShadow(ogePlate(n_x,n_y,(n_w-10.),(n_h-10.),16.,0.,OGE_C_181438,OGE_C_060412,(0.95*n_a)),0.,0.,9.,328973,0.4);
    }
    else {
        int n_edge=((n_tier<3)?OGE_C_ffe384:((n_tier==3)?16766820:((n_tier==4)?13103103:16777215)));
        r_=ogeFade(ogePlate(n_x,n_y,(n_w-10.),(n_h-10.),16.,1.8,n_edge,n_edge,(0.78*n_a)),FADE_DOWN,n_edge,0.33);
    }
    return r_;
}
Quad ogeResRecord(int n_j,float n_x,float n_y,float n_k,float n_t,float n_a){
    Quad r_=off();
    int c_=0;
    float f0_=OGE_NIL;
    float f1_=OGE_NIL;
    float f2_=OGE_NIL;
    float f3_=OGE_NIL;
    float f4_=OGE_NIL;
    float f5_=OGE_NIL;
    int i0_=0;
    int i1_=0;
    float n_w=(284.*n_k);
    float n_h=(28.*n_k);
    if((n_j==0)){
        f0_=n_x;f1_=n_y;f2_=n_w;f3_=n_h;f4_=0.;i0_=OGE_C_1d1943;i1_=OGE_C_100c2e;f5_=(0.94*n_a);c_=1;
    }
    else if((n_j==1)){
        f0_=n_x;f1_=n_y;f2_=n_w;f3_=n_h;f4_=2.2;i0_=OGE_C_ffee9c;i1_=OGE_C_ffdc66;f5_=n_a;c_=1;
    }
    else {
        float n_u=((ogeResTurn(n_t,2.8)*1.4)-0.2);
        float n_on=(sat((n_u*6.))*sat(((1.-n_u)*6.)));
        r_=ogeBand((n_x+((n_u-0.5)*(n_w-90.))),n_y,80.,(n_h-5.),1.,0.,OGE_C_ffee9c,((0.26*n_a)*n_on));
    }
    if(c_==1)r_=ogePlate(f0_,f1_,f2_,f3_,60.,f4_,i0_,i1_,f5_);
    return r_;
}
Quad ogeResCard(int n_j0){
    float4 n_n=state(ORS_ROW);
    float4 n_h=state((ORS_ROW+1));
    float n_t=n_h.y;
    bool n_fresh=OGE_RESULT_NEW;
    int n_rank=(0>((ORS_RANKS-1)<int(floor(n_h.z+.5))?(ORS_RANKS-1):int(floor(n_h.z+.5)))?0:((ORS_RANKS-1)<int(floor(n_h.z+.5))?(ORS_RANKS-1):int(floor(n_h.z+.5))));
    int n_tier=ogeRankTier(n_rank);
    bool n_stage=((ORS_ART==1)||(ORS_HERO==1));
    bool n_hasRight=((ORS_RANK==1)||n_stage);
    bool n_only=((ORS_SCORE==0)&&(ORS_STATS==0));
    float n_px=(n_hasRight?280.:480.);
    float n_pw=488.;
    float n_ph=434.;
    float n_py=249.;
    float n_L=((n_px-(n_pw*0.5))+28.);
    float n_R=((n_px+(n_pw*0.5))-28.);
    float n_W=(n_R-n_L);
    float n_rw=320.;
    float n_letterW=orsRankW(n_rank);
    float n_big=min((5.5*ogeRankScale(n_tier)),((n_rw-48.)/ogeDen(n_letterW)));
    float n_pad=((55.*ogeRankScale(n_tier))+10.);
    bool n_alone=(n_only&&(ORS_RANK==1));
    float n_rx=(n_alone?(n_stage?280.:480.):736.);
    float n_rankY=(n_alone?220.:(n_stage?((n_tier>=3)?148.:144.):216.));
    float n_rankLabelY=max(42.,((n_rankY-n_pad)-16.));
    float n_lineY=(n_alone?max(322.,((n_rankY+n_pad)+24.)):(n_stage?max(float(((n_tier>=3)?250:228)),((n_rankY+n_pad)+28.)):max(312.,((n_rankY+n_pad)+28.))));
    float n_j_f=float(n_j0);
    float n_part_f=OGE_NIL;
    bool n_found=false;
    {[loop] for(float at_n_i=0.;at_n_i<17.5;at_n_i+=1.){int n_i=int(at_n_i+.5);
        float n_c_f=float(orsCount(n_i));
        if((!n_found)){
            if((n_j_f<n_c_f)){
                n_found=true;
            }
            else {
                n_j_f=(n_j_f-n_c_f);
                n_part_f=(n_part_f+1.);
            }
        }
    }}
    int n_j=int((n_j_f+0.5));
    int n_part=int((n_part_f+0.5));
    bool n_over=(((ORS_ART==1)&&(n_part==2))&&(n_j>=48));
    float n_open=ogeResEase((n_t/0.24));
    float n_cardY=(n_py+(12.*(1.-n_open)));
    float n_scoreY=((ORS_STATS>0)?156.:206.);
    float n_bestY=((ORS_STATS>0)?218.:274.);
    bool n_showCard=(((ORS_SCORE==1)||(ORS_STATS>0))||((ORS_RANK==0)&&(ORS_ART==0)));
    Quad n_q=off();
    if((n_part==0)){
        n_q=ogeResVeil(n_j,sat((n_t/0.22)));
    }
#if (ORS_RANK==1)
    {
        if((((n_part==1)||n_over)&&(n_t>=0.78))){
            int n_m=(n_over?(n_j-47):n_j);
            n_q=ogeRankShow(n_m,n_rank,float2(n_rx,n_rankY),((n_letterW*n_big)/ogeDen(ogeRankStep(n_tier))),(n_t-0.78));
            if((n_m==0)){
                n_q=ogeOrbitClear(n_q,(((orsLineW(n_rank)*min(1.5,(330./max(1.,orsLineW(n_rank)))))*0.5)+10.));
            }
        }
    }
#endif
#if (ORS_ART==1)
    {
        if(((n_part==2)&&(!n_over))){
            n_q=ogeResultArt(n_j,float4(736.,360.,320.,204.),n_t);
        }
    }
#else
#if (ORS_HERO==1)
    {
        if(((n_part==2)&&(n_t>=0.18))){
            n_q=ogeFaded(ogeResHero(n_j,n_rank,float(((ORS_HUDA==1)?862:736)),466.,166.,(n_t-0.52)),ogeResEase(((n_t-0.18)/0.34)));
        }
    }
#endif
#endif
#if (ORS_STAY==1)
    {
        if(((n_part==2)&&OGE_RESULT_STAY)){
            n_q=off();
        }
    }
#endif
#if (ORS_HUDA==1)
    {
        if(((n_part==2)&&(n_j>=2))){
            n_q=off();
        }
        if((((n_part==2)&&(n_j>=2))&&(n_t>=0.52))){
            n_q=ogeFaded(ogeResultArt((n_j-2),float4(658.,368.,236.,196.),(n_t-0.52)),ogeResEase(((n_t-0.52)/0.34)));
        }
    }
#endif
    if((n_part==3)){
        if(((n_j<2)&&n_showCard)){
            n_q=ogeResPanel(n_j,n_tier,n_px,n_cardY,n_pw,n_ph,n_open);
        }
        if(((n_j==2)&&n_showCard)){
            n_q=ogeBand(n_px,((n_cardY-(n_ph*0.5))+48.),n_W,1.5,0.2,0.,OGE_C_ffdc66,(0.45*n_open));
        }
        if((((n_j==3)&&n_showCard)&&(ORS_STATS>0))){
            n_q=ogeBand(n_px,246.,n_W,1.5,0.2,0.,OGE_C_a8f0ff,(0.32*n_open));
        }
        if((((((n_j==4)&&n_showCard)&&(ORS_SCORE==1))&&n_fresh)&&(n_t>=0.72))){
            n_q=ogeSoft(ogeShape(SHAPE_DISC,n_px,n_scoreY,230.,60.,0.,0.,1.,OGE_C_ffdc66,(0.24*sat(((n_t-0.72)/0.25)))),42.);
        }
        if((((n_j==5)&&(ORS_RANK==1))&&(n_t>=0.78))){
            n_q=ogePlate(n_rx,n_rankLabelY,94.,20.,8.,0.,OGE_C_0c0824,OGE_C_0c0824,(0.72*sat(((n_t-0.78)/0.16))));
        }
    }
    if(((n_part==4)&&n_showCard)){
        n_q=ogeRunShadow(0,16,0,n_j,n_L,((n_cardY-(n_ph*0.5))+26.),min(1.375,(320./ogeDen(ORS_TITLE_W))),0,rgba(OGE_C_fff8e1,n_open),1.5);
    }
    if((n_part==5)){
#if (((ORS_SCORE==0)&&(ORS_RANK==0))&&(ORS_ART==0))
        {
            if((n_j<6)){
                n_q=ogeRunShadow(0,10,0,n_j,n_px,210.,3.5,1,rgba(OGE_C_fff8e1,n_open),2.5);
            }
        }
#else
        {
            if((n_showCard&&(n_j<6))){
                n_q=ogeRunQuad(0,10,0,n_j,n_R,((n_cardY-(n_ph*0.5))+26.),1.,2,rgba(OGE_C_a8f0ff,(0.88*n_open)));
            }
            if((((ORS_SCORE==1)&&(n_j>=6))&&(n_j<11))){
                n_q=ogeRunQuad(0,2,0,(n_j-6),n_L,(n_scoreY-54.),1.125,0,rgba(OGE_C_a8f0ff,n_open));
            }
#if (ORS_VALUE==1)
            {
                if((n_j==11)){
                    int n_d=ogeResValue();
                    n_q=ogeWordPlate((98+n_d),(n_R-(orsValueW(n_d)*0.5625)),(n_scoreY-54.),1.125,rgba(ogeValueInk(n_d),n_open));
                }
            }
#endif
        }
#endif
    }
#if (ORS_SCORE==1)
    {
        float n_u=(1.-sat(((n_t-0.1)/0.62)));
        float n_k=(1.-((n_u*n_u)*n_u));
        float n_z=(1.-sat(((n_t-0.72)/0.2)));
        float n_bump=((n_t>=0.72)?(1.+((0.025*n_z)*n_z)):1.);
        float n_lo=n_n.x;
        float n_hi=n_n.y;
        if((n_u>.0005)){
            float n_a=(n_n.y*n_k);
            float n_b=((n_n.x*n_k)+((n_a-floor(n_a))*1000000.));
            int n_more=((n_b>=1000000.)?1:0);
            n_hi=(floor(n_a)+float(n_more));
            n_lo=floor((n_b-float((n_more*1000000))));
        }
#if (ORS_CURVED==1)
        {
            float n_unitR=OGE_NIL;
            float n_unitW=((ORS_UNIT>0.)?((ORS_UNIT+8.)*1.5):OGE_NIL);
#if (ORS_UNIT_TYPE==1)
            {
                n_unitR=(((ctWidth(ORS_UNIT_WORD)/1024.)*0.54)+0.1);
                n_unitW=0.;
            }
#endif
            float n_refW=max(0.01,ogeResNumW(n_n.x,n_n.y,1.));
            float n_high=min(82.,(((n_W-10.)-((ORS_UNIT_TYPE==1)?OGE_NIL:((ORS_UNIT+8.)*1.5)))/ogeDen((n_refW+n_unitR))));
            float n_edge=((n_px-((((n_refW*n_high)+(n_unitR*n_high))+n_unitW)*0.5))+(n_refW*n_high));
            if(((n_part==6)&&(n_t>=0.1))){
                float n_gold=sat(((n_t-0.72)/0.25));
                if(((n_j==0)&&(n_gold<.9995))){
                    n_q=ogeResNum(n_lo,n_hi,n_edge,n_scoreY,(n_high*n_bump),LOOK_OS_COUNT,1.);
                }
                if(((n_j==1)&&(n_gold>.0005))){
                    n_q=ogeResNum(n_lo,n_hi,n_edge,n_scoreY,(n_high*n_bump),(n_fresh?LOOK_OS_RECORD:LOOK_OS_SCORE),n_gold);
                }
            }
            if(((n_part==7)&&(n_t>=0.1))){
                float n_uh=(n_high*0.54);
#if (ORS_UNIT_TYPE==0)
                {
                    n_q=ogeRunShadow(0,91,0,n_j,(n_edge+12.),(n_scoreY+(n_high*0.24)),1.5,0,rgba(OGE_C_fff8e1,0.95),1.5);
                }
#else
                {
                    if((n_j==0)){
                        n_q=ogeTextQuad(ORS_UNIT_WORD,0.,0.,(n_edge+(n_high*0.1)),((n_scoreY+(n_high*0.37))-(n_uh*0.38)),n_uh,0,(n_fresh?LOOK_OS_RECORD:LOOK_OS_SCORE),1.);
                    }
                }
#endif
            }
        }
#else
        {
            float n_digits=(ogeResLen(n_n.x,n_n.y)*8.);
            float n_small=((ORS_UNIT>0.)?0.34:OGE_NIL);
            float n_wide=(n_digits+(n_small*(ORS_UNIT+6.)));
            float n_s=min(4.75,((n_W-10.)/ogeDen(n_wide)));
            float n_edge=((n_px-((n_wide*n_s)*0.5))+(n_digits*n_s));
            if(((n_part==6)&&(n_t>=0.1))){
                n_q=ogeRunShadow(2,ogeResInt(n_lo),ogeResInt(n_hi),n_j,n_edge,n_scoreY,(n_s*n_bump),2,rgba(((n_t<0.8)?OGE_C_fffaf0:(n_fresh?OGE_C_ffe67a:OGE_C_ffdc66)),1.),3.);
            }
            if(((n_part==7)&&(n_t>=0.1))){
                n_q=ogeRunShadow(0,91,0,n_j,(n_edge+((n_small*6.)*n_s)),((n_scoreY+(7.5*n_s))-((8.*n_small)*n_s)),(n_small*n_s),0,rgba(OGE_C_fff8e1,0.95),1.5);
            }
        }
#endif
    }
#endif
#if (ORS_BEST==1)
    {
        if((((!n_fresh)&&(n_t>=0.72))&&((n_n.z+n_n.w)>0.5))){
            float n_a=sat(((n_t-0.72)/0.18));
            if(((n_part==8)&&(n_j<5))){
                n_q=ogeRunQuad(0,11,0,n_j,(n_L+10.),n_bestY,1.125,0,rgba(OGE_C_a8f0ff,(0.9*n_a)));
            }
            if((n_part==9)){
#if (ORS_CURVED==1)
                {
                    if((n_j==0)){
                        n_q=ogeResNum(n_n.z,n_n.w,(n_R-10.),n_bestY,min(26.,(220./max(0.01,ogeResNumW(n_n.z,n_n.w,1.)))),LOOK_OS_BEST,n_a);
                    }
                }
#else
                {
                    n_q=ogeRunQuad(2,ogeResInt(n_n.z),ogeResInt(n_n.w),n_j,(n_R-10.),n_bestY,min(1.5,(220./ogeDen((ogeResLen(n_n.z,n_n.w)*8.)))),2,rgba(OGE_C_fff8e1,n_a));
                }
#endif
            }
        }
    }
#endif
#if (ORS_SCORE==1)
    {
        if((((n_part==10)&&n_fresh)&&(n_t>=0.72))){
            float n_u=(1.-sat(((n_t-0.72)/0.24)));
            float n_k=(1.+((0.24*n_u)*n_u));
            float n_a=sat(((n_t-0.72)/0.14));
            if((n_j<3)){
                n_q=ogeResRecord(n_j,n_px,n_bestY,n_k,(n_t-0.72),n_a);
            }
            if(((n_j==3)||(n_j==4))){
                n_q=star(float2((n_px+(float(((n_j==3)?(0-118):118))*n_k)),n_bestY),(8.5*n_k),(((n_j==3)?(0.-1.2):1.2)*n_t),OGE_C_ffdc66,n_a);
            }
            if((n_j>=5)){
                n_q=ogeRunQuad(0,5,0,(n_j-5),n_px,n_bestY,(1.125*n_k),1,rgba(OGE_C_fff8e1,n_a));
            }
        }
    }
#endif
#if (ORS_LIST==1)
    {
        if((n_part==11)){
            n_q=ogeResultList(n_j,float4(n_px,356.,n_W,204.),n_t);
        }
    }
#else
#if (ORS_STATS>0)
    {
        if(((n_part>=11)&&(n_part<=13))){
            bool n_twoCol=(ORS_STATS>4);
            int n_per=((n_part==11)?1:((n_part==12)?ORS_LABEL:((ORS_CURVED==1)?1:10)));
            int n_i=ogeDivI(n_j,n_per);
            int n_k=(n_j-(n_i*n_per));
            float n_from=(0.34+(0.06*float(n_i)));
            float n_a=sat(((n_t-n_from)/0.16));
            float n_slide=(10.*(1.-ogeResEase(n_a)));
            float4 n_v4=state(((ORS_ROW+2)+(n_i/4)));
            int n_m=(n_i%4);
            float n_v=((n_m==0)?n_v4.x:((n_m==1)?n_v4.y:((n_m==2)?n_v4.z:n_v4.w)));
            float n_rowH=((ORS_STATS<=2)?54.:((ORS_STATS==3)?50.:44.));
            int n_col=(n_twoCol?(n_i%2):0);
            int n_line=(n_twoCol?(n_i/2):n_i);
            float n_cw=(n_twoCol?((n_W-16.)*0.5):n_W);
            float n_xL=(n_L+(float(n_col)*(n_cw+16.)));
            float n_xR=(n_xL+n_cw);
            float n_ry=(n_twoCol?(284.+float((n_line*62))):(354.+((float(n_line)-(float((ORS_STATS-1))*0.5))*n_rowH)));
            if(((n_i<ORS_STATS)&&(n_a>.0005))){
                if(((n_part==11)&&(n_twoCol||((n_i%2)==0)))){
                    n_q=ogePlate((((n_xL+n_xR)*0.5)+n_slide),n_ry,(n_cw-2.),(n_twoCol?50.:(n_rowH-8.)),8.,0.,OGE_C_a8f0ff,OGE_C_a8f0ff,(0.045*n_a));
                }
                if((n_part==12)){
                    n_q=ogeRunQuad(0,(28+n_i),0,n_k,((n_xL+12.)+n_slide),(n_twoCol?(n_ry-11.):n_ry),min((n_twoCol?1.:1.25),((n_twoCol?(n_cw-16.):(n_cw*0.54))/ogeDen(orsLabelW(n_i)))),0,rgba(OGE_C_c8e4ff,(0.94*n_a)));
                }
                if((n_part==13)){
                    float n_vy=(n_twoCol?(n_ry+11.):n_ry);
                    float n_maxW=(n_twoCol?(n_cw-16.):(n_cw*0.4));
                    float n_val=floor(((n_v*ogeResEase(((n_t-n_from)/0.42)))+0.25));
#if (ORS_CURVED==1)
                    {
                        n_q=ogeResNum(n_val,0.,((n_xR-12.)+n_slide),(n_vy+2.),min(float((n_twoCol?22:28)),(n_maxW/max(0.01,ogeResNumW(n_v,0.,1.)))),LOOK_OS_STAT,n_a);
                    }
#else
                    {
                        n_q=ogeRunQuad(2,ogeResInt(n_val),0,n_k,((n_xR-12.)+n_slide),n_vy,min((n_twoCol?1.375:1.625),(n_maxW/ogeDen((ogeResLen(n_v,0.)*8.)))),2,rgba(OGE_C_fffaf0,n_a));
                    }
#endif
                }
            }
        }
    }
#endif
#endif
#if (ORS_RANK==1)
    {
        if(((n_part==14)&&(n_t>=0.78))){
            n_q=ogeRunQuad(0,3,0,n_j,n_rx,n_rankLabelY,1.,1,rgba(OGE_C_ffe082,sat(((n_t-0.78)/0.16))));
        }
        if(((n_part==15)&&(n_t>=0.78))){
            float n_u=(1.-sat(((n_t-0.78)/0.16)));
            bool n_fat=((ogeRunLen(0,ogeRankWord(n_rank),0)*8)>int((n_letterW-0.5)));
            float4 n_ink=float4(ogeRankInk(n_tier),1.);
#if defined(OGE_RANK_TYPE)
            {
                if((n_tier>=5)){
                    n_ink=ogeFoilTint(0,0.12,false);
                }
                float n_p=min((1.+((0.16*n_u)*n_u)),(n_rw/ogeDen((n_letterW*n_big))));
                n_q=ogeRankName(n_j,n_rank,n_rx,n_rankY,(((2.*ogeRankHalf(n_tier,((n_letterW*n_big)/ogeDen(ogeRankStep(n_tier)))))*n_p)-16.),((((110.*ogeRankScale(n_tier))+12.)*n_p)-16.),n_ink);
            }
#else
            {
                if((n_tier>=5)){
                    n_ink=ogeFoilTint((n_j/2),0.12,n_fat);
                }
                n_q=ogeRunPop(0,ogeRankWord(n_rank),0,n_j,n_rx,n_rankY,min((n_big*(1.+((0.16*n_u)*n_u))),(n_rw/ogeDen(n_letterW))),1,n_ink);
            }
#endif
        }
        float n_wide=orsLineW(n_rank);
        float n_ls=min(1.5,(330./max(1.,n_wide)));
        float n_a=sat(((n_t-0.94)/0.16));
        if((((n_part==16)&&(n_t>=0.94))&&(n_wide>.0005))){
            n_q=ogeBand(n_rx,n_lineY,min(372.,((n_wide*n_ls)+84.)),32.,0.36,0.2,OGE_C_0c0824,(0.9*n_a));
        }
        if(((n_part==17)&&(n_t>=0.94))){
            float4 n_ink=float4(ogeRankInk(n_tier),n_a);
            if((n_tier>=5)){
                n_ink=float4(1.,0.98,0.94,n_a);
            }
            n_q=ogeRunShadow(0,ogeRankLine(n_rank),0,n_j,n_rx,n_lineY,n_ls,1,n_ink,2.);
        }
    }
#endif
    return n_q;
}
Quad ogeResultPart(int n_j){
    float n_scene=state((ORS_ROW+1)).x;
    Quad n_q=off();
#if (ORS_TITLE==1)
    {
        if(((((n_scene<0.5)&&(int(floor(state(ROW_OS_MENU).x+.5))==2))&&(!ogeCreditsOn()))&&(!ogeLoading()))){
            n_q=ogeResTitle(n_j);
        }
    }
#endif
#if (ORS_ON==1)
    {
        if(((n_scene>2.5)&&(ogePhotoView()==0))){
            n_q=ogeResCard(n_j);
        }
    }
#endif
    return n_q;
}
#endif
#ifdef OGE_K_GUIDE
float ogeGuideWidth(int w,int from,int n,int half0){float a=OGE_NIL;[loop] for(float at=0.;at<9.5;at+=1.){int i=int(at+.5);if(i<n)a+=ogeGlyphAdvance(ogeTextGlyph(0,w,from+i),half0);}return a;}
Quad ogeGuideChar(int w,int from,int n,int k,float x,float y,float s,float4 tint){
    if(k>=n)return off();
    int half0=ogeTextHalf();
    x+=(ogeGuideWidth(w,from,k,half0)-ogeGuideWidth(w,from,n,half0)*.5)*s;
    return ogeResolveRun(ogeRunQuad(4,ogeTextGlyph(0,w,from+k),0,0,x,y,s,0,tint));
}
Quad ogeGuidePart(int j){
    Quad q;q.rim=float4(0.,0.,0.,0.);q.drop=float4(0.,0.,0.,0.);
    int dev=ogeGuideDevice(),rows=OGE_K_GUIDE_ROWS;
    if(j==0){q=box(-90,float2(480.,290.),float2(640.,float(rows)*83.+4.),0.,float4(1.,1.,1.,1.));return q;}
    int r=(j-1)/36,k=j-1-r*36;
    if(r>=rows)return off();
    float cy=290.+(float(r)-float(rows)*.5+.5)*83.;
    r=OGE_K_GUIDE_ROWOF;
    int w=34+r;
    float4 cap=OGE_K_GUIDE_CAP;
    float2 txt=OGE_K_GUIDE_TXT;
    float3 pic=OGE_K_GUIDE_PIC;
    float gap=cap.w>0.?14.:OGE_NIL;
    float x0=320.-(cap.z+gap+cap.w)*.5+cap.z*.5,x1=320.+(cap.z+gap+cap.w)*.5-cap.w*.5;
    if(k<2){
        if(dev>0||cap.x<.5){if(k==1)return off();q=box(-92,float2(320.,cy),float2(66.,66.),0.,float4(1.,1.,1.,1.));q.tag.z=dev==1?pic.y:dev==2?pic.x:pic.z;return q;}
        if(k==1&&cap.w<=0.)return off();
        return box(-91,float2(k==0?x0:x1,cy),float2(k==0?cap.z:cap.w,50.),0.,float4(1.,1.,1.,1.));
    }
    if(k<9){
        if(dev>0)return off();
        int a=int(cap.x),b=int(cap.y),i=k-2;
        if(i<a)return ogeGuideChar(w,0,a,i,x0,cy-4.,2.,rgba(OGE_C_fff8e1,1.));
        return ogeGuideChar(w,a,b,i-a,x1,cy-4.,2.,rgba(OGE_C_fff8e1,1.));
    }
    int from=int(cap.x+cap.y),nn=int(txt.x),ns=int(txt.y);
    if(k<25){
        int i=(k-9)/2;bool body=k-9-i*2==1;float sh=body?OGE_NIL:2.,y=cy-(ns>0?14.:OGE_NIL);
        return ogeGuideChar(w,from,nn,i,635.+sh,y+sh,2.,body?rgba(OGE_C_fff8e1,1.):rgba(OGE_C_0c0824,.9));
    }
    if(k<35)return ogeGuideChar(w,from+nn,ns,k-25,635.,cy+19.,1.25,rgba(OGE_C_ffe28a,1.));
    return off();
}
#ifdef OGE_K_COACH
Quad ogeCoachRow(int j){
    int n=j/19,k=j-n*19,c=ogeGuideDevice()*4+n,v=int(state(ROW_OS_MENU_DEVICE).w+.5);
    if(n>3 OGE_K_COACH_WATCH)return off();
    float4 a=OGE_K_COACH_A;
    float4 b=OGE_K_COACH_B;
    int mask=int(b.y+.5),seen=v-(v/512)*512,fresh=v/512-(v/262144)*512,r=int(b.x+.5),way=int(b.w+.5);
    bool did=(seen&mask)!=0;
    if(mask==0||(did&&(fresh&mask)==0))return off();
    float age=did?float(v/262144)/63.:OGE_NIL,gone=smoothstep(.62,1.,age),fade=1.-gone,s=a.w,mid=OGE_K_COACH_Y-14.*gone;
    float clock=state(ROW_OS_MENU_DEVICE).z*.001,thin=did?1.:clock>0.?1.-smoothstep(2.6,3.2,clock):OGE_NIL,ink=.68+.32*thin;
    float beat=ogeTime()*.75+float(n)*.3;beat-=floor(beat);
    float push=did?OGE_NIL:smoothstep(.08,.16,beat)*(1.-smoothstep(.34,.44,beat)),back0=did?OGE_NIL:smoothstep(.56,.64,beat)*(1.-smoothstep(.82,.92,beat));
    float lean=way==0?OGE_NIL:way==3||way==5?-push:way==4||way==6?push:back0-push;
    float px=a.x+(10.+a.z*.5)*s;
    if(k==0){Quad q=box(-92,float2(a.x+a.y*s*.5,mid),float2(a.y*s,50.*s),0.,float4(1.,1.,1.,(.42+.46*thin)*fade));q.tag.z=-4.;return q;}
    if(k<4&&did){
        if(k!=1)return off();
        float pop=1.+.35*sin(3.14159*sat(age*4.));
        Quad q=box(-92,float2(px,mid),float2(40.,40.)*s*pop,0.,float4(1.,1.,1.,fade));q.tag.z=-3.;return q;
    }
    if(b.z>-.5){
        if(k==3){
            if(push<=0.||way!=0)return off();
            Quad q=box(-92,float2(px,mid),float2(46.,46.)*s*(.9+.3*sat((beat-.08)*3.)),0.,float4(1.,1.,1.,ink*sat(1.-(beat-.08)*3.)));q.tag.z=-1.;return q;
        }
        if(k!=1&&k<11)return off();
        if(k==1){
            bool tall=way==2||way>4;
            Quad q=box(-92,float2(px+(tall||way==0?OGE_NIL:lean*4.*s),mid+(tall?lean*5.*s:push*(way==0?1.5:OGE_NIL)*s)),float2(46.,46.)*s*(way==0?1.-.13*push:1.),tall?OGE_NIL:lean*.42,float4(1.,1.,1.,ink));q.tag.z=b.z;return q;
        }
    }
    float4 cap=OGE_K_COACH_CAP;
    float2 name=OGE_K_COACH_NAME;
    int w=34+r;float cs=.76*s;
    if(k<11){
        if(did||k==3)return off();
        int at=int(cap.x+.5),i=k-4;bool two=cap.w>0.,second=k<4?k==2:i>=at;
        if(k==2&&!two)return off();
        float down=two&&second?back0:push,gap=two?14.:OGE_NIL,all=cap.z+gap+cap.w,x=px+((second?all*.5-cap.w*.5:cap.z*.5-all*.5))*cs,y=mid+4.*down*s;
        if(k<4){Quad q=box(-91,float2(x,y),float2(second?cap.w:cap.z,50.)*cs,0.,float4(1.,1.,1.,ink));q.tag.z=down;return q;}
        return ogeGuideChar(w,second?at:0,second?int(cap.y+.5):at,second?i-at:i,x,y-3.*s,2.*cs,rgba(OGE_C_fff8e1,ink));
    }
    return ogeGuideChar(w,int(name.y+.5),int(name.x+.5),k-11,a.x+(18.+a.z+(a.y-a.z-28.)*.5)*s,mid,1.5*s,rgba(did?OGE_C_ffdf77:OGE_C_fff8e1,ink*fade));
}
#else
Quad ogeCoachRow(int j){return off();}
#endif
#ifdef OGE_K_AIM
Quad ogeAimPart(int j){
    float t=state(ROW_OS_MENU_DEVICE).z*.001;
    if(t<=0. OGE_K_AIM_HIDE)return off();
    float a=sat(t*5.)*sat((4.5-t)*3.),y=OGE_K_AIM_CY-10.*(1.-sat(t*5.));
    if(j==0){Quad q=box(-92,float2(OGE_K_AIM_CX,y),float2(OGE_K_AIM_W,OGE_K_AIM_H),0.,float4(1.,1.,1.,(.92-.4*smoothstep(2.6,3.2,t))*a));q.tag.z=-4.;return q;}
#ifdef OGE_K_AIM_PICS
    if(j<13){
        int i=j<7?j-1:j-7;
        if(i>=OGE_K_AIM_P)return off();
        float x=OGE_K_AIM_PX;
        if(j>6){Quad q=box(-92,float2(x+17.*OGE_K_AIM_K,y+OGE_K_AIM_PY+17.*OGE_K_AIM_K),float2(34.,34.)*OGE_K_AIM_K,0.,float4(1.,1.,1.,a));q.tag.z=i<OGE_K_AIM_G?-5.:-6.;return q;}
        int no=OGE_K_AIM_NO;
        float4 r=ogeArtRect(no);
        return ogeArt(no,x,y+OGE_K_AIM_PY,52.*OGE_K_AIM_K*min(1.,r.w/max(1.,r.z)),0.,a);
    }
#endif
    if(j<13||j>=13+OGE_K_AIM_N)return off();
    float x=OGE_K_AIM_X,row=OGE_K_AIM_ROW;
    return ogeResolveRun(ogeRunQuad(4,ogeTextGlyph(0,OGE_K_AIM_WORD,j-13),0,0,x,y+row,OGE_K_AIM_S,0,rgba(OGE_C_fff8e1,a)));
}
#else
Quad ogeAimPart(int j){return off();}
#endif
Quad ogeCoachPart(int j){if(j<76)return ogeCoachRow(j);if(j<109)return ogeAimPart(j-76);return off();}
float4 ogeGuideShade(int piece,float2 uv,float4 tag,float2 size){
    float2 p=uv*size;
    if(OGE_P_90){
        float y=p.y-2.,r=floor(y/83.);
        float3 c=rgba(OGE_C_171235,1.).rgb;
        if(ogeGuideOdd(r)<.5&&abs(p.x-size.x*.5)<size.x*.5-9.&&abs(y-r*83.-41.5)<39.5)c=rgba(OGE_C_28225e,1.).rgb;
        if(abs(p.x-size.x*.5)<1.&&p.y>9.&&p.y<size.y-9.)c=rgba(OGE_C_7a70b8,1.).rgb;
        if((p.y<2.||p.y>size.y-2.)&&abs(p.x-size.x*.5)<size.x*.5-6.)c=rgba(OGE_C_ffdf77,1.).rgb;
        return ogeInk(float4(c,1.));
    }
    float2 u=p-size*.5;
    if(OGE_P_92&&tag.z<-.5){
        if(tag.z<-3.5&&tag.z>-4.5)return ogeInk(float4(rgba(OGE_C_0c0824,1.).rgb,1.-smoothstep(-.6,.6,distCut(u,size*.5-1.,9.))));
        u*=66./size.y;
        float e=length(u);
        if(tag.z<-4.5){
            float m=tag.z>-5.5?abs(e-19.)-5.5:min(ogeGuideCap(u,float2(-16.,-16.),float2(16.,16.),6.),ogeGuideCap(u,float2(16.,-16.),float2(-16.,16.),6.));
            return ogeInk(float4(lerp(tag.z>-5.5?float3(.35,1.,.5):float3(1.,.36,.3),rgba(OGE_C_0c0824,1.).rgb,smoothstep(-.8,.8,m)),1.-smoothstep(4.2,5.8,m)));
        }
        if(tag.z<-2.5)return ogeInk(float4(lerp(rgba(OGE_C_ffdf77,1.).rgb,rgba(OGE_C_171235,1.).rgb,1.-smoothstep(-.6,.6,min(ogeGuideCap(u,float2(-13.,1.),float2(-4.,11.),3.4),ogeGuideCap(u,float2(-4.,11.),float2(14.,-10.),3.4)))),1.-smoothstep(31.,32.5,e)));
        return ogeInk(float4(rgba(OGE_C_ffdf77,1.).rgb,1.-smoothstep(-.8,.8,abs(e-29.)-2.)));
    }
    float fit=OGE_P_91?50./size.y:66./size.y;
    u*=fit;size*=fit;
    if(OGE_P_91){
        float top0=distCut(u+float2(0.,3.),size*.5-float2(1.,4.),9.),low=distCut(u-float2(0.,2.),size*.5-float2(1.,3.),9.);
        if(min(top0,low)>0.)return float4(0.,0.,0.,0.);
        if(top0>0.)return ogeInk(rgba(OGE_C_4d4382,1.));
        if(top0>-3.)return ogeInk(rgba(tag.z>.5?OGE_C_ffdf77:OGE_C_7ef6ff,1.));
        return ogeInk(rgba(tag.z>.5?OGE_C_4d4382:OGE_C_1b1745,1.));
    }
    float d=length(u),ic=tag.z,hold=step(99.,ic),a=1.-smoothstep(31.,32.5,d),o=9.,h=9.;
    float2 v=u;ic-=hold*100.;
#ifdef OGE_K_GPIC_up
    if(ic<0.5){o=ogeGuideArrow(v);}else
#endif
#ifdef OGE_K_GPIC_down
    if(ic<1.5){v.y=-v.y;o=ogeGuideArrow(v);}else
#endif
#ifdef OGE_K_GPIC_turn
    if(ic<2.5){float an=atan2G(v.y,v.x),arc=max(abs(length(v)-13.)-3.2,(an>-.75&&an<.15)?3.:-3.);float2 e=v-float2(13.,-9.);o=min(arc,max(max(e.x-6.,e.y-6.),-(e.x+e.y)*.707-1.));}else
#endif
#ifdef OGE_K_GPIC_star
    if(ic<3.5){float an=atan2G(v.x,-v.y),m=abs(ogeGuideMod(an+.6283,1.2566)-.6283);o=length(v)*cos(m)-8.-(1.-m/.6283)*8.;}else
#endif
#ifdef OGE_K_GPIC_pause
    if(ic<4.5){o=max(abs(abs(v.x)-7.)-4.,abs(v.y)-13.);}else
#endif
#ifdef OGE_K_GPIC_hop
    if(ic<5.5){o=min(length(v-float2(0.,-10.6))-7.9,min(max(min(abs(v.x),abs(abs(v.x)-7.2))-1.9,abs(v.y-(abs(v.x)<3.6?6.2:4.2))-(abs(v.x)<3.6?6.2:4.2)),max(abs(v.x)-16.,abs(v.y-17.4)-2.3)));}else
#endif
#ifdef OGE_K_GPIC_tap
    if(ic<6.5){o=min(length(v)-7.2,abs(length(v)-15.9)-2.1);}else
#endif
#ifdef OGE_K_GPIC_A
    if(ic<7.5){v=float2(abs(u.x),u.y);o=min(ogeGuideCap(v,float2(0.,-13.),float2(10.,13.),2.3),ogeGuideCap(v,float2(0.,5.),float2(6.,5.),2.));}else
#endif
#ifdef OGE_K_GPIC_B
    if(ic<8.5){o=min(ogeGuideCap(v,float2(-7.,-12.),float2(-7.,12.),2.3),max(min(abs(ogeGuideCap(v,float2(-7.,-6.),float2(2.,-6.),6.))-2.2,abs(ogeGuideCap(v,float2(-7.,6.),float2(3.,6.),6.))-2.2),-7.-v.x));}else
#endif
#ifdef OGE_K_GPIC_menu
    if(ic<9.5){o=max(abs(v.x)-12.,min(abs(v.y),abs(abs(v.y)-8.5))-2.2);}else
#endif
#ifdef OGE_K_GPIC_X
    if(ic<10.5){o=min(ogeGuideCap(v,float2(-8.,-12.),float2(8.,12.),2.4),ogeGuideCap(v,float2(8.,-12.),float2(-8.,12.),2.4));}else
#endif
#ifdef OGE_K_GPIC_mouse
    if(ic<11.5){float mb=length(float2(v.x,max(abs(v.y)-6.,0.)))-12.;o=min(abs(mb)-1.7,max(mb,min(abs(v.y+3.),max(abs(v.x),v.y+3.))-1.2));h=max(mb+3.2,max(v.x+2.2,v.y+6.2));}else
#endif
#ifdef OGE_K_GPIC_trigger
    if(ic<12.5){o=min(ogeGuideCap(v,float2(-1.,0.),float2(6.,16.),5.),abs(length(v-float2(-3.,-9.))-8.)-2.2);h=ogeGuideCap(v,float2(-13.,-3.),float2(-11.,6.),3.2);}else
#endif
#ifdef OGE_K_GPIC_triggerR
    if(ic<13.5){v=float2((abs(u.x)-12.)/.7,u.y/.7);o=min(ogeGuideCap(v,float2(-1.,0.),float2(6.,16.),5.),abs(length(v-float2(-3.,-9.))-8.)-2.2);h=ogeGuideCap(v,float2(-13.,-3.),float2(-11.,6.),3.2);o*=.7;if(u.x<0.){o=abs(o)-.7;h=9.;}h*=.7;}else
#endif
#ifdef OGE_K_GPIC_triggerL
    if(ic<14.5){v=float2((abs(u.x)-12.)/.7,u.y/.7);o=min(ogeGuideCap(v,float2(-1.,0.),float2(6.,16.),5.),abs(length(v-float2(-3.,-9.))-8.)-2.2);h=ogeGuideCap(v,float2(-13.,-3.),float2(-11.,6.),3.2);o*=.7;if(u.x>0.){o=abs(o)-.7;h=9.;}h*=.7;}else
#endif
#ifdef OGE_K_GPIC_triggers
    if(ic<15.5){v=float2((abs(u.x)-12.)/.7,u.y/.7);o=min(ogeGuideCap(v,float2(-1.,0.),float2(6.,16.),5.),abs(length(v-float2(-3.,-9.))-8.)-2.2);h=ogeGuideCap(v,float2(-13.,-3.),float2(-11.,6.),3.2);o*=.7;h*=.7;}else
#endif
#ifdef OGE_K_GPIC_hand
    if(ic<16.5){v=float2(.94*u.x+.34*u.y,.94*u.y-.34*u.x)/.8;o=min(ogeGuideCap(v,float2(-1.,0.),float2(6.,16.),5.),abs(length(v-float2(-3.,-9.))-8.)-2.2);h=ogeGuideCap(v,float2(-13.,-3.),float2(-11.,6.),3.2);h=9.;o*=.8;v=abs(u);h=max(abs(length(v)-23.)-1.6,v.y-v.x*.6);}else
#endif
#ifdef OGE_K_GPIC_joy0
    if(ic<17.5){o=min(ogeGuideCap(v,float2(-8.,11.),float2(8.,11.),3.2),min(ogeGuideCap(v,float2(0.,9.),float2(0.,-1.),2.4),length(v-float2(0.,-6.))-6.5));}else
#endif
#ifdef OGE_K_GPIC_pad0
    if(ic<18.5){o=length(u)-9.7;}else
#endif
#ifdef OGE_K_GPIC_joy1
    if(ic<19.5){o=min(ogeGuideCap(v,float2(-8.,11.),float2(8.,11.),3.2),min(ogeGuideCap(v,float2(0.,9.),float2(0.,-1.),2.4),length(v-float2(0.,-6.))-6.5));v=float2(-u.x,abs(u.y));h=min(h,ogeGuideCap(v,float2(19.,5.),float2(23.,0.),1.7));}else
#endif
#ifdef OGE_K_GPIC_pad1
    if(ic<20.5){o=length(u)-9.7;v=float2(-u.x,abs(u.y));o=min(o,ogeGuideCap(v,float2(19.,5.),float2(23.,0.),1.7));}else
#endif
#ifdef OGE_K_GPIC_joy2
    if(ic<21.5){o=min(ogeGuideCap(v,float2(-8.,11.),float2(8.,11.),3.2),min(ogeGuideCap(v,float2(0.,9.),float2(0.,-1.),2.4),length(v-float2(0.,-6.))-6.5));v=float2(u.x,abs(u.y));h=min(h,ogeGuideCap(v,float2(19.,5.),float2(23.,0.),1.7));}else
#endif
#ifdef OGE_K_GPIC_pad2
    if(ic<22.5){o=length(u)-9.7;v=float2(u.x,abs(u.y));o=min(o,ogeGuideCap(v,float2(19.,5.),float2(23.,0.),1.7));}else
#endif
#ifdef OGE_K_GPIC_joy3
    if(ic<23.5){o=min(ogeGuideCap(v,float2(-8.,11.),float2(8.,11.),3.2),min(ogeGuideCap(v,float2(0.,9.),float2(0.,-1.),2.4),length(v-float2(0.,-6.))-6.5));v=float2(abs(u.x),abs(u.y));h=min(h,ogeGuideCap(v,float2(19.,5.),float2(23.,0.),1.7));}else
#endif
#ifdef OGE_K_GPIC_pad3
    if(ic<24.5){o=length(u)-9.7;v=float2(abs(u.x),abs(u.y));o=min(o,ogeGuideCap(v,float2(19.,5.),float2(23.,0.),1.7));}else
#endif
#ifdef OGE_K_GPIC_joy4
    if(ic<25.5){o=min(ogeGuideCap(v,float2(-8.,11.),float2(8.,11.),3.2),min(ogeGuideCap(v,float2(0.,9.),float2(0.,-1.),2.4),length(v-float2(0.,-6.))-6.5));v=float2(abs(u.x),-u.y);h=min(h,ogeGuideCap(v,float2(5.,20.),float2(0.,24.),1.7));}else
#endif
#ifdef OGE_K_GPIC_pad4
    if(ic<26.5){o=length(u)-9.7;v=float2(abs(u.x),-u.y);o=min(o,ogeGuideCap(v,float2(5.,20.),float2(0.,24.),1.7));}else
#endif
#ifdef OGE_K_GPIC_joy8
    if(ic<27.5){o=min(ogeGuideCap(v,float2(-8.,11.),float2(8.,11.),3.2),min(ogeGuideCap(v,float2(0.,9.),float2(0.,-1.),2.4),length(v-float2(0.,-6.))-6.5));v=float2(abs(u.x),u.y);h=min(h,ogeGuideCap(v,float2(5.,20.),float2(0.,24.),1.7));}else
#endif
#ifdef OGE_K_GPIC_pad8
    if(ic<28.5){o=length(u)-9.7;v=float2(abs(u.x),u.y);o=min(o,ogeGuideCap(v,float2(5.,20.),float2(0.,24.),1.7));}else
#endif
#ifdef OGE_K_GPIC_joy12
    if(ic<29.5){o=min(ogeGuideCap(v,float2(-8.,11.),float2(8.,11.),3.2),min(ogeGuideCap(v,float2(0.,9.),float2(0.,-1.),2.4),length(v-float2(0.,-6.))-6.5));v=float2(abs(u.x),abs(u.y));h=min(h,ogeGuideCap(v,float2(5.,20.),float2(0.,24.),1.7));}else
#endif
#ifdef OGE_K_GPIC_pad12
    if(ic<30.5){o=length(u)-9.7;v=float2(abs(u.x),abs(u.y));o=min(o,ogeGuideCap(v,float2(5.,20.),float2(0.,24.),1.7));}else
#endif
#ifdef OGE_K_GPIC_joy15
    if(ic<31.5){o=min(ogeGuideCap(v,float2(-8.,11.),float2(8.,11.),3.2),min(ogeGuideCap(v,float2(0.,9.),float2(0.,-1.),2.4),length(v-float2(0.,-6.))-6.5));v=float2(abs(u.x),abs(u.y));h=min(h,ogeGuideCap(v,float2(19.,5.),float2(23.,0.),1.7));v=float2(abs(u.x),abs(u.y));h=min(h,ogeGuideCap(v,float2(5.,20.),float2(0.,24.),1.7));}else
#endif
#ifdef OGE_K_GPIC_pad15
    if(ic<32.5){o=length(u)-9.7;v=float2(abs(u.x),abs(u.y));o=min(o,ogeGuideCap(v,float2(19.,5.),float2(23.,0.),1.7));v=float2(abs(u.x),abs(u.y));o=min(o,ogeGuideCap(v,float2(5.,20.),float2(0.,24.),1.7));}else
#endif
#ifdef OGE_K_GPIC_note
    if(ic<33.5){o=min(ogeGuideCap(v,float2(0.,-14.),float2(0.,3.),4.2),length(v-float2(0.,14.))-4.6);}else
#endif
    {}
    float3 c=lerp(OGE_MAIN,float3(1.,1.,1.),max(1.-smoothstep(-.6,.6,o),smoothstep(27.5,28.5,d)));
    c=lerp(c,rgba(OGE_C_ffdf77,1.).rgb,max(1.-smoothstep(-.6,.6,h),hold*smoothstep(26.5,27.5,d)*step(-2.2,atan2G(u.x,-u.y))));
    return float4(c*a,a);
}
#else
Quad ogeGuidePart(int j){return off();}
float4 ogeGuideShade(int piece,float2 uv,float4 tag,float2 size){return float4(0.,0.,0.,0.);}
Quad ogeCoachPart(int j){return off();}
#endif
Quad ogeGuideArea(int j){
    int view=int(state(ROW_OS_MENU).x+.5);
    if(ogeLoading()||view==7)return ogeGuidePart(j);
    if(view==3)return ogeCoachPart(j);
    return off();
}
Quad ogeTopPart(int j){
    Quad q;q.rim=float4(0.,0.,0.,0.);q.drop=float4(0.,0.,0.,0.);
#if defined(OGE_USE_SECRET)
    if(j<OGE_K_SECRET_N)q=ogeSecretPart(j);else
#endif
#ifdef OGE_K_TITLE_LINES
    if(j<OGE_K_SECRET_N+OGE_K_TITLE_N)q=ogeTitleWords(j-OGE_K_SECRET_N);else
#endif
    q=ogeChromePart(j-OGE_K_SECRET_N-OGE_K_TITLE_N);
    return q;
}
#ifdef OGE_RANK_TYPE
#define OGE_K_TYPE_INK tint.r<-.5?float3(.012,.008,.035):tint.r>1.5?ogeFoilInk(uv,tint):
#ifdef OGE_SCORE_LINE
#define OGE_K_TYPE_SOFT ogeTypeSoft(int(floor(tag.z+.5)),tag.w,uv,size,tint.r<-.5)
#else
#define OGE_K_TYPE_SOFT ogeTypeSoft(int(tag.z+.5),tag.w,uv,size,tint.r<-.5)
#endif
#else
#define OGE_K_TYPE_INK
#define OGE_K_TYPE_SOFT ogeTypeInk(int(tag.z+.5),tag.w,uv,size)
#endif
float4 placeGeom(Quad q,int id){
#ifdef OGE_K_OWN_GEOM
    return ogeGamePlaceGeom(q,id);
#else
    return float4(0.,0.,0.,0.);
#endif
}
float2 place(Quad q,float2 corner,int id,float4 geom){
#if 0
    if(id<OGE_G0)return ogePlaneAt(ogePlanePoint(q,corner),id).xy;
#endif
#ifdef OGE_K_OWN_PLACE
    if(id<OGE_G0)return ogeGamePlace(q,corner,id,geom);
#endif
    float2 local=(corner-.5)*q.box.zw;float rot=q.tag.y;
    if(rot!=0.){float ca=cos(rot),sa=sin(rot);local=float2(ca*local.x-sa*local.y,sa*local.x+ca*local.y);}
    return (q.box.xy+local)/float2(960.,540.);
}
float4 shade(float2 uv,float2 pos,float4 tag,float4 tint,float4 rect0,float2 size,float4 geom){
#ifdef OGE_HERO
    ogeAway=(int(state(ROW_OS_MENU).y+.5)&512)!=0?1.:OGE_NIL;
#endif
    int piece=int(floor(tag.x+.5));
#if 1
#ifndef OGE_GAME_ONLY
#endif
    if(OGE_P_30_32||OGE_P_60)return ogeGlyphShade(piece,uv,tag,tint,size);
    if(OGE_P_13)return ogeLogoShade(uv,tint,size);
    if(OGE_P_94)return ogeStarShade(uv,tint,size);
#if 1
#endif
#endif
    if(OGE_P_2)return ogeInk(tint);
#if defined(OGE_USE_CURVE_TYPE)
    if(OGE_P_110)return ogeInk(float4(OGE_K_TYPE_INK tint.rgb,tint.a*OGE_K_TYPE_SOFT));
#endif
#if defined(OGE_USE_FX)
    if(OGE_P_100_108)return fxShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_USE_CUTIN)
    if(OGE_P_111)return cutShade(uv,pos,tag,tint,size);
    if(OGE_P_112)return cutBand(uv,tag,tint,size);
#endif
#if defined(OGE_USE_FACE)
    if(OGE_P_145)return faceShade(uv,tag.z,tint,size);
#endif
#if defined(OGE_USE_HERO)
    if(OGE_P_109)return heroShade(heroBend(uv,tag.w),tag.z,size)*tint.a;
#endif
#if defined(OGE_USE_KIT_ART)
    if(OGE_P_2002)return ogeArtShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_USE_KIT_SHAPE)
    if(OGE_P_2001)return ogeShapeShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_USE_KIT_SOFT)
    if(OGE_P_2007)return softShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_USE_KIT_PLATE)
    if(OGE_P_2020)return plateShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_USE_KIT_BAND)
    if(OGE_P_2021)return bandShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_USE_KIT_FRAME)
    if(OGE_P_2022)return frameShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_USE_KIT_SHINE)
    if(OGE_P_2023)return sparkShade(piece,uv,pos,tag,tint,size);
    if(OGE_P_2024)return raysShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_USE_KIT_ORBIT)
    if(OGE_P_2036)return orbitShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_USE_KIT_BUTTON)
    if(OGE_P_2025)return buttonShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_USE_KIT_STILL)
    if(OGE_P_2026)return stillShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_USE_KIT_HERO)
    if(OGE_P_2004)return heroLookShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_USE_KIT_POLY)
    if(OGE_P_2030)return polyShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_USE_KIT_TEXT)
    if(OGE_P_2003)return ogeTextShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_USE_KIT_TILE)
    if(OGE_P_2031)return tileShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_USE_KIT_WIPE)
    if(OGE_P_2008)return wipeShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_USE_KIT_ENV)
    if(OGE_P_2010)return envShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_USE_KIT_GRID)
    if(OGE_P_2034)return gridShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_USE_KIT_NOTCH)
    if(OGE_P_2032)return notchShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_USE_KIT_HOLE)
    if(OGE_P_2037)return holeShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_USE_KIT_BLUR)
    if(OGE_P_2009)return blurShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_USE_KIT_BUST)
    if(OGE_P_2013)return heroBustShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_USE_KIT_GLOW)
    if(OGE_P_2033)return glowShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_USE_KIT_TRAIL)
    if(OGE_P_2006)return trailShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_USE_KIT_BACK)
    if(OGE_P_2005)return backToneShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_USE_KIT_NAMI)
    if(OGE_P_2043)return namiShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_USE_KIT_MOYOU)
    if(OGE_P_2044)return moyouShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_USE_KIT_ROAD)
    if(OGE_P_2045)return roadShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_USE_DANMAKU)
    if(OGE_P_70_79)return ogeDanmakuShade(piece,uv,tag,tint,size);
#endif
#if defined(OGE_OS_PASS) && OGE_OS_PASS < 3
    if(OGE_P_90_92)return ogeGuideShade(piece,uv,tag,size)*tint.a;
#endif
#if defined(OGE_OS_PASS) || defined(OGE_RANK_HERE)
#if defined(OGE_OSKIT_ART) && !defined(OGE_USE_KIT_ART)
    if(OGE_P_2002)return ogeArtShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_OSKIT_SHAPE) && !defined(OGE_USE_KIT_SHAPE)
    if(OGE_P_2001)return ogeShapeShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_OSKIT_SOFT) && !defined(OGE_USE_KIT_SOFT)
    if(OGE_P_2007)return softShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_OSKIT_PLATE) && !defined(OGE_USE_KIT_PLATE)
    if(OGE_P_2020)return plateShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_OSKIT_BAND) && !defined(OGE_USE_KIT_BAND)
    if(OGE_P_2021)return bandShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_OSKIT_FRAME) && !defined(OGE_USE_KIT_FRAME)
    if(OGE_P_2022)return frameShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_OSKIT_SHINE) && !defined(OGE_USE_KIT_SHINE)
    if(OGE_P_2023)return sparkShade(piece,uv,pos,tag,tint,size);
    if(OGE_P_2024)return raysShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_OSKIT_ORBIT) && !defined(OGE_USE_KIT_ORBIT)
    if(OGE_P_2036)return orbitShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_OSKIT_BUTTON) && !defined(OGE_USE_KIT_BUTTON)
    if(OGE_P_2025)return buttonShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_OSKIT_STILL) && !defined(OGE_USE_KIT_STILL)
    if(OGE_P_2026)return stillShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_OSKIT_HERO) && !defined(OGE_USE_KIT_HERO)
    if(OGE_P_2004)return heroLookShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_OSKIT_POLY) && !defined(OGE_USE_KIT_POLY)
    if(OGE_P_2030)return polyShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_OSKIT_TEXT) && !defined(OGE_USE_KIT_TEXT)
    if(OGE_P_2003)return ogeTextShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_OSKIT_TILE) && !defined(OGE_USE_KIT_TILE)
    if(OGE_P_2031)return tileShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_OSKIT_WIPE) && !defined(OGE_USE_KIT_WIPE)
    if(OGE_P_2008)return wipeShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_OSKIT_ENV) && !defined(OGE_USE_KIT_ENV)
    if(OGE_P_2010)return envShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_OSKIT_GRID) && !defined(OGE_USE_KIT_GRID)
    if(OGE_P_2034)return gridShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_OSKIT_NOTCH) && !defined(OGE_USE_KIT_NOTCH)
    if(OGE_P_2032)return notchShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_OSKIT_HOLE) && !defined(OGE_USE_KIT_HOLE)
    if(OGE_P_2037)return holeShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_OSKIT_BLUR) && !defined(OGE_USE_KIT_BLUR)
    if(OGE_P_2009)return blurShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_OSKIT_BUST) && !defined(OGE_USE_KIT_BUST)
    if(OGE_P_2013)return heroBustShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_OSKIT_GLOW) && !defined(OGE_USE_KIT_GLOW)
    if(OGE_P_2033)return glowShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_OSKIT_TRAIL) && !defined(OGE_USE_KIT_TRAIL)
    if(OGE_P_2006)return trailShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_OSKIT_BACK) && !defined(OGE_USE_KIT_BACK)
    if(OGE_P_2005)return backToneShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_OSKIT_NAMI) && !defined(OGE_USE_KIT_NAMI)
    if(OGE_P_2043)return namiShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_OSKIT_MOYOU) && !defined(OGE_USE_KIT_MOYOU)
    if(OGE_P_2044)return moyouShade(piece,uv,pos,tag,tint,size);
#endif
#if defined(OGE_OSKIT_ROAD) && !defined(OGE_USE_KIT_ROAD)
    if(OGE_P_2045)return roadShade(piece,uv,pos,tag,tint,size);
#endif
#endif
    if(piece>=0){float2 dot0=clamp(floor(uv*rect0.zw+.001),float2(0.,0.),rect0.zw-1.);
        float4 t=sampleAt(_Ink,(rect0.xy+dot0+.5)/float2(4096.,2048.))*tint;return ogeInk(t);}
    if(OGE_P_16)return ogeKeyCellShade(uv,tag);
#ifdef OGE_K_OWN_SHADE
    return ogeGameShade(uv,pos,tag,tint,rect0,size,geom);
#else
    return float4(tint.rgb*tint.a,tint.a);
#endif
}
float4 toFilm(float4 ink,float4 tag,float2 pos){
#ifdef OGE_K_OWN_FILM
    return ogeGameToFilm(ink,tag,pos);
#else
    return ink;
#endif
}
Quad compose(int id){
#ifndef OGE_OS_PASS
    return ogeWorkCompose(id);
#elif OGE_OS_PASS == 1
#if defined(OGE_USE_TITLE)
    if(id<OGE_G+OGE_BACK_N)return ogeResolveRun(ogeSceneBack(id-OGE_G));
#endif
#ifdef OGE_K_RESULT
    if(id<OGE_G1)return ogeResolveRun(ogeResultPart(id-OGE_G-OGE_BACK_N));
#endif
    return off();
#else
#if OGE_OS_PASS == 3 || defined(OGE_NO_PHOTO)
    if(id>=OGE_PULL_AT)return ogePullPart(id-OGE_PULL_AT);
#endif
#if OGE_OS_PASS == 3
    if(id>=OGE_PHOTO_AT)return ogeResolveRun(ogePhoto(id-OGE_PHOTO_AT));
#else
    int j=id-OGE_G1;
    if(j<OGE_TOP_N)return ogeResolveRun(ogeTopPart(j));
    j-=OGE_TOP_N;
    if(j<OGE_CREDITS_N)return ogeCreditsQuadAt(j);
    j-=OGE_CREDITS_N;
    if(ogeLoading()&&j<48)return off();
    if(j<48)return ogeResolveRun(ogeUiPart(j));
    j-=48;
    if(j<145)return ogeGuideArea(j);
#endif
    return off();
#endif
}
struct InVertex{float4 vertex:POSITION;float2 uv:TEXCOORD0;float2 k:TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
struct Stage{float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;float2 pos:TEXCOORD1;nointerpolation float4 tag:TEXCOORD2;nointerpolation float4 tint:TEXCOORD3;nointerpolation float4 rect0:TEXCOORD4;nointerpolation float2 size:TEXCOORD5;nointerpolation float4 geom:TEXCOORD6;
#ifdef OGE_RIM
nointerpolation float4 rim:TEXCOORD7;nointerpolation float4 drop:TEXCOORD8;
#endif
UNITY_VERTEX_OUTPUT_STEREO };
Stage vert(InVertex v){
    Stage o=(Stage)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    int id=int(v.k.x);
    if(OGE_SEG_OUT){o.vertex=float4(2.,2.,2.,1.);return o;}
    if(id==OGE_MARK){
        o.uv=v.uv;o.tag.x=-99.;
        o.vertex=ogeJackMarkPosition(float2(v.uv.x,1.-v.uv.y),ogeJackActive());
        return o;
    }
    Quad q=compose(id);
    if(q.box.z<=0.||q.box.w<=0.){o.vertex=float4(2.,2.,2.,1.);return o;}
    o.uv=v.uv;o.geom=placeGeom(q,id);o.pos=place(q,o.uv,id,o.geom);o.tag=q.tag;o.tint=q.tint;o.size=q.box.zw;
#ifdef OGE_RIM
    o.rim=q.rim;o.drop=q.drop;
#endif
    if(q.tag.x>=0.)o.rect0=coords(int(q.tag.x));
    bool jack=ogeJackActive();
    if(jack&&id==0){
        o.vertex=ogeJackClip(v.uv);
        o.pos=(v.uv-.5)/ogeJackFit()+.5;
    }else{
        o.vertex=jack?ogeJackClip((o.pos-.5)*ogeJackFit()+.5):UnityObjectToClipPos(float3(o.pos.x-.5,.5-o.pos.y,0.));
    }
    return o;
}
float4 frag(Stage i):SV_Target {
    ogeBegin(float4(ddx(i.uv),ddy(i.uv)),float4(ddx(i.pos),ddy(i.pos)),i.size);
#ifdef OGE_RIM
    ogeRimNow=i.rim;ogeCastNow=i.drop;
#else
    ogeRimNow=float4(0.,0.,0.,0.);ogeCastNow=float4(0.,0.,0.,0.);
#endif
    if(i.tag.x==-99.)return ogeJackMark(i.uv);
    if(i.tag.x==-1.&&any(abs(i.pos-.5)>.5))return float4(0.,0.,0.,1.);
    clip(min(min(i.pos.x,i.pos.y),min(1.-i.pos.x,1.-i.pos.y)));
    float4 c=shade(i.uv,i.pos,i.tag,i.tint,i.rect0,i.size,i.geom);
    return OGE_STAYED(toFilm(c,i.tag,i.pos));
}

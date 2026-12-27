#ifndef FIELD_LIGHTING_INCLUDED
#define FIELD_LIGHTING_INCLUDED

float FieldFourth(float x) { float y = x*x; return y*y; }
float FieldFifth(float x) { return FieldFourth(x)*x; }

// 双眼投影在头部平面上。沿视线回投发片，侧脸、耳侧和后发不进入窗口。
float EyeVisibility(float3 p, float3 V, float3 F, float3 U, float3 R)
{
    float eyeFacing = dot(V,F);
    float3 rel = p-_EyesWS.xyz;
    float front = dot(rel,F);
    float3 q = rel - V * (front / max(.16, eyeFacing));
    float2 d = float2(abs(dot(q,R))-_EyeWindow.x, dot(q,U)-.26*_EyeWindow.z);
    float r = length(d/max(.00001,_EyeWindow.yz));
    float plane = smoothstep(-.01,0.,front/max(.0001,_EyeWindow.w));
    return (1-smoothstep(.56,1.20,r)) * plane * smoothstep(_SideLimit,1,eyeFacing);
}

// 左右共用一张阈值图。RG 覆盖前后两个半球，保留鼻翼的小块明暗转折。
float FaceRamp(float2 uv, float3 L, float3 F, float3 R)
{
    float2 xz = float2(dot(L,R), dot(L,F));
    float angle = atan2(abs(xz.x),xz.y+1e-5) * INV_PI;
    float2 mirrorUV = float2(1-uv.x,uv.y);
    float3 a = SAMPLE_TEXTURE2D(_FaceSDF,sampler_FaceSDF,uv).rgb;
    float3 b = SAMPLE_TEXTURE2D(_FaceSDF,sampler_FaceSDF,mirrorUV).rgb;
    float side = smoothstep(-.025,.025,xz.x);
    float3 field = lerp(a,b,lerp(side,1-side,_FlipSDF));
    // 本例 B 为连续阈值场，可减少眼下的孤立亮斑。普通 RG 图保持权重零。
    float dist = lerp(.5*(field.r+field.g),field.b,_SDFSmooth) - angle + _SDFBias;
    float width = _SDFFeather + .5*fwidth(dist);
    float terminator = smoothstep(-width,width,dist);
    // 主光接近头顶时，水平分量的符号不再可靠，逐步交给均匀顶光。
    return lerp(.86,terminator,smoothstep(.015,.18,length(xz)));
}

// 简化的 GGX 分布和 Schlick-GGX 遮蔽，限制极小粗糙度产生的白点。
float3 ClothSpec(float3 N, float3 V, float3 L, float3 f0, float rough)
{
    float3 H = SafeNormalize(V+L);
    float nl = saturate(dot(N,L)), nv = max(.02,saturate(dot(N,V)));
    float nh = saturate(dot(N,H)), vh = saturate(dot(V,H));
    float a2 = pow(rough,4);
    float d = nh*nh*(a2-1)+1;
    float D = a2 / max(1e-6, PI*d*d);
    float k = (rough+1)*(rough+1)*.125;
    float vis = .25 / (lerp(nl,1.,k)*lerp(nv,1.,k));
    float3 fresnel = f0+(1-f0)*FieldFifth(1-vh);
    float3 peak = D*vis*fresnel*nl;
    return peak / (1+peak*.65);
}

half3 ExtraFieldLight(Light l, half3 N, half3 V, half3 color, half3 f0, float rough)
{
    half3 L = l.direction;
    half nl = saturate(dot(N,L)*.75+.25);
    half3 spec = 0;
    if (_Part == 0) spec = ClothSpec(N,V,L,f0,rough)*_Specular;
    return (color*nl + spec)*l.color*l.distanceAttenuation*l.shadowAttenuation;
}

// 每个采样点先比较深度再加权，避免把相邻发束的深度平均成不存在的遮挡面。
half HeadHairShadow(float3 p, float nl)
{
    if (_HairDepthParams.w < .5 || _HairShadowStrength < .0001) return 0;
    float3 c = HairCoordinates(p);
    if (any(c < .005) || any(c > .995)) return 0;
    float mm = _HairDepthParams.x;
    float radius = max(.55*_HairDepthParams.y, _HairSoftness*mm);
    float bias = _HairBias*mm + (1-saturate(abs(nl)))*radius;
    // 以接收面自身的局部斜率估算每个深度纹素中心的预期深度，减少斜发片自遮挡条纹。
    float3 dx = ddx(c), dy = ddy(c);
    float det = dx.x*dy.y - dy.x*dx.y;
    float2 grad = float2(dx.z*dy.y-dy.z*dx.y,dy.z*dx.x-dx.z*dy.x) * (sign(det)/max(1e-10,abs(det)));
    grad *= min(1., 5./max(.001,length(grad)));
    float occluded = 0.;
    UNITY_UNROLL for (int y=-1;y<=1;y++)
    UNITY_UNROLL for (int x=-1;x<=1;x++)
    {
        float2 xy = c.xy+float2(x,y)*radius;
        xy = (floor(xy/_HairDepthParams.y)+.5)*_HairDepthParams.y;
        float predicted = c.z + dot(grad,xy-c.xy);
        float d = SAMPLE_TEXTURE2D_LOD(_HairDepthMap,sampler_HairDepthMap,xy,0).r;
        float w = (x==0 ? 2. : 1.) * (y==0 ? 2. : 1.);
        occluded += w * smoothstep(bias,bias+max(radius,.0001),predicted-d);
    }
    // 发尾穿过局部投影盒时逐渐退回场景阴影，避免长马尾被一条直线截断。
    float3 edge = min(c,1.-c);
    float fade = smoothstep(.005,.067,min(edge.x,min(edge.y,edge.z)));
    return occluded * (.0625*_HairShadowStrength) * fade;
}

// 取屏幕可见发片的局部深度。按角色毫米控制投影距离，避免从头顶沿真实主光
// 拉出大块遮住眼睛的影子。头部上方的分量保证平光时仍有短影，灯光控制横向移动。
half FringeContact(float3 p, float3 F, float3 U, float3 R, float3 L, float height)
{
    if (_FringeCast<.0001 || _FringeProjection.w<.5 || height<-.92) return 0;
    float4 q=FringeCoordinates(p);
    if (q.w<.01 || q.z<.01 || q.z>.99) return 0;
    float mm=_FringeProjection.x, texel=_FringeProjection.z;
    float side=clamp(dot(p-_EyesWS.xyz,R)/max(.0001,_EyeWindow.x),-1.,1.);
    float3 toward=U*.58+L*.61+R*(.26*side);
    float2 lightPlane=float2(dot(toward,normalize(_FringeX.xyz)),dot(toward,normalize(_FringeY.xyz)));
    float2 uv=.5+(q.xy+lightPlane*(_FringeOffsetMM*mm))/q.w;
    if(any(uv<.008) || any(uv>.992)) return 0;

    // 在比较之后滤波，避免双线性直接混合发片与远处的空深度。
    // 权重随亚像素位置连续变化，发梢缓慢划过皮肤时也能保留尖角。
    float2 coord=uv/texel-.5;
    float2 origin=floor(coord);
    float2 sub=coord-origin;
    float radius=1.+_FringePenumbra;
    float sum=0, weight=0;
    UNITY_UNROLL for(int y=-1;y<=2;y++)
    UNITY_UNROLL for(int x=-1;x<=2;x++)
    {
        float2 taper=saturate(1.-abs(float2(x,y)-sub)/radius);
        float w=taper.x*taper.y;
        float2 at=(origin+float2(x,y)+.5)*texel;
        float depth=SAMPLE_TEXTURE2D_LOD(_FringeDepthMap,sampler_HairDepthMap,at,0).r;
        float gap=(q.z-depth)/mm;
        float hit=smoothstep(.35,1.55,gap)*(1.-smoothstep(73.,126.,gap));
        sum+=w*hit;
        weight+=w;
    }
    float facing=smoothstep(-.25,.42,dot(F,L));
    float region=smoothstep(-.92,-.26,height);
    return (sum/max(.0001,weight))*region*(.58+.42*facing)*_FringeCast;
}

half4 FieldFrag(FieldVaryings i, FRONT_FACE_TYPE facing : FRONT_FACE_SEMANTIC) : SV_Target
{
    float3 p = i.positionWS;
    float3 V = GetWorldSpaceNormalizeViewDir(p);
    float3 F = normalize(_HeadForward.xyz);
    float3 U = normalize(_HeadUp.xyz);
    float3 R = normalize(cross(F,U));
    float3 N = SafeNormalize(i.normalWS) * IS_FRONT_VFACE(facing,1,-1);
    float3 T = SafeNormalize(i.tangentWS.xyz);
    float3 B = SafeNormalize(cross(N,T))*i.tangentWS.w;

    // 虹膜 UV 左右镜像，切线空间自动处理符号。外围衰减令眼缘不发生滑移。
    float2 uv = i.uv;
    if (_Part == 4)
    {
        float edge = 1-smoothstep(.28,.47,length(uv-.5));
        uv -= _Parallax * float2(dot(V,T),dot(V,B)) * edge / max(.55,dot(V,N));
    }
    half4 tex = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv);
    half opacity = Coverage(tex.a);
    // 可选的独立发影、眼影网格只画接触色，按遮罩衰减并先于发片混合。
    if (_Contact > .5)
    {
        half mask = _ContactRange.y>_ContactRange.x ?
            smoothstep(_ContactRange.x,_ContactRange.y,tex.r) : tex.r;
        return half4(MixFog(_BaseColor.rgb,i.fogVertexLight.x),opacity*mask);
    }
    half3 base = tex.rgb * _BaseColor.rgb;
    // 复用面部网格，表情图集的颜色接受同一次 SDF、阴影与附加光。
    half blush = saturate(_Blush + _ExpressionBlush) * _BlushGain * _BlushTint.a;
    if (_Part == 2 && blush > 0)
    {
        float2 atlas = uv * _BlushUV.xy + _BlushUV.zw;
        half4 cheek = SAMPLE_TEXTURE2D(_BlushMap,sampler_BlushMap,atlas);
        base = lerp(base,cheek.rgb * _BlushTint.rgb,saturate(cheek.a * blush));
    }
    half4 packed = SAMPLE_TEXTURE2D(_PackedMap,sampler_PackedMap,i.uv);
    half4 detail = SAMPLE_TEXTURE2D(_DetailMap,sampler_DetailMap,i.uv);
    float3 geomN = N;
    if (_Part <= 1 || _Part == 3) N = SurfaceNormal(N,T,B,detail.rg);
    float strandST = 1, lines = 0;
    if (_Part == 3)
    {
        float fringe = saturate((1-tex.a)*1.65) * (1-packed.r);
        if (_StrandDetail > 0)
        {
            strandST = SAMPLE_TEXTURE2D(_StrandMap,sampler_PackedMap,uv).r;
            float open = 1-SAMPLE_TEXTURE2D(_TransmissionMap,sampler_PackedMap,uv).r;
            fringe = lerp(fringe,max(fringe,open*(.40+.60*saturate((1-tex.a)*3.1))),_StrandDetail);
            lines = SAMPLE_TEXTURE2D(_StrandLines,sampler_PackedMap,uv).r*_LineDensity;
        }
        opacity *= 1 - _FringeFade * fringe * EyeVisibility(p,V,F,U,R);
    }

    float4 sc = TransformWorldToShadowCoord(p);
    #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
        sc = ComputeScreenPos(TransformWorldToHClip(p));
    #endif
    Light key = GetMainLight(sc, p, half4(1,1,1,1));
    float3 L = key.direction;
    half3 radiance = key.color*key.distanceAttenuation;
    half shadow = lerp(1,key.shadowAttenuation,_ReceiveShadow);
    float nl = dot(N,L), nv = saturate(dot(N,V));
    float ramp = smoothstep(_Threshold-_Softness, _Threshold+_Softness,nl);
    ramp *= .74+.26*saturate(nl);
    if (_Part == 2) ramp = FaceRamp(uv,L,F,R);
    float localShadow = 0;
    if (_Part == 2 || _Part == 3) localShadow = HeadHairShadow(p,dot(geomN,L));
    if (_Part == 3 && _StrandDetail>0)
    {
        // HN.ba 控制大束受光，G/A 则保留束内窄纹。ST 用于弱化缝隙和根部亮度。
        float3 broad = SurfaceNormal(geomN,T,B,detail.ba);
        float l = lerp(nl,dot(broad,L),.54) + .13*(packed.a-.5) - .21*(1-strandST);
        float band = smoothstep(_Threshold-_Softness,_Threshold+_Softness,l);
        ramp = lerp(ramp, band*(.60+.40*saturate(l)),_StrandDetail);
        base *= lerp(1.,(.87+.13*strandST)*(.94+.14*packed.a),_StrandDetail);
        base *= (1-.23*lines);
    }
    // 眉睫维持线色，眼白与虹膜根据左右眼分别收光，不把脸部 UV 套到虹膜上。
    float eyeLit = 1;
    if (_Part >= 4)
    {
        float side = clamp(dot(p-_EyesWS.xyz,R)/max(.0001,_EyeWindow.x),-1,1);
        eyeLit = smoothstep(-.45,.48, dot(L,F)+side*.52*dot(L,R));
        ramp = (_Part == 5) ? .86 : lerp(.31,.95,eyeLit);
    }
    // 以半瞳距作比例基准，头部缩放、转动后明暗分区仍跟随头骨。
    float eyeHeight = dot(p-_EyesWS.xyz,U)/max(.0001,_EyeWindow.x);
    if (_Part == 3)
    {
        float crown = smoothstep(.85,3.10,eyeHeight);
        float bangs = smoothstep(-.45,.42,eyeHeight)*(1-smoothstep(1.76,2.63,eyeHeight))*(1-packed.r);
        float3 root = lerp(1.,float3(.38,.43,.45),crown*_RootShade);
        root *= 1 + float3(.16,.29,.30)*bangs*_RootShade;
        root *= 1 - float3(.29,.34,.35)*packed.r*_RootShade;
        float cap = smoothstep(2.7,4.86,eyeHeight);
        // 有明确前后发分区时，允许提高发束细节，同时保留原 P.r 与发根的明度层次。
        base *= lerp(root,1.-.52*cap*_RootShade,_StrandDetail*(1.-_RootProfile));
    }
    if (_Part == 1 && _UnderChin > 0)
    {
        float3 rel = (p-_EyesWS.xyz)/max(.0001,_EyeWindow.x);
        float neck = smoothstep(-4.45,-2.65,eyeHeight)*(1-smoothstep(-2.28,-1.76,eyeHeight));
        neck *= 1-smoothstep(.94,1.65,abs(dot(rel,R)));
        base *= 1 - neck*float3(.59,.63,.67)*_UnderChin;
    }
    half3 direct = lerp(_ShadeColor.rgb,1.,ramp*shadow);
    if (_Part == 3 && _HairRampWeight>0)
    {
        half3 rampColor = SAMPLE_TEXTURE2D(_HairRamp,sampler_PackedMap,float2(.39+.61*ramp*shadow,.5)).rgb;
        direct *= lerp(1.,rampColor,_HairRampWeight);
    }
    half3 ambient = max(0,SampleSH(_Part == 2 ? F : N)) * _Ambient;
    half ao = (_Part == 0 || _Part == 3) ? lerp(1,packed.b,_Occlusion) : 1;
    float metal = _Part == 0 ? packed.r*_Metallic : 0;
    float rough = clamp(1-packed.a*_Gloss,.18,.95);
    half3 f0 = lerp(.04*packed.g,base,metal);
    half3 diffuse = base*(1-.76*metal);
    half3 color = diffuse*(direct*radiance + ambient)*ao;

    if (_Part == 0)
    {
        half3 highlight = ClothSpec(N,V,L,f0,rough);
        float3 reflected = reflect(-V,N);
        float2 screenUV = GetNormalizedScreenSpaceUV(i.positionCS);
        half3 probe = GlossyEnvironmentReflection(reflected,p,rough,ao,screenUV);
        float2 capUV = TransformWorldToViewDir(N).xy*.49+.5;
        half3 cap = SAMPLE_TEXTURE2D(_MatCap,sampler_MatCap,capUV).rgb;
        half3 envF = f0+(max(1-rough,f0)-f0)*FieldFifth(1-nv);
        color += highlight*_Specular*radiance*shadow;
        float metalMask = 1;
        if (_SphereGain>0)
            metalMask = saturate(SAMPLE_TEXTURE2D(_SpecMask,sampler_PackedMap,uv).a*2);
        color += (probe*_Reflection + cap*_Studio*ao*metalMask)*envF*(1-.66*rough);
        color += cap*metalMask*ao*_SphereGain*(.4+.6*shadow)*radiance;

        // 艺术化条形柔光箱，随视角滑动。织物保留底色，硬件反光偏冷且更窄。
        float3 vr = TransformWorldToViewDir(reflected);
        float band = abs(vr.y + vr.x*.27 - .38);
        float satin = exp2(-12*band*band)*(.14+.86*packed.g)*(1-rough*.63);
        float strip = 1-smoothstep(.03,.15,band);
        float3 fibre = lerp(base, sqrt(saturate(base)), .34)*satin*.38;
        float3 hardware = (base+.18)*strip*.74;
        float steel = smoothstep(.48,.86,metal);
        float3 specLight = ao*(radiance*shadow+ambient);
        fibre += sqrt(saturate(base))*exp2(-58*band*band)*(.095+.245*packed.g)*saturate(metal*3);
        color += lerp(fibre,hardware,steel)*_Sheen*specLight;
        // 白缎和薄纱分开。紧绷的褶线有冷色亮带，薄纱只在低覆盖率区域偏色。
        if (_Pearl + _Iridescence > 0)
        {
            float fold = exp2(-65*band*band);
            float soft = exp2(-10*band*band);
            float edge = (1-nv)*(1-nv);
            float3 silk = lerp(float3(.68,.79,1),float3(1,.89,.98),soft);
            color += _Pearl * silk * (.18*fold+.095*soft+.12*edge) * specLight * saturate(base.b*2);
            float veil = (1-smoothstep(.65,.91,tex.a))*_Iridescence;
            float phase = 18*(1-nv) + 12*(detail.r-.5)+7*(detail.g-.5);
            float3 iridescent = .5+.5*cos(phase+float3(0,2.094,4.189));
            color = lerp(color, color*(.75+.27*iridescent)+iridescent*.12*specLight,veil);
            opacity = lerp(opacity,1.,veil*(.26+.55*edge));
        }
    }
    else if (_Part == 2)
    {
        // 面部颜色图仅控制局部修饰。保留 SDF 主明暗，避免鼻尖法线造成突变。
        float4 cm = SAMPLE_TEXTURE2D(_FaceMask,sampler_FaceMask,uv) * _FaceDetail;
        float lip = SAMPLE_TEXTURE2D(_LipMask,sampler_LipMask,uv).r;
        float forehead = smoothstep(-.24,1.20,eyeHeight);
        float jaw = cm.b*smoothstep(.03,.45,1-nv);
        float grazing = smoothstep(.19,.55,1-nv)*saturate(.63+1.08*nl);
        // 中央下巴的尖法线不参与侧向轮廓，避免三角形亮斑穿入面中。
        float lateral = abs(dot(p-_EyesWS.xyz,R))/max(.0001,_EyeWindow.x);
        grazing *= smoothstep(.18,.75,-eyeHeight)*smoothstep(.08,.65,lateral);
        color *= 1 - forehead * float3(.13,.17,.19);
        color *= 1 - cm.r*float3(.032,.063,.06) - jaw*float3(.12,.11,.095);
        float nose = cm.a * lerp(.15,1.,smoothstep(-.08,.75,nl));
        if (_FaceAccent>0)
        {
            // 以面部 ST 的局部上边缘表现鼻翼，底色 A 限制范围，唇部只保留少量反射。
            float2 st = SAMPLE_TEXTURE2D(_FacialMap,sampler_PackedMap,uv).rg;
            float above = SAMPLE_TEXTURE2D(_FacialMap,sampler_PackedMap,uv+float2(0,.006)).r;
            float mask = smoothstep(.04,.28,1-tex.a);
            float edge = 1.-smoothstep(.025,.07+fwidth(st.r),abs(st.r-.58));
            float noseLine = edge*smoothstep(.035,.18,above-st.r)*mask;
            float bridge = (1-smoothstep(.03,.32,nv))*st.g*smoothstep(-1.78,-1.14,eyeHeight)
                         *(1-smoothstep(.18,.43,lateral));
            color *= 1-_FaceAccent*(.59*noseLine+.77*bridge+.16*(1-st.r)*mask);
            lip *= 1-.92*_FaceAccent;
        }
        color += (float3(1,.96,.91) * (lip*1.15+nose*.053) + float3(.37,.385,.40)*grazing*cm.b) * radiance * (.38+.62*ramp);
    }
    else if (_Part == 3)
    {
        // 长发沿 UV 的 V 轴走向。用大面法线稳定光带，再叠加细发丝的窄高光。
        float3 H = SafeNormalize(L+V);
        float3 broad = SurfaceNormal(geomN,T,B,detail.ba);
        float3 strand = SafeNormalize(B - broad * dot(B,broad));
        float t = dot(strand,H)+_BandShift+(detail.g-.5)*.32 + (packed.a-.5)*.08*_StrandDetail;
        float width = max(.01,_BandWidth);
        float lobe = exp2(-2.5*t*t/(width*width));
        float lineT = dot(B,H)+_BandShift+.075;
        float glint = exp2(-18*lineT*lineT/(width*width));
        float mask = (.24+.76*packed.g)*smoothstep(-.2,.45,dot(broad,L))*(.4+.6*shadow);
        // 宽的蜂蜜色带与偏冷的发丝反光错开少许，窄带受 HN 细节调制。
        float flute = saturate(.74+1.35*(detail.r-.5));
        half3 hue = lerp(base,half3(1,.835,.48),.78);
        half3 shine = (hue*lobe*.43+half3(.57,.73,1)*glint*.46*flute) * mask * _Specular * radiance;
        if (_StrandDetail>0)
        {
            half3 hue2 = _HairHighlight.rgb*(.42*lobe+.28*glint*flute);
            shine = lerp(shine,hue2*mask*_Specular*radiance*(.32+.68*strandST),_StrandDetail);
        }
        if (_SphereGain>0)
        {
            float2 viewUV = TransformWorldToViewDir(broad).xy*.49+.5;
            half3 sphere = SAMPLE_TEXTURE2D(_MatCap,sampler_MatCap,viewUV).rgb;
            shine += sphere*_SphereGain*(.12+.88*packed.g)*strandST*radiance;
        }
        // 发际窄亮带以眼距定尺度，视线与光向决定纵向漂移，P.g 和线纹打散整条反射。
        if (_CrownBand>0)
        {
            float3 local = (p-_EyesWS.xyz)/max(_EyeWindow.x,.0001);
            float u = dot(local,R);
            float h = eyeHeight - 1.96 + .105*u*u - .58*dot(U,H) + .22*(packed.a-.5);
            float band = exp2(-74*h*h) + .14*exp2(-9*h*h);
            float faceSide = smoothstep(-.45,.6,dot(local,F))*(1.-smoothstep(.65,1.92,abs(u)));
            float gleam = faceSide*band*smoothstep(-.18,.54,dot(F,L))*(.25+.75*packed.g)*(1-lines);
            shine += gleam * _CrownBand * _HairHighlight.rgb * radiance;
        }
        // 仅柔压附加高光，不改变底色及外部场景曝光。
        color += shine / (1 + shine * half3(1.80,1.11,.74));
        color += (.07+.22*packed.g)*_Rim*FieldFourth(1-saturate(dot(broad,V)))*radiance*ao;
    }
    else if (_Part == 4)
    {
        half3 spark = half3(1,.65,.54)*tex.a + base*.34;
        float eyelid = smoothstep(-.08,.58,dot(p-_EyesWS.xyz,U)/max(.0001,_EyeWindow.z));
        color *= lerp(1.,.55,eyelid);
        color += spark * _EyeLight * lerp(.52,1.,eyeLit);
        if (_SphereGain>0)
        {
            float2 cap = TransformWorldToViewDir(N).xy*.4+.5;
            float2 eyeUV = saturate(uv*.78+cap*.22);
            color += SAMPLE_TEXTURE2D(_MatCap,sampler_MatCap,eyeUV).rgb*_SphereGain*lerp(.52,1.,eyeLit);
        }
        float3 hot = max(0,color-.64);
        color -= hot - hot/(1+hot*half3(1.,1.8,.9));
    }
    else if (_Part == 7)
    {
        float lid = smoothstep(-.31,.43,eyeHeight);
        color *= 1 - float3(.24,.23,.19)*lid;
    }
    else if (_Part == 6) color = base * (1+_EyeLight) * lerp(.64,1.,eyeLit);

    // 落到皮肤上使用暖色，仅眼眶与额头接收。逆光时衰减，防止遮罩覆盖整张脸。
    if (_Part==2)
        localShadow *= smoothstep(-.46,.20,eyeHeight)*smoothstep(-.12,.34,dot(F,L));
    color *= lerp(1.,_HairShadowColor.rgb,localShadow);

    // 反向光边缘冷暖来自当前主光和球谐，轮廓色只在掠射角起效。
    float rim = FieldFourth(1-nv);
    color *= 1 - _Contour * smoothstep(.55,.95,rim);
    color += _Rim * rim * (.15+.85*saturate(nl+.2)) * (radiance+ambient) * ao;
    #if defined(_ADDITIONAL_LIGHTS)
        InputData inputData = (InputData)0;
        inputData.positionWS = p;
        inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
        half3 extras = 0;
        #if USE_FORWARD_PLUS
        UNITY_LOOP for (uint lightIndex = 0u; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT,MAX_VISIBLE_LIGHTS); ++lightIndex)
        {
            FORWARD_PLUS_SUBTRACTIVE_LIGHT_CHECK
            Light l = GetAdditionalLight(lightIndex,p,half4(1,1,1,1));
            extras += ExtraFieldLight(l,N,V,diffuse,f0,rough);
        }
        #endif
        uint count = GetAdditionalLightsCount();
        LIGHT_LOOP_BEGIN(count)
            Light l = GetAdditionalLight(lightIndex,p,half4(1,1,1,1));
            extras += ExtraFieldLight(l,N,V,diffuse,f0,rough);
        LIGHT_LOOP_END
        color += extras * ao * _Fill;
    #elif defined(_ADDITIONAL_LIGHTS_VERTEX)
        color += diffuse * i.fogVertexLight.yzw * ao * _Fill;
    #endif
    if (_Part == 3)
    {
        float back = smoothstep(-.16,.62,-dot(V,L));
        color *= lerp(1.,_HairBackTint.rgb,back*(1.-.65*saturate(nl)));
    }
    // 脸和眼白分别接收。近接触影也衰减少量补光，避免彩灯把发尖轮廓完全填平。
    // 虹膜、星点和眉睫单独绘制。与主光发影相交时减轻重复压暗。
    if ((_Part==2 || _Part==7) && _FringeCast>0)
    {
        half closeShadow=FringeContact(p,F,U,R,L,eyeHeight);
        color*=lerp(1.,_FringeCastTint.rgb,closeShadow*(1.-.55*localShadow));
    }
    return half4(MixFog(max(0,color),i.fogVertexLight.x),opacity);
}
#endif
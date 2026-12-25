// MIASTO MISTRZÓW: the region's surface shader = the city's CityStaticPBR (R1, unchanged there) + the real sun's SHADOWS.
// Owner 12.11 12:22-13:37: "na średnim nie ma cieni, nie ma efektów ... w mieście R1 cienie, drzewa, wszystko",
// "ma być tak jak w R1 ... to jest jedna i ta sama gra ... mają być cienie". CityStaticPBR lights with a sun direction of
// its own and has no shadow passes, so nothing of the region cast or took a shadow on any graphics mode. Here the sun term
// is multiplied by the shadow of the scene's directional light (which BraxChampionsExplorer points along _SunDirection, so
// light and shadow agree), faded out at the shadow distance, and a ShadowCaster pass lets the surfaces cast (cut-out
// materials through their alpha, blended glass not at all). Everything else is the city's shader line for line, the same
// properties: BraxChampionsExplorer moves the region's materials here at the end of the scene's generation.
Shader "Braxhorn/ChampionsPBR"
{
    Properties
    {
        _BraxWarstwa("Kolejność w tej samej płaszczyźnie (komputer)", Float) = 0
        [MainTexture] _MainTex("Base colour (sRGB)", 2D) = "white" {}
        [MainColor] _Color("Base colour factor", Color) = (1,1,1,1)
        // 8.12 (owner 02:25 "co to są za testy, że padają? Trzeba to naprawić"): the showroom's atlas paint, as the city's
        // shader has had it since 6.12 (BRAX_SALON_LAKIER). The region's materials are moved from CityStaticPBR to this
        // shader (SunShadows) - without these the configurator's colour did nothing on the cars painted through an atlas.
        [HideInInspector] _SalonProfilLakieru("Showroom paint surface", Vector) = (0,0,1,0)
        [HideInInspector] _SalonKolor("Showroom paint colour", Color) = (1,1,1,1)
        [HideInInspector] _SalonLakierAktywny("Custom showroom paint", Float) = 0
        _MainTex_Rotation("Base UV off-diagonal terms", Vector) = (0,0,0,0)
        _MainTex_texCoord("Base UV set", Float) = 0
        _BumpMap("Normal (linear RGB or Unity packed)", 2D) = "bump" {}
        _BumpScale("Normal strength", Range(0,2)) = 1
        _BumpMap_Rotation("Normal UV off-diagonal terms", Vector) = (0,0,0,0)
        _BumpMap_texCoord("Normal UV set", Float) = 0
        _NormalEncoding("0 RGB XYZ / 1 Unity packed", Float) = 0
        _ARM("Linear AO / Roughness / Metallic", 2D) = "white" {}
        _ARM_Rotation("ARM UV off-diagonal terms", Vector) = (0,0,0,0)
        _ARM_texCoord("ARM UV set", Float) = 0
        _Roughness("Roughness factor", Range(0,1)) = .85
        _Metallic("Metallic factor", Range(0,1)) = 0
        _UseARMForAO("Use ARM red for AO", Float) = 0
        _OcclusionMap("Linear occlusion", 2D) = "white" {}
        _OcclusionMap_Rotation("AO UV off-diagonal terms", Vector) = (0,0,0,0)
        _OcclusionMap_texCoord("AO UV set", Float) = 0
        _OcclusionStrength("Texture AO strength", Range(0,1)) = 1
        _EmissionMap("Actual emissive surface texture", 2D) = "white" {}
        _EmissionMap_Rotation("Emission UV off-diagonal terms", Vector) = (0,0,0,0)
        _EmissionMap_texCoord("Emission UV set", Float) = 0
        [HDR] _EmissionColor("Actual emissive surface factor", Color) = (0,0,0,1)
        _VertexTint("Preserved glTF vertex colour", Float) = 1
        _Cutoff("Alpha cutoff (zero = opaque/blend)", Range(0,1)) = 0
        _AlphaClip("Alpha mask enabled", Float) = 0
        _Cull("Cull mode", Float) = 2
        [HideInInspector] _SrcBlend("Source blend", Float) = 1
        [HideInInspector] _DstBlend("Destination blend", Float) = 0
        [HideInInspector] _ZWrite("Depth write", Float) = 1
        [HideInInspector] _Transparent("Preserve blend alpha", Float) = 0
        // Przesunięcie głębi (polygon offset): nowe elewacje wygrywają ze starą ścianą
        // w tym samym miejscu, więc nie migoczą (z-fighting). 0 = bez zmian.
        _OffsetFactor("Depth offset factor", Float) = 0
        _OffsetUnits("Depth offset units", Float) = 0
        _SunDirection("Surface towards city sun", Vector) = (-.45,.78,-.42,0)
        _SunColor("City daylight colour", Color) = (1,.98,.94,1)
        _SunIntensity("City sun irradiance", Range(0,5)) = 2.4
        _SkyColor("City sky irradiance", Color) = (.60,.68,.78,1)
        _GroundColor("City ground irradiance", Color) = (.42,.40,.36,1)
        _AmbientIntensity("City ambient irradiance", Range(0,2)) = .65
        _ReflectionStrength("Broad sky reflection", Range(0,1)) = .4
        // Tower glass (owner 16.11 17:37 "szkło to szkło"): coated curtain-wall glass reflects the region's REAL sky - the
        // same Poly Haven 360 HDR panorama as the skybox (BraxChampionsSky), turned and exposed the same way - instead of the
        // broad two-colour gradient; _GlassF0 is its reflectance, _Color the dark room seen through it.
        [Toggle(_SKY_GLASS)] _SkyGlass("Real sky panorama in the glass", Float) = 0
        _SkyPanorama("Sky panorama (latitude-longitude, HDR)", 2D) = "black" {}
        _SkyRotation("Sky panorama rotation (degrees, as the skybox)", Float) = 0
        _SkyExposure("Sky panorama exposure (as the skybox)", Float) = 1
        // a Vector, not a Color: a linear project would convert a Color as sRGB and the reflectance would fall to a fifth
        _GlassF0("Glass reflectance at normal incidence (linear)", Vector) = (.20,.22,.25,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull [_Cull]
        Blend [_SrcBlend] [_DstBlend]
        ZWrite [_ZWrite]
        Offset [_OffsetFactor], [_OffsetUnits]
        Pass
        {
            Name "CITY_STATIC_PBR"
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _ BRAX_SALON_LAKIER
            // Lampy wnętrz: światła punktowe w trybie ForceVertex trafiają do 4 slotów
            // unity_4LightPos*; liczymy je tu PER PIKSEL (bez dodatkowych przebiegów ForwardAdd).
            #pragma multi_compile _ VERTEXLIGHT_ON
            #pragma multi_compile _ SHADOWS_SCREEN
            #pragma shader_feature_local _SKY_GLASS
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"

            sampler2D _MainTex, _BumpMap, _ARM, _OcclusionMap, _EmissionMap;
            sampler2D _SkyPanorama;
            float _SkyRotation, _SkyExposure;
            #define MM127_ODBICIE
            #include "MM127Doba.cginc"
            float4 _GlassF0;
            float4 _MainTex_ST, _BumpMap_ST, _ARM_ST, _OcclusionMap_ST, _EmissionMap_ST;
            float4 _MainTex_Rotation, _BumpMap_Rotation, _ARM_Rotation;
            float4 _OcclusionMap_Rotation, _EmissionMap_Rotation;
            float _MainTex_texCoord, _BumpMap_texCoord, _ARM_texCoord;
            float _OcclusionMap_texCoord, _EmissionMap_texCoord;
            #if defined(BRAX_SALON_LAKIER)
            half4 _SalonProfilLakieru, _SalonKolor;
            half _SalonLakierAktywny;
            #endif
            float _BraxWarstwa;
            half4 _Color, _SunColor, _SkyColor, _GroundColor, _EmissionColor;
            float4 _SunDirection;
            // 5.12 one light for the whole region (BraxChampionsSwiatlo): x scales this shader's sun, y its sky and ground light so
            // they equal the scene's real sun and ambient that light every other shader; 0 = not set (as before, x 1)
            float4 _ChampionsSwiatlo;
            half _BumpScale, _NormalEncoding, _Roughness, _Metallic, _UseARMForAO;
            half _OcclusionStrength, _Cutoff, _AlphaClip, _Transparent, _VertexTint;
            half _SunIntensity, _AmbientIntensity, _ReflectionStrength;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 tangent : TANGENT;
                float2 uv : TEXCOORD0;
                float2 uv1 : TEXCOORD1;
                float4 bake3 : TEXCOORD3;
                float4 bake7 : TEXCOORD7;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 uv : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                half3 normal : TEXCOORD2;
                half4 tangent : TEXCOORD3;
                half2 baked : TEXCOORD4;
                half4 color : COLOR;
                SHADOW_COORDS(5)
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };
            float2 MapUV(float4 uv, float4 st, float2 rotation, float set)
            {
                float2 p = lerp(uv.xy, uv.zw, saturate(set));
                return float2(p.x * st.x + p.y * rotation.y,
                              p.x * rotation.x + p.y * st.y) + st.zw;
            }
            half3 WorkingColour(half3 c)
            {
                #ifdef UNITY_COLORSPACE_GAMMA
                return GammaToLinearSpace(c);
                #else
                return c;
                #endif
            }
            half Pow5(half v) { half s=v*v; return s*s*v; }
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v,o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos.z = BraxWarstwa(o.worldPos, o.pos, _BraxWarstwa);
                o.normal = UnityObjectToWorldNormal(v.normal);
                float3 worldTangent = mul((float3x3)unity_ObjectToWorld,v.tangent.xyz);
                worldTangent *= rsqrt(max(dot(worldTangent,worldTangent),1e-12));
                o.tangent = half4(worldTangent,
                                 v.tangent.w * unity_WorldTransformParams.w);
                o.uv = float4(v.uv, v.uv1);
                o.color = v.color;
                // No global/material bake toggle: unbaked instances can share a material.
                // A reserved marker distinguishes lighting from an existing model UV set.
                float has3 = step(abs(v.bake3.w - 2718.0), .1) * step(.99, v.bake3.z);
                float has7 = step(abs(v.bake7.w - 2718.0), .1) * step(.99, v.bake7.z);
                o.baked = lerp(half2(1,1), v.bake3.xy, has3);
                o.baked = lerp(o.baked, v.bake7.xy, has7);
                TRANSFER_SHADOW(o);
                return o;
            }
            half4 frag(v2f i, fixed facing : VFACE) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float2 uvBase = MapUV(i.uv, _MainTex_ST, _MainTex_Rotation.xy, _MainTex_texCoord);
                half4 baseSample = tex2D(_MainTex, uvBase);
                half4 vertexTint = lerp(half4(1,1,1,1), i.color, _VertexTint);
                half alpha = baseSample.a * _Color.a * vertexTint.a;
                // OPAQUE deliberately ignores texture alpha; MASK keeps its true threshold.
                clip(lerp(1, alpha - _Cutoff, _AlphaClip));
                half3 albedo = WorkingColour(baseSample.rgb) * WorkingColour(_Color.rgb) * vertexTint.rgb;
                float2 uvNormal = MapUV(i.uv, _BumpMap_ST, _BumpMap_Rotation.xy, _BumpMap_texCoord);
                half4 packed = tex2D(_BumpMap, uvNormal);
                half3 normalTS = lerp(packed.xyz * 2 - 1, UnpackNormal(packed), _NormalEncoding);
                normalTS.xy *= _BumpScale;
                normalTS = normalize(normalTS);
                half3 n = normalize(i.normal);
                half3 t = i.tangent.xyz;
                half3 b;
                // Supplied tangents describe UV0 before its material transform.
                // Rotated/mirrored UVs, UV1 or absent tangents need the transformed
                // cotangent frame; no source mesh or UV is rewritten.
                bool plainNormalUV = dot(_BumpMap_Rotation.xy,_BumpMap_Rotation.xy) < 1e-12
                                     && _BumpMap_ST.x > 0 && _BumpMap_ST.y > 0;
                if (dot(t,t) > .1 && abs(i.tangent.w) > .1 && _BumpMap_texCoord < .5 && plainNormalUV)
                {
                    t = normalize(t - n * dot(n,t));
                    b = cross(n,t) * i.tangent.w;
                }
                else
                {
                    // Owner 16.11 13:52 ("arena od 10 buildów nie ma murali"): a big picture with no mesh tangents (the arena
                    // murals: one 0..1 UV over 30-90 m) seen from across the hall gives a cotangent frame ~1e-4 long. Its
                    // square (~1e-8) and the old 1e-12 floor both flush to 0 in a phone's half precision (mediump), rsqrt(0)
                    // is infinite, 0 x inf = NaN and the whole surface drew BLACK on the phone (never in the editor, which
                    // computes in full float). The frame is built and normalised in full precision and scaled by its own
                    // largest component first, so nothing small is ever squared and nothing is divided by zero.
                    float3 nF = normalize((float3)n);
                    float3 dx = ddx(i.worldPos), dy = ddy(i.worldPos);
                    float2 ux = ddx(uvNormal), uy = ddy(uvNormal);
                    float3 dyPerp = cross(dy,nF), dxPerp = cross(nF,dx);
                    float3 tF = dyPerp * ux.x + dxPerp * uy.x;
                    float3 bF = dyPerp * ux.y + dxPerp * uy.y;
                    float3 aT = abs(tF), aB = abs(bF);
                    float largest = max(max(max(aT.x,aT.y),max(aT.z,aB.x)),max(aB.y,aB.z));
                    float inv = largest > 0.0 ? 1.0 / largest : 0.0;
                    tF *= inv; bF *= inv;                                   // largest component 1 (or all 0)
                    float frameScale = rsqrt(max(max(dot(tF,tF),dot(bF,bF)), 1.0));
                    t = (half3)(tF * frameScale); b = (half3)(bF * frameScale);
                }
                // Flip the complete perturbed normal on a two-sided back face.
                // Flipping only N beforehand would leave tangent-space X unflipped.
                n = normalize(t * normalTS.x + b * normalTS.y + n * normalTS.z)
                    * (facing >= 0 ? 1 : -1);
                half3 arm = tex2D(_ARM, MapUV(i.uv,_ARM_ST,_ARM_Rotation.xy,_ARM_texCoord)).rgb;
                // glTF metallic-roughness channels: G roughness, B metallic.
                #if defined(BRAX_SALON_LAKIER)
                // (as CityStaticPBR) The atlas stores the paint's roughness and metallic pair. Other finishes
                // keep their original base colour; panel shading and all PBR maps survive.
                half2 errorRM = abs(arm.gb - _SalonProfilLakieru.xy);
                half mask = (1 - smoothstep(.018h, .060h, max(errorRM.x, errorRM.y))) * _SalonLakierAktywny;
                half detail = clamp(dot(albedo, half3(.2126h,.7152h,.0722h)) / max(.001h,_SalonProfilLakieru.z), 0, 2);
                albedo = lerp(albedo, WorkingColour(_SalonKolor.rgb) * detail, mask);
                #endif
                half roughness = clamp(arm.g * _Roughness, .085, 1);
                half metallic = saturate(arm.b * _Metallic);
                #ifdef _SKY_GLASS
                // the unit's frame lives in the base texture's alpha (1 glass, 0 black anodised frame): mip-mapped, so from
                // afar it blends into the glass instead of shimmering; the frame is satin, the glass mirror-smooth
                half glassMask = baseSample.a;
                roughness = lerp(.45, roughness, glassMask);
                #endif
                // 23.11 (owner's photo: white dots sparkling on the tower glass): every unit is tilted a fraction of a degree,
                // so with a mirror-sharp sun (roughness .085) single far units flash the sun at the camera and go out again
                // as it moves. Real glass seen from far averages many units in one pixel: the SUN's highlight broadens with
                // the distance (from 30 to 280 units) - no on/off pixels, no sparkle. The sky in the glass is untouched
                // (owner 17:22: the towers must not get darker).
                #ifndef _SKY_GLASS
                BraxMokro(i.worldPos, i.baked.y, albedo, roughness, n);
                #endif
                half sunRoughness = roughness;
                #ifdef _SKY_GLASS
                float glassDist = length(_WorldSpaceCameraPos.xyz - i.worldPos);
                sunRoughness = max(roughness, lerp(.085, .32, saturate((glassDist - 30) / 250)));
                #endif
                half aoMap = tex2D(_OcclusionMap, MapUV(i.uv,_OcclusionMap_ST,
                                      _OcclusionMap_Rotation.xy,_OcclusionMap_texCoord)).r;
                half textureAO = lerp(1, lerp(aoMap,arm.r,_UseARMForAO), _OcclusionStrength);
                half ambientAO = lerp(.4,1,saturate(i.baked.y)) * textureAO;
                float3 view = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
                half3 light = _MM127Slonce.w > .5 ? _MM127Slonce.xyz : normalize(_SunDirection.xyz);
                half3 h = normalize(view + light);
                half nl = saturate(dot(n,light)), nv = max(saturate(dot(n,view)), .001);
                half nh = saturate(dot(n,h)), vh = saturate(dot(view,h));
                half3 f0 = lerp(half3(.04,.04,.04), albedo, metallic);
                #ifdef _SKY_GLASS
                f0 = lerp(half3(.035,.035,.04), _GlassF0.rgb, glassMask);   // the coating's reflectance; albedo = the room behind
                #endif
                half3 fresnel = f0 + (1-f0) * Pow5(1-vh);
                float a = sunRoughness*sunRoughness, a2 = a*a;
                float denom = nh*nh*(a2-1)+1;
                float distribution = a2 / max(UNITY_PI*denom*denom, 1e-6);
                half k = (sunRoughness+1)*(sunRoughness+1)*.125;
                float geometry = (nv/(nv*(1-k)+k)) * (nl/(nl*(1-k)+k));
                half3 specular = fresnel * (distribution*geometry/max(4*nv*nl,.001));
                half3 diffuse = (1-fresnel)*(1-metallic)*albedo/UNITY_PI;
                // the scene sun's shadow (1 = lit), faded to lit at the shadow distance of the graphics mode
                half sunShadow = 1;
                #if defined(SHADOWS_SCREEN)
                sunShadow = SHADOW_ATTENUATION(i);
                float shadowZ = dot(_WorldSpaceCameraPos.xyz - i.worldPos, UNITY_MATRIX_V[2].xyz);
                sunShadow = saturate(sunShadow + UnityComputeShadowFade(UnityComputeShadowFadeDistance(i.worldPos, shadowZ)));
                #endif
                half2 swiatlo = _ChampionsSwiatlo.x > 0 ? (half2)_ChampionsSwiatlo.xy : half2(1,1);
                // wnętrza (mało nieba w zapisanym świetle) nie gasną w nocy razem z ulicą
                if (_MM127Slonce.w > .5) swiatlo *= half2(_MM127Doba.x, lerp(_MM127Doba.y, max(_MM127Doba.y, .42), _MM127Doba.w * (1 - smoothstep(.25,.6,i.baked.y))));
                half3 direct = (diffuse+specular) * WorkingColour(_SunColor.rgb) * MM127Barwa()
                             * (_SunIntensity * swiatlo.x * nl * saturate(i.baked.x) * sunShadow);
                half3 sky = WorkingColour(_SkyColor.rgb) * swiatlo.y, ground = WorkingColour(_GroundColor.rgb) * swiatlo.y;
                half3 ambient = lerp(ground,sky,n.y*.5+.5) * _AmbientIntensity;
                half3 colour = direct + albedo*(1-metallic)*ambient*ambientAO;
                #ifdef VERTEXLIGHT_ON
                // Lampy wnętrz (hol, klub, pawilon, metro): do 4 świateł punktowych na obiekt,
                // ten sam BRDF co słońce, tłumienie Unity (atten0 = 25/zasięg²) z miękkim końcem.
                [unroll]
                for (int li = 0; li < 4; li++)
                {
                    float3 lampPos = float3(unity_4LightPosX0[li], unity_4LightPosY0[li], unity_4LightPosZ0[li]);
                    float3 toLamp = lampPos - i.worldPos;
                    float d2 = max(dot(toLamp, toLamp), 1e-4);
                    float3 ld = toLamp * rsqrt(d2);
                    float r2 = d2 * unity_4LightAtten0[li] / 25.0;
                    float att = saturate(1.0 - r2 * r2) / (1.0 + d2 * unity_4LightAtten0[li]);
                    half nlL = saturate(dot(n, ld));
                    half3 hL = normalize(view + ld);
                    half nhL = saturate(dot(n, hL)), vhL = saturate(dot(view, hL));
                    half3 fL = f0 + (1-f0) * Pow5(1-vhL);
                    float denomL = nhL*nhL*(a2-1)+1;
                    float distL = a2 / max(UNITY_PI*denomL*denomL, 1e-6);
                    float geomL = (nv/(nv*(1-k)+k)) * (nlL/(nlL*(1-k)+k));
                    half3 specL = fL * (distL*geomL/max(4*nv*nlL,.001));
                    half3 diffL = (1-fL)*(1-metallic)*albedo/UNITY_PI;
                    colour += (diffL+specL) * WorkingColour(unity_LightColor[li].rgb) * (UNITY_PI*att*nlL) * textureAO;
                }
                #endif
                // latarnie całego miasta i reflektory aut (komputer): z każdej odległości, bez zapalania się przed graczem
                colour += BraxLampyMiasta(i.worldPos, n, view, albedo*(1-metallic), f0, roughness) * textureAO;
                // Broad, roughness-filtered sky/ground reflection; no camera render,
                // screen-space reflection, real-time probe, or extra light is involved.
                half3 reflected = reflect(-view,n);
                half3 environment = lerp(ground,sky,reflected.y*.5+.5);
                half odbicieMoc = _ReflectionStrength;
                if (_BraxZorza.w > .5)
                {
                    // metal bez odbicia nieba był czarny (felgi, listwy); mokra nawierzchnia odbija niebo
                    half3 niebo2 = lerp(lerp(half3(.62,.72,.86), half3(.26,.42,.72), saturate(reflected.y*1.6)) * _MM127Doba.y, BraxNocneNiebo(reflected) * 1.6, _MM127Doba.w);
                    niebo2 = lerp(niebo2, half3(.40,.43,.47) * _MM127Doba.y, _BraxPogoda.x * .8);
                    niebo2 = lerp(ground * .55, niebo2, smoothstep(-.12, .10, reflected.y));
                    half mokreOdb = _BraxPogoda.w * smoothstep(.5,.9,n.y) * saturate(1 - roughness * 1.6);
                    half metalOdb = metallic * saturate(i.baked.y * 1.3);
                    environment = lerp(environment, niebo2, saturate(max(metalOdb, mokreOdb)));
                    odbicieMoc = lerp(odbicieMoc, 1, saturate(max(metallic, mokreOdb)));
                }
                #ifdef _SKY_GLASS
                {
                    // as Unity's Skybox/Panoramic: the direction turned round Y by the sky's rotation, then latitude-longitude;
                    // an explicit mip (roughness) so the u seam never picks a wrong mip
                    float3 rd = normalize((float3)reflected);
                    float sa, ca; sincos(radians(_SkyRotation - _MM127Faza), sa, ca);
                    float3 rr = float3(ca*rd.x - sa*rd.z, rd.y, sa*rd.x + ca*rd.z);
                    float2 pano = float2(.5 - atan2(rr.z, rr.x) * (.5/UNITY_PI), 1 - acos(clamp(rr.y,-1,1)) / UNITY_PI);
                    half3 panorama = _MM127Slonce.w > .5 ? MM127Odbicie(rd,rr,pano,roughness*6,16)
                        : min(tex2Dlod(_SkyPanorama, float4(pano, 0, roughness*6)).rgb * _SkyExposure, 16);
                    // the panorama is sky only: under the horizon the city's ground, blended over a few degrees
                    environment = lerp(panorama, ground*_AmbientIntensity*1.4, saturate(-rr.y*12));
                }
                #endif
                half3 viewFresnel = f0 + (1-f0)*Pow5(1-nv);
                colour += environment*viewFresnel*(1-.65*roughness)*odbicieMoc*ambientAO;
                if (dot(_EmissionColor.rgb,_EmissionColor.rgb) > 0)
                    colour += WorkingColour(tex2D(_EmissionMap, MapUV(i.uv,_EmissionMap_ST,
                                      _EmissionMap_Rotation.xy,_EmissionMap_texCoord)).rgb)
                              * WorkingColour(_EmissionColor.rgb);
                #ifdef UNITY_COLORSPACE_GAMMA
                colour = LinearToGammaSpace(max(colour,0));
                #endif
                return half4(colour, lerp(1,alpha,_Transparent));
            }
            ENDCG
        }
        Pass
        {
            Name "CHAMPIONS_SHADOW_CASTER"
            Tags { "LightMode"="ShadowCaster" }
            Blend Off
            ZWrite On
            ZTest LEqual
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_shadowcaster
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST, _MainTex_Rotation;
            half4 _Color;
            half _Cutoff, _AlphaClip, _Transparent;

            struct v2fShadow
            {
                V2F_SHADOW_CASTER;
                float2 uv : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            v2fShadow vertShadow(appdata_base v)
            {
                v2fShadow o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                o.uv = float2(v.texcoord.x * _MainTex_ST.x + v.texcoord.y * _MainTex_Rotation.y,
                              v.texcoord.x * _MainTex_Rotation.x + v.texcoord.y * _MainTex_ST.y) + _MainTex_ST.zw;
                return o;
            }
            float4 fragShadow(v2fShadow i) : SV_Target
            {
                half alpha = tex2D(_MainTex, i.uv).a * _Color.a;
                clip(lerp(1, alpha - _Cutoff, _AlphaClip));   // cut-out surfaces (nets, leaves) cast through their holes
                clip(.5 - _Transparent);                       // blended glass casts nothing
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
    Fallback Off
}

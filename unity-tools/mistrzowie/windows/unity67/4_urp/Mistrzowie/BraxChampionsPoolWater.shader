// URP, etap 1: przebieg przestawiony na UniversalForward, kierunek i kolor słońca podaje BraxSwiatloURP.
Shader "Braxhorn/ChampionsP1PoolWater"
{
    Properties
    {
        _DeepColor ("Deep azure", Color) = (0.035,0.23,0.43,1)
        _ShallowColor ("Sunlit blue", Color) = (0.10,0.61,0.84,1)
        _Opacity ("Water transparency", Range(0,1)) = 0.72
        _RippleStrength ("Ripple intensity", Range(0,2)) = 0.8
        _Bubbles ("Jacuzzi aeration 0-1", Range(0,1)) = 0
        _K ("World units per metre", Float) = 1
        _Flow ("River current 0-1 (uv = flow velocity)", Range(0,1)) = 0
        _SkyPanorama ("Sky panorama (latitude-longitude, HDR, the region's skybox)", 2D) = "black" {}
        _SkyRotation ("Sky panorama rotation (degrees, as the skybox)", Float) = 0
        _SkyExposure ("Sky panorama exposure (as the skybox)", Float) = 1
        _HasSky ("1: reflect the panorama", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        ZWrite Off
        Cull Off
        Blend SrcAlpha OneMinusSrcAlpha
        LOD 150
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _DeepColor, _ShallowColor;
            half _Opacity, _RippleStrength, _Bubbles;
            float _K, _Flow;
            sampler2D _SkyPanorama; float _SkyRotation, _SkyExposure, _HasSky;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float2 uv : TEXCOORD1; };
            // the waves at p (time t): their slope, and two phases for the light net. 30.11 (owner "woda ma być prawdziwa"): six
            // wind waves of unrelated directions and lengths (two of them gave a regular grid of glints), the shorter ones
            // faded out with distance (drobne) - no shimmer of sub-pixel ripples far off
            float2 Fala(float2 p, float t, float2 d, float k, float w, float A, out float ph)
            {
                ph=dot(p,d)*k-t*w;
                return A*k*cos(ph)*d;
            }
            float2 Fale(float2 p, float t, float drobne, out float a, out float b)
            {
                float c,d,e,f;
                float2 s=Fala(p,t,float2(.71,.704),6.1,1.55,1.0,a)
                        +Fala(p,t,float2(-.38,.925),8.7,1.32,.78,b)
                        +Fala(p,t,float2(.96,-.28),4.3,.95,.92,c)
                        +Fala(p,t,float2(-.83,-.56),11.9,2.05,.44,d)
                        +drobne*(Fala(p,t,float2(.27,-.963),17.3,2.6,.26,e)+Fala(p,t,float2(-.995,.1),23.9,3.1,.17,f));
                return (_RippleStrength*.018)*s;
            }
            v2f vert(appdata v)
            {
                v2f o;
                float3 w=mul(unity_ObjectToWorld,v.vertex).xyz;
                // No vertex height displacement: the collisionless, tiled surface
                // must never visibly open a gap at the pool's waterproof coping.
                o.world=w;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.uv;
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float2 p=i.world.xz;
                float t=_Time.y;
                // Analytic moving waves: no texture downloads or repeated maps.
                float a,b;
                float drobne=saturate(1.0-length(_WorldSpaceCameraPos.xyz-i.world)/(25.0*max(_K,1e-3)));
                float2 slope=Fale(p,t,drobne,a,b);
                // 16.11 owner "ta rzeka ... ma płynąć, z prądem": on the river the waves are carried by the current (uv = the
                // flow's velocity, world units/s): two copies 2 s apart in phase, cross-faded, so the drift never stretches
                if(_Flow>.001)
                {
                    float2 v=i.uv*_Flow;
                    float f0=frac(t*.25),f1=frac(t*.25+.5);
                    float a0,b0,a1,b1;
                    float2 s0=Fale(p-v*f0*4.0,t*.35,drobne,a0,b0), s1=Fale(p-v*f1*4.0,t*.35,drobne,a1,b1);
                    float w0=1.0-abs(1.0-2.0*f0);
                    slope=lerp(s1,s0,w0); a=lerp(a1,a0,w0); b=lerp(b1,b0,w0);
                }
                half3 n=normalize(half3(-slope.x,1,-slope.y));
                half3 v=normalize(_WorldSpaceCameraPos.xyz-i.world);
                half3 sun=normalize(half3(.37,.82,-.44));
                half3 h=normalize(v+sun);
                half fresnel=pow(1.0h-saturate(dot(v,n)),5.0h);
                // (30.11: the light net warped by a third wave and weaker - a regular grid of bright diamonds read as a pattern)
                half caustic=.5h+.5h*sin(a*.75+b*.35+1.7*sin(b*.29-a*.18+t*.4));
                half3 color=lerp(_DeepColor.rgb,_ShallowColor.rgb,.40h+.14h*caustic);
                // 30.11 (owner 01:37 "Woda ma być prawdziwa w basenie"): the region's real sky in the water (as the towers'
                // glass: the skybox's panorama, its rotation and exposure), by water's own Fresnel (f0 0.02), and the sun's
                // glints off the ripples - not one flat pale blue
                half3 niebo=half3(.68,.90,1.0);
                if(_HasSky>.5)
                {
                    float3 rd=normalize(reflect(-v,n)); rd.y=max(rd.y,.02);
                    float sa,ca; sincos(radians(_SkyRotation),sa,ca);
                    float3 rr=float3(ca*rd.x-sa*rd.z,rd.y,sa*rd.x+ca*rd.z);
                    float2 pano=float2(.5-atan2(rr.z,rr.x)*(.5/UNITY_PI),1-acos(clamp(rr.y,-1,1))/UNITY_PI);
                    niebo=min(tex2Dlod(_SkyPanorama,float4(pano,0,1)).rgb*_SkyExposure,8);
                }
                half F=.02h+.98h*fresnel;
                color=lerp(color,niebo,saturate(F*1.15h));
                color+=pow(saturate(dot(n,h)),58.0h)*half3(.25,.30,.35)+pow(saturate(dot(n,h)),600.0h)*half3(5.5,5.2,4.6);
                // Fine bubbling and foam are explicitly reserved for the owner's
                // real jacuzzi, never drawn over an absent or unapproved tub.
                if(_Bubbles>.01)
                {
                    float g=sin(p.x*18.9+t*3.2)*sin(p.y*16.2-t*2.7);
                    half foam=smoothstep(.80, .98, g)*_Bubbles;
                    color=lerp(color,half3(.90,.98,1.0),foam*.82);
                }
                // 16.11: the water body under the surface is ChampionsPoolVolume - the surface is the top only: thinner in the
                // middle, a mirror at grazing angles (real water reflects the sky low over the pool)
                half alpha=saturate(_Opacity+.75h*F+.08h*_Bubbles);
                // seen from UNDER the water (diving): a bright rippling ceiling, the sky only through the window straight up
                // (Snell's cone ~48 degrees), farther surface lost in the blue
                if(_WorldSpaceCameraPos.y<i.world.y)
                {
                    half window=smoothstep(.66h,.82h,-v.y);
                    float metres=length(_WorldSpaceCameraPos.xyz-i.world)/max(_K,1e-3);
                    half fog=1.0h-exp(-metres*.24h);
                    color=lerp(_ShallowColor.rgb*1.25h+.06h+caustic*.10h,color,window*.6h);
                    color=lerp(color,_DeepColor.rgb,fog*.85h);
                    alpha=lerp(.93h,.42h,window*(1.0h-fog));
                }
                return half4(color,alpha);
            }
            ENDCG
        }
    }
    FallBack Off
}

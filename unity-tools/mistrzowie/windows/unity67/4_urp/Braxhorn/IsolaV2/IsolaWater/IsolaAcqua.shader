// URP, etap 1: przebieg przestawiony na UniversalForward, kierunek i kolor słońca podaje BraxSwiatloURP.
Shader "BRAXHORN/IsolaAcqua"
{
    Properties
    {
        _Shallow ("Aquamarine", Color) = (0.17,0.78,0.78,1)
        _Deep ("Teal", Color) = (0.021,0.39,0.48,1)
        _Alpha ("Density", Range(0,1)) = 0.6
        _Spa ("Aeration", Range(0,1)) = 0
        [HideInInspector] _PulseTime ("Clock", Float) = 0
        [HideInInspector] _WaveA ("A", Vector) = (0,0,-100,0)
        [HideInInspector] _WaveB ("B", Vector) = (0,0,-100,0)
        [HideInInspector] _WaveC ("C", Vector) = (0,0,-100,0)
        [HideInInspector] _WaveD ("D", Vector) = (0,0,-100,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent+8" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            float4 _Shallow, _Deep, _WaveA, _WaveB, _WaveC, _WaveD;
            float _Alpha, _Spa, _PulseTime;

            struct InputVertex { float4 vertex : POSITION; };
            struct WaterVertex {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float2 basin : TEXCOORD1;
                UNITY_FOG_COORDS(2)
            };

            // xy = slope, z = surface offset, w = narrow illuminated wave crest.
            float4 wake(float2 p, float4 pulse, float t)
            {
                float age=_PulseTime-pulse.z;
                if (age < 0.0 || age >= 2.25 || pulse.w <= 0.0) return float4(0,0,0,0);
                float2 delta=p-pulse.xy;
                float d=sqrt(dot(delta,delta)+0.0001);
                float q=d-(1.62-0.52*_Spa)*age;
                float envelope=pulse.w*saturate(1.0-age/2.25)*exp2(-8.5*q*q);
                float s,c;
                sincos(17.6*q,s,c);
                return float4(delta/d*(0.147*c*envelope),0.008*s*envelope,max(0.0,c)*envelope);
            }

            float4 waves(float2 p,float t)
            {
                float2 phase=float2(dot(p,float2(3.18,1.65))-t*1.57,dot(p,float2(-2.33,5.91))+t*1.94);
                float2 s,c;
                sincos(phase,s,c);
                float4 r=float4(.022*c.x+.017*c.y,.013*c.x-.031*c.y,.006*s.x-.005*s.y,0);
                return r+wake(p,_WaveA,t)+wake(p,_WaveB,t)+wake(p,_WaveC,t)+wake(p,_WaveD,t);
            }

            WaterVertex vert(InputVertex v)
            {
                WaterVertex o;
                o.basin=v.vertex.xz;
                v.vertex.y+=clamp(waves(o.basin,_Time.y).z,-.021,.021);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.pos=UnityObjectToClipPos(v.vertex);
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }

            float bubbles(float2 p,float t)
            {
                float2 q=p*14.0;
                float2 id=floor(q);
                float h=frac(52.982*frac(dot(id,float2(.06711056,.00583715))));
                float f=frac(h+t*(.58+h));
                float2 cell=frac(q)-.5+.17*float2(cos(h*17.0),sin(h*13.0));
                float ring=abs(length(cell)-f*.26);
                float jets=smoothstep(.74,1.48,length(p));
                return saturate(1.0-ring*22.0)*sin(f*3.14159)*(.19+.81*jets);
            }

            float4 frag(WaterVertex i) : SV_Target
            {
                float t=_Time.y;
                float2 p=i.basin;
                float4 w=waves(p,t);
                float2 detail=sin(float2(dot(p,float2(12.3,-7.4))+t*2.55,dot(p,float2(5.61,17.43))-t*3.15));
                float2 slope=w.xy+detail*(.023+.018*_Spa);
                float3 N=normalize(UnityObjectToWorldNormal(float3(-slope.x,1,-slope.y)));
                float3 V=normalize(UnityWorldSpaceViewDir(i.world));
                if (dot(N,V)<0.0) N=-N;
                float facing=saturate(dot(N,V));
                float fresnel=.072+.81*pow(1.0-facing,4.0);
                float3 refl=reflect(-V,N);
                float4 raw=UNITY_SAMPLE_TEXCUBE(unity_SpecCube0,refl);
                float3 sky=DecodeHDR(raw,unity_SpecCube0_HDR);
                float3 L=normalize(UnityWorldSpaceLightDir(i.world)+float3(0,.00001,0));
                float glint=pow(saturate(dot(refl,L)),144.0);
                float caustic=pow(saturate(.50+.25*(detail.x+detail.y)),6.0);
                float3 body=lerp(_Deep.rgb,_Shallow.rgb,saturate(.22+.48*facing+3.0*w.z));
                float3 col=lerp(body,sky,fresnel)+_LightColor0.rgb*glint*.91;
                float foam=.24*saturate(w.w)+.061*caustic;
                if (_Spa>.5) foam+=.39*bubbles(p,t);
                col+=foam*float3(.86,.99,1);
                float4 finalColour=float4(col,saturate(_Alpha+.28*fresnel+.26*foam));
                UNITY_APPLY_FOG(i.fogCoord,finalColour);
                return finalColour;
            }
            ENDCG
        }
    }
    Fallback Off
}

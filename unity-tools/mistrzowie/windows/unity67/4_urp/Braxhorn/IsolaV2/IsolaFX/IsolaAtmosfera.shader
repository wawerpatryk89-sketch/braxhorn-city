// URP, etap 1: przebieg przestawiony na UniversalForward, kierunek i kolor słońca podaje BraxSwiatloURP.
Shader "BRAXHORN/IsolaAtmosfera"
{
    Properties
    {
        _FireAtlas ("Fire • 48 frames", 2D) = "black" {}
        _Exposure ("Light", Float) = 1.7
        _Strength ("Level", Range(0,1)) = 1
        _FlipV ("Invert V", Float) = 0
        [HideInInspector] _Kind ("Channel", Float) = 0
        [HideInInspector] _Metre ("Units per metre", Float) = 1
        [HideInInspector] _BasinX ("Local X", Vector) = (1,0,0,0)
        [HideInInspector] _BasinZ ("Local Z", Vector) = (0,0,1,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent+14" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off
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

            UNITY_DECLARE_TEX2D(_FireAtlas);
            float4 _FireAtlas_TexelSize;
            float _Exposure, _Kind, _Strength, _FlipV, _Metre;
            float4 _BasinX, _BasinZ;
            struct InputFX { float4 pos:POSITION; float2 uv:TEXCOORD0; float3 normal:NORMAL; };
            struct ViewFX
            {
                float4 pos:SV_POSITION;
                float2 uv:TEXCOORD0;
                float3 n:TEXCOORD1;
                float3 world:TEXCOORD2;
                float2 basin:TEXCOORD3;
                float fade:TEXCOORD4;
                UNITY_FOG_COORDS(5)
            };
            ViewFX vert(InputFX v)
            {
                ViewFX o;
                o.uv=float2(v.uv.x,lerp(v.uv.y,1.0-v.uv.y,_FlipV));
                o.world=mul(unity_ObjectToWorld,v.pos).xyz;
                o.n=UnityObjectToWorldNormal(v.normal);
                o.basin=float2(dot(_BasinX,v.pos),dot(_BasinZ,v.pos));
                o.fade=1.0;
                if (_Kind>3.5 && _Kind<4.5)
                {
                    // uv.x is constant per droplet. The original mesh sits at its apex.
                    float h=saturate(o.uv.y);
                    float flight=2.0*sqrt(2.0*max(.0001,h)/9.81);
                    float age=frac(_Time.y/flight+o.uv.x);
                    float q=age*2.0-1.0;
                    o.world.y-=h*q*q*_Metre;
                    o.fade=saturate((1.0-abs(q))*8.0);
                }
                o.pos=UnityWorldToClipPos(o.world);
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }

            float4 flame(float2 uv,float t)
            {
                float f=fmod(floor(t*20.0),48.0);
                float2 tile=float2(fmod(f,6.0),7.0-floor(f/6.0));
                // Top-left first. Sample pixel centres only to prevent colour leakage.
                float2 count=float2(6.0,8.0);
                float2 cell=abs(_FireAtlas_TexelSize.zw)/count;
                float2 coord=(tile*cell+0.5+saturate(uv)*(cell-1.0))*abs(_FireAtlas_TexelSize.xy);
                float3 c=UNITY_SAMPLE_TEX2D(_FireAtlas,coord).rgb;
                float value=max(c.r,max(c.g,c.b));
                float visible=smoothstep(.002,.034,value);
                float coverage=visible*saturate(sqrt(value)*1.17);
                return float4(c*_Exposure*visible,coverage)*_Strength;
            }

            float4 stream(ViewFX i,float t)
            {
                float3 V=normalize(UnityWorldSpaceViewDir(i.world));
                float NdotV=saturate(abs(dot(normalize(i.n),V)));
                float fresnel=pow(1.0-NdotV,2.3);
                float u=i.uv.x*6.28318531;
                float v=i.uv.y;
                float flight=_Kind<1.5?1.0:.33;
                float progress=v-t/flight;
                float longThread=u*(_Kind<1.5?3.0:135.0);
                float phase=progress*(_Kind<1.5?69.115:31.416);
                float flow=.5+.5*sin(phase+.85*sin(longThread+.4*phase));
                float gleam=pow(saturate(flow*(.77+.23*cos(longThread-.32*phase))),4.0);
                float3 c=lerp(float3(.10,.46,.60),float3(.55,.89,.97),.27+fresnel*.58);
                c+=.43*gleam+.1*flow;
                float a=(_Kind<1.5?.46:.36)+.30*fresnel+.11*flow;
                if (_Kind>2.5 && _Kind<3.5)
                {
                    // Outward-moving lace on the foam, with a soft outer edge.
                    float l=v*28.0-t*11.0+sin(u*15.0+t*.9)+.65*sin(u*41.0-t);
                    float f=.53+.25*cos(l)+.22*sin(2.72*l+u*13.0);
                    a=(.24+.66*f)*(1.0-smoothstep(.58,1.0,v));
                    c=float3(.72,.95,1.0)+.12*f;
                }
                if (_Kind>3.5)
                {
                    c=float3(.62,.89,1.0)+.45*fresnel;
                    a=.72*i.fade;
                }
                a=saturate(a*_Strength);
                return float4(c*a,a);
            }

            float4 pond(ViewFX i,float t)
            {
                clip(i.n.y-.5);
                float2 p=i.basin;
                float r=max(.001,length(p));
                // Fold onto the nearest of twelve impact points, 30 degrees apart.
                float angle=atan2(p.y,p.x+.000001);
                float sector=floor(angle*1.90985932+.5)*.523598776;
                float2 delta=p-2.38*float2(cos(sector),sin(sector));
                float d=max(.001,length(delta));
                float k=r-1.77;
                float a=sin(d*29.0-t*12.4)*exp2(-d*1.75);
                float b=sin(abs(k)*32.0-t*13.1)*exp2(-abs(k)*2.45);
                float2 slope=float2(sin(p.x*8.3+p.y*4.7-t*1.81),sin(p.y*12.6-p.x*2.3+t*2.1))*.027;
                slope+=_Strength*(a*delta/d*.095+b*sign(k)*p/r*.085);
                float3 N=normalize(float3(-slope.x,1,-slope.y));
                float3 V=normalize(UnityWorldSpaceViewDir(i.world));
                float F=pow(1.0-saturate(dot(V,N)),4.0);
                float3 reflection=reflect(-V,N);
                float4 sampleSky=UNITY_SAMPLE_TEXCUBE(unity_SpecCube0,reflection);
                float3 sky=DecodeHDR(sampleSky,unity_SpecCube0_HDR);
                float3 L=normalize(UnityWorldSpaceLightDir(i.world)+float3(0,.00001,0));
                float shine=pow(saturate(dot(L,reflection)),101.0);
                float3 color=lerp(float3(.035,.39,.45),sky,.15+.71*F);
                color+=_Strength*.14*saturate(a+b)+_LightColor0.rgb*shine;
                float coverage=.69+.22*F;
                return float4(color*coverage,coverage);
            }

            float4 frag(ViewFX i):SV_Target
            {
                float4 color;
                if (_Kind<.5) color=flame(i.uv,_Time.y);
                else if (_Kind>4.5) color=pond(i,_Time.y);
                else color=stream(i,_Time.y);
                UNITY_APPLY_FOG_COLOR(i.fogCoord,color,unity_FogColor*color.a);
                return color;
            }
            ENDCG
        }
    }
    Fallback Off
}

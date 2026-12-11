Shader "Braxhorn/PlomienBeczki"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct App { float4 vertex : POSITION; float2 offset : TEXCOORD0; float2 uv : TEXCOORD1; };
            struct Data { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };
            Data vert(App v)
            {
                Data o;
                v.vertex.x -= v.offset.x;
                float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
                float2 right = float2(UNITY_MATRIX_V[0][0], UNITY_MATRIX_V[0][2]);
                w.xz += right * rsqrt(max(dot(right,right), .00001)) * v.offset.x;
                o.vertex = UnityWorldToClipPos(w);
                o.uv = v.uv;
                return o;
            }
            float hash21(float2 p) { return frac(sin(dot(p,float2(17.31,41.73))) * 1271.43); }
            float noise21(float2 p)
            {
                float2 a=floor(p), f=frac(p); f=f*f*(3-2*f);
                return lerp(lerp(hash21(a),hash21(a+float2(1,0)),f.x),
                            lerp(hash21(a+float2(0,1)),hash21(a+1),f.x),f.y);
            }
            fixed4 frag(Data i) : SV_Target
            {
                float y=i.uv.y;
                float2 uv=float2(i.uv.x*4,y*4-_Time.y*2.7);
                float ripple=noise21(uv)*.65+noise21(uv*2.1)*.35;
                float x=(i.uv.x-.5)*2+(noise21(float2(y*3,_Time.y*2))-.5)*.49*y;
                float shape=.82-abs(x)-y*.92+(ripple-.5)*(.24+.66*y);
                float alpha=smoothstep(-.04,.12,shape)*smoothstep(0,.15,y)*(1-smoothstep(.90,1,y));
                float core=saturate(shape*1.7+(.27-y)*.65);
                return fixed4(lerp(float3(1,.17,.025),float3(1,.87,.38),core),alpha);
            }
            ENDCG
        }
    }
}

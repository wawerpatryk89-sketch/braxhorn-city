Shader "Braxhorn/MM127/Skan"
{
    Properties
    {
        [HideInInspector] _SrcBlend("Source", Float) = 1
        [HideInInspector] _DstBlend("Destination", Float) = 0
        [HideInInspector] _ZWrite("Depth", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "MM127Doba.cginc"
            float4 _ChampionsSwiatlo;
            struct InputMesh { float4 pos : POSITION; float3 normal : NORMAL; half4 color : COLOR; };
            struct Scan { float4 pos : SV_POSITION; half4 color : COLOR; };

            // Światło jak w ChampionsPBR, bez pobierania tekstur, odbić i drugiego przebiegu cieni.
            Scan vert(InputMesh v)
            {
                Scan o;
                o.pos = UnityObjectToClipPos(v.pos);
                float3 normal = UnityObjectToWorldNormal(v.normal);
                half3 sun = _MM127Slonce.w > .5 ? _MM127Slonce.xyz : normalize(float3(-.45,.78,-.42));
                half2 light = _ChampionsSwiatlo.x > 0 ? _ChampionsSwiatlo.xy : half2(1,1);
                if (_MM127Slonce.w > .5) light *= _MM127Doba.xy;
                half3 sky = GammaToLinearSpace(half3(.60,.68,.78));
                half3 ground = GammaToLinearSpace(half3(.42,.40,.36));
                half3 ambient = lerp(ground, sky, normal.y*.5+.5) * (.65 * light.y);
                #ifdef BRAX_SIATKA
                ambient += BraxLampyMiasta(mul(unity_ObjectToWorld, v.pos).xyz, normal, normal, 1, 0, 1);
                #endif
                half3 direct = GammaToLinearSpace(half3(1,.98,.94)) * MM127Barwa()
                             * ((2.4 / UNITY_PI) * light.x * saturate(dot(normal,sun)));
                o.color = half4(v.color.rgb * (ambient + direct),v.color.a);
                #ifdef UNITY_COLORSPACE_GAMMA
                    o.color.rgb = LinearToGammaSpace(o.color.rgb);
                #endif
                return o;
            }
            half4 frag(Scan i) : SV_Target { return i.color; }
            ENDCG
        }
    }
}

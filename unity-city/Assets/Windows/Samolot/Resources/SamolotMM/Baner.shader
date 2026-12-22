// Baner za samolotem: tkanina faluje od liny do końca. Metry banera po imporcie: lina x = 0, tkanina od −4 do −16, góra = y.
Shader "Braxhorn/Samolot/Baner"
{
    Properties { _MainTex ("Druk", 2D) = "white" {} _Color ("Barwa", Color) = (1,1,1,1) _Fala ("Fala (m)", Float) = .34 _Przeswit ("Światło przez tkaninę", Range(0,1)) = .35 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Back
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:fala addshadow
        #pragma target 3.0
        sampler2D _MainTex; half4 _Color; half _Fala, _Przeswit;
        struct Input { float2 uv_MainTex; };
        float wys(float d, float y, float t) { float a = saturate((d - .2) / 11.0); return _Fala * a * (sin(d * 1.05 - t * 5.2 + y * .35) + .45 * sin(d * 2.3 - t * 8.1 - y * .8)); }
        void fala(inout appdata_full v)
        {
            float d = -v.vertex.x - 4.0, t = _Time.y; if (d < -.05) return;
            float z = wys(d, v.vertex.y, t), dz = (wys(d + .1, v.vertex.y, t) - z) / .1;
            v.vertex.z += z; v.vertex.y += .07 * saturate(d / 12) * sin(d * .6 - t * 2.1);
            float s = v.normal.z >= 0 ? 1 : -1; float3 n = v.normal / max(.2, abs(v.normal.z)); n.x += dz * s; v.normal = normalize(n);
        }
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            half4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb; o.Metallic = 0; o.Smoothness = .12; o.Alpha = 1;
            o.Emission = c.rgb * _LightColor0.rgb * _Przeswit * .5;            // tkanina pod słońce nie robi się czarna
        }
        ENDCG
    }
    Fallback "Diffuse"
}

# składa .shader dla URP z krótkiego opisu: właściwości ze starego pliku, powierzchnia w .hlsl, wspólne przebiegi
import re
def props(stary):
    t=open(stary,encoding='utf-8-sig',errors='ignore').read(); i=t.index('Properties'); j=t.index('{',i); g=0
    for k in range(j,len(t)):
        g+=(t[k]=='{')-(t[k]=='}')
        if g==0: return t[i:k+1]
def nazwa(stary): return re.search(r'Shader\s+"([^"]+)"',open(stary,encoding='utf-8-sig',errors='ignore').read()).group(1)
STAN='''        Cull [_Cull]
        Offset [_OffsetFactor], [_OffsetUnits]
'''
def przebieg(nazwa,tryb,define,hlsl,stan,slowa,prag):
    fwd=define=='MM_FORWARD'
    return f'''        Pass
        {{
            Name "{nazwa}" Tags {{ "LightMode"="{tryb}" }}
{stan}            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex MMVert
            #pragma fragment MMFrag
{slowa}{prag}            #define {define}
            #include "{hlsl}"
            #include "Assets/Windows/URP/MMPrzebiegi.hlsl"
            ENDHLSL
        }}
'''
INST='''            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
'''
def shader(nazwa,opis,wlasc,hlsl,slowa='',stan=STAN,blend='            Blend [_SrcBlend] [_DstBlend], One OneMinusSrcAlpha\n            ZWrite [_ZWrite]\n',tagi='"RenderType"="Opaque" "Queue"="Geometry"',cien=True,glebia=True):
    sl=''.join('            '+x+'\n' for x in slowa.strip().split('\n') if x)
    p=przebieg('ForwardLit','UniversalForward','MM_FORWARD',hlsl,blend,sl,'            #include_with_pragmas "Assets/Windows/URP/MMPragmyForward.hlsl"\n')
    if cien: p+=przebieg('ShadowCaster','ShadowCaster','MM_CIEN',hlsl,'            ZWrite On ZTest LEqual ColorMask 0\n',sl,INST+'            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW\n')
    if glebia:
        p+=przebieg('DepthOnly','DepthOnly','MM_GLEBIA',hlsl,'            ZWrite On ColorMask R\n',sl,INST)
        p+=przebieg('DepthNormals','DepthNormals','MM_NORMALNE',hlsl,'            ZWrite On\n',sl,INST+'            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"\n            #pragma multi_compile _ _WRITE_SMOOTHNESS\n            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT\n')
        p+=przebieg('Meta','Meta','MM_META',hlsl,'            Cull Off\n',sl,'            #pragma shader_feature EDITOR_VISUALIZATION\n')
    return f'''// {opis}
Shader "{nazwa}"
{{
    {wlasc}
    SubShader
    {{
        Tags {{ "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" {tagi} }}
{stan}{p}    }}
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}}
'''

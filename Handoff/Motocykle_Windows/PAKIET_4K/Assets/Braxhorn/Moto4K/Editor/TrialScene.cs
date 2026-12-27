using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using Braxhorn.Raxen;
using Braxhorn.Veltor;
using Braxhorn.Arvex;
using Braxhorn.Korven;
using Braxhorn.Varel;

namespace Braxhorn.Moto4K.EditorTools
{
    internal static class TrialScene
    {
        static readonly string[] Ids={"RaxenN9","VeltorV2","ArvexT3","C18","KorvenC19","X1000R","VarelR4"};
        static Transform Fork(GameObject o,int i)
        {
            switch(i)
            {
                case 0:return o.GetComponent<RaxenN9Motor>().fork;
                case 1:return o.GetComponent<VeltorV2Motor>().fork;
                case 2:return o.GetComponent<ArvexT3Motor>().fork;
                case 4:return o.GetComponent<KorvenC19Motor>().fork;
                case 6:return o.GetComponent<VarelR4Motor>().fork;
                default:return o.GetComponent<HeritageMotor>().fork;
            }
        }

        [MenuItem("BRAXHORN/Moto 4K/Utwórz tor i 7 motocykli")]
        static void Build()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Zakończ Play Mode.");
            var lit=Shader.Find("Universal Render Pipeline/Lit");
            if(!(GraphicsSettings.currentRenderPipeline && lit))throw new InvalidOperationException("Wybierz URP.");
            var prefabs=Garage4K.CreateSet();
            var parent=Finish4K.Base.TrimEnd('/');
            var folder=AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder(parent,"ProbaJazdy"));
            if(string.IsNullOrEmpty(folder))throw new IOException("Nie można utworzyć folderu próby.");
            var saved=SceneManager.GetActiveScene();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            string path=folder+"/Proba_7.unity";
            try
            {
                if(!SceneManager.SetActiveScene(scene))throw new InvalidOperationException("Scena próby");
                var shell=new GameObject("Moto 4K - próba");
                var body=shell.AddComponent<Rigidbody>();
                body.constraints=RigidbodyConstraints.FreezeRotationX|RigidbodyConstraints.FreezeRotationZ;
                body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
                body.interpolation=RigidbodyInterpolation.Interpolate;
                body.linearDamping=0;body.angularDamping=0;
                var contact=new PhysicsMaterial("TireContact"){
                    dynamicFriction=0,staticFriction=0,bounciness=0,frictionCombine=PhysicsMaterialCombine.Minimum,
                    bounceCombine=PhysicsMaterialCombine.Minimum};
                AssetDatabase.CreateAsset(contact,folder+"/Contact.asset");
                var front=shell.AddComponent<SphereCollider>();
                var rear=shell.AddComponent<SphereCollider>();
                front.center=new Vector3(0,.303f,.722f);rear.center=new Vector3(0,.322f,-.722f);
                front.radius=.303f;rear.radius=.322f;
                front.sharedMaterial=rear.sharedMaterial=contact;
                var hull=shell.AddComponent<BoxCollider>();
                hull.center=new Vector3(0,.827f,0);hull.size=new Vector3(.58f,1.15f,1.564f);
                hull.sharedMaterial=contact;
                var list=new GameObject[7];
                var suit=Shader.Find("Universal Render Pipeline/Complex Lit")??lit;
                for(int i=0;i<Ids.Length;i++)
                {
                    var bike=(GameObject)PrefabUtility.InstantiatePrefab(prefabs[Ids[i]],scene);
                    PrefabUtility.UnpackPrefabInstance(bike,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
                    bike.transform.SetParent(shell.transform,false);bike.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
                    // Only hide the display stand on the moving instance.
                    foreach(var part in bike.GetComponentsInChildren<Transform>(true))
                        if(part.name=="Stand"||part.name.StartsWith("Stand_",StringComparison.Ordinal))
                            part.gameObject.SetActive(false);
                    TrialRider.Attach(bike.transform,Fork(bike,i),Ids[i],folder,suit);
                    if(bike.GetComponentsInChildren<Rigidbody>(true).Length!=0)throw new InvalidDataException(Ids[i]);
                    foreach(var effect in bike.GetComponentsInChildren<ParticleSystem>(true))
                    {
                        var main=effect.main;
                        main.simulationSpace=ParticleSystemSimulationSpace.World;
                        var inherit=effect.inheritVelocity;inherit.enabled=true;
                        inherit.mode=ParticleSystemInheritVelocityMode.Initial;
                        inherit.curve=new ParticleSystem.MinMaxCurve(.60f);
                    }
                    bike.SetActive(i==0);list[i]=bike;
                }
                shell.transform.position=new Vector3(0,.014f,-240);
                var cam=new GameObject("Kamera").AddComponent<Camera>();
                cam.gameObject.AddComponent<AudioListener>();
                cam.nearClipPlane=.05f;cam.farClipPlane=1280;cam.fieldOfView=44;
                cam.clearFlags=CameraClearFlags.SolidColor;
                cam.backgroundColor=new Color(.56f,.72f,.88f);
                cam.transform.position=shell.transform.position+new Vector3(.72f,1.68f,-4.5f);
                cam.transform.LookAt(shell.transform.position+new Vector3(0,.84f,2.25f));
                var mainLight=new GameObject("Słońce").AddComponent<Light>();
                mainLight.type=LightType.Directional;mainLight.shadows=LightShadows.Soft;
                mainLight.transform.rotation=Quaternion.Euler(37,-46,0);
                mainLight.color=new Color(1,.912f,.82f);mainLight.intensity=1.67f;
                RenderSettings.sun=mainLight;RenderSettings.ambientMode=AmbientMode.Trilight;
                RenderSettings.ambientSkyColor=new Color(.67f,.74f,.88f);
                RenderSettings.ambientEquatorColor=new Color(.51f,.55f,.63f);
                RenderSettings.ambientGroundColor=new Color(.265f,.273f,.31f);
                RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;
                RenderSettings.fogDensity=.0017f;RenderSettings.fogColor=cam.backgroundColor;
                var ground=TrialCircuit.Create(folder,lit);
                var test=shell.AddComponent<RideTrial>();
                test.Configure(list,cam,front,rear,hull,ground);
                if(!EditorSceneManager.SaveScene(scene,path))throw new IOException(path);
            }
            finally
            {
                SceneManager.SetActiveScene(saved);
                EditorSceneManager.CloseScene(scene,true);
            }
            AssetDatabase.SaveAssets();
            var asset=AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            if(!asset)throw new FileNotFoundException(path);
            Selection.activeObject=asset;EditorGUIUtility.PingObject(asset);
            Debug.Log("Otwórz "+path+" i wybierz Play. F9 uruchamia próbę całej siódemki.");
        }
    }
}

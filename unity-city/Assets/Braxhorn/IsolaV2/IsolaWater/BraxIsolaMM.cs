using UnityEngine;

namespace BRAXHORN.Isola
{
    // Default branch is for the actual Miasto Mistrzów checkout.
    // BRAX_ISOLA_STANDALONE is only for a separate visual demonstration project.
    public sealed class BraxIsolaMM : MonoBehaviour
    {
#if !BRAX_ISOLA_STANDALONE
        BraxChampionsPoolSwimVolume native;
        BraxGymPlayer registered;

        void OnTriggerStay(Collider other)
        {
            var actor=other.GetComponentInParent<BraxGymPlayer>();
            if (actor) registered=actor;
        }

        void OnTriggerEnter(Collider other) => OnTriggerStay(other);

        void OnDisable()
        {
            // Unity need not emit OnTriggerExit when a whole island is unloaded.
            // ExitSwimmingZone checks the id, so this cannot clear another basin.
            if (registered && native) registered.ExitSwimmingZone(native.GetInstanceID());
            registered=null;
        }
#endif

        internal static void Install(Transform parent, BraxIsolaSurface water, float units)
        {
#if BRAX_ISOLA_STANDALONE
            Debug.LogWarning("ISOLA • Podgląd bez sterownika pływania MM.");
#else
            var surface=water.transform;
            float axis=Mathf.Sign(surface.localPosition.z);
            float top=surface.localPosition.y;
            float bottom=top-water.Depth+.044f;
            float upper=top+.16f;
            string basin="isola_doro_"+parent.GetInstanceID();
            // Rectangles in villa metres. Width at the curved far end decreases
            // in two increments. Overlap takes care of the collider centre crossing.
            BraxChampionsPoolSwimVolume Strip(float left,float right,float near,float far)
            {
                var centre=new Vector3((left+right)*.5f,(bottom+upper)*.5f,axis*(near+far)*.5f);
                var t=BraxIsolaWater.Child(parent,"Specchio • Nuoto",centre);
                var trigger=t.gameObject.AddComponent<BoxCollider>();
                trigger.isTrigger=true;
                trigger.size=new Vector3(right-left,upper-bottom,far-near);
                var sw=t.gameObject.AddComponent<BraxChampionsPoolSwimVolume>();
                sw.waterSurface=surface;
                sw.basinId=basin;
                sw.allowsSwimming=true;
                t.gameObject.AddComponent<BraxIsolaMM>().native=sw;
                return sw;
            }
            // Do not flag the steps, sunbed platforms, inner terrace or hot tub as deep water.
            var lane=Strip(-13.15f,13.15f,16.08f,18.69f);
            Strip(-12.70f,12.70f,18.65f,19.79f);
            Strip(-11.72f,11.72f,19.75f,20.39f);
            foreach (int s in new[]{-1,1})
            {
                Strip(s<0?-13.15f:3.34f,s<0?-3.34f:13.15f,15.33f,16.12f);
                Strip(s<0?-13.15f:10.45f,s<0?-10.45f:13.15f,12.00f,15.37f);
                Strip(s<0?-5.38f:3.34f,s<0?-3.34f:5.38f,12.00f,15.37f);

                // Deck-side transfer. Native city action, no direct teleport or extra controller.
                var foot=BraxIsolaWater.Child(parent,"Specchio • Accesso",
                    new Vector3(s*14.51f,5.0145f,axis*18.03f));
                var entry=foot.gameObject.AddComponent<BraxBasenStatku>();
                entry.strefa=lane;
                entry.jednostka=units;
                var destination=new Vector3(s*12.32f,bottom+.079f,axis*18.03f);
                entry.wodaLokalnie=destination-lane.transform.localPosition;
            }
#endif
        }
    }
}

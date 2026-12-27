using UnityEngine;

namespace Braxhorn.Arvex
{
    // Only added to the separate studio camera.
    public sealed class ArvexT3Preview : MonoBehaviour
    {
        public ArvexT3Motor motor;
        float angle = 54f, distance = 3.35f, height = 1.23f;
        bool orbit, cockpit, behind, freeView;
        Transform seat;
        float gas, steer, speed, braking;

        void Start()
        {
            foreach (Transform t in motor.GetComponentsInChildren<Transform>())
                if (t.name == "CockpitView") seat = t;
            motor.PlayShow();
        }

        void LateUpdate()
        {
            if (motor.ShowRunning && !freeView)
            {
                float t = motor.ShowTime;
                cockpit = t>=9.2f && t<12.12f;
                float a0 = t < 2.84f ? 63f - t*10.91f :
                           t < 4.92f ? 36f - (t-2.84f)*23.71f :
                           t < 7.64f ? 147f - (t-4.92f)*11.76f :
                           t < 12.12f ? 103f - (t-7.64f)*15.38f :
                           t < 14.36f ? 120f + (t-12.12f)*12.5f :
                           t < 15.68f ? 160f - (t-14.36f)*12.88f : 51f - (t-15.68f)*14.4f;
                angle = Mathf.Repeat(a0+360f,360f);
            }
            if (motor.ShowRunning && !freeView && motor.ShowTime>=2.84f && motor.ShowTime<4.92f)
            {
                float heading = angle * Mathf.Deg2Rad;
                Vector3 target = new Vector3(0,.806f,.735f);
                Vector3 pos = target+new Vector3(Mathf.Sin(heading)*2.27f,
                    .298f - .13f*(motor.ShowTime-2.84f), Mathf.Cos(heading)*2.27f);
                transform.position = motor.transform.TransformPoint(pos);
                transform.LookAt(motor.transform.TransformPoint(target),motor.transform.up);
                GetComponent<Camera>().fieldOfView = 21f;
                return;
            }
            if (orbit) angle = Mathf.Repeat(angle+Time.deltaTime*14,360);
            if (cockpit && seat != null)
            {
                float push = !freeView && motor.ShowRunning
                    ? Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(9.2f,12.12f,motor.ShowTime)) : .54f;
                transform.position = motor.transform.TransformPoint(Vector3.Lerp(
                    new Vector3(.067f,1.437f,-.349f), new Vector3(-.006f,1.242f,.017f),push));
                transform.LookAt(motor.transform.TransformPoint(new Vector3(0,1.006f,.493f)),motor.transform.up);
                GetComponent<Camera>().fieldOfView = Mathf.Lerp(31f,24f,push);
            }
            else
            {
                float a = angle * Mathf.Deg2Rad;
                Vector3 p = new Vector3(Mathf.Sin(a)*distance, height, Mathf.Cos(a)*distance);
                transform.position = motor.transform.TransformPoint(p);
                transform.LookAt(motor.transform.TransformPoint(new Vector3(0,.56f,0)),motor.transform.up);
                GetComponent<Camera>().fieldOfView = 31f;
            }
        }

        void OnGUI()
        {
            GUILayout.BeginArea(new Rect(16,16,244,390),GUI.skin.box);
            GUILayout.Label("ARVEX  T3  900    " + Mathf.RoundToInt(motor.Rpm) + " obr./min");
            if (GUILayout.Button("Pokaz  •  17 s")) { freeView = orbit = cockpit = false; motor.PlayShow(); gas = speed = steer = braking = 0; }
            if (GUILayout.Button(motor.ignition || motor.ShowRunning ? "Wyłącz" : "Rozruch"))
            {
                bool on = !(motor.ignition || motor.ShowRunning);
                gas = speed = steer = braking = 0;
                motor.SetRide(on,0,0,0,0,0);
            }
            if (GUILayout.Button("Zmień stronę")) { freeView=true; cockpit=false; orbit=false; behind=!behind; angle=behind?136:54; }
            if (GUILayout.Button(cockpit?"Na zewnątrz":"Kokpit")) { freeView=true; cockpit=!cockpit; }
            orbit=GUILayout.Toggle(orbit,"Obrót kamery");
            if (orbit) freeView = true;
            if (!cockpit)
            {
                float next=GUILayout.HorizontalSlider(angle,0,360);
                if (!Mathf.Approximately(angle,next)) { freeView=true; angle=next; }
                distance=GUILayout.HorizontalSlider(distance,1.75f,5.75f);
            }
            if (!motor.ShowRunning)
            {
                GUILayout.Label("Gaz");
                gas=GUILayout.HorizontalSlider(gas,0,1);
                GUILayout.Label("Skręt");
                steer=GUILayout.HorizontalSlider(steer,-1,1);
                GUILayout.Label("Obrót kół  •  " + Mathf.RoundToInt(3.6f*speed)+" km/h");
                speed=GUILayout.HorizontalSlider(speed,0,66.66f);
                braking=GUILayout.RepeatButton("Hamulec / światło STOP") ? 1f : 0f;
                if (braking>0) speed=0;
                motor.SetRide(motor.ignition,0,gas,speed,steer,braking);
            }
            GUILayout.EndArea();
        }
    }
}

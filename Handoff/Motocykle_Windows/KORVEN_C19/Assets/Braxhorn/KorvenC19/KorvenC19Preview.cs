using UnityEngine;

namespace Braxhorn.Korven
{
    // Only added to the separate studio camera.
    public sealed class KorvenC19Preview : MonoBehaviour
    {
        public KorvenC19Motor motor;
        float angle = 54f, distance = 4.12f, height = 1.42f;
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
                cockpit = t>=10.36f && t<12.36f;
                float a0 = t < 2.88f ? 63f - t*7.4f :
                           t < 4.96f ? 15f + 8*(t-2.88f) :
                           t < 6.12f ? 83f :
                           t < 8.12f ? 148f - 6*(t-6.12f) :
                           t < 12.36f ? 102f - 9*(t-8.12f) : 146f - 7*(t-12.36f);
                angle = a0;
            }
            if (orbit) angle = Mathf.Repeat(angle+Time.deltaTime*14,360);
            if (cockpit && seat != null)
            {
                transform.position = seat.position;
                transform.LookAt(motor.transform.TransformPoint(new Vector3(0,1.103f,.116f)),motor.transform.up);
                GetComponent<Camera>().fieldOfView = 46f;
            }
            else
            {
                float a = angle * Mathf.Deg2Rad;
                Vector3 p = new Vector3(Mathf.Sin(a)*distance, height, Mathf.Cos(a)*distance);
                transform.position = motor.transform.TransformPoint(p);
                transform.LookAt(motor.transform.TransformPoint(new Vector3(0,.655f,0)),motor.transform.up);
                GetComponent<Camera>().fieldOfView = 31f;
            }
        }

        void OnGUI()
        {
            GUILayout.BeginArea(new Rect(16,16,244,390),GUI.skin.box);
            GUILayout.Label("KORVEN  /  C19      " + Mathf.RoundToInt(motor.Rpm) + " obr./min");
            if (GUILayout.Button("Pokaz  •  16 s")) { freeView = orbit = cockpit = false; motor.PlayShow(); gas = speed = steer = braking = 0; }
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

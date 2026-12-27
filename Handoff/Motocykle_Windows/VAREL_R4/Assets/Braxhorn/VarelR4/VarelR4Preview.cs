using UnityEngine;

namespace Braxhorn.Varel
{
    // Only added to the separate studio camera.
    public sealed class VarelR4Preview : MonoBehaviour
    {
        public VarelR4Motor motor;
        float angle = 54f, distance = 3.26f, height = 1.13f;
        bool orbit, cockpit, behind;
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
            if (orbit) angle = Mathf.Repeat(angle+Time.deltaTime*14,360);
            if (cockpit && seat != null)
            {
                transform.position = seat.position;
                transform.LookAt(motor.transform.TransformPoint(new Vector3(0,.944f,.555f)),motor.transform.up);
                GetComponent<Camera>().fieldOfView = 42f;
            }
            else
            {
                float a = angle * Mathf.Deg2Rad;
                Vector3 p = new Vector3(Mathf.Sin(a)*distance, height, Mathf.Cos(a)*distance);
                transform.position = motor.transform.TransformPoint(p);
                transform.LookAt(motor.transform.TransformPoint(new Vector3(0,.535f,0)),motor.transform.up);
                GetComponent<Camera>().fieldOfView = 31f;
            }
        }

        void OnGUI()
        {
            GUILayout.BeginArea(new Rect(16,16,230,398),GUI.skin.box);
            GUILayout.Label("VAREL  /  R4      " + Mathf.RoundToInt(motor.Rpm) + " obr./min");
            if (GUILayout.Button("Pokaz  •  14 s")) { motor.PlayShow(); gas = speed = steer = braking = 0; }
            if (GUILayout.Button(motor.ignition || motor.ShowRunning ? "Wyłącz" : "Rozruch"))
            {
                bool on = !(motor.ignition || motor.ShowRunning);
                gas = speed = steer = braking = 0;
                motor.SetRide(on,0,0,0,0,0);
            }
            if (GUILayout.Button("Zmień stronę")) { cockpit=false; orbit=false; behind=!behind; angle=behind?136:54; }
            if (GUILayout.Button(cockpit?"Na zewnątrz":"Kokpit")) cockpit=!cockpit;
            orbit=GUILayout.Toggle(orbit,"Obrót kamery");
            if (!cockpit)
            {
                angle=GUILayout.HorizontalSlider(angle,0,360);
                distance=GUILayout.HorizontalSlider(distance,1.75f,5.75f);
            }
            if (!motor.ShowRunning)
            {
                GUILayout.Label("Gaz");
                gas=GUILayout.HorizontalSlider(gas,0,1);
                GUILayout.Label("Skręt");
                steer=GUILayout.HorizontalSlider(steer,-1,1);
                GUILayout.Label("Obrót kół  •  " + Mathf.RoundToInt(3.6f*speed)+" km/h");
                speed=GUILayout.HorizontalSlider(speed,0,24);
                braking=GUILayout.RepeatButton("Hamulec / światło STOP") ? 1f : 0f;
                if (braking>0) speed=0;
                motor.SetRide(motor.ignition,0,gas,speed,steer,braking);
            }
            GUILayout.EndArea();
        }
    }
}

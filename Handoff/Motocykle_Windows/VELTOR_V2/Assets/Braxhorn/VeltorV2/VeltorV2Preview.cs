using UnityEngine;

namespace Braxhorn.Veltor
{
    // Only added to the separate studio camera.
    public sealed class VeltorV2Preview : MonoBehaviour
    {
        public VeltorV2Motor motor;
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
                cockpit = t>=10.32f && t<12.8f;
                float a0 = t < 2.56f ? 39f + t*10f :
                           t < 4.76f ? 26f - (t-2.56f)*21.3f :
                           t < 8.44f ? 140f + (t-4.76f)*16.4f :
                           t < 12.8f ? 106f - (t-8.44f)*15.38f :
                           t < 14.76f ? 128f + (t-12.8f)*16f : 52f - (t-14.76f)*14.4f;
                angle = Mathf.Repeat(a0+360f,360f);
                if (t>=2.56f && t<8.44f)
                {
                    bool rear=t>=4.76f;
                    Vector3 target = rear ? new Vector3(0,.805f,-.631f) : new Vector3(0,.733f,.642f);
                    float dist=rear?2.39f:2.57f;
                    float heading=angle*Mathf.Deg2Rad;
                    Vector3 pos = target+new Vector3(Mathf.Sin(heading)*dist,
                        rear ? .358f-.094f*(t-4.76f) : .35f-.13f*(t-2.56f), Mathf.Cos(heading)*dist);
                    transform.position = motor.transform.TransformPoint(pos);
                    transform.LookAt(motor.transform.TransformPoint(target),motor.transform.up);
                    GetComponent<Camera>().fieldOfView = rear ? 21.25f : 22.45f;
                    return;
                }
            }
            if (orbit) angle = Mathf.Repeat(angle+Time.deltaTime*14,360);
            if (cockpit && seat != null)
            {
                transform.position = seat.position;
                transform.LookAt(motor.transform.TransformPoint(new Vector3(0,1.007f,.502f)),motor.transform.up);
                GetComponent<Camera>().fieldOfView = 24f;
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
            GUILayout.BeginArea(new Rect(16,16,244,432),GUI.skin.box);
            GUILayout.Label("VELTOR  V2  1100    " + Mathf.RoundToInt(motor.Rpm) + " obr./min");
            if (GUILayout.Button("Pokaz  •  16 s")) { freeView = orbit = cockpit = false; motor.PlayShow(); gas = speed = steer = braking = 0; }
            if (GUILayout.Button(motor.ignition || motor.ShowRunning ? "Wyłącz" : "Rozruch"))
            {
                bool on = !(motor.ignition || motor.ShowRunning);
                gas = speed = steer = braking = 0;
                motor.SetRide(on,0,0,0,0,0);
            }
            if (GUILayout.Button("Zmień stronę")) { freeView=true; cockpit=false; orbit=false; behind=!behind; angle=behind?136:54; }
            if (GUILayout.Button(cockpit?"Na zewnątrz":"Kokpit")) { freeView=true; cockpit=!cockpit; }
            motor.headlight=GUILayout.Toggle(motor.headlight,"Reflektory  L + P");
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

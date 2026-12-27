using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Braxhorn.Moto4K
{
    internal struct RideInput
    {
        public float gas, steer, brake;
        public bool ignition, camera, reset, test;
        public int selection;
        public static RideInput Read(int index)
        {
            var a = new RideInput { selection=-1 };
            if(!Application.isFocused || Time.timeScale<=0) return a;
#if ENABLE_INPUT_SYSTEM
            var k=Keyboard.current;
            if(k!=null)
            {
                a.gas=k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0;
                a.brake=k.spaceKey.isPressed || k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0;
                a.steer=(k.dKey.isPressed||k.rightArrowKey.isPressed ? 1:0)-(k.aKey.isPressed||k.leftArrowKey.isPressed ? 1:0);
                a.ignition=k.eKey.wasPressedThisFrame;
                a.camera=k.cKey.wasPressedThisFrame;
                a.reset=k.rKey.wasPressedThisFrame;
                a.test=k.f9Key.wasPressedThisFrame;
                if(k.digit1Key.wasPressedThisFrame) a.selection=0;
                if(k.digit2Key.wasPressedThisFrame) a.selection=1;
                if(k.digit3Key.wasPressedThisFrame) a.selection=2;
                if(k.digit4Key.wasPressedThisFrame) a.selection=3;
                if(k.digit5Key.wasPressedThisFrame) a.selection=4;
                if(k.digit6Key.wasPressedThisFrame) a.selection=5;
                if(k.digit7Key.wasPressedThisFrame) a.selection=6;
            }
            var p=Gamepad.current;
            if(p!=null)
            {
                a.gas=Mathf.Max(a.gas,p.rightTrigger.ReadValue());
                a.brake=Mathf.Max(a.brake,p.leftTrigger.ReadValue());
                if(a.steer==0) a.steer=p.leftStick.ReadValue().x;
                a.ignition|=p.buttonSouth.wasPressedThisFrame;
                a.camera|=p.buttonNorth.wasPressedThisFrame;
                a.reset|=p.buttonWest.wasPressedThisFrame;
                if(p.dpad.right.wasPressedThisFrame) a.selection=(index+1)%7;
                if(p.dpad.left.wasPressedThisFrame) a.selection=(index+6)%7;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            a.gas=Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow) ? 1 : 0;
            a.brake=Input.GetKey(KeyCode.Space)||Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow) ? 1 : 0;
            a.steer=(Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0);
            a.ignition=Input.GetKeyDown(KeyCode.E);
            a.camera=Input.GetKeyDown(KeyCode.C);
            a.reset=Input.GetKeyDown(KeyCode.R);
            a.test=Input.GetKeyDown(KeyCode.F9);
            for(int i=0;i<7;i++) if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i))) a.selection=i;
#endif
            return a;
        }
    }
}

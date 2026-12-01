using UnityEngine;
namespace KubGU.ThreeD {
/// <summary>Shared camera input and obstruction handling for walking and the exam.</summary>
public sealed class PlayerLook {
    public float Yaw,Pitch=17,Distance=7.3f;
    public bool FirstPerson {get;private set;}
    public bool Captured {get;private set;}
    float resolvedDistance = 7.3f;
    public void Reset() {
        Yaw = 0;
        Pitch = 17;
        Distance = resolvedDistance = 7.3f;
        FirstPerson = false;
    }
    public void Capture(bool value) {
        Captured = value;
        var target = value ? CursorLockMode.Locked : CursorLockMode.None;
        if (Cursor.lockState != target) Cursor.lockState = target;
        if (Cursor.visible == value) Cursor.visible = !value;
    }
    public void InputFrame(){
        if(Input.GetKeyDown(KeyCode.Tab))Capture(!Captured);
        if(Input.GetKeyDown(KeyCode.V))FirstPerson=!FirstPerson;
        if(Captured||Input.GetMouseButton(1)){
            Yaw=Mathf.Repeat(Yaw+Input.GetAxis("Mouse X")*2.5f,360);
            Pitch=Mathf.Clamp(Pitch-Input.GetAxis("Mouse Y")*2,-65,78);
        }
        Distance=Mathf.Clamp(Distance-Input.mouseScrollDelta.y,2.2f,24);
    }
    public void Apply(Camera view,Vector3 eye){
        var rotation=Quaternion.Euler(Pitch,Yaw,0);
        if(FirstPerson){view.transform.SetPositionAndRotation(eye,rotation);return;}
        var direction = rotation * Vector3.back;
        float targetDistance = Distance;
        if (Physics.SphereCast(eye,.23f,direction,out var hit,Distance,~(1<<2),QueryTriggerInteraction.Ignore))
            targetDistance = Mathf.Max(.15f, hit.distance - .12f);
        // Pull in at once at walls. Only the clear distance eases outward.
        resolvedDistance = Mathf.Min(targetDistance, Mathf.MoveTowards(resolvedDistance, targetDistance, Time.unscaledDeltaTime * 18));
        view.transform.SetPositionAndRotation(eye + direction * resolvedDistance, rotation);
    }
}
}

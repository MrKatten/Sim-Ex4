using UnityEngine;
using UnityEngine.InputSystem;
namespace SimulationCourse {
 public sealed class KartCamera : MonoBehaviour {
 public Transform target;
 void LateUpdate() {
 if (!target) return;
 if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) {
 var rb=target.GetComponent<Rigidbody>(); rb.position=new Vector3(0,0.05f,0); rb.rotation=Quaternion.identity; rb.linearVelocity=Vector3.zero; rb.angularVelocity=Vector3.zero;
 }
 Vector3 desired=target.position-target.forward*6f+Vector3.up*3.5f;
 transform.position=Vector3.Lerp(transform.position,desired,1-Mathf.Exp(-8*Time.deltaTime));
 transform.LookAt(target.position+Vector3.up*0.5f);
 }
 }
}

using UnityEngine;
namespace SimulationCourse {
 public sealed class KartTelemetry : MonoBehaviour {
 public KartController kart;
 void OnGUI() {
 if (!kart) return;
 var w=kart.Wheels; float s=kart.GetComponent<Rigidbody>().linearVelocity.magnitude;
 GUILayout.BeginArea(new Rect(15,15,440,280), GUI.skin.box);
 GUILayout.Label($"Speed: {s:F1} m/s | {s*3.6f:F1} km/h");
 GUILayout.Label($"RPM: {kart.Engine.CurrentRpm:F0} / {kart.Engine.MaxRpm:F0}");
 GUILayout.Label($"Torque: {kart.EngineTorque:F1} Nm");
 GUILayout.Label($"Rear Fx: {w[2].Fx+w[3].Fx:F1} N");
 GUILayout.Label($"Front Fy: {w[0].Fy+w[1].Fy:F1} N");
 GUILayout.Label($"Vlat FL / FR / RL / RR: {w[0].VLat:F2} / {w[1].VLat:F2} / {w[2].VLat:F2} / {w[3].VLat:F2}");
 GUILayout.Label(kart.HandbrakeActive ? "HANDBRAKE ON" : "Handbrake off");
 GUILayout.Label("WASD: drive | Space: drift | R: reset");
 kart.SettingsGUI();
 GUILayout.EndArea();
 }
 }
}

using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.InputSystem;
using SimulationCourse;
using System.IO;

public static class KartSceneBuilder {
 [MenuItem("Karting/Build demo scene")]
 public static void Build() {
 if (EditorApplication.isPlayingOrWillChangePlaymode) return;
 Directory.CreateDirectory("Assets/Scenes"); Directory.CreateDirectory("Assets/Generated");
 var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
 var ground=GameObject.CreatePrimitive(PrimitiveType.Cube); ground.name="Test ground"; ground.transform.position=new Vector3(0,-0.5f,0); ground.transform.localScale=new Vector3(400,1,400);
 var asphalt=Mat("Asphalt",new Color(.19f,.22f,.24f)); ground.GetComponent<Renderer>().sharedMaterial=asphalt;
 var white=Mat("Markings",Color.white); var red=Mat("Body",new Color(.85f,.08f,.035f)); var black=Mat("Rubber",new Color(.045f,.045f,.05f)); var metal=Mat("Metal",new Color(.55f,.58f,.62f));
 for(int i=0;i<80;i++) { float a=i*Mathf.PI*2/80; var mark=Visual(null,PrimitiveType.Cube,"Track marking",new Vector3(Mathf.Sin(a)*35,.005f,Mathf.Cos(a)*35),new Vector3(.18f,.01f,1.8f),white); mark.transform.rotation=Quaternion.Euler(0,a*Mathf.Rad2Deg+90,0); }
 for(int i=-8;i<=8;i++) Visual(null,PrimitiveType.Cube,"Distance marker",new Vector3(4,.01f,i*10),new Vector3(1,.02f,.15f),white);
 var kart=new GameObject("Kart"); kart.transform.position=new Vector3(0,.05f,0);
 var rb=kart.AddComponent<Rigidbody>(); rb.mass=220; rb.linearDamping=0; rb.angularDamping=.5f; rb.interpolation=RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
 var col=kart.AddComponent<BoxCollider>(); col.center=new Vector3(0,.15f,0); col.size=new Vector3(1.1f,.3f,1.8f);
 var pm=new PhysicsMaterial("Frictionless"){dynamicFriction=0,staticFriction=0,frictionCombine=PhysicsMaterialCombine.Minimum}; AssetDatabase.CreateAsset(pm,AssetDatabase.GenerateUniqueAssetPath("Assets/Generated/Frictionless.asset")); col.sharedMaterial=pm;
 Visual(kart.transform,PrimitiveType.Cube,"Chassis",new Vector3(0,.24f,0),new Vector3(1.05f,.18f,1.8f),red);
 Visual(kart.transform,PrimitiveType.Cube,"Seat",new Vector3(0,.48f,-.2f),new Vector3(.48f,.35f,.48f),black);
 Visual(kart.transform,PrimitiveType.Cube,"Nose",new Vector3(0,.36f,.68f),new Vector3(.55f,.22f,.55f),red);
 Visual(kart.transform,PrimitiveType.Cube,"Engine block",new Vector3(.35f,.45f,-.65f),new Vector3(.35f,.32f,.4f),metal);
 var engine=kart.AddComponent<KartEngine>(); var controller=kart.AddComponent<KartController>(); var so=new SerializedObject(controller);
 string[] names={"frontLeft","frontRight","rearLeft","rearRight"};
 for(int i=0;i<4;i++){ var pivot=new GameObject(names[i]+"Wheel").transform; pivot.SetParent(kart.transform,false); pivot.localPosition=new Vector3(i%2==0?-.7f:.7f,0,i<2?.78f:-.78f); var tire=Visual(pivot,PrimitiveType.Cylinder,"Tyre",new Vector3(0,.3f,0),new Vector3(.6f,.13f,.6f),black); tire.transform.localRotation=Quaternion.Euler(0,0,90); var hub=Visual(pivot,PrimitiveType.Cylinder,"Hub",new Vector3(0,.3f,0),new Vector3(.28f,.14f,.28f),metal); hub.transform.localRotation=tire.transform.localRotation; so.FindProperty("_"+names[i]+"Wheel").objectReferenceValue=pivot; }
 var actions=ScriptableObject.CreateInstance<InputActionAsset>(); var map=new InputActionMap("Kart"); var move=map.AddAction("Move",InputActionType.Value); move.AddCompositeBinding("2DVector(mode=1)").With("Up","<Keyboard>/w").With("Down","<Keyboard>/s").With("Left","<Keyboard>/a").With("Right","<Keyboard>/d"); move.AddBinding("<Gamepad>/leftStick"); var hand=map.AddAction("Handbrake",InputActionType.Button); hand.AddBinding("<Keyboard>/space"); hand.AddBinding("<Gamepad>/buttonSouth"); actions.AddActionMap(map);
 string path="Assets/Generated/KartControls.inputactions"; File.WriteAllText(path,actions.ToJson()); AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport); var imported=AssetDatabase.LoadAssetAtPath<InputActionAsset>(path);
 var mr=InputActionReference.Create(imported.FindAction("Kart/Move")); var hr=InputActionReference.Create(imported.FindAction("Kart/Handbrake")); AssetDatabase.CreateAsset(mr,AssetDatabase.GenerateUniqueAssetPath("Assets/Generated/Move.asset")); AssetDatabase.CreateAsset(hr,AssetDatabase.GenerateUniqueAssetPath("Assets/Generated/Handbrake.asset"));
 so.FindProperty("_moveActionRef").objectReferenceValue=mr; so.FindProperty("_handbrakeActionRef").objectReferenceValue=hr; so.FindProperty("_engine").objectReferenceValue=engine; so.ApplyModifiedPropertiesWithoutUndo();
 kart.AddComponent<KartTelemetry>().kart=controller;
 var cam=new GameObject("Main Camera"); cam.tag="MainCamera"; cam.AddComponent<Camera>(); cam.AddComponent<AudioListener>(); cam.transform.position=new Vector3(0,4,-6); cam.transform.LookAt(kart.transform); cam.AddComponent<KartCamera>().target=kart.transform;
 var light=new GameObject("Sun"); light.AddComponent<Light>().type=LightType.Directional; light.transform.rotation=Quaternion.Euler(50,-30,0);
 EditorSceneManager.SaveScene(scene,"Assets/Scenes/KartDemo.unity"); EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Scenes/KartDemo.unity",true)}; AssetDatabase.SaveAssets(); Selection.activeGameObject=kart;
 }
 static Material Mat(string name,Color color){var m=new Material(Shader.Find("Standard"));m.color=color;AssetDatabase.CreateAsset(m,AssetDatabase.GenerateUniqueAssetPath("Assets/Generated/"+name+".mat"));return m;}
 static GameObject Visual(Transform parent,PrimitiveType type,string name,Vector3 pos,Vector3 scale,Material mat){var g=GameObject.CreatePrimitive(type);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=pos;g.transform.localScale=scale;Object.DestroyImmediate(g.GetComponent<Collider>());g.GetComponent<Renderer>().sharedMaterial=mat;return g;}
}

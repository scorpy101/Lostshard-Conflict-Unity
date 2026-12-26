using UnityEngine;
using Lostshard.UnityGame;
var player = UnityEngine.Object.FindFirstObjectByType<PlayerMotor>();
player.enabled = false;
var body = player.GetComponent<CharacterController>(); body.enabled = false;
player.transform.position = new Vector3(2.5f,.74f,44.3f); body.enabled = true;
var camera = Camera.main; camera.GetComponent<PlayerCameraRig>().enabled = false;
camera.transform.position = new Vector3(82,73,-35); camera.transform.LookAt(new Vector3(2.5f,3.5f,44.3f)); camera.fieldOfView = 51;
foreach (var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = false;
return new { meshes = GameObject.Find("Order - authored").GetComponentsInChildren<MeshRenderer>().Length,
    colliders = GameObject.Find("Order - authored").GetComponentsInChildren<MeshCollider>().Length,
    terrain = WorldTerrain.Height(2.5,44.3), camera = camera.transform.position.ToString() };

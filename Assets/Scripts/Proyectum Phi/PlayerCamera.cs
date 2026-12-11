// ///
// /// Todo este codigo es para copiarlo de la version anterior y tenerlo de
// /// referencia, intentare no usar ningun codigo de aqui
// /// 


// using System.Collections.Generic;
// using UnityEngine;

// public class PlayerCamera : MonoBehaviour
// {
// 	[SerializeField] Camera cam;
// 	/* [SerializeField] TutorialPopUp tutorialPopUp; */
// 	[SerializeField] CharacterController playerController;
// 	public float movementSpeed = 10f;
// 	public float lookSpeed = 2f;
// 	public float boostMultiplier = 2f;
// 	private float verticalVelocity = 0f;
// 	public float gravity = 15f; // configurable desde el inspector
// 	[SerializeField] float jumpHeight = 2f;

// 	public Stack<Objeto3D> historyZ;

// 	private float yaw = 0f;
// 	private float pitch = 0f;

// 	// --- VARIABLES PARA EL SISTEMA DE AGARRE ---
// 	private Rigidbody grabbedObject = null;
// 	public float grabDistance = 3f;
// 	public float grabStrength = 300f;
// 	public float maxGrabDistance = 50f;
// 	private Vector3 holdOffset;


// 	//Voy a empezar a utilizar cosas distintas a Start, para poder no depender de unity en cuanto a el orden de ejecucion de los programas
// 	public void StartFlyCamera()
// 	{
// 		//mirar al frente
// 		transform.eulerAngles = new Vector3(pitch, yaw, 0f);


// 		//Esto son configuraciones para mejorar el rendimiento
// 		Application.targetFrameRate = 60;
// 		QualitySettings.vSyncCount = 1;

// 		cam.allowHDR = false;
// 		cam.allowMSAA = false;

// 		Cursor.lockState = CursorLockMode.Locked;
// 		Cursor.visible = false;
// 	}
	

// 	void Update()
// 	{

// 		if (Input.GetMouseButtonDown(0)) CheckInteractionWithMouseLeft();
// 		if (Input.GetMouseButtonDown(1)) TryGrabObject();
// 		if (Input.GetMouseButton(1)) MoveObject();
// 		if (Input.GetMouseButtonUp(1)) ReleaseObject();

// 		NotFreeCameraMode();
// 	}

// 	private void TryGrabObject()
// 	{
// 		if (grabbedObject != null) return;

// 		Ray ray = cam.ScreenPointToRay(Input.mousePosition);
// 		if (Physics.Raycast(ray, out RaycastHit hit, maxGrabDistance))
// 		{
// 			Rigidbody rb = hit.collider.attachedRigidbody;
// 			PhysicsVariable[] pvArray = hit.collider.GetComponentsInParent<PhysicsVariable>();
// 			PhysicsVariable pv = null;
// 			if(pvArray != null && pvArray.Length > 0){ 
// 				pv = pvArray[0];
// 				Debug.Log("pv for grabbed object = " + pv.GetValue()); 
// 			}
// 			if(pv != null && !pv.GetValue()){ return; } // No están activadas las fisicas
// 			if (rb != null && !rb.isKinematic)
// 			{
// 				grabbedObject = rb;

// 				holdOffset = hit.point - rb.position;

// 				grabbedObject.useGravity = false;
// 				grabbedObject.linearDamping = 10f; // estabilidad
// 			}
// 		}
// 	}

// 	public void MoveObject()
// 	{
// 		if (grabbedObject == null) return;

// 		Vector3 targetPos = cam.transform.position + cam.transform.forward * grabDistance - holdOffset;

// 		Vector3 force = (targetPos - grabbedObject.position) * grabStrength;
// 		grabbedObject.AddForce(force, ForceMode.Acceleration);
// 	}

// 	private void ReleaseObject()
// 	{
// 		if (grabbedObject == null) return;

// 		grabbedObject.useGravity = true;		
// 		grabbedObject.linearDamping = 0.05f;
// 		grabbedObject = null;
// 	}

// 	private void NotFreeCameraMode()
// 	{
// 		// 🔹 Movimiento normal (solo XZ) con colisiones y gravedad
// 		float moveForward = Input.GetAxis("Vertical");
// 		float moveRight = Input.GetAxis("Horizontal");

// 		float speed = movementSpeed / 2;
// 		if (Input.GetKey(KeyCode.LeftShift)) speed *= boostMultiplier;

// 		// Calcula dirección según la cámara
// 		Vector3 forward = transform.forward;
// 		Vector3 right = transform.right;

// 		// Elimina movimiento vertical (solo XZ)
// 		forward.y = 0;
// 		right.y = 0;
// 		forward.Normalize();
// 		right.Normalize();

// 		Vector3 direction = forward * moveForward + right * moveRight;

// 		// 🔸 Gravedad manual
// 		if (playerController.isGrounded)
// 		{
// 			verticalVelocity = -0.5f;
// 			if (Input.GetKeyDown(KeyCode.Space))
// 			{
// 				verticalVelocity = Mathf.Sqrt(2f * gravity * jumpHeight);
// 			}
// 		}
// 		else
// 		{
// 			verticalVelocity -= gravity * 2 * Time.deltaTime;
// 		}

// 		// Combina movimiento horizontal + vertical
// 		Vector3 velocity = direction * speed;
// 		velocity.y = verticalVelocity;

// 		playerController.Move(velocity * Time.deltaTime);

// 		// Rotación libre del ratón
// 		yaw += lookSpeed * Input.GetAxis("Mouse X");
// 		pitch -= lookSpeed * Input.GetAxis("Mouse Y");
// 		pitch = Mathf.Clamp(pitch, -90f, 90f);
// 		transform.eulerAngles = new Vector3(pitch, yaw, 0f);
// 	}

	
// 	/// <summary>
// 	/// Hago esto porque para utilizar Invoke y esperar un frame a que se haya borrado el objeto necesito una funcion local.
// 	/// </summary>
// 	public void SaveScene()
// 	{
// 		GeneradorDeEscena3D.SaveScene();
// 	}


// 	public void CheckInteractionWithMouseLeft()
// 	{
// 		Ray ray = cam.ScreenPointToRay(Input.mousePosition);
// 		RaycastHit hit;

// 		if (Physics.Raycast(ray, out hit, 1000))
// 		{
// 			Debug.Log("Has hecho clic en: " + hit.collider.gameObject.name);

// 			DoorBehaviour door = hit.collider.GetComponentInParent<DoorBehaviour>();
// 			if (door != null)
// 			{
// 				Debug.Log("Cambiando habitacion");
// 				door.Travel();
// 				/* TutorialPopUp.SetFirstTimeTravelTrue(); */
// 			}
// 			if (hit.collider.gameObject.tag != "Undestructible")
// 			{
// 				/* if (VariablesLoader.Data.freeCamera)
//                 {
// 					OpenClickMenu(hit.collider.gameObject.transform.root.gameObject);
// 					clickMenu.ShowNPCDialog(false);
//                 } */
// 			}
// 			// Si el objeto tiene un script "Interactuable", llama a su acción
// 			NpcDialog interact = hit.collider.GetComponentInParent<NpcDialog>();
// 			if (interact != null)
// 			{
// 				Debug.Log("Voy a hablar");
// 				interact.Interact();
// 			}
// 		}
// 	}
// }


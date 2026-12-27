using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Controlador del jugador y de la cámara. Funciona en dos modos (VariablesLoader.Data.freeCamera):
/// - MODO EDITOR (freeCamera = true, "Proyectum Delta"): cámara voladora; se puede hacer clic sobre un objeto
///   para abrir el ClickMenu, borrar con Z, deshacer con Ctrl+Z y mover/rotar/escalar con atajos de teclado.
/// - MODO ALUMNO (freeCamera = false, "Proyectum Phi"): primera persona con gravedad, colisiones, salto,
///   interacción con puertas/NPCs/botones y agarre de objetos con físicas.
/// <para/>
/// NOTA de diseño: esta clase hace muchas cosas a la vez (movimiento, UI del tutorial, herramientas de edición,
/// interacción, agarre). Para tener las tres escenas previstas (editor, juego, RV) sobre la misma lógica, conviene
/// separarla más adelante en componentes: movimiento del jugador, herramientas del editor, interacción y agarre.
/// </summary>
public class FlyCamera : MonoBehaviour
{
	#region Campos

	// ---------- Referencias (Inspector) ----------
	[SerializeField] Canvas canvas;                          // menú principal
	[SerializeField] Camera cam;
	[SerializeField] TutorialPopUp tutorialPopUp;
	[SerializeField] GameObject tutorialCanvas;
	[SerializeField] GameObject canvasAuxGO;                 // menú auxiliar
	[SerializeField] GameObject clippyText;
	[SerializeField] CharacterController playerController;   // solo se usa en modo alumno
	[SerializeField] GameObject confirmationPopUp;
	[SerializeField] HideToolTipToggle hideToolTipToggle;
	[SerializeField] Canvas clickMenuCanvas;                 // canvas del menú de clic sobre un objeto
	[SerializeField] ClickMenu clickMenu;

	// ---------- Movimiento ----------
	public const float movementSpeed = 10f;
	public const float lookSpeed = 2f;
	public const float boostMultiplier = 2f;
	private float verticalVelocity = 0f;
	public const float gravity = 9.81f;                              // configurable desde el inspector
	[SerializeField] const float jumpHeight = 2f;

	// ---------- Orientación de la cámara ----------
	private float yaw = 0f;
	private float pitch = 0f;

	// true = cursor libre (menús abiertos) y se ignora el movimiento de la cámara
	private bool locked = true;

	// ---------- Historial para deshacer (Ctrl+Z) ----------
	public Stack<Objeto3D> historyZ;

	// ---------- Sistema de agarre (modo alumno, "Proyectum Phi") ----------
	private Rigidbody grabbedObject = null;
	public const float grabDistance = 3f;
	public const float grabStrength = 150f;
	public const float maxGrabDistance = 5f;
	private Vector3 holdOffset;

	// ---------- Vars bools ----------
	private bool inputFieldSelectedNPC = false;

	#endregion

	#region Inicio

	// Se usan métodos propios en vez de Start para no depender del orden de ejecución de Unity:
	// StartManager llama a este método cuando los datos ya están cargados.
	public void StartFlyCamera()
	{
		// Mirar al frente
		transform.eulerAngles = new Vector3(pitch, yaw, 0f);

		// Configuración para mejorar el rendimiento
		// NOTA: con vSyncCount = 1 Unity ignora targetFrameRate (manda la frecuencia del monitor).
		// Para limitar a 60 fps de verdad, usa vSyncCount = 0 junto con targetFrameRate = 60.
		Application.targetFrameRate = 60;
		QualitySettings.vSyncCount = 1;

		// NOTA: en URP, HDR y MSAA se configuran sobre todo en el asset del pipeline; estas líneas solo
		// permiten o no que la cámara los use.
		cam.allowHDR = false;
		cam.allowMSAA = false;

		UnlockAllForCanvas();
		hideToolTipToggle.setToolTipVisibility(true, true);

		historyZ = new Stack<Objeto3D>();

		bool alumno = !VariablesLoader.Data.freeCamera;

		if (alumno)
		{
			// NOTA: la altura 1.824083f se repite en este script y en DoorBehaviour. Conviene una constante común.
			Vector3 pos = transform.position;
			pos.y = 1.824083f;
			transform.position = pos;
		}
		playerController.enabled = alumno;
	}

	#endregion

	#region Bloqueo de cursor y menús

	/// <summary>Abre el menú principal: cursor libre, canvas visible y tutorial reubicado.</summary>
	public void LockAllForCanvas()
	{
		Lock();
		canvas.gameObject.SetActive(true);
		canvasAuxGO.SetActive(false);
		confirmationPopUp.SetActive(false);
		hideToolTipToggle.setToolTipVisibility(false, false);

		// Tutorial
		if (tutorialCanvas.activeInHierarchy)
		{
			MoveTutorialCanvas(72, 16);
			clippyText.SetActive(false);
		}
		else
		{
			clippyText.SetActive(true);
		}
	}

	/// <summary>Cierra el menú principal: cursor bloqueado en el centro y canvas oculto.</summary>
	public void UnlockAllForCanvas()
	{
		Unlock(); // 237 160
		if (clickMenuCanvas.gameObject.activeInHierarchy) {	clickMenu.Unlock();	}
		canvas.gameObject.SetActive(false);
		canvasAuxGO.SetActive(false);
		confirmationPopUp.SetActive(false);
		hideToolTipToggle.setToolTipVisibility(true, false);

		// Tutorial
		if (tutorialCanvas.activeInHierarchy) { MoveTutorialCanvas(237, 160); }
	}

	/// <summary>Reubica el tutorial cuando se abre el menú auxiliar.</summary>
	public void AdjustTutorialPopUpAuxMenu()
	{
		if (tutorialCanvas.activeInHierarchy) { MoveTutorialCanvas(237, -160); }
	}

	/// <summary>Vuelve del menú auxiliar al principal.</summary>
	public void AdjustTutorialPopUpAuxMenuOut()
	{
		LockAllForCanvas();
	}

	/// <summary>Abre el ClickMenu (menú de un objeto): cursor libre y canvas visible.</summary>
	public void LockAllForClickMenu()
	{
		Lock();
		clickMenuCanvas.gameObject.SetActive(true);
		SetInputFieldSelectedNPC(false);

		// Tutorial
		if (tutorialCanvas.activeInHierarchy) { MoveTutorialCanvas(-234.7f, -155.8f); }
	}

	/// <summary>Cierra el ClickMenu, recoloca el tutorial y guarda la escena con los cambios.</summary>
	public void UnlockAllForClickMenu()
	{
		Unlock(); // 237 160
		clickMenuCanvas.gameObject.SetActive(false);
		if (tutorialCanvas.activeInHierarchy)
		{
			for (int i = 0; i < tutorialCanvas.transform.childCount; i++)
			{
				RectTransform childGOTransform = tutorialCanvas.transform.GetChild(i).GetComponent<RectTransform>();
				childGOTransform.anchoredPosition = new Vector2(237, 160);
			}
		}

		// Guardar los cambios a la escena
		// NOTA: esto también se ejecuta al pulsar Escape (Update llama a este método), así que se guarda en cada Escape.
		GeneradorDeEscena3D.SaveScene();
	}

	/// <summary>Mueve todos los hijos del canvas del tutorial a una posición de pantalla.</summary>
	// NOTA (bug): los parámetros x e y NO se usan; siempre se coloca en (72, 16). Por eso las llamadas con
	// (237, 160), (237, -160) y (-234.7, -155.8) no tienen efecto. Debería ser new Vector2(x, y).
	public void MoveTutorialCanvas(float x, float y)
	{
		for (int i = 0; i < tutorialCanvas.transform.childCount; i++)
		{
			RectTransform childGOTransform = tutorialCanvas.transform.GetChild(i).GetComponent<RectTransform>();
			childGOTransform.anchoredPosition = new Vector2(x, y);
		}
	}

	/// <summary>Cursor libre y visible; se ignora el movimiento de cámara.</summary>
	public void Lock()
	{
		Cursor.lockState = CursorLockMode.None;
		Cursor.visible = true;
		locked = true;
	}

	/// <summary>Cursor bloqueado en el centro e invisible; la cámara responde al ratón.</summary>
	public void Unlock()
	{
		Cursor.lockState = CursorLockMode.Locked;
		Cursor.visible = false;
		locked = false;
	}

	#endregion

	#region Update

	void Update()
	{
		// ===== MODO EDITOR (Proyectum Delta) =====
		if (VariablesLoader.Data.freeCamera)
		{
			// F11: alternar pantalla completa / ventana
			if (Input.GetKeyDown(KeyCode.F11))
			{
				if (Screen.fullScreen)
				{
					Screen.SetResolution(1280, 720, false);
				}
				else
				{
					// Usa la resolución nativa del monitor
					int width = Display.main.systemWidth;
					int height = Display.main.systemHeight;
					Screen.SetResolution(width, height, FullScreenMode.ExclusiveFullScreen);
				}
			}
			// NOTA: esta comprobación llega tarde: arriba ya se usó VariablesLoader.Data.freeCamera,
			// que fallaría antes si Data fuera null. Debería ir al principio de Update.
			if (VariablesLoader.Data == null) return;

			// Tutorial: M lo salta, el resto de teclas avanzan los pasos
			if (!VariablesLoader.Data.tutorialPlayed)
			{
				if (Input.GetKeyDown(KeyCode.M)) tutorialPopUp.EndTutorial();
				else tutorialPopUp.ContinueTutorial();
			}
			if (Input.GetKeyDown(KeyCode.Escape))
			{
				UnlockAllForCanvas();
				UnlockAllForClickMenu();
			}

			// Atajos de teclado del ClickMenu (solo si está abierto)
			// NOTA: los dos bloques (mantener / no mantener) son idénticos salvo GetKey vs GetKeyDown.
			// Se puede evitar la duplicación eligiendo la función una vez (por ejemplo, un Func<KeyCode,bool>).
			if (clickMenu.gameObject.activeInHierarchy && !inputFieldSelectedNPC)
			{
				if (clickMenu.holdMovementMode)
				{
					// Movimiento
					if (Input.GetKey(KeyCode.D)) clickMenu.MoveX(clickMenu.movementSensibility);
					if (Input.GetKey(KeyCode.A)) clickMenu.MoveX(-clickMenu.movementSensibility);
					if (Input.GetKey(KeyCode.E)) clickMenu.MoveY(clickMenu.movementSensibility);
					if (Input.GetKey(KeyCode.Q)) clickMenu.MoveY(-clickMenu.movementSensibility);
					if (Input.GetKey(KeyCode.W)) clickMenu.MoveZ(clickMenu.movementSensibility);
					if (Input.GetKey(KeyCode.S)) clickMenu.MoveZ(-clickMenu.movementSensibility);

					// Escala
					if (Input.GetKey(KeyCode.Plus) || Input.GetKey(KeyCode.KeypadPlus)) clickMenu.Scale(0.15f);
					if (Input.GetKey(KeyCode.Minus) || Input.GetKey(KeyCode.KeypadMinus)) clickMenu.Scale(-0.15f);

					// Rotación
					if (Input.GetKey(KeyCode.UpArrow)) clickMenu.RotateX(10);
					if (Input.GetKey(KeyCode.DownArrow)) clickMenu.RotateX(-10);
					if (Input.GetKey(KeyCode.RightArrow)) clickMenu.RotateY(-10);
					if (Input.GetKey(KeyCode.LeftArrow)) clickMenu.RotateY(10);
				}
				else
				{
					// Movimiento
					if (Input.GetKeyDown(KeyCode.D)) clickMenu.MoveX(clickMenu.movementSensibility);
					if (Input.GetKeyDown(KeyCode.A)) clickMenu.MoveX(-clickMenu.movementSensibility);
					if (Input.GetKeyDown(KeyCode.E)) clickMenu.MoveY(clickMenu.movementSensibility);
					if (Input.GetKeyDown(KeyCode.Q)) clickMenu.MoveY(-clickMenu.movementSensibility);
					if (Input.GetKeyDown(KeyCode.W)) clickMenu.MoveZ(clickMenu.movementSensibility);
					if (Input.GetKeyDown(KeyCode.S)) clickMenu.MoveZ(-clickMenu.movementSensibility);

					// Escala
					if (Input.GetKeyDown(KeyCode.Plus) || Input.GetKeyDown(KeyCode.KeypadPlus)) clickMenu.Scale(0.15f);
					if (Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus)) clickMenu.Scale(-0.15f);

					// Rotación
					if (Input.GetKeyDown(KeyCode.UpArrow)) clickMenu.RotateX(10);
					if (Input.GetKeyDown(KeyCode.DownArrow)) clickMenu.RotateX(-10);
					if (Input.GetKeyDown(KeyCode.RightArrow)) clickMenu.RotateY(-10);
					if (Input.GetKeyDown(KeyCode.LeftArrow)) clickMenu.RotateY(10);
				}

				// Extra: borrar el objeto seleccionado
				if (Input.GetKeyDown(KeyCode.Z)) clickMenu.Delete();
			}

			// Con un menú abierto no se mueve la cámara ni se interactúa con la escena
			if (locked) return;

			if (Input.GetKeyDown(KeyCode.Space)) LockAllForCanvas();
			if (Input.GetMouseButtonDown(0)) CheckInteractionWithMouseLeft();

			// Ctrl+Z deshace; Z solo borra
			if ((Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) && Input.GetKeyDown(KeyCode.Z)) UndoZ();
			else if (Input.GetKeyDown(KeyCode.Z)) DestroyWithZ();

			if (Input.GetKeyDown(KeyCode.M)) CycleFreeCamera();
			FreeCameraCode();
		}
		// ===== MODO ALUMNO (Proyectum Phi) =====
		else
		{
			if (Input.GetMouseButtonDown(0)) CheckInteractionWithMouseLeft();
			if (Input.GetMouseButtonDown(1)) TryGrabObject();
			if (Input.GetMouseButton(1)) MoveObject();
			if (Input.GetMouseButtonUp(1)) ReleaseObject();
			if (Input.GetKeyDown(KeyCode.M)) CycleFreeCamera();
			// Recentrar con la tecla R
			if (Input.GetKeyDown(KeyCode.R) && playerController != null)
			{
				playerController.enabled = false;
				cam.transform.root.position = new Vector3(0, 2, 0);
				playerController.enabled = true;
			} 
			// Esconder el tooltip con la tecla H (hide)
			if (Input.GetKeyDown(KeyCode.H)) hideToolTipToggle.toggleToolTipVisibility();

			NotFreeCameraMode();
		}
	}

	#endregion

	#region Cambio de modo / escena

	// Este código se debería cambiar cuando haya escenas separadas (editor / juego / RV).
	/// <summary>
	/// Alterna entre modo editor y modo alumno: guarda la sala, cambia la escena y guarda los datos permanentes.
	/// </summary>
	// NOTA 1: los nombres de escena están escritos a mano ("Proyectum Phi", "Proyectum Delta"); constantes mejor.
	// NOTA 2: al cargar la escena nueva se reinicia todo, así que mover la cámara en el bloque de Phi no sirve de nada.
	// NOTA 3: VariablesLoader.LoadOrCreate fuerza freeCamera = true al leer el fichero. Si la escena a la que
	// vas vuelve a llamarlo (por ejemplo, con otro StartManager), pisaría el modo alumno: compruébalo.
	public void CycleFreeCamera()
	{
		// Cambio a Proy Phi (modo alumno)
		if (VariablesLoader.Data.freeCamera == true)
		{
			// Cambio de escena
			SaveScene();
			
			VariablesLoader.Data.freeCamera = false;
			// Mantener la altura fija (por ejemplo, 1.824083f)
			Vector3 pos = transform.position;
			pos.y = 1.824083f;
			transform.position = pos;

			playerController.enabled = true;

			SceneManager.LoadScene("Proyectum Phi");
		}
		// Cambio a Proy Delta (modo editor)
		else
		{
			// Cambio de escena
			SaveScene();

			VariablesLoader.Data.freeCamera = true;
			playerController.enabled = false;

			SceneManager.LoadScene("Proyectum Delta");
		}

		VariablesLoader.Save();
	}

	#endregion

	#region Movimiento

	/// <summary>Movimiento del modo editor: cámara voladora (WASD/flechas, Q/E subir y bajar, Shift acelera).</summary>
	private void FreeCameraCode()
	{
		// Movimiento con teclado
		float moveForward = Input.GetAxis("Vertical");   // W/S o ↑/↓
		float moveRight = Input.GetAxis("Horizontal");   // A/D o ←/→
		float moveUp = 0f;

		if (Input.GetKey(KeyCode.E)) moveUp += 1f;       // E = subir
		if (Input.GetKey(KeyCode.Q)) moveUp -= 1f;       // Q = bajar

		float speed = movementSpeed;
		if (Input.GetKey(KeyCode.LeftShift)) speed *= boostMultiplier;

		Vector3 direction = new Vector3(moveRight, moveUp, moveForward);
		transform.Translate(direction * speed * Time.deltaTime);

		// Movimiento de cámara con ratón (siempre activo)
		yaw += lookSpeed * Input.GetAxis("Mouse X");
		pitch -= lookSpeed * Input.GetAxis("Mouse Y");
		pitch = Mathf.Clamp(pitch, -90f, 90f);

		// NOTA: la rotación se reescribe cada frame desde yaw/pitch. Si otro script cambia la rotación
		// (por ejemplo, DoorBehaviour.Travel al viajar), se pierde en el siguiente frame a no ser que
		// también se actualice yaw/pitch.
		transform.eulerAngles = new Vector3(pitch, yaw, 0f);

		// Recentrar con la tecla R
		if (Input.GetKeyDown(KeyCode.R)) cam.transform.root.position = new Vector3(0, 2, 0);
		// Esconder el tooltip con la tecla H (hide)
		if (Input.GetKeyDown(KeyCode.H)) hideToolTipToggle.toggleToolTipVisibility();
	}

	/// <summary>Movimiento del modo alumno: solo plano XZ, con colisiones, gravedad y salto (Ctrl).</summary>
	private void NotFreeCameraMode()
	{
		// Movimiento normal (solo XZ) con colisiones y gravedad
		float moveForward = Input.GetAxis("Vertical");
		float moveRight = Input.GetAxis("Horizontal");

		float speed = movementSpeed / 2;
		if (Input.GetKey(KeyCode.LeftShift)) speed *= boostMultiplier;

		// Calcula dirección según la cámara
		Vector3 forward = transform.forward;
		Vector3 right = transform.right;

		// Elimina movimiento vertical (solo XZ)
		forward.y = 0;
		right.y = 0;
		forward.Normalize();
		right.Normalize();

		Vector3 direction = forward * moveForward + right * moveRight;

		// Gravedad manual
		// NOTA: el salto usa Sqrt(2 * gravity * jumpHeight), pero la caída aplica gravity * 2.
		// Como no coinciden, el salto no llega a jumpHeight. Usa el mismo valor de gravedad en ambos.
		if (playerController.isGrounded)
		{
			verticalVelocity = -0.5f;   // pequeña fuerza hacia abajo para mantenerse pegado al suelo
			if (Input.GetKeyDown(KeyCode.Space))
			{
				verticalVelocity = Mathf.Sqrt(2f * gravity * jumpHeight);
			}
		}
		else
		{
			verticalVelocity -= gravity * 2 * Time.deltaTime;
		}

		// Combina movimiento horizontal + vertical
		Vector3 velocity = direction * speed;
		velocity.y = verticalVelocity;

		playerController.Move(velocity * Time.deltaTime);

		// Rotación libre del ratón
		yaw += lookSpeed * Input.GetAxis("Mouse X");
		pitch -= lookSpeed * Input.GetAxis("Mouse Y");
		pitch = Mathf.Clamp(pitch, -90f, 90f);
		transform.eulerAngles = new Vector3(pitch, yaw, 0f);
	}

	#endregion

	#region Edición: borrar y deshacer

	/// <summary>Borra el objeto al que apunta el ratón (tecla Z) y lo guarda en el historial para poder deshacerlo.</summary>
	// NOTA: el tag "Undestructible" se comprueba en el collider golpeado, pero se destruye la RAÍZ del objeto.
	// Si el collider es hijo de un objeto raíz grande (por ejemplo, toda la sala) que no lleva el tag en ese hijo,
	// se borraría todo. Conviene comprobar el tag también en la raíz.
	public void DestroyWithZ()
	{
		// Si se quisiese un objeto sin hitbox, hace falta crear una hitbox en una layer que no afecte al personaje
		Ray ray = cam.ScreenPointToRay(Input.mousePosition);
		RaycastHit hit;

		if (Physics.Raycast(ray, out hit, 1000))
		{
			Debug.Log("Destruyendo: " + hit.collider.gameObject.transform.root.name);

			// LA HITBOX COLLIDER DEBE ESTAR EN EL HIJO, COMO SE SUELE HACER
			GameObject interact = hit.collider.gameObject;
			if (interact != null)
			{
				if (interact.CompareTag("Undestructible"))
					Debug.Log("Can not destroy this Undestructible object.");
				else
				{
					GameObject go = interact.transform.root.gameObject;
					SaveZ(go);

					Destroy(interact.transform.root.gameObject);
					// Destroy no es inmediato: se espera un instante para que el objeto ya no exista al guardar
					Invoke(nameof(SaveScene), 0.01f);

					TutorialPopUp.SetFirstTimeZPushedTrue();
				}
			}
		}
	}

	/// <summary>Borra un objeto concreto (lo usa el ClickMenu) y lo guarda en el historial.</summary>
	public void DestroyWithClickMenu(GameObject go)
	{
		Debug.Log("Destruyendo: " + go.transform.root.name);

		SaveZ(go);

		Destroy(go);
		Invoke(nameof(SaveScene), 0.01f);

		TutorialPopUp.SetFirstTimeZPushedTrue();
	}

	/// <summary>Convierte el objeto a sus datos (Objeto3D/Activity) y los mete en la pila de deshacer.</summary>
	public void SaveZ(GameObject go)
	{
		Debug.Log("Añadida al Stack: " + go.name);

		// Caso Objeto3D
		Objeto3D objeto3D = GeneradorDeEscena3D.Transform2Objeto3D(go);
		if (objeto3D == null)
		{
			Debug.LogWarning("Ha habido un error con el objeto que se queria guardar en el saveZ y no se puede guardar, era null");
			return;
		}

		historyZ.Push(objeto3D);
	}

	/// <summary>Deshace el último borrado: vuelve a crear el objeto (o la actividad) desde sus datos.</summary>
	public void UndoZ()
	{
		Debug.Log("Deshaciendo destrucción");
		if (historyZ.Count > 0)
		{
			Objeto3D go = historyZ.Pop();
			if (go is Activity)
			{
				GeneradorDeEscena3D.CrearActivity((Activity)go);
			}
			else
			{
				GeneradorDeEscena3D.CrearObjeto(go);
			}
			TutorialPopUp.SetFirstTimeCtrlZPushedTrue();
		}
		else
			Debug.Log("Stack Vacio.");
	}

	/// <summary>
	/// Envoltorio para poder usar Invoke (necesita un método local): guarda la escena tras esperar a que se borre el objeto.
	/// </summary>
	// NOTA: una corrutina con "yield return null" es más limpia y no usa strings con tiempos arbitrarios.
	public void SaveScene()
	{
		GeneradorDeEscena3D.SaveScene();
	}

	#endregion

	#region Interacción (clic izquierdo)

	/// <summary>
	/// Lanza un rayo desde el centro de la pantalla y actúa según lo que golpee:
	/// puerta (viajar), objeto (abrir ClickMenu en modo editor, botón de UI en modo alumno) o NPC (hablar).
	/// </summary>
	public void CheckInteractionWithMouseLeft()
	{
		Ray ray = cam.ScreenPointToRay(new Vector2(Screen.width / 2f, Screen.height / 2f));
		RaycastHit hit;

		if (Physics.Raycast(ray, out hit, 1000))
		{
			Debug.Log("Has hecho clic en: " + hit.collider.gameObject.name);

			// ---- Puerta ----
			// NOTA: tras viajar, el método sigue ejecutándose con el objeto golpeado de la sala anterior.
			// Si las puertas no llevan el tag "Undestructible", en modo editor se abriría también el ClickMenu.
			// Un "return" después de Travel() lo evita.
			DoorBehaviour door = hit.collider.GetComponentInParent<DoorBehaviour>();
			if (door != null)
			{
				Debug.Log("Cambiando habitacion");
				door.Travel();
				TutorialPopUp.SetFirstTimeTravelTrue();
			}

			// NOTA: CompareTag es más rápido que comparar el string y avisa si el tag no existe.
			if (hit.collider.gameObject.tag != "Undestructible")
			{
				// Click Menu (modo editor)
				if (VariablesLoader.Data.freeCamera)
				{
					// NOTA: el primer ShowPhysicsToggle(true) se anula enseguida con el false de abajo;
					// el toggle solo queda visible si el objeto tiene PhysicsVariable. La primera llamada sobra.
					clickMenu.ShowPhysicsToggle(true);

					OpenClickMenu(hit.collider.gameObject.transform.root.gameObject);
					clickMenu.ShowNPCDialog(false);
					clickMenu.ShowPhysicsToggle(false);

					PhysicsVariable pv = hit.collider.GetComponentInParent<PhysicsVariable>();
					if (pv != null) { clickMenu.ShowPhysicsToggle(true); }
				}
				// Todo lo interactuable en el modo alumno (demo)
				else
				{
					// En demo no se edita: se comprueba si se apunta a un botón de UI en el mundo.
					// No usa el raycast original.
					if (CheckInteractionWithUI()) return;
				}
			}

			// ---- NPC ----
			// Si el objeto tiene NpcDialog, se activa su diálogo.
			NpcDialog interact = hit.collider.GetComponentInParent<NpcDialog>();
			if (interact != null)
			{
				Debug.Log("Voy a hablar");
				interact.Interact();
				if (VariablesLoader.Data.freeCamera)
				{
					clickMenu.ShowNPCDialog(true);
					clickMenu.SetNPCDialogBox(interact.textoDialogo);
				}
			}
		}
	}

	/// <summary>Abre el ClickMenu sobre un objeto.</summary>
	public void OpenClickMenu(GameObject go)
	{
		LockAllForClickMenu();

		clickMenu.SelectGO(go);
	}

	/// <summary>
	/// Para las actividades con UI en el mundo (Overworld Canvas): lanza un raycast de UI desde el centro de la
	/// pantalla y pulsa el primer botón activo e interactuable que encuentre.
	/// </summary>
	/// <returns>True si se pulsó un botón.</returns>
	private bool CheckInteractionWithUI()
	{
		if (EventSystem.current == null)
		{
			Debug.LogError("No existe EventSystem activo");
			return false;
		}

		PointerEventData pointer = new PointerEventData(EventSystem.current);

		pointer.position = cam.pixelRect.center;

		List<RaycastResult> results = new List<RaycastResult>();

		EventSystem.current.RaycastAll(pointer, results);

		Debug.Log("UI detectados: " + results.Count);

		foreach (RaycastResult result in results)
		{
			Debug.Log("UI encontrado: " + result.gameObject.name);

			Button button = result.gameObject.GetComponentInParent<Button>();

			if (button != null && button.IsActive() && button.IsInteractable())
			{
				Debug.Log("BOTÓN DETECTADO: " + button.name);

				button.onClick.Invoke();
				return true;
			}
		}

		return false;
	}

	#endregion

	// ========================
	// BLOQUE de Proyectum Phi
	// ========================


	#region Agarre de objetos (modo alumno, "Proyectum Phi")

	/// <summary>
	/// Clic derecho: intenta agarrar el objeto al que se apunta, si tiene Rigidbody no cinemático
	/// y sus físicas están activadas (PhysicsVariable).
	/// </summary>
	// NOTA: aquí el rayo sale de Input.mousePosition y en CheckInteractionWithMouseLeft del centro de la pantalla.
	// Con el cursor bloqueado coinciden, pero mejor usar el mismo criterio en los dos sitios.
	private void TryGrabObject()
	{
		if (grabbedObject != null) return;

		Ray ray = cam.ScreenPointToRay(Input.mousePosition);
		if (Physics.Raycast(ray, out RaycastHit hit, maxGrabDistance))
		{
			Rigidbody rb = hit.collider.attachedRigidbody;
			// NOTA: solo se usa el primer elemento; GetComponentInParent<PhysicsVariable>() hace lo mismo más simple.
			PhysicsVariable[] pvArray = hit.collider.GetComponentsInParent<PhysicsVariable>();
			PhysicsVariable pv = null;
			if (pvArray != null && pvArray.Length > 0)
			{
				pv = pvArray[0];
				Debug.Log("pv for grabbed object = " + pv.GetValue());
			}
			if (pv != null && !pv.GetValue()) { return; } // No están activadas las físicas
			if (rb != null && !rb.isKinematic)
			{
				grabbedObject = rb;

				holdOffset = hit.point - rb.position;

				grabbedObject.useGravity = false;
				grabbedObject.linearDamping = 10f; // estabilidad
				grabbedObject.angularDamping = 3f; // estabilidad
					
			}
		}
	}

	/// <summary>Mientras se mantiene el clic derecho, empuja el objeto hacia un punto delante de la cámara.</summary>
	// NOTA: se llama desde Update, pero las fuerzas de físicas deben aplicarse en FixedUpdate;
	// si no, el resultado depende de los fps.
	public void MoveObject()
	{
		if (grabbedObject == null) return;

		Vector3 targetPos = cam.transform.position + cam.transform.forward * grabDistance - holdOffset;

		Vector3 force = (targetPos - grabbedObject.position) * grabStrength;
		grabbedObject.AddForce(force, ForceMode.Acceleration);
	}

	/// <summary>Al soltar el clic derecho, devuelve la gravedad al objeto y lo suelta.</summary>
	// NOTA: el amortiguamiento se restaura a 0.05f fijo, no al valor que tenía el objeto antes de agarrarlo.
	// Conviene guardar el valor original al agarrar.
	private void ReleaseObject()
	{
		if (grabbedObject == null) return;

		grabbedObject.linearDamping = 0.2f;
		
		grabbedObject.useGravity = true;
		grabbedObject = null;
	}

	#endregion


	/// <summary>
	/// Para evitar que el editor de unity se estropee algunas funciones, no es una funcion importante
	/// </summary>
	private void OnDisable()
	{
		Cursor.lockState = CursorLockMode.None;
		Cursor.visible = true;
	}

	public void SetInputFieldSelectedNPC(bool x){ inputFieldSelectedNPC = x; }
}
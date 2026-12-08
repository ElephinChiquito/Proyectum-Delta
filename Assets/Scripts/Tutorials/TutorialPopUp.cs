using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

/// <summary>
/// Tutorial interactivo del modo editor. Cada paso (step) muestra un texto de TutorialPopUp.dialogs
/// (los rellena LanguageButton según el idioma) y avanza cuando el jugador hace la acción pedida.
/// <para/>
/// CÓMO FUNCIONA: otros scripts avisan de que el jugador hizo algo llamando a un método SetFirstTime...True
/// (por ejemplo, FlyCamera al pulsar Z llama a SetFirstTimeZPushedTrue). Ese método solo activa su bandera si
/// el tutorial está justo en el paso correspondiente. ContinueTutorial (llamado cada frame desde FlyCamera.Update
/// mientras el tutorial no esté completado) comprueba la bandera del paso actual y avanza.
/// <para/>
/// Pasos: 0 intro, 1 mover, 2 subir/bajar, 3 menú, 4 salir del menú, 5 crear escena, 6 borrar (Z), 7 deshacer,
/// 8 puertas, 9 viajar, 10 pestaña objetos, 11 volver, 12 configuración, 13 copiar prompt, 14 pegar JSON,
/// 15 crear escena, 16 abrir ClickMenu, 17 cerrarlo, 18 terminar (C), 19 fin.
/// </summary>
// NOTA 1: si renombras los métodos SetFirstTime...True que usan botones (OnClick en el Inspector), hay que
// volver a asignarlos. Los estáticos (Z, Ctrl+Z, viajar, ClickMenu) los llaman scripts, no el Inspector.
// NOTA 2: hay 13 banderas, 13 métodos casi iguales y dos bloques que las reinician. Se puede simplificar con
// un único enum de pasos y una sola bandera: Notify(Paso p) { if (step == (int)p) accionHecha = true; }.
// NOTA 3: la mezcla de campos static e instancia es inconsistente (algunas banderas son static y otras no).
// Los static sobreviven a SceneManager.LoadScene, los de instancia no.
public class TutorialPopUp : MonoBehaviour
{
	#region Referencias y estado

	// ---------- Referencias (Inspector) ----------
	[SerializeField] private GameObject tutorialCanvasReference; // arrástralo en el inspector
	[SerializeField] Image buttonCreate;
	[SerializeField] Image buttonView;
	[SerializeField] Image buttonDoor;
	[SerializeField] Image roomCounter;      // NOTA: no se usa en este script
	[SerializeField] Image objectsMenu;
	[SerializeField] Image auxMenu;
	[SerializeField] Image copyAIPrompt;
	[SerializeField] Image forceJson;
	[SerializeField] Image backAuxMenu;
	[SerializeField] public TextMeshProUGUI tutorialText;

	/// <summary>Canvas del tutorial (copia estática de la referencia, asignada en Awake).</summary>
	public static GameObject tutorialCanvas;

	/// <summary>Paso actual del tutorial (índice en dialogs).</summary>
	public static int step = 0;

	/// <summary>Textos de cada paso en el idioma actual. Los asigna LanguageButton.SetLanguage.</summary>
	public static string[] dialogs;

	// ---------- Colores del parpadeo de los botones ----------
	// NOTA: al terminar el parpadeo el botón se deja con colorAzulBoton, aunque su color original fuera otro.
	Color colorRojo = new Color(0.5f, 0.0f, 0.1f);
	Color colorAzulBoton = new Color(0.1647f, 0.2039f, 0.3137f);

	#endregion

	#region Banderas de acciones del jugador (una por paso)

	// Cada método SetFirstTime...True activa su bandera solo si el tutorial está en ese paso.

	private bool firstTimeCreatePushed = false;
	/// <summary>Botón "crear escena" pulsado (pasos 5 y 15).</summary>
	public void SetFirstTimeCreatePushedTrue() { if (step == 5 || step == 15) firstTimeCreatePushed = true; }

	private static bool firstTimeViewPushed = false;
	/// <summary>Botón de salir del menú pulsado (paso 4).</summary>
	public void SetFirstTimeViewPushedTrue() { if (step == 4) firstTimeViewPushed = true; }

	private static bool firstTimeZPushed = false;
	/// <summary>Tecla Z (borrar) usada (paso 6).</summary>
	public static void SetFirstTimeZPushedTrue() { if (step == 6) firstTimeZPushed = true; }

	private static bool firstTimeCtrlZPushed = false;
	/// <summary>Ctrl+Z (deshacer) usado (paso 7).</summary>
	public static void SetFirstTimeCtrlZPushedTrue() { if (step == 7) firstTimeCtrlZPushed = true; }

	private static bool firstTimeDoorPushed = false;
	/// <summary>Botón de crear puerta pulsado (paso 8).</summary>
	public void SetFirstTimeDoorPushedTrue() { if (step == 8) firstTimeDoorPushed = true; }

	public static bool firstTimeTravel = false;
	/// <summary>Viaje por una puerta realizado (paso 9).</summary>
	public static void SetFirstTimeTravelTrue() { if (step == 9) firstTimeTravel = true; }

	public bool firstTimeObjectsPushed = false;
	/// <summary>Pestaña de objetos pulsada (paso 10).</summary>
	public void SetFirstTimeObjectsPushedTrue() { if (step == 10) firstTimeObjectsPushed = true; }

	public bool firstTimeBackAuxButton = false;
	/// <summary>Botón de volver del menú auxiliar pulsado (paso 11).</summary>
	public void SetFirstTimeBackAuxButtonTrue() { if (step == 11) firstTimeBackAuxButton = true; }

	public bool firstTimeConfigPushed = false;
	/// <summary>Pestaña de configuración pulsada (paso 12).</summary>
	public void SetFirstTimeConfigPushedTrue() { if (step == 12) firstTimeConfigPushed = true; }

	public bool firstTimeCopyPushed = false;
	/// <summary>Botón de copiar el prompt pulsado (paso 13).</summary>
	public void SetFirstTimeCopyPushedTrue() { if (step == 13) firstTimeCopyPushed = true; }

	public bool firstTimeForceJsonPushed = false;
	/// <summary>Botón de forzar JSON pulsado (paso 14).</summary>
	public void SetFirstTimeForceJsonPushedTrue() { if (step == 14) firstTimeForceJsonPushed = true; }

	public static bool firstTimeClickMenuOpen = false;
	/// <summary>ClickMenu abierto (paso 16). Lo llama ClickMenu.SelectGO.</summary>
	public static void SetFirstTimeClickMenuOpenTrue() { if (step == 16) firstTimeClickMenuOpen = true; }

	public static bool firstTimeClickMenuClosed = false;
	/// <summary>ClickMenu cerrado (paso 17). Lo llama ClickMenu.Unlock.</summary>
	public static void SetFirstTimeClickMenuClosedTrue() { if (step == 17) firstTimeClickMenuClosed = true; }

	#endregion

	#region Inicio, fin y reinicio

	void Awake()
	{
		// Copiamos la referencia serializada al campo estático
		tutorialCanvas = tutorialCanvasReference;
	}

	/// <summary>Muestra el texto del paso actual. La llama StartManager tras cargar el idioma.</summary>
	// NOTA: si dialogs todavía es null (LanguageButton no se ha ejecutado) esto lanza NullReferenceException.
	public void StartTutorialPopUp()
	{
		tutorialText.text = dialogs[step];
	}

	/// <summary>Termina o salta el tutorial: lo oculta y lo marca como completado (se guarda).</summary>
	// NOTA: el comentario antiguo del principio del fichero ("falta actualizar tutorialPlayed = true") ya está resuelto aquí.
	public void EndTutorial()
	{
		Debug.Log("Tutorial skipped");
		tutorialCanvas.SetActive(false);
		VariablesLoader.Data.tutorialPlayed = true;
		VariablesLoader.Save();
	}

	/// <summary>Reinicia el tutorial desde el paso 0 (botón de la configuración).</summary>
	// NOTA: Wait(3) devuelve un IEnumerator pero no se arranca con StartCoroutine, así que no espera nada.
	// Para esperar 3 frames haría falta StartCoroutine y que Reload/SetActive estuvieran dentro de esa corrutina.
	public void RestartTutorial()
	{
		VariablesLoader.Data.tutorialPlayed = false;
		VariablesLoader.Save();

		// Reiniciar variables
		step = 0;
		firstTimeCreatePushed = false;
		firstTimeViewPushed = false;
		firstTimeZPushed = false;
		firstTimeCtrlZPushed = false;
		firstTimeDoorPushed = false;
		firstTimeTravel = false;
		firstTimeObjectsPushed = false;
		firstTimeBackAuxButton = false;
		firstTimeConfigPushed = false;
		firstTimeCopyPushed = false;
		firstTimeForceJsonPushed = false;
		firstTimeClickMenuOpen = false;
		firstTimeClickMenuClosed = false;

		Wait(3);

		Reload();
		tutorialCanvas.SetActive(true);
	}

	/// <summary>Espera x frames (hay que lanzarla con StartCoroutine).</summary>
	public IEnumerator Wait(int x)
	{
		for (int i = 0; i < x; i++)
			yield return null;
	}

	/// <summary>Vuelve a escribir el texto del paso actual (por ejemplo, tras cambiar de idioma).</summary>
	public void Reload()
	{
		tutorialText.text = dialogs[step];
	}

	#endregion

	#region Avance del tutorial

	/// <summary>
	/// Se llama cada frame (desde FlyCamera.Update) mientras el tutorial esté activo.
	/// Permite navegar con B (atrás) y N (adelante) y avanza solo cuando se cumple la condición del paso actual.
	/// </summary>
	public void ContinueTutorial()
	{
		// Navegar el tutorial con las teclas B y N
		if (Input.GetKeyDown(KeyCode.B)) PrevDialog();
		if (Input.GetKeyDown(KeyCode.N))
		{
			// Salvo en el último paso real: el último mensaje del array ("esto es un error") existe solo para no salirse
			// del array, así que se usa Length-2 para que el último mensaje real sea alcanzable.
			if (step == dialogs.Length - 2) { return; }
			NextDialog();
		}

		// NOTA: los números de paso están escritos a mano (también en los SetFirstTime...True de arriba).
		// Un enum evitaría errores al insertar o reordenar pasos.
		switch (step)
		{
			case 0:  // Intro: C continúa
				if (Input.GetKeyDown(KeyCode.C))
				{
					NextDialog();
				}
				break;

			case 1:  // Moverse
				if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.A)
				|| Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.D)
				|| Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.LeftArrow)
				|| Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.UpArrow))
				{
					NextDialog();
				}
				break;
			case 2:  // Subir / bajar
				if (Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.E))
				{
					NextDialog();
				}
				break;
			case 3:  // Abrir el menú con espacio; el siguiente botón parpadea
				if (Input.GetKeyDown(KeyCode.Space))
				{
					NextDialog();
					StartCoroutine(MakeButtonNotice(buttonView, colorAzulBoton, colorRojo));
				}
				break;

			case 4:  // Salir del menú (botón o Escape)
				if (firstTimeViewPushed || Input.GetKeyDown(KeyCode.Escape))
				{
					firstTimeViewPushed = false;
					NextDialog();
					StartCoroutine(MakeButtonNotice(buttonCreate, colorAzulBoton, colorRojo));
				}
				break;

			case 5:  // Crear la escena por defecto
				if (firstTimeCreatePushed)
				{
					firstTimeCreatePushed = false;
					firstTimeViewPushed = false;
					NextDialog();
				}
				break;
			case 6:  // Borrar con Z
				if (firstTimeZPushed)
				{
					NextDialog();
				}
				break;
			case 7:  // Deshacer con Ctrl+Z
				if (firstTimeCtrlZPushed)
				{
					NextDialog();
					StartCoroutine(MakeButtonNotice(buttonDoor, colorAzulBoton, colorRojo));
				}
				break;
			case 8:  // Crear una puerta
				if (firstTimeDoorPushed)
				{
					NextDialog();
				}
				break;
			case 9:  // Viajar por una puerta
				if (firstTimeTravel)
				{
					NextDialog();
					StartCoroutine(MakeButtonNotice(objectsMenu, colorAzulBoton, colorRojo));
				}
				break;
			case 10: // Pestaña de objetos
				if (firstTimeObjectsPushed)
				{
					NextDialog();
					StartCoroutine(MakeButtonNotice(backAuxMenu, colorAzulBoton, colorRojo));
				}
				break;
			case 11: // Volver al menú (botón o Escape)
				if (firstTimeBackAuxButton || Input.GetKeyDown(KeyCode.Escape))
				{
					NextDialog();
					StartCoroutine(MakeButtonNotice(auxMenu, colorAzulBoton, colorRojo));
				}
				break;
			case 12: // Pestaña de configuración
				if (firstTimeConfigPushed)
				{
					NextDialog();
					StartCoroutine(MakeButtonNotice(copyAIPrompt, colorAzulBoton, colorRojo));
				}
				break;
			case 13: // Copiar el prompt de la IA
				if (firstTimeCopyPushed)
				{
					NextDialog();
					StartCoroutine(MakeButtonNotice(forceJson, colorAzulBoton, colorRojo));
				}
				break;
			case 14: // Pegar la respuesta de la IA (forzar JSON)
				if (firstTimeForceJsonPushed)
				{
					NextDialog();
					StartCoroutine(MakeButtonNotice(backAuxMenu, colorAzulBoton, colorRojo));
					StartCoroutine(MakeButtonNotice(buttonCreate, colorAzulBoton, colorRojo));
					// El paso 15 reutiliza esta bandera, así que se reinicia
					firstTimeCreatePushed = false;
				}
				break;
			case 15: // Crear la escena nueva
				if (firstTimeCreatePushed)
				{
					NextDialog();
				}
				break;
			case 16: // Abrir el ClickMenu
				if (firstTimeClickMenuOpen)
				{
					NextDialog();
				}
				break;
			case 17: // Cerrar el ClickMenu (o Escape)
				if (firstTimeClickMenuClosed || Input.GetKeyDown(KeyCode.Escape))
				{
					NextDialog();
				}
				break;
			case 18: // Terminar con C
				if (Input.GetKeyDown(KeyCode.C))
				{
					NextDialog();
				}
				break;
			default: // Cualquier otro paso (19 en adelante): terminar el tutorial
				EndTutorial();
				break;
		}
	}

	/// <summary>Avanza al paso siguiente y actualiza el texto.</summary>
	public void NextDialog()
	{
		Debug.Log("Next step: " + (step + 1));
		step = step + 1;
		Reload();
	}

	/// <summary>Vuelve al paso anterior y reinicia todas las banderas.</summary>
	// NOTA: este bloque de reinicio es el mismo que el de RestartTutorial; se puede extraer a un método ResetFlags().
	public void PrevDialog()
	{
		if (step == 0) return;

		step--;
		firstTimeCreatePushed = false;
		firstTimeViewPushed = false;
		firstTimeZPushed = false;
		firstTimeCtrlZPushed = false;
		firstTimeDoorPushed = false;
		firstTimeTravel = false;
		firstTimeObjectsPushed = false;
		firstTimeBackAuxButton = false;
		firstTimeConfigPushed = false;
		firstTimeCopyPushed = false;
		firstTimeForceJsonPushed = false;
		firstTimeClickMenuOpen = false;
		firstTimeClickMenuClosed = false;

		Reload();
	}

	#endregion

	#region Parpadeo de botones

	/// <summary>
	/// Hace parpadear un botón (alterna "highlight" y "background" cada 1.5 s) mientras el tutorial siga en el
	/// mismo paso. Si el botón no está activo, espera. Al cambiar de paso deja el botón con el color de fondo.
	/// </summary>
	private IEnumerator MakeButtonNotice(Image image, Color background, Color highlight)
	{
		int currentStep = step;
		while (step == currentStep)
		{
			if (image.gameObject.activeInHierarchy)
			{
				image.color = highlight;
				yield return new WaitForSecondsRealtime(1.5f);

				image.color = background;
				yield return new WaitForSecondsRealtime(1.5f);
			}
			else { yield return null; }
		}
		image.color = background;
	}

	#endregion
}
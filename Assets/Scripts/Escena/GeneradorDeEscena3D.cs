using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

/// <summary>
/// Núcleo del proyecto. Hace dos trabajos:
/// 1) LEER: convierte el JSON de una sala en objetos y actividad instanciados en la escena.
/// 2) GUARDAR: recorre la escena, convierte cada GameObject generado en su clase de datos
///    (Objeto3D o Activity) y escribe "escena X_Y.json" con las coordenadas de Map2D.
/// <para/>
/// Convenciones que usa (importante respetarlas):
/// - Todo lo generado en tiempo de ejecución se reconoce por el sufijo "(Clone)" en el nombre.
/// - Las actividades llevan el tag "Activity".
/// - Los prefabs de Resources van en minúsculas.
/// - Los JSON se guardan en Application.persistentDataPath.
/// </summary>
public class GeneradorDeEscena3D : MonoBehaviour
{
	#region Campos

	// ---------- Listas de nombres disponibles (se rellenan en EsperarCargaYUsar) ----------

	/// <summary>Nombres de los prefabs de Resources/Objetos3D.</summary>
	public static string[] mainObjects;
	/// <summary>Nombres de los prefabs de Resources/Actividades.</summary>
	public static string[] mainActivities;
	/// <summary>Nombres de los objetos personalizados cargados desde la carpeta externa.</summary>
	public static string[] customObjects;
	/// <summary>Prefabs personalizados (es la caché de CustomObjectsLoader).</summary>
	public static List<GameObject> customList;

	/// <summary>Prefabs de NPC.</summary>
	// NOTA: este campo no se usa en este script. Si no lo usa nadie más, se puede borrar.
	public GameObject[] npc;

	[SerializeField] ObjectTimer objectTimer;

	/// <summary>True cuando ya se ha cargado la sala inicial al arrancar.</summary>
	public static bool escenaInicialCargada = false;

	// Ruta del último historial cargado: evita crear dos veces la misma escena (duplicados).
	private string lastSceneCreated = "";

	#endregion

	#region Arranque

	/// <summary>
	/// Corrutina de arranque: espera a que CustomObjectsLoader termine, rellena las listas
	/// de nombres disponibles y, si ya existe el fichero de la sala 0_0, la crea.
	/// La lanza StartManager (LoadThenStartSystems).
	/// </summary>
	public System.Collections.IEnumerator EsperarCargaYUsar()
	{
		// Esperar a que terminen de cargarse los objetos de la carpeta externa
		while (!CustomObjectsLoader.isLoadingComplete)
			yield return null;

		Debug.Log("Loading custom objects list on start for generador de escenas 3d");

		// Cargar todos los prefabs de Resources/Objetos3D
		GameObject[] prefabs = Resources.LoadAll<GameObject>("Objetos3D");
		// Prefabs de actividades (Resources/Actividades), para poder comprobarlas fácilmente
		GameObject[] activityPrefabs = Resources.LoadAll<GameObject>("Actividades");

		// Objetos de la carpeta externa
		customList = CustomObjectsLoader.prefabCache;
		GameObject[] customPrefabs = customList.ToArray();

		// Guardar solo los nombres (es lo que se compara con el "type" del JSON)
		mainObjects = prefabs.Select(p => p.name).ToArray();
		mainActivities = activityPrefabs.Select(p => p.name).ToArray();
		customObjects = customPrefabs.Select(p => p.name).ToArray();

		// Cargar la sala inicial si existe su fichero
		// NOTA: se comprueba Map2D.x/y pero se crea siempre (0, 0). Funciona porque Map2D arranca en 0,0.
		if (File.Exists(Path.Combine(Application.persistentDataPath, "escena " + Map2D.x + "_" + Map2D.y + ".json")))
		{
			Debug.Log("VOY A GENERAR LA ESCENA 0_0");
			CrearEscena(0, 0);
		}

		escenaInicialCargada = true;
	}

	#endregion

	#region Generar desde el historial de la IA

	/// <summary>
	/// Genera la sala a partir del historial de IA más reciente (historial_ia_*.json).
	/// Se llama desde un botón. Si no existe ningún historial, crea uno por defecto (tutorial).
	/// </summary>
	public void GenerarEscena()
	{
		// Buscar el fichero más reciente
		string directorio = Application.persistentDataPath;
		string[] archivos = Directory.GetFiles(directorio, "historial_ia_*.json");

		// Si no hay ninguno, crear el de tutorial (un NPC y una TestActivity)
		if (archivos.Length == 0)
		{
			Debug.LogWarning("No se encontraron ficheros de escena en: " + directorio);
			GestorHistorialIA.GuardarRespuestaForzada(@"{
  ""objects"": [
        {
            ""type"": ""npc"",
            ""position"": {
                ""x"": -2.0,
                ""y"": 0.0,
                ""z"": -2.5
            },
            ""scale"": 1.0,
            ""rotation"": ""north"",
            ""dialog"": ""Hola, soy un NPC, mi función principal es ser utilizado como recurso educativo en manera de profesor interactuable, puedo ser interactuado varias veces cada punto separa mis interacciones.""
        }
    ],
	""activity"": {
		""type"": ""TestActivity"",
		""position"": { ""x"": 6, ""y"": 0, ""z"": 2 },
		""scale"": 1,
		""rotation"": ""south"",
		""physics"": false,
		""questions"": [
			{
				""question"": ""¿Qué absorben los árboles?"",
				""options"": [""Oxígeno"", ""Dióxido de carbono"", ""Helio"", """"],
				""correctAnswer"": 1
			},
			{
				""question"": ""¿Qué producen los árboles?"",
				""options"": [""Oxígeno"", ""Metano"", ""Hidrógeno"", ""Nitrógeno""],
				""correctAnswer"": 0
			}
		]
	}
}");
			// Actualizar la lista para que incluya el fichero recién creado
			archivos = Directory.GetFiles(directorio, "historial_ia_*.json");
		}

		// Ordenar por fecha de creación y quedarse con el último
		string ruta = archivos.OrderByDescending(File.GetCreationTime).First();

		// No permitir crear dos veces la misma escena
		if (lastSceneCreated.Equals(ruta))
		{
			Debug.Log("Escena ya creada con anterioridad, se quieren evitar duplicados.");
			return;
		}
		lastSceneCreated = ruta;

		Debug.Log("Cargando fichero: " + ruta);

		// Leer el JSON y convertirlo en Escena3D
		string json = File.ReadAllText(ruta);
		Escena3D escena = Escena3D.Cargar(json);
		if (escena == null || (escena.objects == null && escena.activity == null))
		{
			Debug.LogError("Error: El JSON está vacío o mal formado: " + ruta);
			return;
		}

		// Crear los objetos (en la sala generada por la IA todos llevan físicas)
		foreach (Objeto3D objeto in escena.objects)
		{
			objeto.physics = true;
			Debug.Log($"Creando objeto: {objeto.type} en {objeto.position} y con physics = {objeto.physics}");
			CrearObjeto(objeto);
		}

		// Crear la actividad única, si la hay.
		// IMPORTANTE: va DESPUÉS de los objetos, porque PedestalActivity busca su objeto objetivo entre los ya creados.
		if (escena.activity != null && !string.IsNullOrEmpty(escena.activity.type))
		{
			Activity actividad = escena.activity;
			Debug.Log($"Creando actividad: {actividad.type} en {actividad.position} y con physics = {actividad.physics}");

			CrearActivity(actividad);
		}

		// Guardar siempre por si se cierra el proyecto
		SaveScene();
		Debug.Log("Escena generada con " + escena.objects.Count + " objects.");
		objectTimer.IniciarMostrado();
	}

	#endregion

	#region Crear (leer JSON -> escena)

	/// <summary>
	/// Crea la sala de coordenadas (x, y) leyendo su fichero "escena x_y.json".
	/// Se usa al arrancar y al viajar entre habitaciones (DoorBehaviour.Travel).
	/// Debe existir el fichero (el que llama lo comprueba antes).
	/// </summary>
	public static void CrearEscena(int x, int y)
	{
		string ruta = Path.Combine(Application.persistentDataPath, "escena " + x + "_" + y + ".json");

		Debug.Log("Cargando fichero: " + ruta);

		string json = File.ReadAllText(ruta);
		Escena3D escena = Escena3D.Cargar(json);

		foreach (Objeto3D objeto in escena.objects)
		{
			Debug.Log($"Creando objeto: {objeto.type} en {objeto.position}");
			CrearObjeto(objeto);
		}
		if (escena.activity != null && !string.IsNullOrEmpty(escena.activity.type))
		{
			// El código actual trata las actividades como objetos físicos singulares,
			// que para las actividades previstas funciona bien. La escalabilidad es dudosa
			// (cada actividad nueva obliga a tocar CrearActivity y Transform2Objeto3D).
			Activity objeto = escena.activity;
			Debug.Log($"Creando actividad: {objeto.type} en {objeto.position} y con physics = {objeto.physics}");

			CrearActivity(objeto);
			Debug.Log("Actividad: " + escena.activity.type);
		}

		Debug.Log("Escena generada con " + escena.objects.Count + " objects.");
	}

	/// <summary>
	/// Instancia un objeto en la escena a partir de sus datos.
	/// El prefab sale de Resources/Objetos3D (objetos propios) o de la caché de objetos personalizados.
	/// Después aplica posición, escala y rotación.
	/// </summary>
	public static void CrearObjeto(Objeto3D objeto)
	{
		GameObject go = null;

		// ---- Caso 1: objeto propio del juego (Resources/Objetos3D, nombres en minúsculas) ----
		if (mainObjects.Contains(objeto.type.ToLower()))
		{
			GameObject prefab = Resources.Load<GameObject>("Objetos3D/" + objeto.type.ToLower());

			if (prefab == null)
			{
				Debug.LogWarning("Prefab no encontrado para: " + objeto.type);
				return;
			}

			go = Instantiate(prefab);

			// El NPC además recibe su texto de diálogo
			if (objeto.type.ToLower().Equals("npc"))
			{
				NpcDialog dialogoScript = go.GetComponent<NpcDialog>();
				if (dialogoScript != null && !string.IsNullOrEmpty(objeto.dialog))
				{
					dialogoScript.textoDialogo = objeto.dialog;
				}
			}
		}

		// ---- Caso 2: objeto personalizado (carpeta externa) ----
		// NOTA: aquí la comparación distingue mayúsculas; los objetos propios no.
		// Se podría comparar con ToLower() si customObjects también se pasa a minúsculas.
		else if (customObjects.Contains(objeto.type))
		{
			// Buscar el prefab por nombre en la caché
			GameObject prefab = null;

			foreach (GameObject customGO in customList)
			{
				if (customGO.name.Equals(objeto.type))
				{
					prefab = customGO;
					break;
				}
			}

			if (prefab == null)
			{
				Debug.LogWarning("Prefab no encontrado para: " + objeto.type);
				return;
			}

			go = Instantiate(prefab);
			go.SetActive(true);   // los prefabs de la caché están desactivados
			go.AddComponent<PhysicsVariable>();
		}

		// ---- Caso 3: tipo desconocido ----
		else
		{
			Debug.LogWarning("type de objeto no reconocido: " + objeto.type);
			return;
		}

		// ---- Gestion de fisicas en Delta y Phi ----
		PhysicsVariable physicsVar = go.GetComponent<PhysicsVariable>();

		if (physicsVar != null)
		{
			physicsVar.SetValue(objeto.physics);

			// Si estas en modo editor que sea falso
			bool enablePhysics = !VariablesLoader.Data.freeCamera && physicsVar.GetValue();

			Rigidbody rb = go.GetComponentInChildren<Rigidbody>();

			if (rb == null)
			{
				rb = go.AddComponent<Rigidbody>();
			}

			if (rb != null)
			{
				rb.linearDamping = 0.2f;
				rb.angularDamping = 1.0f;

				rb.useGravity = enablePhysics;
				rb.isKinematic = !enablePhysics; // Kinematic hace que sea como si no hubiera fisicas

				rb.collisionDetectionMode =
					CollisionDetectionMode.ContinuousSpeculative;
			}
		}

		// ---- Transform final ----
		go.transform.position = objeto.position.ToVector3();
		go.transform.localScale = new Vector3(
			objeto.scale, objeto.scale, objeto.scale);
		go.transform.rotation = objeto.Rotation;
	}

	/// <summary>
	/// Instancia la actividad desde Resources/Actividades y la configura según su tipo:
	/// - TestActivityData: añade las preguntas al script TestActivity.
	/// - PedestalActivityData: busca el objeto objetivo en la escena y crea su sombra.
	/// </summary>
	public static void CrearActivity(Activity activity)
	{
		GameObject prefab = Resources.Load<GameObject>("Actividades/" + activity.type.ToLower());

		if (prefab == null)
		{
			Debug.LogWarning("Prefab no encontrado para: " + activity.type);
			return;
		}

		GameObject go = Instantiate(prefab);

		go.transform.position = activity.position.ToVector3();
		go.transform.localScale = new Vector3(activity.scale, activity.scale, activity.scale);
		go.transform.rotation = activity.Rotation;

		// IMPORTANTE: SaveScene usa este tag para distinguir actividades de objetos normales
		go.tag = "Activity";

		// ---- Actividad tipo test ----
		if (activity is TestActivityData testData)
		{
			TestActivity testScript = go.GetComponent<TestActivity>();
			if (testScript != null && testData.questions != null && testData.questions.Length != 0)
			{
				// Añadir todas las preguntas
				foreach (Pregunta pregunta in testData.questions)
				{
					string question = pregunta.question;
					string[] options = pregunta.options;
					int correctAnswer = pregunta.correctAnswer;

					testScript.AddNewQuestion(question, options, correctAnswer);

					Debug.Log("Añadiendo pregunta question: " + question + "  |  correctAnswer: " + correctAnswer);
				}
			}
			else
			{
				Debug.LogWarning("error en la creacion de activity problema con el script");
			}
		}
		// ---- Actividad del pedestal (resto de casos: añadir aquí las nuevas) ----
		else if (activity is PedestalActivityData pedestalData)
		{
			PedestalActivity pedestalScript = go.GetComponent<PedestalActivity>();
			if (pedestalScript != null && pedestalData.objectiveGo != null)
			{
				// Buscar entre todos los objetos activos alguno con el nombre del objetivo
				GameObject[] objetos = FindObjectsByType<GameObject>(FindObjectsInactive.Exclude);

				for (int i = 0; i < objetos.Length; i++)
				{
					// Convierte el nombre (string del JSON) en el GameObject real de la escena
					if (objetos[i].name.Equals(pedestalData.objectiveGo + "(Clone)"))
					{
						pedestalScript.setObjectiveGo(objetos[i]);

						// Crear la sombra (copia del objetivo, hija de la actividad)
						GameObject shadowGo = Instantiate(objetos[i], go.transform);
						pedestalScript.setShadowGo(shadowGo);

						break;
					}
				}
			}
			else
			{
				Debug.LogWarning("Error, no se encontro un pedestal u objeto valido para la actividad Pedestal");
			}
		}
		else
		{
			Debug.LogWarning("type de objeto no reconocido: " + activity.type);
			return;
		}
	}

	#endregion

	#region Guardar (escena -> JSON)

	/// <summary>
	/// Guarda la sala actual en "escena X_Y.json" (X, Y vienen de Map2D).
	/// Recorre todos los GameObject activos; los que tienen "Clone" en el nombre se convierten
	/// en Objeto3D (o en Activity si llevan el tag "Activity").
	/// </summary>
	public static void SaveScene()
	{
		if (!escenaInicialCargada)
		{
			Debug.LogWarning("No se guarda: escena todavía cargando");
			return;
		}
		// NOTA: Esto se desactiva si se esta en el modo !freecam Proy Phi
		if (!VariablesLoader.Data.freeCamera)
		{
			Debug.Log("Se evita guardar en el modo Demo Proy Phi");
			return;
		}
		// NOTA: FindObjectsByType recorre TODA la escena. Es costoso y se llama a menudo
		// (al cerrar el menú de click, al borrar...). Más adelante conviene mantener
		// una lista de los objetos generados en vez de buscarlos cada vez.
		GameObject[] todos = FindObjectsByType<GameObject>(FindObjectsInactive.Exclude);
		Escena3D copy = new Escena3D();
		// Este es el activity se guarda y se trata el ultimo
		GameObject activityGO = null;

		foreach (GameObject obj in todos)
		{
			// La sombra de PedestalActivity no se guarda
			if (obj.name.Contains("Shadow")) continue;

			// Objeto normal
			if (obj.name.Contains("Clone") && !obj.tag.Equals("Activity"))
			{
				Objeto3D aux = Transform2Objeto3D(obj);
				copy.objects.Add(aux);
			}
			// Actividad
			if (obj.name.Contains("Clone") && obj.tag.Equals("Activity"))
			{
				// Se debe guardar la actividad la ultima
				activityGO = obj;
				continue;
			}
		}

		if(activityGO != null)
		{
			// Guardar la actividad
			Debug.Log("Guardando la actividad de la escena");
			
			Activity aux = (Activity)Transform2Objeto3D(activityGO);
			if (aux == null)
			{
				Debug.LogWarning("Warning la actividad en cuestion es null al guardar la escena, esto puede pasar porque la actividad de pedestal no tenga el objectiveGo");
			}
			else
			{
				copy.activity = aux;
			}
		}

		string json = copy.ToJson();
		string ruta = Path.Combine(Application.persistentDataPath, "escena " + Map2D.x + "_" + Map2D.y + ".json");
		File.WriteAllText(ruta, json);
		Debug.Log("Escena guardada en: " + ruta + "En la habitacion: " + "escena " + Map2D.x + "_" + Map2D.y + ".json");
	}

	/// <summary>
	/// Rellena los datos comunes (type, posición, escala, rotación, diálogo, físicas)
	/// de un Objeto3D (o subclase) a partir de un GameObject de la escena.
	/// </summary>
	private static void RellenarObjeto3D(GameObject obj, Objeto3D destino)
	{
		destino.type = obj.name.Replace("(Clone)", "").Trim();

		destino.position = new Vector3Data
		(
			obj.transform.position.x,
			obj.transform.position.y,
			obj.transform.position.z
		);

		// Solo se guarda la X: la escala es uniforme
		destino.scale = obj.transform.localScale.x;

		// Se guarda la rotación exacta (Quaternion). Antes se comprobaban 4 casos (north...)
		// pero era incorrecto: un objeto con físicas se mueve y gira libremente.
		destino.rotationExacta = obj.transform.rotation;

		// NOTA: si el nombre contiene "npc" pero no tiene NpcDialog, GetComponent devuelve null
		// y esta línea lanza NullReferenceException. Comprobar null o usar TryGetComponent.
		if (obj.name.Contains("npc"))
		{
			destino.dialog = obj.GetComponent<NpcDialog>().textoDialogo;
		}

		// Si no tiene PhysicsVariable (objetos propios) se guarda como true
		PhysicsVariable pv = obj.GetComponent<PhysicsVariable>();
		if (pv != null) { destino.physics = pv.GetValue(); }
		else { destino.physics = true; }
	}

	/// <summary>
	/// Convierte un GameObject de la escena en su clase de datos:
	/// - con tag "Activity": TestActivityData o PedestalActivityData (según el script que tenga);
	/// - en otro caso: Objeto3D.
	/// Devuelve null si la actividad no es reconocida o si el objeto objetivo del pedestal ya no existe.
	/// </summary>
	public static Objeto3D Transform2Objeto3D(GameObject obj)
	{
		if (obj.tag.Equals("Activity"))
		{
			// ---- Test ----
			TestActivity test = obj.GetComponentInChildren<TestActivity>();
			if (test != null)
			{
				TestActivityData data = new TestActivityData();
				RellenarObjeto3D(obj, data);
				data.type = TestActivityData.TYPE;   // el nombre del prefab puede variar en mayúsculas
				data.questions = test.PreguntasParaGuardar();
				return data;
			}

			// ---- Pedestal ----
			PedestalActivity pedestalActivity = obj.GetComponentInChildren<PedestalActivity>();
			if (pedestalActivity != null)
			{
				PedestalActivityData data = new PedestalActivityData();
				RellenarObjeto3D(obj, data);
				data.type = PedestalActivityData.TYPE;

				// Si el objectiveGo ya no existe (se borró), no hay nada que guardar: devolver null
				GameObject objectiveGo = pedestalActivity.getObjectiveGo();
				if (objectiveGo == null) { return null; }

				// NOTA (posible bug): objectiveGo es el objeto de la escena, y su nombre lleva "(Clone)".
				// Al recargar, CrearActivity compara contra el nombre SIN "(Clone)", así que tras guardar
				// y volver a cargar la sala el objetivo no se encontraría. Habría que guardar el nombre limpio
				// (como hace RellenarObjeto3D con type).
				data.objectiveGo = objectiveGo.name.Replace("(Clone)", "").Trim();
				return data;
			}

			// Para añadir otra actividad: else if (obj.GetComponentInChildren<OtraActividad>() ...)

			// Tiene tag Activity pero ningún script de actividad conocido
			Debug.LogWarning("Actividad sin script reconocido: " + obj.name);
			return null;
		}
		// Si no es una actividad, es un objeto3D normal
		else
		{
			Objeto3D aux = new Objeto3D();
			RellenarObjeto3D(obj, aux);
			return aux;
		}
	}

	#endregion

	#region Limpieza

	/// <summary>
	/// Destruye todo lo generado en tiempo de ejecución (los GameObject con "Clone" en el nombre),
	/// activos o no. Se usa antes de cambiar de habitación.
	/// NOTA: borra cualquier objeto con "Clone" en el nombre, sea tuyo o no (por ejemplo, un clon de UI).
	/// Si algún día falla algo raro al viajar de sala, empieza buscando por aquí.
	/// </summary>
	public static void CleanScene()
	{
		GameObject[] todos = FindObjectsByType<GameObject>(FindObjectsInactive.Include);
		foreach (GameObject obj in todos)
		{
			if (obj.name.Contains("(Clone)"))
			{
				// Se desactiva pq el programa de pedestal lo necesita asi para que no de error
				obj.SetActive(false);
				Destroy(obj);
			}
		}
	}

	/// <summary>
	/// Este codigo es para el boton, que se usa para limpiar la escena entera
	/// En este caso se necesita tanto borrar la escena como guardar la escena desp
	/// por tanto se debe guardar desp de borrar
	/// </summary>
	public static async void CleanSceneButtonEditor()
	{
		CleanScene();
		await Awaitable.NextFrameAsync();
    	SaveScene();
	}


	#endregion
}
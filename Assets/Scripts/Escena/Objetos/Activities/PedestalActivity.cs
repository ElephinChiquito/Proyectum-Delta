using Unity.VisualScripting;
using UnityEngine;

/// <summary>
/// Actividad del pedestal: el jugador debe buscar un objeto (objectiveGo) y colocarlo en el pedestal.
/// Una "sombra" semitransparente del objeto previsualiza dónde encaja (en snapPoint).
/// GeneradorDeEscena3D.CrearActivity rellena objectiveGo y shadowGo al crear la actividad.
/// </summary>
public class PedestalActivity : MonoBehaviour
{
	#region Campos (Inspector)

	/// <summary>Objeto de la escena que hay que colocar en el pedestal.</summary>
	[SerializeField] GameObject objectiveGo;
	private string objectiveName;
	/// <summary>Punto del pedestal donde encaja el objeto (y donde se coloca la sombra).</summary>
	[SerializeField] Transform snapPoint;
	/// <summary>Copia transparente del objetivo que muestra dónde va.</summary>
	[SerializeField] GameObject shadowGo;
	/// <summary>Material transparente de la sombra (se asigna en el prefab).</summary>
	[SerializeField] private Material shadowMaterial;
	
	// Para confetti
	[SerializeField] private ParticleSystem confetti;
	private bool activityCompleted = false;

	#endregion

	public void Awake()
	{
		activityCompleted = false;
	}

	#region Objetivo y sombra

	/// <summary>Asigna el objeto objetivo.</summary>
	public void setObjectiveGo(GameObject set) { objectiveGo = set; objectiveName = set.transform.root.name; }

	/// <summary>
	/// Devuelve el objeto objetivo, o null si nunca se asignó o ya fue destruido.
	/// SaveScene usa el null para saber que no puede guardar la actividad.
	/// </summary>
	// NOTA: IsUnityNull() es una extensión de Unity.VisualScripting. "objectiveGo == null" ya detecta
	// los objetos de Unity destruidos y evitaría depender de ese paquete.
	public GameObject getObjectiveGo()
	{
		if (objectiveGo == null) 
		{ 
			// Si existe un nombre aunque se perdiera el gameobject referencia puede quedar otro con el mismo nombre
			if(!string.IsNullOrEmpty(objectiveName))
			{
				// Busca el objeto con (Clone) incluido
				objectiveGo = GameObject.Find(objectiveName);
			}
			else{ return null; }
		}
		return objectiveGo;
	}

	public string getObjectiveName(){ return objectiveName; }

	/// <summary>
	/// Convierte la copia recibida en la sombra del pedestal: la renombra, le quita físicas y scripts,
	/// le pone el material transparente, la coloca en el snapPoint y la deja oculta.
	/// </summary>
	/// <param name="set">Copia del objetivo (ya instanciada como hija de la actividad).</param>
	public void setShadowGo(GameObject set)
	{
		shadowGo = set;

		// Renombrar: el sufijo "_Shadow" hace que SaveScene la ignore, y "(Clone)" que CleanScene la limpie
		shadowGo.name = set.name.Replace("(Clone)", "").Trim() + "_Shadow(Clone)";

		// Quitar físicas y scripts: es solo una imagen
		foreach (var c in shadowGo.GetComponentsInChildren<Collider>()) Destroy(c);
		foreach (var rb in shadowGo.GetComponentsInChildren<Rigidbody>()) Destroy(rb);
		foreach (var m in shadowGo.GetComponentsInChildren<MonoBehaviour>()) Destroy(m);

		// Material transparente en todas las mallas (uno por cada submalla)
		foreach (var r in shadowGo.GetComponentsInChildren<Renderer>())
		{
			var mats = new Material[r.sharedMaterials.Length];
			for (int i = 0; i < mats.Length; i++) mats[i] = shadowMaterial;
			r.sharedMaterials = mats;
		}

		// Colocar en el punto de encaje y ocultar hasta que haga falta
		shadowGo.transform.SetPositionAndRotation(snapPoint.position, snapPoint.rotation);
		shadowGo.SetActive(VariablesLoader.Data.freeCamera);
	}

	/// <summary>Devuelve la sombra.</summary>
	public GameObject getShadowGo() { return shadowGo; }

	/// <summary>Muestra u oculta la sombra.</summary>
	public void TurnShadowGo(bool res) { shadowGo.SetActive(res); }

	#endregion

	#region Detección

	/// <summary>
	/// Cuando un collider entra en la zona del pedestal (trigger), si es el objeto objetivo se muestra la sombra.
	/// Solo funciona en modo alumno (no en el editor de cámara libre).
	/// </summary>
	// NOTA 1: no hay OnTriggerExit, así que la sombra se queda visible aunque el objeto salga de la zona.
	// Tampoco se detecta que la actividad se haya completado: de momento solo se enseña la sombra.
	// NOTA 2: si el objetivo se borró (objectiveGo es null) o la sombra no existe, esto lanza NullReferenceException.
	// Conviene comprobar ambos antes de usarlos.
	void OnTriggerEnter(Collider other)
	{
		// Solo en modo alumno
		if (VariablesLoader.Data.freeCamera)
		{
			Debug.Log($"Pedestal no funciona en el editor");
			TurnShadowGo(true);
			return;
		}
		Debug.Log($"Detected collider {activityCompleted}");
		// Se compara el nombre del objeto raíz (con "(Clone)" incluido) con el del objetivo
		if (other.transform.root.name == objectiveName)
		{

			if (!activityCompleted)
			{
				Debug.Log("Actividad Completada");
				activityCompleted = true;

				GameObject correctObject = other.transform.root.gameObject;

				// Desactivar las físicas del objeto
				Rigidbody rb = correctObject.GetComponentInChildren<Rigidbody>();

				if (rb != null)
				{
					rb.useGravity = false;
					rb.isKinematic = true;
				}

				// Colocar el objeto en la posición y rotación de la sombra
				correctObject.transform.SetPositionAndRotation(
					shadowGo.transform.position,
					shadowGo.transform.rotation
				);

				// Ocultar la sombra

				// Reproducir el confeti
				confetti.Play();
			}
			
		}
		else
		{
			TurnShadowGo(true);
		}
	}

	void OnTriggerExit(Collider other)
	{
		if (!VariablesLoader.Data.freeCamera)
		{
			TurnShadowGo(false);
		}
	}

	#endregion
}
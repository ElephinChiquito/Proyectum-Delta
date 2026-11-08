using Unity.VisualScripting;
using UnityEngine;

public class PedestalActivity : MonoBehaviour
{
	[SerializeField] GameObject objectiveGo;
	[SerializeField] Transform snapPoint;
	[SerializeField] GameObject shadowGo;
	[SerializeField] private Material shadowMaterial;   // material transparente, asignado en el prefab


	

	public void setObjectiveGo(GameObject set){ objectiveGo = set; }
	public GameObject getObjectiveGo()
	{
		if(objectiveGo.IsUnityNull()){ return null; } 
		return objectiveGo; 
	}

	public void setShadowGo(GameObject set)
	{
		shadowGo = set;

		// Llevar sombra
		shadowGo.name = set.name.Replace("(Clone)", "").Trim() + "_Shadow(Clone)";
		
		// Fuera físicas y scripts: es solo una imagen
		foreach (var c in shadowGo.GetComponentsInChildren<Collider>()) Destroy(c);
		foreach (var rb in shadowGo.GetComponentsInChildren<Rigidbody>()) Destroy(rb);
		foreach (var m in shadowGo.GetComponentsInChildren<MonoBehaviour>()) Destroy(m);

		// Material transparente en todas las mallas
		foreach (var r in shadowGo.GetComponentsInChildren<Renderer>())
		{
			var mats = new Material[r.sharedMaterials.Length];
			for (int i = 0; i < mats.Length; i++) mats[i] = shadowMaterial;
			r.sharedMaterials = mats;
		}

		shadowGo.transform.SetPositionAndRotation(snapPoint.position, snapPoint.rotation); 
		shadowGo.SetActive(false);
	}
	
	public GameObject getShadowGo(){ return shadowGo; }

	public void TurnShadowGo(bool res){ shadowGo.SetActive(res); }

	// Detectar si entra un objeto en el snapPoint
	// Arreglar para que sea solo si estas en el modo demo.
	void OnTriggerEnter(Collider other)
	{
		// Solo funcionara si estas en el modo demo no en free camera
		if (VariablesLoader.Data.freeCamera)
		{
			return;
		}
		Debug.Log("Detected collider");
		if (other.transform.root.name.Equals(objectiveGo.name))
		{
			Debug.Log("Se encontro el objectiveGo");
			TurnShadowGo(true);
		}
	}


}
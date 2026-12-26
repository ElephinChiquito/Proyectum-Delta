using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;

public class BotonCrearObjetoEspecifico : MonoBehaviour
{
	
	#region Parametros
	[SerializeField] TextMeshProUGUI texto;
	[SerializeField] RawImage rawImage;
	private string nombreObjeto;
	public string GetNombreObjeto(){ return nombreObjeto; }

	#endregion

	#region Setters
	public void Initialize(string nombre, Texture2D imagen)
	{
		this.nombreObjeto = nombre;
		texto.text = nombre;
		rawImage.texture = imagen;

		// Que no tenga clone en el nombre
		gameObject.name = "BotonCrearObjeto";
	}

	#endregion
	
	public void OnClick()
	{
		Debug.Log($"Creando objeto {nombreObjeto}");
		Objeto3D obj3D = new Objeto3D
			(nombreObjeto, new Vector3Data(0,0,0), 1, true);
		GeneradorDeEscena3D.CrearObjeto(obj3D);
	}

}
